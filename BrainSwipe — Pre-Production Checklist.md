# BrainSwipe — Pre-Production Checklist (Solo Dev)

## Design & Planning
- [x] Game Design Document (GDD)
- [x] Technical Development Document (TDD)
- [ ] Re-check Risk Register against solo scope/timeline

## Legal & Compliance
- [ ] Privacy Policy (must reflect COPPA/GDPR-K — app includes minors)
- [ ] Terms of Service / EULA
- [ ] Trademark search on "BrainSwipe"
- [ ] Decide: Apple Kids Category / Google Play Families vs. general-audience + internal age-gating (this decision constrains your ad SDK choice below)
- [ ] Apple Developer Program account (has approval wait time)
- [ ] Google Play Console account (new accounts have feature warm-up restrictions)
- [ ] IARC age rating questionnaire

## Content
- [ ] Question style/tone guide (so all your own writing stays consistent)
- [ ] Procedural generators for math/color/reflex first (cuts manual authoring load a lot)
- [ ] Smaller initial bank for authored categories (logic/word/visual/memory) — can launch with less than 500–1000 and grow post-launch
- [ ] Quick difficulty calibration (test questions on a few friends before launch)

## Design Validation
- [ ] Clickable prototype (Figma or in-engine) of core feed + the lives redesign specifically
- [ ] Show prototype to a handful of target users before full build
- [ ] Art/mood board locked so you're not redesigning mid-build

## Technical Setup
- [ ] Unity project + Git repo initialized
- [ ] Firebase project (Auth, Firestore, Realtime DB, Cloud Functions, Remote Config, Crashlytics, Analytics)
- [ ] Ad mediation vendor chosen (must comply with Kids/Families decision above)
- [ ] Basic CI/CD (Unity Cloud Build, or just a build script if CI is overkill solo)
- [ ] Firestore/Realtime DB security rules (currency/score fields not client-writable)

## Budget & Scope Reality Check
- [ ] Personal time budget mapped against Phase 1 scope (most roadmap estimates assumed a team — recut for one person)
- [ ] Firebase cost estimate at realistic early DAU
- [ ] Decide what's cut from Phase 1 if timeline doesn't fit solo bandwidth

## QA & Launch Prep
- [ ] Device test list — your own devices + a couple borrowed ones, or a free-tier cloud device testing service
- [ ] TestFlight / Play Console internal testing track set up
- [ ] Soft-launch goal defined (even a small one)
- [ ] Basic KPI tracking (Firebase Analytics dashboard is enough to start)

## Go-To-Market
- [ ] Store listing copy + screenshots
- [ ] ASO keyword research
- [ ] One concrete plan for where first users come from (don't skip this — distribution is the hardest part solo)
