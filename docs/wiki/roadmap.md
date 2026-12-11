# Roadmap — Cathartic Colours

Strategy page: the release goal, the phases and the suggested order. **Item tracking lives on GitHub** (since CC-034, [ADR-002](decisions/ADR-002-issue-tracking.md)):

- **Board:** [Cathartic Colours Roadmap](https://github.com/users/rtumelty/projects/1). It holds each item's Status (Backlog → Planning → Approved → In progress → In review → Done) and its Severity, Size and Phase.
- **Issues:** one per item, titled `CC-nnn: <title>`, with labels `type:*`, `severity:*` and `size:*`. The body has the description, wiki links and `Depends on`. Deliverables (`CC-nnn.n`) are sub-issues.
- **Views:** Board (by Status), Backlog by severity, Bugs.
- **New items:** see project `CLAUDE.md` §6. The next id is one more than the highest `CC-` issue title.

This page lists only work still to do and the recommended order. An item drops off it when it's merged; finished items stay on the board (Done) and in the issue history. It doesn't repeat any status or field. Change those on the board, not here.

**Release goal:** Android launch of Cathartic Colours.

## Releases
Each release is a GitHub milestone ([milestones](https://github.com/rtumelty/Cathartic-Colours/milestones)); an item's milestone says which release it ships in (Ronan, 2026-12-11).

- **v0.0.1:** everything merged to `develop` up to 2026-12-11.
- **v0.0.2**, in this order:
  1. **Play publishing:** [CC-071](https://github.com/rtumelty/Cathartic-Colours/issues/165) (release signing and publishing every `develop` merge to the Google Play closed testing track). Its EditMode gate is unblocked now that CC-066 has merged.
  2. **Phone build and test fixes, as one batch:** [CC-069](https://github.com/rtumelty/Cathartic-Colours/issues/161) (the device state probe gets no requests on Android 17), [CC-079](https://github.com/rtumelty/Cathartic-Colours/issues/182) (the device test build makes an App Bundle after a release build), [CC-065](https://github.com/rtumelty/Cathartic-Colours/issues/141) (the device test build leaves project settings changed) and [CC-081](https://github.com/rtumelty/Cathartic-Colours/issues/187) (mute audio when PlayMode tests run headless).
  3. **Easier to learn**, from the 2026-12-11 design review: [CC-075](https://github.com/rtumelty/Cathartic-Colours/issues/178) (mix colours like paint), first, because it changes the colours every mode shows, then [CC-076](https://github.com/rtumelty/Cathartic-Colours/issues/179) (Advanced Color Merge blocks drawn as shapes that fit together), then [CC-078](https://github.com/rtumelty/Cathartic-Colours/issues/181) (onboarding: first-time hints and teaching puzzles; its plan settles whether hand-made boards are enough without the CC-009 puzzle generator).

## Later, by phase (not yet in a release)
1. **Quick fixes and tooling:** [CC-060](https://github.com/rtumelty/Cathartic-Colours/issues/134) (faster test runs) whenever the sandbox is free. [CC-062](https://github.com/rtumelty/Cathartic-Colours/issues/138) (new-game setup into Core) goes with or just before [CC-009](https://github.com/rtumelty/Cathartic-Colours/issues/21), which will need it. New small finds join this phase on the board until the next batch.
2. **Polish:** [CC-055](https://github.com/rtumelty/Cathartic-Colours/issues/118) (menus and HUD restyle, after the v0.0.2 visuals) → [CC-058](https://github.com/rtumelty/Cathartic-Colours/issues/121) (reduce-motion setting); [CC-073](https://github.com/rtumelty/Cathartic-Colours/issues/176) (review the audio events and suggest missing sounds) after CC-055; [CC-017](https://github.com/rtumelty/Cathartic-Colours/issues/29) (profile on the phone) before launch; [CC-057](https://github.com/rtumelty/Cathartic-Colours/issues/120) (combo pitch).
3. **Monetisation and launch:** [CC-036](https://github.com/rtumelty/Cathartic-Colours/issues/57) (production launch) before [CC-015](https://github.com/rtumelty/Cathartic-Colours/issues/27) (ads) → [CC-016](https://github.com/rtumelty/Cathartic-Colours/issues/28) (remove-ads purchase), which need a store listing.
4. **Candidates for after launch** (suggested 2026-12-11, not yet decided): [CC-009](https://github.com/rtumelty/Cathartic-Colours/issues/21) puzzle mode, with [CC-019](https://github.com/rtumelty/Cathartic-Colours/issues/31) (the level-complete panel); [CC-010](https://github.com/rtumelty/Cathartic-Colours/issues/22) / [CC-011](https://github.com/rtumelty/Cathartic-Colours/issues/23) / [CC-012](https://github.com/rtumelty/Cathartic-Colours/issues/24); [CC-013](https://github.com/rtumelty/Cathartic-Colours/issues/25) → [CC-014](https://github.com/rtumelty/Cathartic-Colours/issues/26); [CC-080](https://github.com/rtumelty/Cathartic-Colours/issues/184) (tool scripts for macOS, before any iOS work); [CC-056](https://github.com/rtumelty/Cathartic-Colours/issues/119) (merge info on a tapped tile); the explorations [CC-067](https://github.com/rtumelty/Cathartic-Colours/issues/144) (spawn drought guard), [CC-074](https://github.com/rtumelty/Cathartic-Colours/issues/177) (more bots for the spawn tuning tool) and [CC-077](https://github.com/rtumelty/Cathartic-Colours/issues/180) (a blend's missing shape as an outline).

## Id to issue

Every open roadmap id and its issue. Rows are removed when an item is merged or closed. Deliverables are sub-issues of their item. Feature pages are linked from the issue body and from [index.md](index.md).

| Id | Issue | Title |
|---|---|---|
| CC-009 | [#21](https://github.com/rtumelty/Cathartic-Colours/issues/21) | Puzzle mode and generator (unique solutions) |
| CC-010 | [#22](https://github.com/rtumelty/Cathartic-Colours/issues/22) | Time attack mode |
| CC-011 | [#23](https://github.com/rtumelty/Cathartic-Colours/issues/23) | Shifting level size mode |
| CC-012 | [#24](https://github.com/rtumelty/Cathartic-Colours/issues/24) | Environmental hazards |
| CC-013 | [#25](https://github.com/rtumelty/Cathartic-Colours/issues/25) | Platform Toolkit: auth, cloud saves, achievements |
| CC-014 | [#26](https://github.com/rtumelty/Cathartic-Colours/issues/26) | Social features |
| CC-015 | [#27](https://github.com/rtumelty/Cathartic-Colours/issues/27) | Ads, attribution and consent |
| CC-016 | [#28](https://github.com/rtumelty/Cathartic-Colours/issues/28) | One-time IAP to remove ads |
| CC-017 | [#29](https://github.com/rtumelty/Cathartic-Colours/issues/29) | Performance: profiling baseline, Adaptive Performance / ADPF |
| CC-019 | [#31](https://github.com/rtumelty/Cathartic-Colours/issues/31) | Level-complete panel is unreachable |
| CC-036 | [#57](https://github.com/rtumelty/Cathartic-Colours/issues/57) | Store release: signing, keystore and Google Play publishing |
| CC-055 | [#118](https://github.com/rtumelty/Cathartic-Colours/issues/118) | Restyle the menus and HUD to match the neon board |
| CC-056 | [#119](https://github.com/rtumelty/Cathartic-Colours/issues/119) | Show a tile's merge info in a popup when it is tapped |
| CC-057 | [#120](https://github.com/rtumelty/Cathartic-Colours/issues/120) | Raise the merge sound's pitch for several merges in one move |
| CC-058 | [#121](https://github.com/rtumelty/Cathartic-Colours/issues/121) | Add a reduce-motion setting |
| CC-060 | [#134](https://github.com/rtumelty/Cathartic-Colours/issues/134) | Make the EditMode and PlayMode test runs faster |
| CC-062 | [#138](https://github.com/rtumelty/Cathartic-Colours/issues/138) | Move new-game setup from GameRenderer into Core |
| CC-065 | [#141](https://github.com/rtumelty/Cathartic-Colours/issues/141) | The device test build leaves project settings changed |
| CC-067 | [#144](https://github.com/rtumelty/Cathartic-Colours/issues/144) | Explore a drought guard for the spawn colour bias |
| CC-069 | [#161](https://github.com/rtumelty/Cathartic-Colours/issues/161) | The device state probe gets no requests on Android 17 |
| CC-071 | [#165](https://github.com/rtumelty/Cathartic-Colours/issues/165) | Publish the release build to a Google Play test track on every merge to develop |
| CC-073 | [#176](https://github.com/rtumelty/Cathartic-Colours/issues/176) | Review the audio events and suggest where sound is missing |
| CC-074 | [#177](https://github.com/rtumelty/Cathartic-Colours/issues/177) | Add random and lookahead bots to the spawn tuning tool |
| CC-075 | [#178](https://github.com/rtumelty/Cathartic-Colours/issues/178) | Mix colours like paint (red, yellow, blue) instead of light |
| CC-076 | [#179](https://github.com/rtumelty/Cathartic-Colours/issues/179) | Draw Advanced Color Merge blocks as shapes that fit together |
| CC-077 | [#180](https://github.com/rtumelty/Cathartic-Colours/issues/180) | Explore showing a blend's missing shape as a faint outline |
| CC-078 | [#181](https://github.com/rtumelty/Cathartic-Colours/issues/181) | Onboarding: first-time rule hints and teaching puzzles |
| CC-079 | [#182](https://github.com/rtumelty/Cathartic-Colours/issues/182) | On-phone test build makes an App Bundle after a release build |
| CC-080 | [#184](https://github.com/rtumelty/Cathartic-Colours/issues/184) | Port the tool scripts to a cross-platform language for macOS and iOS work |
| CC-081 | [#187](https://github.com/rtumelty/Cathartic-Colours/issues/187) | Mute audio when PlayMode tests run headless |
