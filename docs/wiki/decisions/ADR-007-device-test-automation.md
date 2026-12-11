# ADR-007 — Running the playthrough tests on an Android phone

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-11-27 |
| Roadmap id | [CC-047](https://github.com/rtumelty/Cathartic-Colours/issues/102) |
| Supersedes | — |

> **Note (2026-12-08, [CC-070](../features/CC-070-package-id.md)):** the app ids changed from `com.catharticcolours.game` to `com.eggspree.colors` (Egg Spree Games, Ronan's Google Play account). This page uses the new ids; the decision is unchanged.

## Context
CC-046 ([ADR-006](ADR-006-official-test-tools.md)) runs the test-plan cases as PlayMode tests in a batchmode editor. Ronan's main use case is the phone: real GPU, file system, FMOD and touch. CC-047 runs the same tests on a Galaxy S23 over USB and adds an adb driver for agents.

Constraints:
- **Official tools first.** Custom code only fills a named gap (as in ADR-006).
- **Never touch the installed game or its save.** The game (`com.eggspree.colors`) is Ronan's own build with his save.
- **Never hang.** Agents run these unattended, and Ronan follows over Remote Control.
- **USB only.** The phone is on USB; the network between the PC and the phone isn't something a run should depend on.

The spike in CC-047.1 ran the smoke tests, the CC-046 tool spike tests and four cases (TP-MENU-01, TP-STD-04, TP-STD-08, TP-SAVE-01) with `-runTests -testPlatform Android` on the S23 (Android 16).

| # | Question | Answer |
|---|---|---|
| 1 | Does the UI Test Framework's panel simulator drive the menus in a player? | **Yes.** `RuntimeUITestFixture` and `PanelSimulator` compile into a player (their editor parts are `#if UNITY_EDITOR`), and the menu spike test and TP-MENU-01 pass. Layout uses the phone's real screen (1080x2340). |
| 2 | Do Input System test devices make moves? | **Yes.** The keyboard and touchscreen spike tests and TP-STD-08 (swipes) pass. `InputTestFixture` needs a development build, which test players always are. |
| 3 | Do screenshots work? | **Yes.** `GameDriver.Screenshot` reads the screen at the end of the frame (the editor's composite isn't used). The PNGs are full-resolution device frames. |
| 4 | How long does a test build take? | Clean (IL2CPP, first build): about **14 min** plus 17 s of tests. Unchanged code: about **1 min** (56 s build). See "Timings" for the build-only route. |
| 5 | Is the installed game untouched? | **Yes.** The test app installs as its own package. After the runs the game's version code (8106), install time and `savegame.json` (md5) were unchanged. |

## Gaps found
1. **Results come back only over the network.** The Test Framework's player sends results to the editor over its player connection. Android players find the editor by broadcasting on the local network (UDP multicast), not over USB. The first run connected over Wi-Fi (`192.168.86.60`). The second didn't: the tests passed on the phone, but the app waited forever with "Sending test results to the editor".
2. **A lost connection hangs batch mode.** After `-playerHeartbeatTimeout` the Test Framework logs "Test execution timed out" and marks the run failed, but the batchmode editor doesn't exit. That run hung for about 3 hours.
3. **The test build's app id.** The Test Framework installs test players as `com.UnityTestRunner.UnityTestRunner`, shared by every Unity project on the phone, and named after the project.
4. **Settings churn.** A test build leaves `ProjectSettings.asset` (`managedCodeVariant` written out explicitly) and `UniversalRenderPipelineGlobalSettings.asset` (a serialisation id) changed, with no behaviour change.

## Options

### Option A — Unity's player connection as-is (`-runTests -testPlatform Android`)
- **Pros:** no custom code; results arrive in the editor's `-testResults` file.
- **Cons:** gaps 1 and 2: a run depends on the LAN and can hang batch mode for hours. Unattended runs can't use it.

### Option B — Unity's documented build-only route, with adb for install, launch and results (chosen)
- **Description:**
  - The Test Framework still builds the player: same command, same filters, same test assemblies, same development build. A `TestPlayerBuildModifier` (the Test Framework's documented extension point) turns off its install, launch and editor connection, writes the APK to a known path, and a `PostBuildCleanup` exits the editor. This is the pattern in the Test Framework's own `TestPlayerBuildModifier` documentation.
  - A `TestRunCallback` in the player (the Test Framework's documented runtime callback) writes the NUnit results to a file in the app's own folder, then quits.
  - `tools/device-tests.ps1` installs, launches and waits over adb, with time limits, and pulls the results and screenshots.
- **Pros:** USB only; can't hang (every wait has a limit); the tests and the build are unchanged from the official route.
- **Cons:** about 300 lines of script and 150 of C#; the editor's `-testResults` isn't used.

### Option C — Third-party device automation (AltTester, Appium)
- **Cons:** an SDK and server in the build, a licence, and not official. Not needed, since B works.

## Decision
**Option B.** The official route builds and runs the tests correctly on the phone. Only the way results come back and the way the run ends are replaced, both through the Test Framework's documented hooks.

### Gaps and what fills them
| Gap | Filled by | Where |
|---|---|---|
| 1, 2: results over the network; hang | `TestPlayerBuildModifier` (build only, when `CC_TEST_PLAYER_APK` is set; no `AutoRunPlayer`, `ConnectToHost` or `WaitForPlayerConnection`) and its `PostBuildCleanup` (exits the editor once the Test Framework has restored the project's app id, 0 if the APK exists). `DeviceTestResults` (`TestRunCallback`) writes `results.xml` and a `done` marker to `<persistentDataPath>/cc-test-results/`, logs one `CC-TEST` line per test to logcat, then quits. `tools/device-tests.ps1` waits with limits: build (40 min), run (20 min), and stops at once if the app's process disappears. | `Assets/Tests/TestPlayer/` (editor only), `Assets/Tests/Support/DeviceTestResults.cs` (player) |
| 3: shared test app id | The same modifier sets the id `com.eggspree.colors.tests` and name "Cathartic Colours Tests". The Test Framework restores the project's id and product name after the build, so they never reach `ProjectSettings.asset`. The script refuses to install an APK whose package (read with `aapt`) is anything else. | Editor only; script |
| 4: settings churn | The script reads every `ProjectSettings/*.asset`, build profile and URP asset before the build and writes back any that changed, byte for byte (CC-065; before that it restored three files from git, and only if they were clean). (The Android build saves `ProjectSettings.asset` while the test values are set, so restoring them in memory before exit is not enough.) | Script |
| Screenshots in a player | `GameDriver`'s default report folder in a player is `<persistentDataPath>/cc-test-results/screenshots`, pulled with the results. | Player |

### Probe requests (for CC-047.3)
The development-build state probe ([CC-047 plan](../features/CC-047-device-playthroughs.md), D4) takes requests as a **request file**, not an `am broadcast`. A broadcast needs a Java `BroadcastReceiver` in the game's APK, which is more game code. The app's external files folder (`/storage/emulated/0/Android/data/<package>/files/`) is group-writable by adb's shell user on this phone, so `adb push`/`adb shell` writes the request and `adb pull` reads the answer, without `run-as`.

**Amended by CC-069 (2026-12-11).** On Android 17 (Pixel 7) the app stopped seeing request files the shell user wrote in its external folder, so the probe never answered. The probe still uses files, but in the app's **internal** files folder (`/data/user/0/<package>/files/cc-probe`, `Context.getFilesDir()`), reached with `adb shell run-as <package>`. Development builds are debuggable, so `run-as` works for them and refuses a release build. The answer is copied out through `/data/local/tmp` for `adb pull`. A broadcast receiver or a socket would also have worked, but each needs more code in the game (Java, or a listener and the network permission); moving the folder needed neither. The editor still uses `Application.persistentDataPath`.

## Consequences
- **Commands:**
  - `tools/device-tests.ps1 (-Category <NUnit categories> | -Filter <regex>)` runs tests on the phone. CC-047.2 wires it into `tools/run-playthrough.ps1 -Device`.
  - Exit codes: 0 passed, 1 failed, 2 setup or build, 3 phone not ready, 4 app crashed or timed out.
- **The test selection is built into the app.** Each new selection is a new build (about 1 min when the code hasn't changed).
- **Test apps are development builds** (the Test Framework always makes them so). `InputTestFixture` needs that.
- **On the phone:** the test app stays installed between runs (it is updated in place); the game is never touched. The device's logcat buffer isn't cleared; the script reads from the launch time.
- **Device time:** each test app start spends a few seconds on IL2CPP resource extraction after an update.
- **Documented in:** [test-automation](../systems/test-automation.md).

## Timings (S23, CC-047.1)
| Run | Build | On the phone |
|---|---|---|
| Official route, clean build, 11 tests | 14 min 20 s | 17 s of tests |
| Official route, unchanged code, 1 test | 56 s | (hung: gap 1) |
| Build-only route, 1 test (APK reused) | — | 19 s from launch to results |
| Build-only route, 11 tests | 1 min 08 s (incl. editor start) | 20 s from launch to results |

## Status
Accepted, 2026-11-27 (CC-047.1).
