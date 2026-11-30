# Roadmap — Cathartic Colours

Strategy page: the release goal, the phases and the suggested order. **Item tracking lives on GitHub** (since CC-034, [ADR-002](decisions/ADR-002-issue-tracking.md)):

- **Board:** [Cathartic Colours Roadmap](https://github.com/users/rtumelty/projects/1). It holds each item's Status (Backlog → Planning → Approved → In progress → In review → Done) and its Severity, Size and Phase.
- **Issues:** one per item, titled `CC-nnn: <title>`, with labels `type:*`, `severity:*` and `size:*`. The body has the description, wiki links and `Depends on`. Deliverables (`CC-nnn.n`) are sub-issues.
- **Views:** Board (by Status), Backlog by severity, Bugs.
- **New items:** see project `CLAUDE.md` §6. The next id is one more than the highest `CC-` issue title.

This page lists only work still to do and the recommended order. An item drops off it when it's merged; finished items stay on the board (Done) and in the issue history. It doesn't repeat any status or field. Change those on the board, not here.

**Release goal:** Android launch of Cathartic Colours.

## Phases and suggested order
1. **Quick fixes:** [CC-052](https://github.com/rtumelty/Cathartic-Colours/issues/114), the second quick-fix batch, in this order: [CC-050](https://github.com/rtumelty/Cathartic-Colours/issues/111) (slow development cold start), [CC-051](https://github.com/rtumelty/Cathartic-Colours/issues/112) (stale resume flag), [CC-049](https://github.com/rtumelty/Cathartic-Colours/issues/110) (High: on Android a resumed game shows no blocks), [CC-048](https://github.com/rtumelty/Cathartic-Colours/issues/109) (flaky audio test), [CC-045](https://github.com/rtumelty/Cathartic-Colours/issues/79) (broken URP references). New small finds join this phase on the board until the next batch.
2. **Gameplay:** [CC-026](https://github.com/rtumelty/Cathartic-Colours/issues/38) (rule gaps, now merge-rule changes on the rules framework), [CC-007](https://github.com/rtumelty/Cathartic-Colours/issues/19) (a new spawn rule) → [CC-035](https://github.com/rtumelty/Cathartic-Colours/issues/55) (spawn rubber-banding, a spawn rule per mode; after CC-007, since both change spawning) → [CC-009](https://github.com/rtumelty/Cathartic-Colours/issues/21) (with [CC-019](https://github.com/rtumelty/Cathartic-Colours/issues/31), the level-complete panel) → [CC-010](https://github.com/rtumelty/Cathartic-Colours/issues/22) / [CC-011](https://github.com/rtumelty/Cathartic-Colours/issues/23) / [CC-012](https://github.com/rtumelty/Cathartic-Colours/issues/24)
3. **Platform and monetisation:** [CC-036](https://github.com/rtumelty/Cathartic-Colours/issues/57) (signing and Google Play) before [CC-015](https://github.com/rtumelty/Cathartic-Colours/issues/27) → [CC-016](https://github.com/rtumelty/Cathartic-Colours/issues/28), which need a store listing; [CC-013](https://github.com/rtumelty/Cathartic-Colours/issues/25) → [CC-014](https://github.com/rtumelty/Cathartic-Colours/issues/26)
4. **Polish:** [CC-017](https://github.com/rtumelty/Cathartic-Colours/issues/29) (profile on device), [CC-018](https://github.com/rtumelty/Cathartic-Colours/issues/30) (can run in parallel any time; finalise after the new screens from 2–3 exist)

## Id to issue

Every open roadmap id and its issue. Rows are removed when an item is merged or closed. Deliverables are sub-issues of their item. Feature pages are linked from the issue body and from [index.md](index.md).

| Id | Issue | Title |
|---|---|---|
| CC-007 | [#19](https://github.com/rtumelty/Cathartic-Colours/issues/19) | Next-spawn preview |
| CC-009 | [#21](https://github.com/rtumelty/Cathartic-Colours/issues/21) | Puzzle mode and generator (unique solutions) |
| CC-010 | [#22](https://github.com/rtumelty/Cathartic-Colours/issues/22) | Time attack mode |
| CC-011 | [#23](https://github.com/rtumelty/Cathartic-Colours/issues/23) | Shifting level size mode |
| CC-012 | [#24](https://github.com/rtumelty/Cathartic-Colours/issues/24) | Environmental hazards |
| CC-013 | [#25](https://github.com/rtumelty/Cathartic-Colours/issues/25) | Platform Toolkit: auth, cloud saves, achievements |
| CC-014 | [#26](https://github.com/rtumelty/Cathartic-Colours/issues/26) | Social features |
| CC-015 | [#27](https://github.com/rtumelty/Cathartic-Colours/issues/27) | Ads, attribution and consent |
| CC-016 | [#28](https://github.com/rtumelty/Cathartic-Colours/issues/28) | One-time IAP to remove ads |
| CC-017 | [#29](https://github.com/rtumelty/Cathartic-Colours/issues/29) | Performance: profiling baseline, Adaptive Performance / ADPF |
| CC-018 | [#30](https://github.com/rtumelty/Cathartic-Colours/issues/30) | Aesthetic rework of gameplay and UI |
| CC-019 | [#31](https://github.com/rtumelty/Cathartic-Colours/issues/31) | Level-complete panel is unreachable |
| CC-026 | [#38](https://github.com/rtumelty/Cathartic-Colours/issues/38) | Review mode rule gaps (Advanced dead ends, Color Merge size) |
| CC-035 | [#55](https://github.com/rtumelty/Cathartic-Colours/issues/55) | Rubber-band spawn colours against board imbalance |
| CC-036 | [#57](https://github.com/rtumelty/Cathartic-Colours/issues/57) | Store release: signing, keystore and Google Play publishing |
| CC-045 | [#79](https://github.com/rtumelty/Cathartic-Colours/issues/79) | Broken references in URP render settings |
| CC-048 | [#109](https://github.com/rtumelty/Cathartic-Colours/issues/109) | Make the TP-AUDIO-01 playthrough test independent of random merges |
| CC-049 | [#110](https://github.com/rtumelty/Cathartic-Colours/issues/110) | On Android, a game resumed from a save shows no blocks or a misplaced board |
| CC-050 | [#111](https://github.com/rtumelty/Cathartic-Colours/issues/111) | Development builds wait about 12 s for a profiler at every cold start |
| CC-051 | [#112](https://github.com/rtumelty/Cathartic-Colours/issues/112) | After a resume and an app kill, Start Game resumes the old save |
| CC-052 | [#114](https://github.com/rtumelty/Cathartic-Colours/issues/114) | Quick-fix batch 2: resume bugs on Android, slow cold start, flaky test, URP references |
| CC-053 | [#115](https://github.com/rtumelty/Cathartic-Colours/issues/115) | Device playthrough never exits when it starts the adb server |
| CC-054 | [#116](https://github.com/rtumelty/Cathartic-Colours/issues/116) | TP-SAVE-02's screenshot on the phone shows an unfitted camera |
