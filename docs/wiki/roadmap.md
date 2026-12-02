# Roadmap — Cathartic Colours

Strategy page: the release goal, the phases and the suggested order. **Item tracking lives on GitHub** (since CC-034, [ADR-002](decisions/ADR-002-issue-tracking.md)):

- **Board:** [Cathartic Colours Roadmap](https://github.com/users/rtumelty/projects/1). It holds each item's Status (Backlog → Planning → Approved → In progress → In review → Done) and its Severity, Size and Phase.
- **Issues:** one per item, titled `CC-nnn: <title>`, with labels `type:*`, `severity:*` and `size:*`. The body has the description, wiki links and `Depends on`. Deliverables (`CC-nnn.n`) are sub-issues.
- **Views:** Board (by Status), Backlog by severity, Bugs.
- **New items:** see project `CLAUDE.md` §6. The next id is one more than the highest `CC-` issue title.

This page lists only work still to do and the recommended order. An item drops off it when it's merged; finished items stay on the board (Done) and in the issue history. It doesn't repeat any status or field. Change those on the board, not here.

**Release goal:** Android launch of Cathartic Colours.

## Phases and suggested order
1. **Quick fixes:** [CC-063](https://github.com/rtumelty/Cathartic-Colours/issues/139) (batch 3, in progress): [CC-053](https://github.com/rtumelty/Cathartic-Colours/issues/115) (device playthrough never exits), [CC-054](https://github.com/rtumelty/Cathartic-Colours/issues/116) (TP-SAVE-02's unfitted camera on the phone), [CC-061](https://github.com/rtumelty/Cathartic-Colours/issues/135) (moves that change nothing are invalid; a board of only indicators resolves on its own) and [CC-064](https://github.com/rtumelty/Cathartic-Colours/issues/140) (camera shake and sound for an invalid swipe). New small finds join this phase on the board until the next batch. [CC-060](https://github.com/rtumelty/Cathartic-Colours/issues/134) (faster test runs) can go whenever the sandbox is free. [CC-062](https://github.com/rtumelty/Cathartic-Colours/issues/138) (new-game setup into Core) goes with or just before [CC-009](https://github.com/rtumelty/Cathartic-Colours/issues/21), which will need it.
2. **Gameplay:** [CC-026](https://github.com/rtumelty/Cathartic-Colours/issues/38) (rule gaps, now merge-rule changes on the rules framework), [CC-035](https://github.com/rtumelty/Cathartic-Colours/issues/55) (spawn rubber-banding, a spawn rule per mode, on the previewed or wildcard spawn rule from CC-007) → [CC-009](https://github.com/rtumelty/Cathartic-Colours/issues/21) (with [CC-019](https://github.com/rtumelty/Cathartic-Colours/issues/31), the level-complete panel) → [CC-010](https://github.com/rtumelty/Cathartic-Colours/issues/22) / [CC-011](https://github.com/rtumelty/Cathartic-Colours/issues/23) / [CC-012](https://github.com/rtumelty/Cathartic-Colours/issues/24); [CC-056](https://github.com/rtumelty/Cathartic-Colours/issues/119) (merge info on a tapped tile)
3. **Platform and monetisation:** [CC-036](https://github.com/rtumelty/Cathartic-Colours/issues/57) (signing and Google Play) before [CC-015](https://github.com/rtumelty/Cathartic-Colours/issues/27) → [CC-016](https://github.com/rtumelty/Cathartic-Colours/issues/28), which need a store listing; [CC-013](https://github.com/rtumelty/Cathartic-Colours/issues/25) → [CC-014](https://github.com/rtumelty/Cathartic-Colours/issues/26)
4. **Polish:** [CC-017](https://github.com/rtumelty/Cathartic-Colours/issues/29) (profile on device), [CC-059](https://github.com/rtumelty/Cathartic-Colours/issues/122) (perspective camera), [CC-057](https://github.com/rtumelty/Cathartic-Colours/issues/120) (combo pitch); [CC-055](https://github.com/rtumelty/Cathartic-Colours/issues/118) (menus and HUD restyle, after the new screens from 2–3 exist) → [CC-058](https://github.com/rtumelty/Cathartic-Colours/issues/121) (reduce-motion setting)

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
| CC-026 | [#38](https://github.com/rtumelty/Cathartic-Colours/issues/38) | Review mode rule gaps (Advanced dead ends, Color Merge size) |
| CC-035 | [#55](https://github.com/rtumelty/Cathartic-Colours/issues/55) | Rubber-band spawn colours against board imbalance |
| CC-036 | [#57](https://github.com/rtumelty/Cathartic-Colours/issues/57) | Store release: signing, keystore and Google Play publishing |
| CC-053 | [#115](https://github.com/rtumelty/Cathartic-Colours/issues/115) | Device playthrough never exits when it starts the adb server |
| CC-054 | [#116](https://github.com/rtumelty/Cathartic-Colours/issues/116) | TP-SAVE-02's screenshot on the phone shows an unfitted camera |
| CC-055 | [#118](https://github.com/rtumelty/Cathartic-Colours/issues/118) | Restyle the menus and HUD to match the neon board |
| CC-056 | [#119](https://github.com/rtumelty/Cathartic-Colours/issues/119) | Show a tile's merge info in a popup when it is tapped |
| CC-057 | [#120](https://github.com/rtumelty/Cathartic-Colours/issues/120) | Raise the merge sound's pitch for several merges in one move |
| CC-058 | [#121](https://github.com/rtumelty/Cathartic-Colours/issues/121) | Add a reduce-motion setting |
| CC-059 | [#122](https://github.com/rtumelty/Cathartic-Colours/issues/122) | Try a slight perspective camera to show tile depth |
| CC-060 | [#134](https://github.com/rtumelty/Cathartic-Colours/issues/134) | Make the EditMode and PlayMode test runs faster |
| CC-061 | [#135](https://github.com/rtumelty/Cathartic-Colours/issues/135) | Ignore moves that wouldn't change the board |
| CC-062 | [#138](https://github.com/rtumelty/Cathartic-Colours/issues/138) | Move new-game setup from GameRenderer into Core |
| CC-063 | [#139](https://github.com/rtumelty/Cathartic-Colours/issues/139) | Quick-fix batch 3 |
| CC-064 | [#140](https://github.com/rtumelty/Cathartic-Colours/issues/140) | Shake the camera and play a sound when a swipe can't move anything |
