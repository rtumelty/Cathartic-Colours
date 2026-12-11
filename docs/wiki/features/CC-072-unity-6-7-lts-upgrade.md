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
- [x] `ProjectVersion.txt` names the new version
- [x] Package resolution has no errors
- [x] A before/after package table is on this page
- [x] The diff is reviewed
- [x] Template items (the full test suites run in CC-072.2)

### CC-072.2 ([#174](https://github.com/rtumelty/Cathartic-Colours/issues/174)) — Compile and API fixes, and the test suites
**Risk:** High (Entities, Input System as a core package, FMOD) · **Worker:** primary
1. Fix every compile error and every new obsolete-API warning in `Assets/Scripts/` and the test assemblies, keeping behaviour the same (D6). List each API change on this page: old API → new API, and the file.
2. Check that FMOD 2.04 compiles and loads the banks: the CC-068 event path test runs, and still fails only on InvalidMove.
3. Run EditMode, PlayMode and the automated playthroughs (`run-playthrough.ps1 -All`), each with a time limit. The recorded-game hashes are unchanged.

**DoD:**
- [x] 0 compile errors
- [x] Warning counts in `Assets/Scripts/` are recorded before and after, and none are new (after ADR-011)
- [x] EditMode fails only on InvalidMove
- [x] PlayMode and the playthroughs pass
- [x] The affected system pages are updated: assemblies and input (audio-fmod needed no change)
- [x] Template items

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
- [x] No script or current doc names 6000.6.9f1, apart from history pages and the log
- [x] The device build installs over the current app, keeping the save, because the version code rises
- [x] Template items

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
- **CC-072.1, install route (minor, 2026-12-10).** The installed Unity Hub is the Microsoft Store build (4.0.2), which has no headless mode: `-- --headless install` answers that it isn't supported and points to Unity's standalone CLI. The editor was installed with that CLI instead (`%LOCALAPPDATA%\Unity\bin\unity.exe`), same modules as D2, the OpenJDK id carrying its version:
  `unity install 6000.7.0f1 -m android android-sdk-ndk-tools "android-open-jdk-17.0.21.1+2" --cm --accept-eula --no-elevate`
  - Ronan approved accepting the Android SDK, NDK and OpenJDK licences (`--accept-eula`).
  - Ronan gave his account Modify rights on `C:\Program Files\Unity\Hub\Editor` (one `icacls` command, run by him as admin), so the CLI can write there with `--no-elevate`. The editor and the zip modules (SDK, NDK, OpenJDK) then install with no admin step.
  - **The editor installer and the Android Build Support installer still ask for Windows admin approval** whatever the folder rights. Ronan approved the editor's prompt.
  - **Android Build Support failed from the CLI** because the CLI installs the SDK first. The Android installer clears `AndroidPlayer` before installing, and it can't delete `SDK\cmdline-tools\21.0\lib\external\com\google\guava\listenablefuture\9999.0-empty-to-avoid-conflict-with-guava\listenablefuture-9999.0-empty-to-avoid-conflict-with-guava.jar`. Under the Hub path that file's path is 261 characters, one over the Windows limit, and the installer isn't long-path aware even with `LongPathsEnabled` on. The failed run also removed the NDK, OpenJDK and most of the SDK.
  - **What worked:** the agent deleted the leftover `SDK` folder with a `\\?\` long-path delete. Ronan added Android Build Support from the Hub window. The agent then reinstalled the SDK, NDK and OpenJDK with `unity install-modules --editor-version 6000.7.0f1 -m android-sdk-ndk-tools "android-open-jdk-17.0.21.1+2" --cm --force --no-elevate`.
  - **For the next upgrade:** install Android Build Support first (Hub, or the CLI with only `-m android`), then the SDK, NDK and OpenJDK modules.
  - **Installed and checked:** `AndroidPlayer` holds the build program, SDK build-tools 36.0.0, platforms 34, 36 and 37, NDK 27.2.12479018 (r27c), and OpenJDK 17.0.21.1.

## Upgrade record (CC-072.1)
**Editor:** 6000.6.9f1 → **6000.7.0f1** (newest 6.7 LTS offered on 2026-12-10, D1).

**Packages** (resolved versions from `packages-lock.json`; engine modules left out):

| Package | Source | Before (6000.6.9f1) | After (6000.7.0f1) |
|---|---|---|---|
| com.fmod.fmod-for-unity.v204 | embedded | 2.04 | 2.04 (unchanged) |
| com.unity.burst | builtin | 2.0.0 | 2.0.0 |
| com.unity.collections | builtin | 6.6.0 | 6.7.0 |
| com.unity.entities | builtin | 6.6.0 | 6.7.0 |
| com.unity.ext.nunit | builtin | 2.1.0 | 2.1.1 |
| com.unity.graph-authoring | builtin | 1.0.0 | 1.0.0 |
| com.unity.ide.rider | registry | 3.1.0 | 3.1.0 |
| com.unity.inputsystem | registry | 1.20.1 | **6.7.0, builtin** (core package) |
| com.unity.nuget.mono-cecil | registry | 1.11.6 | 1.11.6 |
| com.unity.nuget.newtonsoft-json | registry | 3.2.2 | 3.2.2 |
| com.unity.profiling.core | registry | 1.0.3 | 1.0.3 |
| com.unity.purchasing | registry | 5.5.1 | 5.5.1 (unchanged) |
| com.unity.render-pipelines.core | builtin | 17.6.0 | 17.7.0 |
| com.unity.render-pipelines.universal | builtin | 17.6.0 | 17.7.0 |
| com.unity.render-pipelines.universal-config | builtin | 17.6.0 | 17.7.0 |
| com.unity.scriptablebuildpipeline | registry | 3.0.3 | 4.0.3 (dependency) |
| com.unity.searcher | registry | 4.9.5 | 4.9.5 |
| com.unity.services.core | registry | 1.19.0 | 1.19.1 |
| com.unity.services.deployment | registry | 1.7.2 | 1.8.0 |
| com.unity.services.deployment.api | registry | 1.1.3 | 1.1.3 |
| com.unity.shadergraph | builtin | 17.6.0 | 17.7.0 |
| com.unity.test-framework | builtin | 1.8.0 | 1.9.0 |
| com.unity.test-framework.performance | builtin | 6.6.0 | 6.7.0 |
| com.unity.ugui | builtin | 2.6.0 | 2.7.0 |
| com.unity.ui.test-framework | builtin | 6.6.0 | 6.7.0 |

**Manifest:** Entities 6.7.0, Input System 6.7.0, URP 17.7.0, Test Framework 1.9.0 and UI Test Framework 6.7.0 follow the editor (D3). Rider 3.1.0 and Unity IAP 5.5.1 are unchanged. No package is in preview.
- **Input System** keeps its `manifest.json` line, now `6.7.0`. The lock file lists it as `builtin`, shipped with the editor, and no longer from the registry.
- **The upgrader added three engine modules:** `localizationruntime`, `smartstrings` and `spritemask`. This is 6.7 splitting existing engine features into modules, not new features chosen for the game (D3). They're kept, because removing them could take out features the project already uses.

**Re-serialisation review** (first 6.7 open, 2026-12-11: 0 `error CS`, package resolution with no errors). Every change is a version or format bump:
- `ProjectVersion.txt`: 6000.7.0f1 (ea2b73bb28cf).
- `ProjectSettings.asset`:
  - `serializedVersion` 30 → 32, with new default-valued fields (Android window insets, vector-drawable icon slots, Android TV banner sizes, Switch storage, `windowsCopyVCRuntime`, `m_UseLegacyStaticBatchingDefault`).
  - Removed obsolete fields: `AndroidEnableTango`, `iOSAutomaticallyDetectAndAddCapabilities`.
  - `webProgressiveAssetLoading` moved.
  - The iOS and tvOS minimum OS went 15.0 → 16.0, the new editor minimum. The game ships on Android only.
  - **D7:** the new `AndroidCompileSdkVersion: 0` is "highest installed", matching `AndroidTargetSdkVersion: 0`. Min SDK (26) and the version code (9) are unchanged.
- `GraphicsSettings.asset`: new built-in skinning and blend-shape compute shader references, plus `fastBuildMode` and `m_DefaultMeshBufferTarget` at their defaults.
- `URPProjectSettings.asset`: material version 10 → 11.
- `UniversalRenderPipelineGlobalSettings.asset`: asset version 11 → 14. The render-pipeline resource lists were re-created with 17.7's resource types, and the 2D shadow shaders were merged into one `m_ShadowShader`.
- `DefaultVolumeProfile.asset`:
  - URP added a `ScreenSpaceAmbientOcclusionVolumeOverride` with no overridden parameters, so it has no effect. The 2D renderer doesn't run SSAO anyway.
  - A misspelt field was renamed: `chromaticAbberationIntensity` → `chromaticAberrationIntensity`, same value.
- `ProjectAuditorSettings.asset`: the new script reference format. The seven stored default thresholds were dropped, because 6.7 stores only overrides; none had been customised.
- **New `ProjectSettings/PackageManager.policy`:** 120 bytes, encoded. It's Package Manager's project security policy, new in 6.7 and shown in Project Settings → Package Manager → Security, with the Default policy. It's committed with the rest of the project settings, so every checkout, CI included, uses the same policy.

**Compile errors for CC-072.2:** none on the first open. The warnings are in the CC-072.2 results. (The CC-072.1 report said there were 0 warnings in `Assets/Scripts/`. That was wrong: it counted only `CS` codes and missed Unity's analyser warnings.)

## CC-072.2 results (2026-12-11)
**Compile:** 0 errors on 6000.7.0f1.

**Warnings in game and test code.** A warning is logged twice per compile, and the counts below are per location. The 6.6 numbers come from the last playthrough log on `develop` (2026-12-08).

| Warning | 6.6 | 6.7, first open | 6.7 after the fix |
|---|---|---|---|
| UAC0009 (`DEVELOPMENT_BUILD` is deprecated) | 6 in 5 files (`SaveGameSystem`, `DevLaunchSettings`, `DevStateProbe`, `LookDevBoard`, `GameRenderer` ×2) | the same 6 | the same 6 |
| UAL0010 / UAL0013 (statics need a lifecycle attribute, new in 6.7) | — | 17 types: 11 in `Assets/Scripts/`, 6 in `Assets/Tests/` | **0** |

- **The fix** ([ADR-011](../decisions/ADR-011-explicit-statics-lifecycle.md), Ronan, 2026-12-11): `[NoAutoStaticsCleanup]` plus `using Unity.Scripting.LifecycleManagement;` on `GameManager`, `SafeOneShot`, `DevLaunchSettings`, `DevAudioRecorderSystem` (in `DevStateProbe.cs`), `LookDevBoard`, `GameRenderer`, `Haptics`, `LayoutObserver`, `PresentationRegistry`, `TiltSensor`, `SaveGameManager`, `TileMeshBuilderTests`, `SpawnTuningReport`, `AudioEventRecorderSystem`, `GameDriver`, `PanelClock` and `TestPlayerBuildModifier`. No behaviour change: the attribute only states that each type manages its own statics, as it already does.
- **UAC0009 is older than this upgrade,** so it stays out of scope.
- **FMOD:** UAC0009 ×4 as on 6.6, plus 6.7's UAL0010/UAL0013 on about 40 of its files. Recorded, not fixed (ADR-003).

**API changes in game code:** none. Entities 6.7.0, the Input System as a core package and URP 17.7.0 compiled with no source changes. The only code change is the attribute above.

**Generated asset changes from the first PlayMode run.** URP re-saved two assets in its 17.7 format:
- `UniversalRP.asset`: asset version 13 → 15. New upscaler fields at their defaults. The nine SSAO prefilter flags were merged into one `m_PrefilterSSAOKeywords`; SSAO isn't used by the 2D renderer. Plus new exposure, volumetric-fog and light-falloff prefilter fields.
- `UniversalRenderPipelineGlobalSettings.asset`: the 2D shadow geometry generators (legacy and soft) were filled in.

They're committed with the other generated changes.

**Tests on 6000.7.0f1:**

| Suite | Result |
|---|---|
| EditMode | 948 tests: 945 passed, 1 failed, 2 skipped |
| PlayMode | 151 of 151 passed |

- **The EditMode failure** is `FMODEventPathTests.EveryEventPathIsInTheBanksOnEveryPlatform`: `event:/SFX/InvalidMove` is missing on Desktop and Mobile. That's expected until CC-066 lands. The test running at all shows FMOD 2.04 compiles and reads its banks on 6.7.
- **The 2 skips are by design:** the recorded-games file writer and the spawn-tuning run.
- **Recorded-game hashes are unchanged:** every `RecordedGamesTests` case passed.
- **The test set matches `develop`.** An older local 6.6 result had 21 more tests, CC-071's `ReleaseSigningTests`, which exist only on that branch.
- **Both suites were run again after the attribute change,** with the same results.
- **Playthroughs** (`run-playthrough.ps1 -All -UnityExe <6.7>`, report `TestResults/playthrough/20261211-111022/`): 83 cases, 67 passed, 0 failed, 16 not automated. 68 tests ran in 2 min 38 s.

## CC-072.3 tools and docs (2026-12-11)
**Helper.** `tools/unity-editor.ps1` defines four functions and has no side effects when dot-sourced:
- `Get-UnityEditorVersion` reads `m_EditorVersion` from `Cathartic Colours/ProjectSettings/ProjectVersion.txt`. It throws a message naming the file if the file is missing or has no version line.
- `Get-UnityEditorPath` gives `<editors folder>\<version>\Editor\Unity.exe`. The editors folder comes from `Get-UnityEditorsDir`: the `UNITY_EDITORS_DIR` environment variable, or the Unity Hub default `C:\Program Files\Unity\Hub\Editor`. Ronan asked for the variable after the quiz (2026-12-11), so a machine with editors elsewhere needs no `-UnityExe` on every run. On his machine it's set for his user to the Hub default. It doesn't check that the file exists, because each script already does and prints its own error.
- `Get-UnityAndroidSdkDir` and `Get-UnityAdbPath` give the editor's bundled Android SDK folder and its `adb.exe`.

**Scripts.** `build-android`, `run-playthrough`, `run-spawn-tuning`, `device` and `device-tests` no longer give `-UnityExe` a default. Right after their strict-mode lines they dot-source the helper and fill in `-UnityExe` when it wasn't passed, so a passed path still wins. `device-cases/_common.ps1` takes `adb` from the helper. Where a script names the editor to install, it now names the version from `ProjectVersion.txt`. A Sonnet worker wrote the helper and the script changes, as planned. The primary reviewed them and ran the checks.

**Checks:**
- `build-android.ps1 -PrintVersionCode` printed code 11206 and exit 0.
- `-UnityExe C:\nope\Unity.exe` on `build-android`, `run-playthrough` and `run-spawn-tuning` printed "Install Unity 6000.7.0f1 (the version in ProjectSettings/ProjectVersion.txt)…" and exited non-zero, as before.
- `device.ps1 new-run` worked. `device.ps1 state` reached the phone through the 6.7 `adb`; the probe didn't answer because the game wasn't running.
- `_common.ps1` resolved the 6.7 `adb`, and `adb devices` listed the phone.
- Every changed script parses in Windows PowerShell 5.1.

**Docs.** The project `CLAUDE.md` §1 and §4, `build-android`, `test-automation`, `merge-rules` and the test plan's TP-AUDIO-06, TOOL and DROID setup now name the project's version, or the helper, instead of 6000.6.9f1. The history pages (CC-006, CC-033, CC-043, CC-046, CC-047, ADR-003, ADR-006) keep their 6.6 wording.

**Windows Defender.** The CC-043 build-speed exclusion is for the 6.6 editor's `AndroidPlayer` folder. The 6.7 folder has none until Ronan adds it. This is optional: without it, builds take about 25 s longer.

## Device check (CC-072.3, 2026-12-11, Pixel 7)
| Check | Result |
|---|---|
| Development build | `CatharticColours-0.0.1-11208-dev.apk`, 22:42 (a full C++ build on the new editor) |
| Install over the 6.6 app | version code 11003 → 11208. All three save files match the backup by md5, and the menu shows Resume Game. Backup: `TestResults/device-runs/20261211-130136-cc072-install/save-backup/` |
| Launch | cold start, the state probe answers in 4.8 s, main menu shown |
| Tilt | `tilt enabled True; sensor attitude`. The `CC-TILT source=attitude` log line appears every 2 s, so the sensors come through the core Input System |
| Device playthrough | `run-playthrough.ps1 -Device -Case TP-STD-04`: passed (report `TestResults/playthrough/20261211-134953/`) |
| Release bundle | `CatharticColours-0.0.1-11209-release.aab`, 16:46. `check-probe.ps1 -Expect Absent`: OK. The dev APK with `-Expect Present`: OK |

**Generated settings.** The first Android build on 6.7 filled in URP 17.7's runtime settings list, the new Screen Space Reflections block in the default volume profile (with overrides marked active, values unchanged), shader-stripping flags for ambient occlusion, exposure and volumetric fog, and the default multiplayer and dedicated-server settings. These were committed in one commit, so later builds leave the tree clean. The 2D renderer uses none of these effects.

**Build order.** The first device playthrough built its test app as an App Bundle and refused to install it. A Release build had just run, and its profile leaves "Build App Bundle" on, as the CC-043 page warns. This was fixed for this run by building the Development profile again first. Logged as [CC-079](https://github.com/rtumelty/Cathartic-Colours/issues/182), because the test build should always make an APK. It isn't caused by 6.7. That rebuild also left the profile-switch changes in `ProjectSettings.asset` (engine-code stripping), which were reverted, as [CC-065](https://github.com/rtumelty/Cathartic-Colours/issues/141) describes.

## Feature test plan
The shortest path to check the upgrade, in order:
1. **TP-TOOL-01:** open the project from Unity Hub with 6000.7.0f1. There's no upgrade prompt and no Console errors.
2. **TP-TOOL-14:** `tools\build-android.ps1 -PrintVersionCode` runs, and `-UnityExe C:\nope\Unity.exe` names 6000.7.0f1 as the editor to install.
3. **TP-TOOL-02:** the EditMode and PlayMode command-line runs. EditMode has only the known `event:/SFX/InvalidMove` failure until CC-066.
4. **TP-TOOL-11:** install the development build over the 6.6 build; the save is kept.
5. **TP-HUD-10** onwards (camera tilt, CC-059), on the phone: tilt follows the phone as before (MANUAL step 1).
6. **TP-TOOL-12:** the release bundle has no state probe.

## Status log
- 2026-12-10: Requested by Ronan; issue #172 created; plan drafted
- 2026-12-10: Ronan's answers: the newest 6.7 LTS patch, a shared editor-path helper, and run now while CC-071 is paused
- 2026-12-10: Approved by Ronan; sub-issues #173 to #175
- 2026-12-11: CC-072.1 approved by Ronan; CC-072.2: static-lifecycle warnings fixed per ADR-011, all suites green on 6.7 apart from the known InvalidMove failure
- 2026-12-11: CC-072.1 done: 6000.7.0f1 installed, project upgraded, 0 compile errors, diff reviewed
- 2026-12-11: CC-072.2 approved by Ronan; CC-072.3: editor-path helper in the tools, CLAUDE.md and wiki updated
- 2026-12-11: CC-072.3 device check: installs over 6.6 keeping the save, tilt and TP-STD-04 pass on the phone, release bundle has no probe; CC-079 logged
- 2026-12-11: Quiz answered; UNITY_EDITORS_DIR override added to the editor-path helper and set on Ronan's machine
