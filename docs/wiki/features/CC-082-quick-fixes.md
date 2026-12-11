# CC-082 — Quick-fix batch 4: phone build and test fixes

| Field | Value |
|---|---|
| Issue | [#189](https://github.com/rtumelty/Cathartic-Colours/issues/189) (status and fields live on the [board](https://github.com/users/rtumelty/projects/1)); release v0.0.2 |
| Branch | `feature/CC-082-quick-fixes` (from `develop`, created by the coordination session) |
| PR | [#190](https://github.com/rtumelty/Cathartic-Colours/pull/190) |
| Sub-issues | CC-069 [#161](https://github.com/rtumelty/Cathartic-Colours/issues/161), CC-079 [#182](https://github.com/rtumelty/Cathartic-Colours/issues/182), CC-065 [#141](https://github.com/rtumelty/Cathartic-Colours/issues/141), CC-081 [#187](https://github.com/rtumelty/Cathartic-Colours/issues/187) |
| Precedent | [CC-063](CC-063-quick-fixes.md): one branch, one commit per issue, one PR |
| Related | [test-automation](../systems/test-automation.md), [build-android](../systems/build-android.md), [audio-fmod](../systems/audio-fmod.md), [ADR-007](../decisions/ADR-007-device-test-automation.md) |

## Goal
Fix the four open phone build and test items on one branch, one commit each, with one pull request:
- **CC-069:** the device state probe gets no requests on Android 17.
- **CC-079:** the on-phone test build makes an App Bundle after a release build.
- **CC-065:** the device test build leaves project settings changed.
- **CC-081:** audio plays through the speakers when PlayMode tests run headless; mute it.

## Way of working (Ronan, 2026-12-11)
The feature session runs the whole batch **without stopping** for plan or deliverable approval, and without MANUAL steps. It writes its plan here (approach per issue, tests, risk and worker), then implements, tests and commits each fix in turn. Ronan reviews only the final pull request. Anything that would normally need his judgement or a manual step is listed in the PR for him to check, not waited on. Stop rules still apply: if something would change scope or architecture beyond these four issues, or break a safety rule, stop and ask.

## Plan
Written by the feature session, 2026-12-11. One commit per issue, in this order. Every fix is tooling or test code; none touches the game rules, so the recorded-game hashes can't change.

| # | Issue | Risk | Worker |
|---|---|---|---|
| 1 | CC-069 probe on Android 17 | Medium (device transport, ADR-007) | Primary model |
| 2 | CC-079 test build makes an App Bundle | Low | Primary model |
| 3 | CC-065 test build leaves settings changed | Low | Primary model |
| 4 | CC-081 mute headless audio | Medium (FMOD, test timing) | Primary model |

All four are small and tightly linked to what the session just read, so no sub-agents: briefing one would cost more than the change.

### 1. CC-069: the probe moves to the app's internal storage, reached with `run-as`
**Cause.** The probe folder was in the app's *external* files folder (`/storage/emulated/0/Android/data/<package>/files/cc-probe`). There, adb's shell user writes through Android's shared-storage layer while the app reads its own folder through a different path, and on Android 17 the app doesn't see a file the shell wrote (most likely a cached "file not there" answer for the path the probe checks four times a second). `run-as` can't reach that folder either.

**Fix.** In Android players the probe folder becomes `<internal files dir>/cc-probe` (`Context.getFilesDir()`, `/data/user/0/<package>/files`). Development builds are debuggable, so `adb shell run-as <package>` runs as the app's own user there: the request and the answer are plain files the app owns, with no shared-storage layer between. `tools/device.ps1` writes the request with `run-as … tee` and copies the answer out through `/data/local/tmp` for `adb pull`. The editor keeps `Application.persistentDataPath`. This keeps ADR-007's choice of files (no Java receiver, no socket, no new permission) and only changes where they live; ADR-007 gets an amendment. A release build still has none of the probe (`#if DEVELOPMENT_BUILD`), and `run-as` refuses a non-debuggable app.

**Tests.** EditMode: the folder resolves to `persistentDataPath` in the editor; the existing `AnswerRequest` tests keep passing. Device: `device.ps1 launch` and `state` answer on the Pixel 7 (Android 17); `-Area DROID` cases that use the probe run.

### 2. CC-079: the test build always makes an APK
**Fix.** `TestPlayerBuildModifier.ModifyOptions` remembers `EditorUserBuildSettings.buildAppBundle`, sets it off for the test player, and `Cleanup` puts it back. `device-tests.ps1` also checks what it got: if the file is an App Bundle (it holds `BundleConfig.pb`), it says so and how to recover, instead of the misleading "package isn't …tests".

**Tests.** EditMode: the modifier turns the bundle setting off for an Android build and restores it in cleanup, and leaves non-Android builds alone. Device: a test-app build straight after a release-profile build gives an APK that installs.

### 3. CC-065: the test build leaves no settings changed
**Cause.** The Test Framework changes `stripEngineCode` and the managed code variant (`managedCodeVariant: Android: 3`, "Checked") for a test player and restores them in later clean-up steps. The modifier's build-only exit (`EditorApplication.Exit`) only waited for the app id to come back, so the editor could save ProjectSettings before the other values were restored. `device-tests.ps1` restored watched files from git only if they were clean before the build, and didn't watch `UniversalRP.asset`.

**Fix.** `device-tests.ps1` snapshots every watched file before the build (ProjectSettings `*.asset`, the URP assets, the build profiles) and puts back the snapshot byte for byte afterwards, whatever its git state, so a file Ronan or an agent had changed keeps those changes and nothing the build wrote survives. The modifier's exit also waits until the managed code variant is no longer "Checked" (or 60 s).

**Tests.** EditMode: the snapshot list covers the files named in CC-065. Device: `git status` is clean after a `run-playthrough.ps1 -Device` run.

### 4. CC-081: mute FMOD in headless and on-phone test runs
**Decision.** Mute when PlayMode tests run unattended: headless editor runs (`Application.isBatchMode`, which covers the command-line PlayMode suite and `run-playthrough.ps1`) and the on-phone test app (a player running the test assemblies). Interactive play in the editor, PlayMode tests started from the editor's Test Runner window, and the game itself on the phone (including the development build that the `DROID` device cases drive) are unchanged.

**How.** A `[RuntimeInitializeOnLoadMethod]` hook in `CatharticColours.TestSupport` (an assembly only in the editor and test players) calls a Core helper that mutes FMOD's master channel group (`RuntimeManager.CoreSystem`). Events are still created and played, so `SafeOneShot`, the "Could not play" warning, the CC-068 event-path test and the probe's recent-event list are unaffected. Audio never feeds the simulation, so recorded-game hashes and timing don't change.

**Tests.** EditMode: the pure decision (editor + batch → mute; editor interactive → no; player → mute only in the test app, which is where the hook exists). PlayMode: in a batch run the master channel group reports muted, and a real event played while muted still creates an event instance.

### Finish
Full EditMode and PlayMode suites, the feature test plan folded into `test-plan.md`, systems pages (test-automation, build-android, audio-fmod), ADR-007 amendment, index and log, one PR, development APK installed on the phone if connected, quiz.

## Divergences
Implementation specifics only; no change of scope, order or routing.
- **CC-069:** the planned EditMode test of the folder choice became three tests of `DevStateProbe.ResolveBaseFolder` (Android player, editor and other players, fallback). The JNI call has no `#if`: `ReleaseBuildProbeTests` requires a single development guard in the probe file, and the call only runs in an Android player anyway.
- **CC-079:** `EditorUserBuildSettings.buildAppBundle` writes through to the active build profile asset (the first test run re-serialised `Android™ Development.asset`). So the modifier only writes the setting when it is on, and the EditMode tests use a fake setting instead of the real one.
- **CC-065:** the planned EditMode test of the watched-file list became a check of the script's snapshot and restore on a copy of the settings files (33 files; a changed `ProjectSettings.asset` and a line-ending change to `UniversalRP.asset` both put back). PowerShell scripts have no test assembly.
- **Seen in passing:** the editor PlayMode suite leaves `ProjectSettings.asset` and `EditorBuildSettings.asset` with line-ending-only changes (git shows no content change). Not part of CC-065, which is the on-phone build; reverted after each run.

## Feature test plan
Shortest path, in one sitting with the phone connected (cases folded into [test-plan](../test-plan.md), area TOOL):
1. **TP-TOOL-18** (CC-081): run the command-line PlayMode suite with the speakers on: silent, all green. Press Play in the editor: sound as before.
2. **TP-TOOL-15** (CC-069): install the development APK, `tools\device.ps1 new-run`, `launch`, `state`: the probe answers on Android 17.
3. **TP-TOOL-16** (CC-079): `tools\build-android.ps1 -Profile Release`, then `tools\run-playthrough.ps1 -Device -Case TP-STD-04`: the test app installs and the case runs.
4. **TP-TOOL-17** (CC-065): `git status` after step 3 is clean.
