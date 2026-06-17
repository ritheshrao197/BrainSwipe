# BrainSwipe — Core Systems (Code Scaffold)

This is a real implementation of the vertical slice recommended earlier: event bus,
object pooling, feed selection, adaptive difficulty, rewards, local-first save/sync,
and one procedural game type (Math) wired end to end — matching the architecture in
the TDD. Drop `Scripts/` into your Unity project's Assets folder and wire up prefabs
and UI bindings; the logic is real and self-contained, the view layer is intentionally
left as integration points since that part is scene/prefab-specific and can't be
authored outside the Unity Editor.

## Folder structure
- `Scripts/Core` — interfaces, enums, event bus, data models, Bootstrap
- `Scripts/Managers` — GameCardPool, FeedManager, DifficultyManager, RewardManager, SaveSystem
- `Scripts/Games` — MathGame (procedural, needs no authored content bank)
- `CloudFunctions` — server-side answer validation + Firestore security rules

## Setup
1. Install the Newtonsoft Json Unity package (`com.unity.nuget.newtonsoft-json` via Package Manager) — `SaveSystem` uses it because Unity's built-in `JsonUtility` can't serialize `Dictionary`, which `PlayerProfile.SkillScores` needs.
2. Create a `GameCard` prefab per `GameType` (start with just Math) and assign it in `GameCardPool`'s inspector list, with a sensible prewarm count (2–3 is enough for the visible-card window).
3. Deploy `CloudFunctions/validateAnswer.js` with `firebase deploy --only functions`, and `firestore.rules` with `firebase deploy --only firestore:rules`.
4. `DifficultyManager` and `RewardManager` have zero `UnityEngine` dependencies on purpose — you can write Edit Mode unit tests directly against them without needing Play Mode, per the TDD's testing strategy.

## What's deliberately not included
View/UI bindings (card prefab visuals, swipe gesture handling, button wiring), the other five game types, and the Realtime Database leaderboard sharding/aggregation function. Happy to generate any of those next — the leaderboard aggregation function or a second game type (Logic or Memory) are probably the next-highest-value pieces.

## Honest caveat
This hasn't been compiled inside an actual Unity Editor (no Unity environment here), so treat it as a structurally correct, idiomatic scaffold rather than guaranteed-zero-typo code — give it a compile pass after dropping it in, and it should be an hour of work at most to settle.
