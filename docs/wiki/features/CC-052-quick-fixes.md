# CC-052 — Quick-fix batch 2

| Field | Value |
|---|---|
| Issue | [#114](https://github.com/rtumelty/Cathartic-Colours/issues/114) (status and fields live on the [board](https://github.com/users/rtumelty/projects/1)) |
| Branch | `feature/CC-052-quick-fixes` (from `develop`, created by the planning session on approval) |
| PR | — |
| Precedent | [CC-041](CC-041-quick-fixes.md), the first quick-fix batch: one branch, one commit per issue, one PR |
| Related | [CC-047](https://github.com/rtumelty/Cathartic-Colours/issues/102) (found four of the five; its device driver is how they're checked), [test-automation](../systems/test-automation.md), [build-android](../systems/build-android.md), [save-system](../systems/save-system.md) |

## Goal
Fix the five open items in the Quick fixes phase on one branch: one commit per issue, and one pull request at the end. The main one is CC-049: on Android, a game resumed from a save shows no blocks. Players hit that bug every time they resume a game.

## Today (verified on `develop`, 2026-11-28)
- **Resume path:**
  1. `MainMenuController` sets the PlayerPrefs flag `LoadFromSave` and calls `PlayerPrefs.Save()`.
  2. `GameRenderer.InitializeGame` reads the flag, then calls `DeleteKey` without `Save()`.
  3. `SaveGameManager.InitializeFromSave` sets the active configuration and colour profile from the save, through `GameManager.StartResumedGame`.
  4. `RestoreWorldState` creates the saved block entities.
  5. `GameRenderer.UpdateVisuals` creates a block visual for each `BlockComponent` the first time it sees one.

  A new game takes the same path, but with one spawned indicator block.
- **What CC-047 saw:** the resumed game's state is right (board, score, moves, HUD), and it's wrong only on Android:
  - TP-STD-04 and TP-OVER-01: no blocks drawn.
  - TP-SAVE-02: blocks are drawn, but the board is offset under the header, as if the camera wasn't fitted.

  Confirmed with an Android screenshot of the real development APK, so it isn't a test-capture quirk. New games look right.
- **Candidate causes for CC-049, from reading the code (not yet tested):**
  - **Timing on the first frame.** A resumed game creates all its block visuals at once, while `JellyManager.RuntimeMaterial` or the layout may not be ready yet:
    - the material is applied only when a visual is created;
    - the camera fit arrives through `OnLayoutRecalculated`, which `GameRenderer` subscribes to from a coroutine, so an early layout event can be missed.
  - **The block prefab's appear animation or scale,** with many blocks appearing in one frame.
  - **The colour profile** that `StartResumedGame` picks (by saved name) differs from the menu's runtime copy.
- **Profiler:**
  - `Android™ Development.asset` has `m_ConnectProfiler: 1`, so each cold start waits about 12 s for a profiler (CC-050).
  - `Android™ Development (Debuggable).asset` also has it on, and is the profile used for on-device profiling (CC-017).
- **Tooling:** CC-047's `tools/device.ps1` (launch, tap, state, screenshot, with your save backed up and restored), `run-playthrough.ps1 -Device` and `check-probe.ps1` all work on the S23.

## Scope
**In, in this order** (each is a sub-issue of CC-052):

| # | Issue | Fix | Risk / worker |
|---|---|---|---|
| 1 | [CC-050](https://github.com/rtumelty/Cathartic-Colours/issues/111) | Turn Autoconnect Profiler off in the `Android™ Development` profile, and keep it on in `Development (Debuggable)` for profiling. Lower TP-DROID-09's expected start time from the measured cold start. Update [build-android](../systems/build-android.md). First, because it saves about 12 s on every device launch for the rest of the batch. | Low / Haiku |
| 2 | [CC-051](https://github.com/rtumelty/Cathartic-Colours/issues/112) | Replace the persisted `LoadFromSave` PlayerPrefs flag with an in-memory choice on `GameManager`. The menu and the game run in one process, so nothing needs to survive a kill. Start clears it; Resume sets it; `InitializeGame` takes it and clears it. Old installs may hold a stale key, so delete it once on startup. EditMode tests for the choice; the TP-DROID-10 repro (resume, stop, launch, Start → moves 0) as a device case. | Medium / Sonnet |
| 3 | [CC-049](https://github.com/rtumelty/Cathartic-Colours/issues/110) | **Diagnose first, on the phone:** use `device.ps1` and the probe, plus temporary development-only logs (block visual count, material, scale, camera, and layout event order), to tell the candidate causes apart. Then fix the cause in Presentation. Prove it with device screenshots of TP-STD-04, TP-OVER-01 and TP-SAVE-02 before and after, and a new device check that compares the probe's block count with visible blocks. If it can be caught in the editor, also add a PlayMode test that fails before the fix. | **High / primary** |
| 4 | [CC-048](https://github.com/rtumelty/Cathartic-Colours/issues/109) | TP-AUDIO-01 starts from a known board with `Driver.ResumeWith` (spawning off, no mergeable pairs), as the merge cases do. Prove it with 10 consecutive passing runs of `-testCategory TP_AUDIO_01`. | Low / Sonnet |
| 5 | [CC-045](https://github.com/rtumelty/Cathartic-Colours/issues/79) | Re-assign or reset the 7 broken references in `Renderer2D.asset` (the probe-volume debug shaders) to URP 17.6's defaults, and remove the unused `Lit2DSceneTemplate.scenetemplate` if nothing uses it. Check with the CC-002 reference check (0 broken), and with device screenshots of the menu and each mode compared before and after. Last, so a rendering-settings change can't confuse the CC-049 diagnosis. | Medium / Sonnet |

**Out**
- CC-019 (level-complete panel) and CC-026 (rule gaps) stay in Gameplay.
- New finds become backlog issues, not part of this branch.

## Approach
- **Same workflow as CC-041:**
  - one commit per issue, titled `CC-0nn: <what it fixes>`;
  - every commit leaves the game playable;
  - behaviour that isn't part of an issue stays the same.
- **The device is the check:**
  - Fixes that change what a player sees (CC-049, CC-045) or the app start (CC-050, CC-051) are verified on the S23 with the CC-047 tools.
  - Evidence (screenshots, probe state, logcat) goes into `TestResults\` and is linked from this page.
  - Before each device step, the session checks the phone is connected. If it isn't, the session does the other fixes and tells Ronan what's waiting.
- **Temporary diagnostics** for CC-049 are removed before its commit, or kept only under `DEVELOPMENT_BUILD` if they stay useful. `check-probe.ps1` and the release build check still pass.
- **Tests:**
  - Core changes (CC-051's resume choice) get EditMode tests.
  - Presentation fixes get a PlayMode or device case.
  - The recorded-game hashes (`RecordedGamesTests`) must not change; none of these fixes touches rules.

## Definition of Done (each fix)
- [x] 0 compile errors and no new warnings
- [x] Full EditMode and PlayMode suites pass from the command line (CC-048's flake gone after fix 4)
- [x] Device-visible fixes: device evidence recorded on this page
- [x] Affected system pages and test-plan cases updated in the same commit
- [x] Sub-issue set to In review on the board; committed and pushed per user-level §4

## Definition of Done (batch)
- [x] All five fixes committed, or stopped with a recorded reason
- [x] `run-playthrough.ps1 -Device -All` and `-Device -Area DROID` pass on the phone, and resumed-game screenshots show blocks
- [x] Release build: `check-probe.ps1` still finds no probe, and no CC-049 diagnostics are left in it
- [x] One Android development build at the PR (user-level §2.3)
- [x] Feature test plan folded into [test-plan.md](../test-plan.md)
- [ ] PR into `develop` listing every fix, with `Closes` lines; knowledge-check quiz (user-level §2.3)

## Workflow exception (Ronan, 2026-11-29, as CC-041)
- **No approval stops between fixes and no manual checks.** The session works straight through and opens one PR.
- Sub-issues go to In progress, then In review on push. The planning session closes them after the merge.
- Long builds don't hold up commits.
- The agent may edit build-profile and URP asset YAML itself, which project `CLAUDE.md` §5 would normally make a manual step. Each such change is checked with a batchmode open and a device build.
- **Stop and tell Ronan over Remote Control if:**
  - CC-049's cause needs a design change beyond a Presentation fix (for example, how block visuals are created or the camera is fitted);
  - CC-045 changes how the game looks on the device;
  - a fix grows beyond its issue.

  The session then records it, skips that fix and moves on.
- Runs in the sandbox (`E:\Projects\Cathartic-Colours`), the only feature session.

## Risk and model routing
See the Scope table. The primary model does CC-049 itself and reviews every worker's output before its commit.

## MANUAL (Ronan)
None during the batch. Every fix is verified by the agent on the phone. Your review of the PR and your merge are the only checks. Your installed development build and its save are backed up and restored around each device run, as in CC-047.

## Decisions
- **D1 — Batch workflow without stops** (Ronan, 2026-11-29; as CC-041).
- **D2 to D4** approved with the plan (Ronan, 2026-11-29).
- **D2 — Order:** CC-050 first (it speeds every later device step); CC-051 before CC-049 (same resume path, simpler); CC-045 last (keeps rendering settings fixed while CC-049 is diagnosed).
- **D3 — CC-051 removes the persisted flag** rather than adding a `PlayerPrefs.Save()`, since nothing about the choice needs to survive a restart.
- **D4 — CC-050 keeps the profiler connection in the Debuggable profile** for CC-017.

## Divergences
- **Routing, CC-050 and CC-048** (minor, flagged): the primary model made both changes itself instead of a Haiku or Sonnet worker. Each is a few lines, so briefing a worker would have taken longer than the change. CC-051 went to Sonnet as planned and was accepted at the first review.
- **Routing, CC-045** (minor, flagged): the primary model made the change instead of a Sonnet worker. Finding which references were stale took the URP source and most of the effort; the edit itself was seven lines.
- **CC-054 split out** (minor, flagged): the CC-049 issue also listed TP-SAVE-02's offset board. It turned out to be a test-app timing problem, not the blocks bug, so it has its own backlog issue.
- **Stalled device run** (2026-11-30): `run-playthrough.ps1 -Device` finished its cases at 11:08 but didn't exit for 26 hours, because `Start-Process -Wait` also waits for the adb server the child started. Filed as [CC-053](https://github.com/rtumelty/Cathartic-Colours/issues/115); later device runs in this batch started the adb server first and had their own time limit.
- **Phone not connected at the start** (2026-11-29): as the plan allows, the fixes that don't need the phone came first. The CC-050 profile change was committed before its cold-start measurement; the TP-DROID-09 limit follows in its own commit once measured.

## Implementation notes
- **CC-051:** `GameManager` holds the resume choice in memory: `RequestResume()` (the Resume button), `RequestNewGame()` (Start Game, and the PlayMode test support), and `TakeResumeRequest()`, which `GameRenderer.InitializeGame` calls once. A `BeforeSceneLoad` hook deletes the old `LoadFromSave` PlayerPrefs key and saves PlayerPrefs, only if the key exists. The new device case TP-DROID-14 repeats the CC-047 repro (Resume, force-stop, launch, Start Game → moves 0).
- **CC-048:** TP-AUDIO-01 resumes `. . Rs Gs` on the bottom row of a 4x4 board with spawning off. Each press moves both blocks one cell, and red and green never merge, so each press raises only the move event. The test still checks the event arrives in the frame of the press. Evidence: 10 of 10 runs of `-testCategory TP_AUDIO_01` passed in a row (2026-11-29, `TestResults/cc048/`), and the full PlayMode suite passed 97 of 97 twice.
- **CC-049, cause:** the blocks were drawn, but under the grid cells. `JellyShader` is an opaque Shader Graph with depth writes forced off (so wobbling spheres aren't cut by the cell cubes they touch), and `BlockMaterial` was in the same opaque queue (2000) as `CellMaterial`. Nothing stopped a cell drawn after a block from covering it, and the order was up to Unity's opaque sort. On the S23 a resumed game drew every cell last.
- **CC-049, how it was found:** temporary development-only logs (removed before the commit) showed every block visual active, coloured, at full scale, in view of a correctly fitted camera, with the same material and layers in a new game and a resumed one. Experiments on the phone ruled out the save's contents, the block count and the mode: a new Advanced Color Merge game with 16 blocks drew them, and resuming that same game hid them. After a move in a resumed game, slivers of the spheres showed at the cells' top edges, so the blocks were behind the cells. A scene dump then showed both materials in queue 2000.
- **CC-049, fix:** `BlockMaterial.mat` sets render queue 2450 (AlphaTest): blocks draw after the cells and before transparent effects (3000). The shader keeps depth writes off, so it looks the same as a new game did before. The candidate causes listed under Today (first-frame timing, animation, colour profile) were all ruled out on the phone.
- **CC-049, tests:** `BlockRenderOrderTests` (EditMode) loads the Block and Cell prefabs and checks blocks draw after cells and before transparent effects, and that a runtime copy keeps the queue; it fails on the old material. It's an asset setting, so no PlayMode test: the editor's draw order didn't show the bug. The new device case TP-DROID-15 compares a screenshot with the game for a resumed game and a new one. To place cells on screen, the development state probe (`DevStateProbe`, development builds only) now has a `view`: the renderer's block visual count, the empty-cell colour, and each cell's screen centre and token. `GameRenderer.CellCentre` and `BlockVisualCount` serve it.
- **CC-049, evidence** (`TestResults/device-runs/20261130-101728-cc049-before/`): before the fix, Ronan's resumed save (86 moves, 30 blocks) showed an empty grid on builds 8807 and 9004 (`8807-resumed.png`, `9004-resumed.png`), and so did a resumed 16-move game (`9004-resume-of-new-advanced.png`). After the fix the same save shows all 30 blocks (`fixed-resumed.png`), and TP-DROID-15 passed: 30 of 30 drawn on resume, 2 of 2 in a new game.
- **CC-049, playthroughs on the phone** (`TestResults/playthrough/20261130-105414/`): TP-STD-04, TP-OVER-01 and TP-SAVE-02 passed in the device test app, and their screenshots now show the blocks. TP-SAVE-02's board is still offset (the camera fit didn't run in that case), but by hand the same flow on the development build (ColorMerge_4x4 preset, 3 moves, Main Menu, Resume) is fitted 0.7 s after loading, so it isn't player-facing. It's filed as [CC-054](https://github.com/rtumelty/Cathartic-Colours/issues/116) rather than grown into this fix.
- **CC-050, measured** (2026-11-30): a cold start of the development build is ready in 4.4 to 4.5 s on the S23 (three runs), down from 14.2 s on build 8807. TP-DROID-09's limit is now 10 s.
- **CC-045, what the 7 references were:** six in `Renderer2D.asset`'s `probeVolumeResources` (probe-volume debug shaders, mesh and texture) and its `m_FallOffLookup` texture. In URP 17.6 the probe-volume fields are marked obsolete ("moved to GraphicsSettings") and nothing reads them, and `Renderer2DData` no longer has `m_FallOffLookup`: the 2D light falloff texture is now made at runtime (`Light2DLookupTexture.CreateFalloffLookupTexture`). All seven pointed at assets URP no longer ships.
- **CC-045, fix:** the six obsolete fields are set to empty (`{fileID: 0}`) and the `m_FallOffLookup` line is removed. Unity kept the file as edited when it imported it. `Lit2DSceneTemplate.scenetemplate` (an editor "new scene" template, whose own texture reference was broken) is deleted: nothing referenced it. The scene it used, `Assets/Settings/Scenes/URP2DSceneTemplate.unity`, isn't in the build and is left in place.
- **CC-045, checks:** a GUID check over every scene, prefab, material, controller and settings asset in `Assets/` (37 files, against the `.meta` files in Assets, Packages and the package cache) finds 0 broken references, down from 8. On the phone, build 9006 (with the change) against the CC-049 build: Ronan's resumed 30-block save is pixel-identical (largest channel difference 2 of 255), the menu looks the same (its differences are the selected mode's text), and TP-DROID-15 passes. Evidence: `TestResults/device-runs/20261130-115104-cc045-after/`.
- **Test results path:** `-testResults` with a relative path is resolved against the Unity project folder (`Cathartic Colours/`), not the repository root. Pass an absolute path, or old results in the root `TestResults\` will be read by mistake.

## Feature test plan
Shortest path, on the phone with the development build. All of it is folded into [test-plan.md](../test-plan.md); the device cases run with `tools\run-playthrough.ps1 -Device -Area DROID`.
1. Cold start reaches the menu within 10 s, about 4.5 s on the S23 (TP-DROID-09, CC-050).
2. Resume a game, kill the app, launch, Start Game: a new game with 0 moves (TP-DROID-14, CC-051).
3. Every block the game holds is drawn, on resume and in a new game (TP-DROID-15, CC-049). By hand: resume a game with many blocks and check every block shows.
4. TP-AUDIO-01 starts from a fixed board and passes 10 runs in a row (`-testCategory TP_AUDIO_01`, CC-048).
5. The menu and each mode look as before CC-045 (a one-off check, recorded under Implementation notes; no lasting case).

## Status log
- 2026-11-28: Planned
- 2026-11-29: Approved by Ronan; #114 Approved; CC-050, CC-051, CC-049, CC-048 and CC-045 (#111, #112, #110, #109, #79) are its sub-issues
- 2026-11-30: All five fixes committed and pushed; #111, #112, #110, #109 and #79 In review. On the S23: `run-playthrough -Device -All` passed 61 of 61 (`TestResults/playthrough/20261130-115610/`, results.xml; the run hung after its results were written, as in CC-053, so it has no report.md), and `-Device -Area DROID` passed 9, with 6 not automated (`20261130-131626/`; TP-DROID-15 drew 30 of 30 blocks on resume). Release build 0.0.1-9008 (AAB): `check-probe -Expect Absent` OK. Development build 0.0.1-9008-dev: probe present. PR opened into `develop`.
