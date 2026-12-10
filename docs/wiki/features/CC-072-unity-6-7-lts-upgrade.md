# CC-072 — Upgrade the Unity editor from 6.6 to 6.7 LTS

| Field | Value |
|---|---|
| Issue | [#172](https://github.com/rtumelty/Cathartic-Colours/issues/172) (status and fields live on the [board](https://github.com/users/rtumelty/projects/1)) |
| Branch | `feature/CC-072-unity-6-7-lts-upgrade` (from `develop`, created by the planning session on approval) |
| PR | — |
| Sub-issues | CC-072.1 [#173](https://github.com/rtumelty/Cathartic-Colours/issues/173) · CC-072.2 [#174](https://github.com/rtumelty/Cathartic-Colours/issues/174) · CC-072.3 [#175](https://github.com/rtumelty/Cathartic-Colours/issues/175) |
| Related | [CC-033](CC-033-unity-6-6-upgrade.md) (the 6.3 → 6.6 upgrade, whose shape this follows), [CC-071](https://github.com/rtumelty/Cathartic-Colours/issues/165) (its self-hosted runner builds with the same editor), [assemblies](../systems/assemblies.md), [build-android](../systems/build-android.md), [audio-fmod](../systems/audio-fmod.md), [input](../systems/input.md) |

## Goal
The project opens, compiles, passes its tests and builds for Android on the **Unity 6.7 LTS** editor (Ronan, 2026-12-10), with no change to how the game plays. Being on an LTS editor gives two years of fixes before and after the Google Play launch.

## Today (verified on `develop`, 2026-12-10)
- **Editor:** 6000.6.9f1, the only 6.x editor installed. A Unity 7 alpha (7000.0.0a22) is also installed and is not used.
- **Packages** (`manifest.json`):

  | Package | Version | Notes |
  |---|---|---|
  | `com.unity.entities` | 6.6.0 | Core |
  | `com.unity.render-pipelines.universal` | 17.6.0 | |
  | `com.unity.inputsystem` | 1.20.1 | |
  | `com.unity.purchasing` | 5.5.1 | |
  | `com.unity.test-framework` | 1.8.0 | |
  | `com.unity.ui.test-framework` | 6.6.0 | |
  | `com.unity.ide.rider` | 3.1.0 | |

  There are also 12 engine modules. FMOD for Unity 2.04 is embedded under `Packages/` ([ADR-003](../decisions/ADR-003-fmod-embedded-package.md)).
- **The editor path is hard-coded** in six places:
  - `tools/build-android.ps1`, `run-playthrough.ps1`, `device.ps1`, `device-tests.ps1`, `run-spawn-tuning.ps1` and `device-cases/_common.ps1` (the last one for `adb`);
  - the project `CLAUDE.md` §1 and §4;
  - the wiki: build-android, test-automation, merge-rules and test-plan.
- **What 6.7 changes that touches us** (Unity's 6.7 "What's new"; [announcement](https://discussions.unity.com/t/unity-6-7-lts-is-now-available/1743329), 2026-12-04):
  - **Input System becomes a core package,** versioned with the editor. It's the input for swipes and, since CC-059, the tilt sensors (`AttitudeSensor`, `GravitySensor`).
  - **UI Toolkit:** the Advanced Text Generator is the runtime default. HUD and menu text may render slightly differently.
  - **Android:** there's a new Compile API Level setting, which must be at or above the Target API Level. Two `TouchScreenKeyboard.Android` properties are removed; we don't use them.
  - **Entities:** no breaking API changes are listed. "Every GameObject is an entity" was taken out of the 6.7 announcement; it's a Unity 7 feature.
  - **FMOD:** nothing in the 6.7 notes. Our 2.04 integration is checked by compiling it, by the FMOD event path test (CC-068) and by playing with sound.
- **Tests:**
  - **EditMode:** red only on `event:/SFX/InvalidMove`, until CC-066 lands (intended).
  - **PlayMode:** green, 151 tests (CC-070).
  - **Recorded-game hashes** (`RecordedGamesTests`) pin the rules' behaviour.

## Decisions (D1, D5 and D8 answered by Ronan, 2026-12-10)
- **D1 — Which 6.7 patch** (Ronan, 2026-12-10): the **newest 6000.7 LTS patch** Unity Hub offers when the session starts. The session records the exact version on this page and doesn't move again mid-feature.
- **D2 — Install by Hub CLI.** The agent installs the editor with Android Build Support, the SDK and NDK tools, and OpenJDK, as in CC-033 D3:
  `"Unity Hub.exe" -- --headless install --version <v> -m android android-sdk-ndk-tools android-open-jdk --childModules`
  - If Windows asks for elevation, Ronan runs that one command.
  - **6000.6.9f1 stays installed** until the PR is merged, so `develop` and any paused feature branch keep building.
- **D3 — Packages follow the editor.** Core packages move to the editor's built-in versions: Entities, Collections, Burst, Input System, Test Framework and UI Test Framework. URP and Rider move to the editor-resolved versions. Unity IAP moves only if 5.5.1 doesn't resolve or compile.
  - **Input System as a core package:** its `manifest.json` entry changes, or goes, as Unity requires. The tilt sensor code from CC-059 is checked on the phone.
  - **No other new packages.** Nothing is added just because 6.7 offers it, such as Character Controller or Physics Core 2D.
- **D4 — Same commit shape as CC-033:**
  1. the generated upgrade (ProjectVersion, manifest, lock, re-serialised settings and assets), reviewed for format-only changes;
  2. code and API fixes;
  3. tools and docs.
- **D5 — One editor path for every tool** (Ronan, 2026-12-10): a small shared helper, `tools/unity-editor.ps1`, that reads the version from `ProjectSettings/ProjectVersion.txt` and returns the Hub path. The six scripts use it for their `-UnityExe` default and for `adb`.
  - **What it buys:** the next upgrade changes no script, and a branch on an older editor builds with the right one.
  - **Cost:** a new small pattern, recorded on this page and in build-android.
  - **Rejected:** changing the six hard-coded paths to the new version, as today.
- **D6 — No behaviour change.**
  - The recorded-game hashes must not change.
  - Any new obsolete-API warning in `Assets/Scripts/` is fixed with the replacement API. FMOD's own warnings are recorded, not fixed (ADR-003).
  - A change in how text looks (Advanced Text Generator) is judged by Ronan on the phone. It isn't "fixed" by turning the new generator off unless he asks.
- **D7 — Android settings.** Compile API Level is left at "highest installed" to match Target API Level, and the diff must show only that new field. Min and target API stay as they are.
- **D8 — It runs now, while CC-071 is paused** (Ronan, 2026-12-10). CC-071 waits on Google's identity check before Ronan can do its Play Console steps. Its branch is clean and pushed at `9319882`.
  - CC-072 takes the sandbox now. CC-071 then merges `develop` and continues on 6.7, so its CI runner is set up on the editor the game will ship with.

## Deliverables (in order)

### CC-072.1 ([#173](https://github.com/rtumelty/Cathartic-Colours/issues/173)) — Install 6.7 LTS and upgrade the project
**Risk:** Medium · **Worker:** Sonnet · **Review:** primary
1. Install the editor and Android modules (D1, D2). Check that `Data/PlaybackEngines/AndroidPlayer` exists.
2. Record the package versions before the upgrade.
3. Open the project in 6.7 batchmode, with a 60-minute limit for the full re-import, and keep the log. Resolve the packages per D3, and reopen until package resolution has no errors.
4. Review the re-serialisation diff: only version and format bumps, plus D7's field. Commit the generated changes with their `.meta` files.
5. List any compile errors for CC-072.2. They're not fixed here.

**DoD:**
- [ ] `ProjectVersion.txt` names the new version
- [ ] Package resolution has no errors
- [ ] A before/after package table is on this page
- [ ] The diff is reviewed
- [ ] Template items

### CC-072.2 ([#174](https://github.com/rtumelty/Cathartic-Colours/issues/174)) — Compile and API fixes, and the test suites
**Risk:** High (Entities, Input System as a core package, FMOD) · **Worker:** primary
1. Fix every compile error and every new obsolete-API warning in `Assets/Scripts/` and the test assemblies, keeping behaviour the same (D6). List each API change on this page: old API → new API, and the file.
2. Check that FMOD 2.04 compiles and loads the banks: the CC-068 event path test runs, and still fails only on InvalidMove.
3. Run EditMode, PlayMode and the automated playthroughs (`run-playthrough.ps1 -All`), each with a time limit. The recorded-game hashes are unchanged.

**DoD:**
- [ ] 0 compile errors
- [ ] Warning counts in `Assets/Scripts/` are recorded before and after, and none are new
- [ ] EditMode fails only on InvalidMove
- [ ] PlayMode and the playthroughs pass
- [ ] The affected system pages are updated: assemblies and input, plus audio-fmod if needed
- [ ] Template items

### CC-072.3 ([#175](https://github.com/rtumelty/Cathartic-Colours/issues/175)) — Tools, docs and the device check
**Risk:** Medium (the shared editor-path helper) · **Worker:** Sonnet · **Review:** primary
1. **Tools:** add `tools/unity-editor.ps1` (D5) and use it in the six scripts. Check it by running each script's cheapest path that resolves the editor, such as `build-android.ps1 -PrintVersionCode`, and by pointing it at a missing version to see a clear error.
2. **Project `CLAUDE.md`:** §1 gets the editor and package versions, and §4 the editor path or the helper. Log it with op `schema`. This is a workflow change Ronan asked for.
3. **Wiki:** build-android, test-automation, merge-rules, and the test plan's TP-TOOL and TP-DROID preconditions. CC-033's page keeps its history.
4. **Android check** (the feature's one device build, done at PR time):
   - build the development APK and install it on the phone;
   - `run-playthrough.ps1 -Device -Case TP-STD-04`;
   - check that the tilt sensors work (`device.ps1 state`, or the CC-059 sensor log line);
   - `check-probe.ps1 -Expect Absent` on a release bundle.

**DoD:**
- [ ] No script or current doc names 6000.6.9f1, apart from history pages and the log
- [ ] The device build installs over the current app, keeping the save, because the version code rises
- [ ] Template items

**Wrap-up:** PR into `develop` (`Closes #172`), then the quiz.

## MANUAL (Ronan)
1. **At PR review, play the development build on the phone** for a minute in each mode:
   - **Text:** check that the HUD and menu text looks right. Text drawing changed in 6.7, and only you can judge whether it still looks as intended.
   - **Tilt:** check that the tilt camera feels the same as on 6.6, because the sensors now come through the core Input System. That's a feel judgement.
2. **If Windows asks for elevation** for the Hub install (D2), run the one command the session gives you.

## Risks
- **Input System as a core package** is the most likely source of compile or behaviour change: swipes and the tilt sensors. Covered by the PlayMode swipe tests and the phone check.
- **FMOD 2.04 on a newer editor.** It's embedded, so files can be patched if needed (ADR-003). Any patch is a divergence, to ask about first.
- **The full re-import** of a 15 GB `Library/` folder takes a long time on the first open, so it gets a 60-minute limit.
- **IL2CPP and Gradle changes** may lengthen the first Android build.

## Workflow
- One approval stop after each deliverable.
- **Stop and ask Ronan if:**
  - a recorded-game hash changes;
  - FMOD needs patching;
  - Unity IAP must change major version;
  - a package can only resolve to a preview or pre-release version.
- Runs in the sandbox (`E:\Projects\Cathartic-Colours`), as the only active feature session (D8).

## Risk and model routing
| Deliverable | Risk | Worker | Notes |
|---|---|---|---|
| CC-072.1 | Medium | Sonnet | Install and generated upgrade; the primary reviews the package choices and the diff |
| CC-072.2 | High | Primary | API fixes, with judgement on behaviour parity |
| CC-072.3 | Medium | Sonnet | Editor-path helper, tools and docs; the primary does the device check |

## Divergences
_None yet._

## Status log
- 2026-12-10: Requested by Ronan; issue #172 created; plan drafted
- 2026-12-10: Ronan's answers: the newest 6.7 LTS patch, a shared editor-path helper, and run now while CC-071 is paused
- 2026-12-10: Approved by Ronan; sub-issues #173 to #175
