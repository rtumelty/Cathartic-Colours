# Roadmap — Cathartic Colours

Strategy page: the release goal, the phases and the suggested order. **Item tracking lives on GitHub** (since CC-034, [ADR-002](decisions/ADR-002-issue-tracking.md)):

- **Board:** [Cathartic Colours Roadmap](https://github.com/users/rtumelty/projects/1). It holds each item's Status (Backlog → Planning → Approved → In progress → In review → Done) and its Severity, Size and Phase.
- **Issues:** one per item, titled `CC-nnn: <title>`, with labels `type:*`, `severity:*` and `size:*`. The body has the description, wiki links and `Depends on`. Deliverables (`CC-nnn.n`) are sub-issues.
- **Views:** Board (by Status), Backlog by severity, Bugs.
- **New items:** see project `CLAUDE.md` §6. The next id is one more than the highest `CC-` issue title.

This page lists only work still to do and the recommended order. An item drops off it when it's merged; finished items stay on the board (Done) and in the issue history. It doesn't repeat any status or field. Change those on the board, not here.

**Release goal:** Android launch of Cathartic Colours.

## Phases and suggested order
1. **Quick fixes:** [CC-069](https://github.com/rtumelty/Cathartic-Colours/issues/161) (the device state probe gets no requests on Android 17). New small finds join this phase on the board until the next batch, such as [CC-065](https://github.com/rtumelty/Cathartic-Colours/issues/141) (the device test build leaves project settings changed) and [CC-079](https://github.com/rtumelty/Cathartic-Colours/issues/182) (the device test build makes an App Bundle after a release build). [CC-060](https://github.com/rtumelty/Cathartic-Colours/issues/134) (faster test runs) can go whenever the sandbox is free. [CC-062](https://github.com/rtumelty/Cathartic-Colours/issues/138) (new-game setup into Core) goes with or just before [CC-009](https://github.com/rtumelty/Cathartic-Colours/issues/21), which will need it.
2. **Gameplay:** [CC-067](https://github.com/rtumelty/Cathartic-Colours/issues/144) (drought guard for the spawn colour bias) only if play shows it's needed → [CC-009](https://github.com/rtumelty/Cathartic-Colours/issues/21) (with [CC-019](https://github.com/rtumelty/Cathartic-Colours/issues/31), the level-complete panel) → [CC-010](https://github.com/rtumelty/Cathartic-Colours/issues/22) / [CC-011](https://github.com/rtumelty/Cathartic-Colours/issues/23) / [CC-012](https://github.com/rtumelty/Cathartic-Colours/issues/24); [CC-056](https://github.com/rtumelty/Cathartic-Colours/issues/119) (merge info on a tapped tile)
3. **Platform and monetisation:** [CC-071](https://github.com/rtumelty/Cathartic-Colours/issues/165) (release signing, Play Console setup and publishing every `develop` merge to the closed testing track; paused on Google's identity check; its branch merges `develop` first to pick up Unity 6.7) → [CC-036](https://github.com/rtumelty/Cathartic-Colours/issues/57) (production launch) before [CC-015](https://github.com/rtumelty/Cathartic-Colours/issues/27) → [CC-016](https://github.com/rtumelty/Cathartic-Colours/issues/28), which need a store listing; [CC-013](https://github.com/rtumelty/Cathartic-Colours/issues/25) → [CC-014](https://github.com/rtumelty/Cathartic-Colours/issues/26); [CC-080](https://github.com/rtumelty/Cathartic-Colours/issues/184) (port the tool scripts to a cross-platform language, needed before any iOS work from a Mac)
4. **Polish:** [CC-017](https://github.com/rtumelty/Cathartic-Colours/issues/29) (profile on device), [CC-057](https://github.com/rtumelty/Cathartic-Colours/issues/120) (combo pitch), [CC-066](https://github.com/rtumelty/Cathartic-Colours/issues/142) (invalid-move sound in FMOD), which the FMOD event path test (CC-068) fails on until it lands; [CC-055](https://github.com/rtumelty/Cathartic-Colours/issues/118) (menus and HUD restyle, after the new screens from 2–3 exist) → [CC-058](https://github.com/rtumelty/Cathartic-Colours/issues/121) (reduce-motion setting); [CC-073](https://github.com/rtumelty/Cathartic-Colours/issues/176) (review the audio events and suggest missing sounds) after CC-055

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
| CC-066 | [#142](https://github.com/rtumelty/Cathartic-Colours/issues/142) | Add the invalid-move sound in FMOD |
| CC-067 | [#144](https://github.com/rtumelty/Cathartic-Colours/issues/144) | Explore a drought guard for the spawn colour bias |
| CC-069 | [#161](https://github.com/rtumelty/Cathartic-Colours/issues/161) | The device state probe gets no requests on Android 17 |
| CC-071 | [#165](https://github.com/rtumelty/Cathartic-Colours/issues/165) | Publish the release build to a Google Play test track on every merge to develop |
| CC-073 | [#176](https://github.com/rtumelty/Cathartic-Colours/issues/176) | Review the audio events and suggest where sound is missing |
| CC-079 | [#182](https://github.com/rtumelty/Cathartic-Colours/issues/182) | On-phone test build makes an App Bundle after a release build |
| CC-080 | [#184](https://github.com/rtumelty/Cathartic-Colours/issues/184) | Port the tool scripts to a cross-platform language for macOS and iOS work |
