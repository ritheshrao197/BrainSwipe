# BrainSwipe — Technical Development Document (TDD)
**Version 1.0** · Companion to BrainSwipe GDD v2.0 · Engine: Unity 6 (URP) · Backend: Firebase

---

## 1. Purpose & Scope

The GDD defines what the game is and why each system exists. This document defines how engineering builds it: concrete architecture, class responsibilities, data schemas, API contracts, and the implementation patterns needed to hit the performance, anti-cheat, and content-pipeline requirements raised in the GDD's Risk Register (§17).

## 2. Tech Stack

| Layer | Choice |
|---|---|
| Engine | Unity 6 (URP) |
| Language | C# |
| Content delivery | Unity Addressables |
| Auth / Profile / Config | Firebase Authentication, Firestore, Remote Config |
| Leaderboards | Firebase Realtime Database (sharded counters) — not Firestore, per GDD §13 |
| Server logic / validation | Firebase Cloud Functions (Node.js or Python) |
| Analytics | Firebase Analytics → BigQuery export |
| Crash reporting | Crashlytics |
| Push | Firebase Cloud Messaging |
| Ad mediation | Vendor TBD (AppLovin MAX or ironSource — open decision, §18) |
| CI/CD | Unity Cloud Build or GitHub Actions + Unity CLI |

## 3. System Architecture

```
Bootstrap
  → Authentication (Firebase Auth, anonymous-first with optional account linking)
  → Player Profile (load/cache PlayerProfile doc)
  → Feed Manager (owns the card queue + selection algorithm)
  → Game Loader (Addressables fetch + pooled instantiation)
  → Question Generator (procedural or content-bank pull)
  → Difficulty Manager (per-category skill score, tier mapping)
  → Reward Manager (XP/coins/combo calculation, writes to profile)
  → Analytics (event dispatch, batched)
  → Save System (local cache + Firestore sync)
```

Each manager is a singleton-scoped service registered at Bootstrap, communicating through a lightweight event bus (`GameEvents.OnAnswerSubmitted`, `GameEvents.OnCardCompleted`, etc.) rather than direct cross-references — this keeps FeedManager, DifficultyManager, and RewardManager decoupled, which matters once Phase 3 multiplayer/AI-coach systems need to listen to the same events.

**Data flow per swipe:**
1. FeedManager requests the next card spec from the selection algorithm (§8).
2. GameLoader pulls the corresponding prefab from the pool (§6) and the question payload from QuestionGenerator (§10).
3. Player answers → AnswerValidated event fires locally (instant feedback) **and** queues a server validation call for any score that touches a leaderboard (§11).
4. RewardManager calculates XP/coins/combo, updates DifficultyManager's skill score, fires AnalyticsEvent.
5. SaveSystem batches the profile delta and flushes on a timer (not per-answer — see Firebase cost mitigation in Risk Register).

## 4. Core Interfaces

```csharp
public interface IGame
{
    void Initialize(GameData data);
    void StartGame();
    AnswerResult Validate(PlayerAnswer answer);
    void Complete();
    void Reset(); // called by pool on recycle, not Destroy
}

public struct AnswerResult
{
    public bool IsCorrect;
    public float ResponseTimeMs;
    public Difficulty QuestionDifficulty;
}
```

Every game type (`MathGame`, `PuzzleGame`, `MemoryGame`, `ReactionGame`, `LogicGame`, `WordGame`) implements `IGame`. FeedManager and RewardManager only ever talk to the interface, never the concrete type — new game types in Phase 3 (creator packs, AI-generated modes) plug in without touching feed or reward logic.

## 5. Data Models

**PlayerProfile** (Firestore, one doc per player, minimal write frequency)
```json
{
  "uid": "string",
  "displayName": "string",
  "ageGate": "under13 | teen | adult",       // drives data-minimization rules, §14
  "xp": 0,
  "coins": 0,
  "streak": { "current": 0, "longest": 0, "freezeAvailable": false },
  "skillScores": { "math": 1200, "logic": 1150, "memory": 1300, "...": "..." },
  "ownedThemes": [],
  "premium": false,
  "lastSyncedAt": "timestamp"
}
```

**GameData** (content bank entry — expands GDD §33)
```json
{
  "id": "string",
  "type": "math | logic | memory | reflex | visual | word | color | puzzle",
  "difficulty": "beginner | easy | medium | hard | expert | master",
  "question": { "...": "type-specific payload" },
  "correctAnswer": "...",          // never sent to client in plaintext for ranked modes — see §11
  "rewardXP": 0,
  "rewardCoins": 0,
  "timeLimitMs": 0,
  "source": "procedural | authored | ai_generated",
  "contentBankVersion": 1,
  "createdAt": "timestamp"
}
```

**LeaderboardEntry** (Realtime Database, sharded by scope)
```
/leaderboards/{scope}/{period}/{shardId}/{uid}: { score, timestamp }
```
Sharding avoids hot-document write contention at high DAU; a Cloud Function aggregates shards into a read-optimized snapshot on a schedule (e.g., every 60s) rather than every client reading raw shard data live.

## 6. Object Pooling & Card Lifecycle

This is the primary fix for the "performance degradation" risk flagged earlier — the feed must never call `Instantiate`/`Destroy` on the swipe path.

```csharp
public class GameCardPool : MonoBehaviour
{
    private Dictionary<GameType, Queue<GameCard>> _pools;

    public GameCard Rent(GameType type)
    {
        if (_pools[type].Count > 0) return _pools[type].Dequeue();
        return CreateNewCard(type); // only hits this path on pool exhaustion
    }

    public void Return(GameCard card)
    {
        card.Reset();        // calls IGame.Reset(), clears listeners
        card.gameObject.SetActive(false);
        _pools[card.Type].Enqueue(card);
    }
}
```

Pool size per type should be pre-warmed at Bootstrap based on the visible-card window (typically current + next 2), not grown reactively during gameplay.

## 7. Adaptive Difficulty Engine — Implementation

Per GDD §6: an ELO-style rolling update, not full IRT (deferred to Phase 3).

```csharp
float ComputeSkillDelta(bool correct, float responseTimeMs, float questionDifficultyRating, float playerSkill)
{
    float expected = 1f / (1f + Mathf.Pow(10f, (questionDifficultyRating - playerSkill) / 400f));
    float actual = correct ? 1f : 0f;
    float speedFactor = Mathf.Clamp(1f - (responseTimeMs / questionTimeLimitMs), 0.2f, 1f);
    return K_FACTOR * speedFactor * (actual - expected);
}
```

`K_FACTOR` (~16–24) controls adaptation speed; tune per category since math skill should converge faster than logic skill. Store only the last 15–20 deltas per category (rolling window) rather than full history, so a bad day doesn't permanently anchor the tier.

## 8. Feed Algorithm — Implementation

Selection runs as weighted sampling over a candidate pool, not pure randomness:

```
candidates = ContentBank.Query(playerSkillTier ± 1)
filter out: same category appeared 2+ times in last 10 cards
filter out: this exact question/layout seen in last 7 days (freshness decay)
weight: 80% toward player's top-engagement categories, 20% exploration
if last 2 answers were wrong: force-include one "confidence" card below current tier
select via weighted random from filtered candidates
```

This whole step should run client-side against a locally cached content slice (synced periodically) rather than a server round-trip per card — a network call per swipe would violate the "no waiting" principle from GDD §4.

## 9. Backend & API Contracts (Cloud Functions)

| Function | Purpose |
|---|---|
| `validateAnswer(uid, questionId, answer, clientTimeMs)` | Server confirms correctness against the stored answer (never trust client-reported correctness for ranked/competitive modes) and a plausible time bound; returns XP/coin award |
| `submitRankedScore(uid, mode, score, sessionToken)` | Writes to the sharded leaderboard structure only after passing `validateAnswer` checks for every question in the run |
| `getLeaderboard(scope, period)` | Reads the pre-aggregated snapshot, not raw shards |
| `getDailyChallenge(date)` | Returns the single shared daily question set |

**Firestore security rules** should restrict every player to read/write only their own `PlayerProfile` doc, with `xp`, `coins`, and `skillScores` writable only via Cloud Function (using the Admin SDK), not directly by the client — otherwise a modified client can simply write itself unlimited currency.

## 10. Content Pipeline & AI Generation

- **Procedural (math, color, most reflex):** parameterized template generators running entirely client-side or pre-batched server-side; effectively infinite, no bank needed.
- **Authored/AI-assisted (logic, visual IQ, word, memory layouts):** generation pipeline produces candidates → automated answer-checker validates correctness computationally → duplicate detector checks against existing bank → candidate enters a **quarantine pool** served to a small traffic percentage → promoted to full rotation only after completion/accuracy stats fall within expected range → flagged content (via in-app "report this question") auto-pauses after a report threshold.
- Target minimum bank size before launch: 500–1,000 items per authored category (per GDD §5), versioned (`contentBankVersion`) so old content can be safely deprecated without breaking analytics history.

## 11. Anti-Cheat & Leaderboard Validation

Any score touching a public leaderboard or Daily Challenge ranking must pass through `validateAnswer` server-side — the correct answer is never shipped to the client in plaintext for these modes (only a hash or the question payload, with checking done server-side). Add basic rate limiting per `uid`/device (max submissions per minute) to blunt scripted/bot submission attempts, and flag statistically implausible response-time patterns for manual review.

## 12. Performance Engineering

- Addressables grouped by category and remote-hosted, with local caching so offline/poor-network players aren't blocked mid-feed.
- CI-enforced memory ceiling: fail the build if a profiling pass exceeds 250MB on the baseline test device.
- Frame budget: card swap (pool rent → populate → animate in) must complete within the 300–400ms transition target end-to-end; profile this specifically, not just overall FPS.
- Automated nightly "swipe bot": scripted test that simulates a few hundred swipes across all game types and reports frame-time and memory regressions before merge.

## 13. Analytics Events (core schema)

| Event | Key parameters |
|---|---|
| `game_started` | game_type, difficulty, source (feed/ranked) |
| `answer_submitted` | correct, response_time_ms, combo_count |
| `swipe` | from_card_type, to_card_type, time_on_card_ms |
| `ad_shown` / `ad_clicked` | placement, ad_type |
| `purchase_completed` | sku, price, currency |
| `streak_milestone` | streak_day |
| `content_reported` | question_id, reason |

Batch and flush on a timer (e.g., every 20–30s or 10 events, whichever first) rather than firing a network call per event.

## 14. Security, Privacy & Compliance Implementation

- `ageGate` field set at signup drives a data-minimization branch: `under13` profiles skip collection of any field used purely for ad targeting, disable public profile/DMs, and route to a parental-consent flow before any cloud sync beyond local save.
- No behavioral ad targeting for `under13`/`teen` (per region) — ad mediation SDK configured for contextual-only ads on those profiles.
- Firestore/Realtime DB security rules audited specifically for "can a player write fields they shouldn't" (currency, skill score, leaderboard entries) — these must be Cloud-Function-only writes.

## 15. Testing Strategy

- Unit tests on pure logic: difficulty delta calculation, combo multiplier rules, answer validation functions.
- Automated swipe-regression bot (§12) on every build.
- Device test matrix covering the actual target-market device distribution, tested weekly on physical hardware.
- Staged QA pass per release covering the lives/mode split (§8 of GDD) specifically, since that's the highest-risk UX change from v1.0.

## 16. CI/CD & Release Process

- Trunk-based development with short-lived feature branches; Unity Cloud Build (or GitHub Actions + Unity CLI) triggers on merge to main.
- Content and feature rollouts staged via Remote Config percentage rollout — new game types or feed algorithm changes ship to a small cohort before 100%.
- Crashlytics + Analytics dashboards monitored for the first 24–48 hours of any staged rollout before widening.

## 17. Engineering Work Breakdown by Phase

**Phase 1 (6–8 weeks, scope caveat per GDD §15):** Bootstrap/Auth/Profile, FeedManager + GameCardPool, 4 game types (math, memory, logic, puzzle) implementing `IGame`, DifficultyManager (ELO-lite), RewardManager, casual-feed lives split (§8 of GDD), Firebase wiring, basic analytics events.

**Phase 2 (4–6 weeks):** Cloud Functions for `validateAnswer`/`submitRankedScore`, Realtime DB leaderboard sharding + aggregation, Daily Challenge, social sharing, friends graph, achievements, premium subscription/IAP integration.

**Phase 3 (8–12 weeks):** AI content generation pipeline + quarantine system, multiplayer duel netcode (technical decision pending, §18), tournament infrastructure, creator puzzle pack ingestion, IRT-based difficulty upgrade, seasonal event tooling.

## 18. Open Technical Decisions

- Ad mediation vendor (AppLovin MAX vs. ironSource vs. other) — affects SDK integration timeline.
- Multiplayer duel transport for Phase 3 (Firebase Realtime DB as a lightweight relay vs. a dedicated netcode solution) — depends on expected concurrency and latency requirements once that phase is scoped.
- IRT library/approach for the Phase 3 difficulty upgrade — needs enough Phase 1/2 data volume to evaluate before committing.
- Whether Firestore remains the system of record for `PlayerProfile` at full scale, or migrates to a different store once write volume is measured post-launch.
