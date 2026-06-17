# BrainSwipe — Game Design Document
**Version 2.0** (revised from v1.0) · Engine: Unity 6 (URP) · Platform: Android, iOS

---

## Changelog from v1.0

The core concept, categories, art direction, and progression systems are unchanged. This revision fixes one structural contradiction (lives vs. infinite scroll), replaces three hand-wavy systems ("Adaptive AI," "Feed Algorithm," leaderboards) with concrete mechanics, and adds four sections the original was missing entirely: Trust & Safety, Compliance, Accessibility, and a Risk Register. KPI targets have been rebenchmarked to realistic ranges.

---

## 1. Executive Summary

BrainSwipe turns brain training into a short-form content experience. Instead of watching videos, users swipe vertically through endless micro-games (5–30 seconds each): mental math, logic, memory, reflex, visual IQ, word, color, and puzzle challenges.

Core philosophy: **"Don't watch content. Play content."**

## 2. Vision & Differentiation

The goal is an Infinite Brain Feed where learning feels like scrolling social media. Concretely, that means matching TikTok on feed smoothness and zero-friction continuation, while adding the things TikTok doesn't have: a skill progression system, competitive ranking, and measurable cognitive improvement.

| | BrainSwipe | Lumosity / Elevate | TikTok/Reels |
|---|---|---|---|
| Format | Infinite vertical swipe | Menu → select game | Infinite vertical swipe |
| Session blocks on failure | No (see §8) | No | No |
| Competitive/social layer | Yes (leaderboards, duels) | Limited | Yes |
| Skill progression | Yes (XP, adaptive difficulty) | Yes | No |

The differentiator isn't any single game type — math puzzles and memory games are commoditized — it's the *delivery format*. That makes feed quality (§7) and zero-friction continuation (§8) the two systems that matter most to get right; everything else is replaceable content.

## 3. Target Audience & Compliance

Primary: students 10–25, college students, competitive exam aspirants. Secondary: office employees, puzzle lovers, parents, casual gamers. Stated range: 10–55.

Because the audience explicitly includes minors, this needs to be designed in from day one rather than retrofitted:

- Age-gate at signup; under-13 (or under-16 in EU/UK) accounts get no behavioral/targeted ads, no public profile, no DMs, and require parental consent for data collection (COPPA / GDPR-K compliant flow).
- Comments and "challenge a friend" features need moderation (see §11) before they ship, not after.
- Data collection for the adaptive difficulty and feed algorithm should be minimized for minor accounts — track gameplay signals needed for difficulty tuning, but skip anything used purely for ad targeting.

## 4. Core Gameplay Loop

```
Open App → Continue Feed → Instant Game → Solve → Reward → Swipe Up → Next Game → Repeat
```

No loading screens, no menus, no waiting between cards — this principle should hold for *every* card in the casual endless feed, including after a wrong answer. See §8 for how lives fit into this without contradicting it.

## 5. Game Categories & Content Bank Sizing

Categories are unchanged from v1.0: Mental Math, Logic, Memory, Pattern Recognition, Reflex, Visual IQ, Word Games, Color Games, Puzzle Games, Daily Challenge.

One addition: not all categories scale the same way, and the content pipeline needs to plan for that split now rather than discover it later.

- **Procedurally generatable (effectively infinite):** mental math, color games, most reflex games. These should be parameterized generators, not authored question banks.
- **Hand-authored or semi-procedural (finite, needs a content pipeline):** logic puzzles, visual IQ (find-the-difference, hidden object), word games, memory layouts.

For the finite categories, target a minimum bank of 500–1,000 unique items per category at launch. At a target of 40+ games/session and 100K+ DAU, a category with only 100 items will start repeating within days for power users — repetition is the fastest way to break the "TikTok feels endless" illusion.

## 6. Adaptive Difficulty Engine

"Adaptive AI" needs an actual mechanism. Recommended approach (simple enough to ship in Phase 1, room to grow later):

- Maintain a per-category skill score per player, updated after each answer using a lightweight ELO-style update: correct fast answer → larger increase, correct slow answer → smaller increase, wrong answer → decrease scaled by how easy the question was.
- Map skill score to one of the six difficulty tiers (Beginner → Master) via fixed thresholds.
- Use a rolling window (last 15–20 answers per category) rather than all-time average, so the system adapts to a player having an off day or a streak, rather than locking them into a tier permanently.

This is intentionally simpler than full Item Response Theory (IRT) — IRT is the right upgrade path for Phase 3 once there's enough data volume to calibrate it, but it's overkill for a Phase 1 ship.

## 7. Feed Algorithm

Tracks the same signals as v1.0 (accuracy, time taken, favorite/skipped games, completion rate, daily activity), but the selection logic needs explicit rules, not just "recommends games accordingly":

- **Category diversity:** no more than 2 cards from the same category in any rolling window of 10.
- **Difficulty pacing (anti-frustration):** no more than 2 consecutive cards above the player's current comfortable tier; insert an easier "confidence" card after 2 consecutive wrong answers.
- **Freshness decay:** a specific question/layout shouldn't reappear for the same player within a configurable window (e.g., 7 days), even if the category is a favorite.
- **Exploration vs. exploitation:** ~80% of cards from categories the player engages with most, ~20% from categories they rarely play, to surface new favorites without abandoning personalization.

## 8. Lives, Hearts & Friction — Redesigned

This is the fix for the contradiction flagged in the analysis. v1.0 had a single global hearts system that blocks all play on a wrong answer. v2.0 splits this by mode:

- **Casual endless feed (the default, TikTok-equivalent experience):** never blocks. A wrong answer shows the correct answer briefly, costs no life, and the feed continues immediately. This is the mode most users live in, and it must never stall.
- **Ranked / competitive modes (duels, tournaments, daily challenge leaderboard run):** lives or limited attempts apply here, since these modes are explicitly about scored performance under constraint, and friction is part of the stakes. Running out of attempts in these modes ends *that run*, not the app session — the player can immediately swipe back into the casual feed.

This keeps the addictive, frictionless core loop intact while preserving lives as a meaningful resource (and monetization lever) in the modes where blocking actually makes sense.

## 9. Progression: XP, Combo, Streaks

XP formula unchanged (Easy 10 / Medium 20 / Hard 35 / Expert 50, plus bonuses for perfect/combo/speed/streak).

Combo system clarified: 5 correct → 2X XP, 10 correct → 3X XP, 20 correct → 5X XP, and **any single wrong answer in the casual feed resets the combo to 1X** (it does not cost a life, per §8 — it only costs the multiplier). This keeps stakes meaningful without reintroducing blocking friction.

Daily streak: unchanged (Day 1 → 365, escalating rewards). Add a **streak freeze**, purchasable with coins or earned via achievement, that protects a streak through one missed day — this is one of Duolingo's highest-leverage retention mechanics and costs little to build.

## 10. Monetization

Free tier: ads, daily rewards, limited themes. Premium: unlimited ranked attempts, no ads, exclusive games/themes, stats, offline mode, VIP badge.

Refinements:

- **Ad frequency caps**, set explicitly rather than left open: e.g., max 1 interstitial per 8–10 swipes in the casual feed, rewarded video always opt-in (never forced) for bonus coins or extra ranked attempts.
- eCPM target of >$8 from v1.0 is aggressive — typical casual mobile eCPM (blended, global) runs lower depending on geo mix and ad format; treat $8 as a stretch goal for top-tier geos (US/UK/AU), not a blended global target.

## 11. Social, Trust & Safety

Not present in v1.0; required given the minor-inclusive audience and social features (comments, share, challenge friend, follow).

- Comment and username profanity/PII filtering before any comment or social feature ships.
- Report and block on any user-generated content or friend interaction.
- No direct messaging for under-18 accounts; friend requests for minors require mutual school/contact-list verification rather than open discovery.
- Daily Challenge and Tournament leaderboards need server-side answer validation (see §13) — public leaderboards are the first thing competitive users try to cheat.

## 12. Accessibility

Not present in v1.0.

- Colorblind-safe alternative palettes for color games (e.g., "Tap Blue / Avoid Red" needs a shape or pattern fallback, not color alone).
- Text scaling and minimum contrast ratios for question/answer text.
- Audio cues for timers (not purely visual), since reflex games are time-pressured.
- One-handed/thumb-zone layout option, since this is a single-hand-scroll app by design.

## 13. Backend & Technical Architecture

Bootstrap → Authentication → Player Profile → Feed Manager → Game Loader → Question Generator → Difficulty Manager → Reward Manager → Analytics → Save System (unchanged from v1.0).

Backend: Firebase Authentication, Analytics, Cloud Messaging, Remote Config, Crashlytics, Cloud Functions — all fine as-is.

Two changes from v1.0:

- **Leaderboards:** Firestore alone gets expensive and slow for real-time global leaderboard reads/writes at 100K+ DAU. Use Cloud Functions to write scores into a purpose-built leaderboard structure (sharded counters / Realtime Database, or a dedicated leaderboard service) rather than querying Firestore directly for rank.
- **Anti-cheat:** scores for ranked modes, tournaments, and the Daily Challenge must be validated server-side (via Cloud Functions) against the question's known correct answer and a plausible time bound — never trust a client-reported score for anything that touches a public leaderboard.

## 14. Performance Targets

60 FPS, portrait 1080×1920, Addressables, object pooling, async scene loading, sprite atlasing, GPU instancing, memory <250MB — unchanged. Note: URP is justified here specifically for the glassmorphism/neon glow art direction (blur and glow post-effects); if art direction simplifies later, a lighter 2D pipeline could reduce build size and lower-end device load.

## 15. Development Roadmap

Phase 1 (6–8 weeks): auth, infinite swipe feed, 4 game types fully polished (math, memory, logic, puzzle) rather than spreading thin across more, XP/coins, casual-feed lives model from §8, daily streaks, Firebase integration.

*Caveat: 6–8 weeks assumes a confirmed team size and is tight for a fully-polished feed engine plus 4 game types plus backend integration. Treat this as a target to validate against actual headcount before committing externally.*

Phase 2 (4–6 weeks): daily challenges, global leaderboards (with anti-cheat per §13), social sharing, friends, achievements, premium subscription.

Phase 3 (8–12 weeks): AI-generated puzzles, multiplayer duels, tournaments, creator puzzle packs, personalized AI coach, seasonal events, IRT-based difficulty upgrade (per §6).

## 16. Success Metrics (KPIs)

Rebenchmarked against typical casual/hyper-casual mobile ranges rather than aspirational figures:

| Metric | Realistic Target | Stretch Goal |
|---|---|---|
| Day-1 Retention | 30–40% | 50%+ |
| Day-7 Retention | 12–18% | 25%+ |
| Average Session Length | 8–12 min | 15+ min |
| Games per Session | 20–30 | 40+ |
| Daily Active Users | growth-stage dependent | 100K+ |
| Average Answer Time | <15 sec | <12 sec |
| Premium Conversion | 2–4% | 5–8% |
| Ad eCPM (blended) | $3–6 | $8+ (top-tier geo) |

The v1.0 figures (>60% D1, >35% D7, >$8 blended eCPM) are achievable in narrow segments but unrealistic as blended global launch targets — keeping both columns avoids setting the team up for a false failure signal early.

## 17. Potential Failure Points & Risk Mitigation

### 17.1 Technical Risks

| Risk | Probability | Impact | Mitigation |
|---|---|---|---|
| Performance degradation | Medium | High | Object pooling for game cards (reuse, don't instantiate/destroy per swipe); per-device performance budgets tested on representative low/mid-range hardware; automated nightly regression bot that swipes hundreds of cards and flags frame-time drops |
| Firebase cost scaling | High | Medium | Cloud Billing budget alerts from day 1; batch analytics writes instead of per-answer writes; client-side caching of leaderboard snapshots instead of real-time listeners; move leaderboards off Firestore onto sharded counters / Realtime Database (see §13); cost-per-DAU model before launch |
| AI content quality | Medium | High | Soft-launch quarantine — new AI-generated questions go to a small traffic % first, promoted to full rotation only after normal completion/accuracy stats; computational answer-validation before content enters the bank; player-facing "report this question" button that auto-pauses items after enough reports |
| iOS/Android parity | Low | Medium | Device test matrix based on actual target-market device distribution (likely mid-range Android-heavy, not flagship-only); weekly physical-device testing, not just simulator; safe-area-aware UI scaling from day 1 |

### 17.2 Business Risks

| Risk | Probability | Impact | Mitigation |
|---|---|---|---|
| User churn after 7 days | High | High | Instrument early-churn signals (3 wrong answers in a row, <5 games in session one) and intervene with easier content or personalized push rather than generic re-engagement; guarantee a "win" within the first 60 seconds of onboarding; streak rewards and streak freeze (§9) for players past the first session |
| Low monetization conversion | Medium | Medium | A/B test paywall *timing* (post-personal-best vs. cold open) rather than relying on price tiers alone; track full funnel (impression → tap → purchase screen → completed) to find the actual drop-off point; time-limited intro pricing in week 1 |
| Competitor copy-cats | High | Medium | Game mechanics generally aren't legally defensible — treat IP protection (trademark on brand/logo) as a minor lever, not the main one. The real moat is the adaptive-difficulty data advantage and the social/leaderboard graph creating switching costs, plus shipping new modes faster than a clone can match |
| Content fatigue | Medium | Medium | Defined content cadence with an owner (e.g., one new mode/month, one themed event/quarter) rather than "regularly"; track per-category engagement decay over time to add variety proactively; Phase 3 creator puzzle packs as a longer-term supply source |
| Lives system blocks the core loop, killing the "infinite scroll" feel | Medium | High | Split lives by mode per §8; casual feed never blocks |
| Content repetition at scale (finite question banks) | Medium | High | Minimum bank sizing per §5; procedural generation where possible |
| Leaderboard/score cheating | Medium | Medium | Server-side validation per §13 |
| COPPA/GDPR-K non-compliance | Low | High | Age-gating and data minimization per §3, built in from Phase 1 |
| Aggressive roadmap timeline vs. actual headcount | Medium | Medium | Validate Phase 1 scope against confirmed team size before committing |

## 18. Art, Audio, Animation

Unchanged from v1.0: modern, minimal, neon, dark, glassmorphism, rounded UI, floating cards, large typography, animated backgrounds. Color palette, audio cue list, and animation list (swipe transition, card scale, XP fly, coin explosion, confetti, combo glow, pulse timer, screen shake, fire streak) all carry forward as designed.
