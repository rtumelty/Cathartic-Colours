# CLAUDE.md — Cathartic Colours

Project-specific rules and wiki schema. The **general workflow** (planning, sessions, git, wiki model, roadmap fields, test plans, quiz, model routing) lives in Ronan's user-level `~/.claude/CLAUDE.md`. Read both before doing anything. If the user-level file isn't loaded in this session, say so and ask Ronan before starting work.

Changes to this file are logged in `docs/wiki/log.md` (op `schema`).

---

## 1. Project at a glance
- **Game:** Cathartic Colours — casual 2048-style colour-merge puzzle game. Target: **Android release**.
- **Repo:** `github.com/rtumelty/Cathartic-Colours`. Branches per user-level §4 (`master`, `develop`, `feature/CC-<nnn>-<slug>`).
- **Layout**
  - `Cathartic Colours/` — Unity project (Unity **6000.7.0f1** LTS, URP 2D 17.7.0, Entities 6.7.0 / DOTS ECS, Input System 6.7.0 (a core package since 6.7), UI Toolkit, Unity IAP 5.5.1, FMOD for Unity **2.04** as an embedded package in `Packages/com.fmod.fmod-for-unity.v204`, see [ADR-003](docs/wiki/decisions/ADR-003-fmod-embedded-package.md))
  - `Cathartic Colours - FMOD/` — FMOD Studio 2.04 project (Unity reads banks from its `Build/` folder; Desktop and Mobile banks are committed)
  - `CatharticColours.pz` — original PuzzleScript prototype (reference only)
  - `docs/wiki/` — LLM-maintained wiki · `docs/raw/` — immutable sources
- **Roadmap id prefix:** `CC` (e.g. `CC-001`, deliverable `CC-001.2`).
- **Asset serialization:** Force Text. Always commit `.meta` files with their assets.

## 2. Wiki specifics
- Paths as in the user-level schema: `docs/wiki/{index,log,roadmap,test-plan}.md`, `features/`, `decisions/`, `systems/`.
- Test plan areas (initial): Main menu · Standard mode · Color Merge mode · Advanced Color Merge mode · Gameplay HUD · Game over · Save/Resume · Audio · Android build · Project tracking (GitHub, since CC-034). Add areas as features land.
- Systems pages to maintain (`docs/wiki/systems/`): `ecs-frame-order`, `merge-rules` (per mode, plus scoring, spawning and end conditions), `configuration`, `save-system`, `audio-fmod`, `build-android`, `input`, `ui-layout`, `presentation`, `assemblies`.

## 3. Codebase patterns to follow
- **Namespaces:** `Simulation`, `ECS.Components`, `ECS.Systems`, `ECS.Utilities`, `Gameplay`, `Data`, `SaveSystem`.
- **Rules run in the pure simulation; ECS wraps it** ([ADR-001](docs/wiki/decisions/ADR-001-pure-board-simulation.md), since CC-006). The `CatharticColours.Simulation` assembly (`Assets/Scripts/Simulation/`, namespace `Simulation`) references only `Unity.Mathematics` and `Unity.Collections`: no `UnityEngine.Object`, Entities or `GameManager`. It holds the block enums (`BlockColor`, `BlockSize`, `ScoreTier`, `GameMode`) and, as CC-006 lands, the board state, merge rules and move step. New rule logic goes here, with EditMode tests in `Assets/Tests/EditMode/` (`CatharticColours.Simulation.Tests`).
- **ECS:** `partial struct` systems implementing `ISystem`, ordered with `[UpdateInGroup]`/`[UpdateAfter]`/`[UpdateBefore]`; singleton components for game state (`GameStateComponent`, `ScoreComponent`, `GridConfigComponent`, `GameModeComponent`); **tag components** to enable systems (`SpawnColorSystemTag`, mode tags); **event entities** for one-off effects (`AudioEventComponent`, `MergeEventComponent`) consumed and destroyed by their system; `EntityCommandBuffer` for structural changes.
- **Rules as strategies:** each mode's merge rules are a struct (`StandardMergeRules`, `ColorMergeRules`, `AdvancedColorMergeRules`) implementing `IMergeRules`, used as a generic constraint (`where TRules : struct, IMergeRules`). Since CC-008 ([ADR-005](docs/wiki/decisions/ADR-005-composable-rule-families.md)) a mode is a `GameRules` value: one rule per family (merge, spawn, scoring, end condition, grid change, timer) plus settings, built by `GameRules.For(GameMode, StepSettings)`. Merge rules stay generic because they run per cell; the other families are structs picked by an enum and a per-family dispatcher switch. No boxing, Burst-compatible. A new mode picks one rule per family; a new rule is a struct, an enum value and a `case` (see "How to add a mode" in [merge-rules](docs/wiki/systems/merge-rules.md)). Random draws stay in a rule's documented order: the recorded-game hashes (`RecordedGamesTests`) must not change unless behaviour is meant to.
- **Where new code goes** ([ADR-004](docs/wiki/decisions/ADR-004-core-presentation-assemblies.md), [assemblies](docs/wiki/systems/assemblies.md), since CC-002): **Core** (`CatharticColours.Core`, fed by `Scripts/Core`, `Data`, `ECS`, `SaveSystem`) unless the code needs MonoBehaviours, UI Toolkit, input or scene objects, which go in **Presentation** (`CatharticColours.Presentation`, `Scripts/Gameplay`). Core never references Presentation. Pure rules without Unity types go in `Simulation`. A new Core folder needs a `CatharticColours.Core.asmref`; a folder under `Scripts/` with neither an assembly definition nor a reference lands in `Assembly-CSharp`, which tests can't reference.
- **Name clash:** a global-namespace `Block` MonoBehaviour exists (`Assets/Scripts/Gameplay/Block.cs`), and it wins name lookup outside the `Simulation` namespace. Write `Simulation.Block` in ECS and gameplay code.
- **Favour Burst-compatible solutions** in ECS code: unmanaged components and data, no managed objects, interfaces or statics (`GameManager`) inside systems, `[BurstCompile]` on systems where possible. A non-Burst choice needs a stated reason on the feature page.
- **Configuration as ScriptableObjects:** `GameConfiguration`, `ColorProfile` (menu `CatharticColors/…`); runtime copies held by static `GameManager`.
- **Presentation** (MonoBehaviours: `GameRenderer`, `GameUIManager`, `JellyManager`, `PointsParticleSpawner`) reads ECS state; UI is UI Toolkit (UXML/USS), elements found by name with `root.Q<>()`.
- **Audio:** FMOD one-shots by event path constants in `FMODEventPaths`.
- **Save:** JSON via `SaveGameManager` (`persistentDataPath/savegame.json`).

- **Privacy policy and store disclosures** (Ronan, 2026-12-11, since CC-071): the published privacy policy must match what the game does. A plan whose feature adds or changes something players must be told about includes a deliverable to update the disclosures. That covers collecting or sending any data off the device; adding a third-party SDK or service (ads, analytics, attribution, crash reporting, cloud saves); accounts or sign-in; in-app purchases going live; new Android permissions; and changes to the target age group. The deliverable:
  - updates `docs/store/privacy-policy.md`, which is the only source;
  - regenerates `privacy-policy/index.html` on the `gh-pages` branch from it, keeps the `CNAME` file there, and checks <https://catharticcolours.eggspree.com/privacy-policy/>;
  - updates the matching answers in [play-console](docs/wiki/systems/play-console.md);
  - gives Ronan, in the session, a `MANUAL (Ronan)` step to update the Play Console forms (data safety, content rating, app content declarations, store listing).

  The policy and the Play Console answers go live before or with the first build that has the feature.

## 4. Running tests and builds
- **Tests (command line):**
  `. .\tools\unity-editor.ps1; & (Get-UnityEditorPath) -batchmode -projectPath "Cathartic Colours" -runTests -testPlatform EditMode -testResults "<absolute path to the repo>\TestResults\editmode.xml" -logFile -`
  then the same with `-testPlatform PlayMode`. (Do not pass `-quit` with `-runTests`. Give `-testResults` an absolute path: a relative one is resolved against the Unity project folder, not the repo.) Close the editor first: a batchmode run can't open a project that's already open. The editor is the one named in `Cathartic Colours/ProjectSettings/ProjectVersion.txt`, at `<editors folder>\<version>\Editor\Unity.exe` (6000.7.0f1 now). The editors folder is the `UNITY_EDITORS_DIR` environment variable, set per machine, or the Unity Hub default `C:\Program Files\Unity\Hub\Editor` when it isn't set. `tools/unity-editor.ps1` (CC-072) works out that path, and adb's, from the project version. Every tools script uses it, so an editor upgrade needs no script edits. Dot-source it, then call `Get-UnityEditorPath`, `Get-UnityEditorVersion` or `Get-UnityAdbPath`. EditMode runs the `CatharticColours.Simulation.Tests` (CC-006), `CatharticColours.Core.Tests` (CC-002.2/.3) and `CatharticColours.Build.Editor.Tests` assemblies. PlayMode runs the `CatharticColours.PlayMode.Tests` smoke tests, the driver self-tests and the test-plan cases, all through `GameDriver` (CC-046). Tests that touch saves set `SaveGameManager.SaveFilePathOverride`, so the real save is never used. See [docs/wiki/systems/assemblies.md](docs/wiki/systems/assemblies.md).
- **Playthroughs (CC-046):** `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\run-playthrough.ps1 (-Case TP-STD-04[,TP-STD-05] | -Area STD | -All)` runs the automated test-plan cases in PlayMode. It writes `TestResults\playthrough\<timestamp>\` with `report.md` (one line per case: PASS, FAIL, SKIPPED, NOT RUN or NOT AUTOMATED, with screenshot links), `results.xml`, `unity.log` and `screenshots\`. Close the editor first; run it in the agent sandbox only. See [docs/wiki/systems/test-automation.md](docs/wiki/systems/test-automation.md).
- **On the phone (CC-047):** `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\run-playthrough.ps1 -Device (-Case … | -Area … | -All)` runs the automated cases in a separate test app (`com.catharticcolours.game.tests`) on the USB phone; `-Area DROID` runs the device-only cases in `tools/device-cases/`. `tools\device.ps1 <command>` drives the installed development build (launch, state, tap, swipe, screenshot, save-backup/restore). The phone must be connected, awake and unlocked; scripts exit 3 if it isn't. See [docs/wiki/systems/test-automation.md](docs/wiki/systems/test-automation.md#on-the-phone-cc-047) and [ADR-007](docs/wiki/decisions/ADR-007-device-test-automation.md).
- **Phone safety (CC-047):** never uninstall the game or change phone settings, and back up the save before moves on the owner's game. Release builds must not contain the state probe: `tools\check-probe.ps1 -Apk <package> -Expect Absent`.
- **Hard time limits on long runs** (Ronan, 2026-11-30, after two feature sessions hung for 3 and 26 hours): every batchmode, build, playthrough or device run gets an explicit time limit, about the expected time plus 50%, and is never waited on without one. Run it in the background, or with a timeout that stops the process, never `Start-Process -Wait` or a bare wait on a child that may not exit. When the limit passes, stop the process, record what was running and the last log lines, and tell Ronan instead of waiting further.
- **Android build:** `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\build-android.ps1` writes a development APK to `Cathartic Colours/Builds/Android/`. Close the editor first; run it in the agent sandbox only. See [docs/wiki/systems/build-android.md](docs/wiki/systems/build-android.md).

## 5. Editor-only and external-tool work
- Scene/prefab wiring, UXML layout changes with complex bindings and all FMOD Studio edits are `MANUAL (Ronan)` unless trivially safe.
- **FMOD:** always **save the FMOD project** (Ctrl+S) before building banks or committing. Unsaved edits live in `.unsaved/` (git-ignored) and are not part of the project. Then close FMOD Studio, rebuild the banks with `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\build-fmod-banks.ps1` and commit the changed `Build/` files with the `Metadata/` changes. Agents run the script in the sandbox copy only, never against a project open in FMOD Studio.

## 6. Sessions and environment
- **Session roles (Ronan, 2026-12-11; user-level §2.0):**
  - **Coordination session:** one long-running session owns the roadmap and the board, starts planning and feature sessions, does the hand-off and runs post-merge reviews. It doesn't write feature plans. On approval of a plan it sets the issue to Approved and creates the deliverable sub-issues with `gh`. It then creates `feature/CC-<nnn>-<slug>` from `develop`, commits the feature page (with its index/log entries and any ADRs) there and pushes it, in a temporary worktree in its scratchpad. It commits to `develop` only when `roadmap.md` strategy or this schema changes. The kickoff prompt names the branch, the feature page and the issue number. It then starts the feature session with that prompt, locally with Remote Control on (user-level §2.1 step 4); a feature that waits for another one starts when that merge is detected.
  - **Planning session:** one per item, started by the coordination session (local, fresh, Remote Control on, in this folder with `use_worktree: false`). It explores the area in depth and writes the draft feature page to the path its brief names; Ronan approves the plan there. It reads `develop` from a temporary worktree in its own scratchpad and never changes this folder's checkout, which belongs to the running feature session. It doesn't commit, push or create branches or sub-issues; it may set its item to Planning on the board.
- **Tracking (since CC-034, [ADR-002](docs/wiki/decisions/ADR-002-issue-tracking.md)):**
  - Board: **user project #1**, <https://github.com/users/rtumelty/projects/1> (node id `PVT_kwHOAGm39c4BsNZC`), linked to the repo.
  - Fields: `Status`, `Severity`, `Size`, `Phase` (Foundations, Core refactor, Quick fixes, Gameplay, Platform and monetisation, Polish).
  - Labels: `type:feature|bug|chore`, `severity:critical|high|medium|low`, `size:S|M|L|XL`.
  - Views: Board, Backlog by severity, Bugs. Workflows set Done when an item is closed or its PR is merged.
  - `roadmap.md` is only the strategy page plus an id-to-issue table, and holds **open work only** (Ronan, 2026-11-19): the post-merge review removes a merged item from the phase order and the table. Finished items are found on the board or with `gh issue list --state closed`. Wiki links to an item point at its issue URL.
- **New finds:** create the issue, then put it on the board. Next id = highest `CC-` issue title + 1. Then add a row to the `roadmap.md` id-to-issue table in the next commit made for another reason.
  ```
  gh issue list --repo rtumelty/Cathartic-Colours --search "CC- in:title" --state all --limit 500 --json title --jq '.[].title' | sort | tail -1
  gh issue create --repo rtumelty/Cathartic-Colours --title "CC-nnn: <title>" --label type:bug,severity:medium,size:S --body "<description, wiki links, Depends on: #n>"
  gh project item-add 1 --owner rtumelty --url <issue url>
  gh project item-edit --project-id PVT_kwHOAGm39c4BsNZC --id <item id> --field-id <field id> --single-select-option-id <option id>
  ```
  Field and option ids: `gh project field-list 1 --owner rtumelty --format json`.
- **Status changes** are `gh project item-edit` calls (Status field), never commits. Close an issue with `gh issue close <n> --reason completed` when it's Done.
- **`gh` on Windows:** `C:\Program Files\GitHub CLI\gh.exe`, signed in as rtumelty with the `project` scope. Refresh `PATH` as for git (below). In PowerShell 5.1, pass GraphQL through `gh api graphql --input <file>` or Git Bash, not inline `-f query=...`: PowerShell mangles the quotes.
- **Feature sessions run locally only**, on Ronan's machine in this folder, with Remote Control enabled so he can follow them from other devices. Don't use or suggest cloud sessions: they can't see the user-level `~/.claude/CLAUDE.md` and have no Unity editor, FMOD Studio or Android SDK. Still push the planning commits and the feature branch before a session starts, so `origin` stays the source of truth.
- **Local git (Windows):** Git for Windows at `C:\Program Files\Git\cmd`. Global `core.sshCommand` points at `C:/Windows/System32/OpenSSH/ssh.exe` so git uses the Windows ssh-agent key for the `git@github.com` remote. If `git` isn't found in an agent shell, refresh `PATH` from the Machine and User environment rather than asking Ronan.
