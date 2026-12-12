# Test automation

## Purpose
Describes the `GameDriver`, which plays the real game from the main menu through gameplay for PlayMode tests and for agents: what it is, why it exists, how to write a test with it, every call it offers, the board notation, and what it cannot do. The choice of tools is in [ADR-006](../decisions/ADR-006-official-test-tools.md); the plan is the [CC-046 feature page](../features/CC-046-automated-playthroughs.md). The assemblies and how to run the tests are in [assemblies](assemblies.md).

All paths are relative to the Unity project folder (`Cathartic Colours/`).

## Key files
| File | Role |
|---|---|
| `Assets/Tests/Support/GameDriver.cs` | The driver: menus, known boards, moves, readouts, screenshots, audio events, waiting |
| `Assets/Tests/Support/PlaythroughTest.cs` | Base class for tests: creates a driver before each test and ends it after |
| `Assets/Tests/Support/PlayModeTestSupport.cs` | Temp save folder, scene unloading and ECS query helpers |
| `Assets/Tests/Support/BoardNotation.cs` | The board notation: parse, format and compare. Shared with the EditMode `TestBoards` helper |
| `Assets/Tests/Support/AudioEventRecorderSystem.cs` | Test-only ECS system that records audio event paths |
| `Assets/Tests/Support/PanelClock.cs`, `PngWriter.cs` | Gap fillers named in ADR-006 (UI clock, PNG file writer) |
| `Assets/Tests/Support/CatharticColours.TestSupport.asmdef` | The test-support assembly. Referenced by the PlayMode tests and the EditMode `CatharticColours.Simulation.Tests` |
| `Assets/Tests/Support/ExtendedPlay.cs` | Extended play for the regression cases: plays up to N moves and checks the rules after every move |
| `Assets/Tests/PlayMode/DriverSelfTests.cs` | Tests of the driver itself, on boards with known results |
| `Assets/Tests/PlayMode/Cases/<Area>Cases.cs` | The test-plan cases (CC-046.3): one file per area (`MenuCases`, `StandardCases`, `ColorMergeCases`, `AdvancedColorMergeCases`, `HudCases`, `GameOverCases`, `SaveCases`, `AudioCases`), one test per case |
| `Assets/Tests/PlayMode/Cases/CaseChecks.cs` | Checks the case files share: the merge case, the first-move case and the game-over boards |
| `Assets/Tests/PlayMode/SmokeTests.cs`, `ToolSpikeTests.cs` | The first tests built on the driver |
| `Assets/Tests/Support/DeviceTestResults.cs` | In a test player: writes `results.xml` and a `done` marker for `tools/device-tests.ps1`, logs a `CC-TEST` line per test, then quits (CC-047, ADR-007) |
| `Assets/Tests/TestPlayer/TestPlayerBuildModifier.cs` | Editor only: gives the Android test app its own id and, for `tools/device-tests.ps1`, builds it without installing, launching or connecting (ADR-007). Since CC-079 it builds the test app with the Android Development build profile (the Test Framework builds with a profile the modifier names), so the test app is a development APK whatever settings a release build left in the editor. Since CC-083 it hands the build an in-memory copy of that profile which lists the project's shared scenes itself (`WithSharedScenes`): the Test Framework builds with its test scene plus the profile's own scene list, which is empty for a profile that uses the shared list, so the game's scenes were missing from the test app between CC-079 and CC-083 |
| `Assets/Scripts/Gameplay/Dev/DevStateProbe.cs` | Development builds only: the state probe (below) |
| `tools/device-tests.ps1`, `tools/check-probe.ps1` | Run tests on the phone; check an APK for the probe |

## How it works

### What the driver is, and why
The driver does what a tester does, through the same code a player uses:
- **Menus:** the UI Test Framework's simulator sends real pointer events to the scenes' own controls (`start-button`, `gamemode-dropdown`, the sliders).
- **Moves:** Input System test devices (a virtual keyboard, gamepad and touchscreen) feed `GameInputHandler` and `SwipeDetector`.
- **Readouts:** the board, score and move count come from the ECS world. The text labels come from the HUD.

The game has no test hooks. A test sees only what a player could do, plus read-only access to the ECS world. This is why a passing playthrough says something about the real game. See [ADR-006](../decisions/ADR-006-official-test-tools.md) for the options that were rejected.

### Writing a test
Derive from `PlaythroughTest`, use `[UnityTest]` and drive the game through `Driver`:

```csharp
[Category("TP_STD")]
public class StandardCases : PlaythroughTest
{
    [UnityTest, Category("TP_STD_04")]
    public IEnumerator TP_STD_04_SmallPairMergesToMedium()
    {
        yield return Driver.ResumeWith(". . . .|. . . .|. . Rs Rs|. . . .", GameMode.Standard);
        yield return Driver.Move(Direction.Right);
        Driver.AssertBoard(". . . .|. . . .|. . . Rm|. . . .");
        Assert.AreEqual(10, Driver.Score);
    }
}
```

- **Setup and teardown are automatic.** Before each test the driver redirects saves to a temp folder (the real save is never read or written), resets `GameManager` to a first launch and creates the virtual devices. After each test it unloads the scenes and restores everything.
- **Categories:** one per test-plan case, with the id's dashes turned into underscores (`TP-STD-04` becomes `TP_STD_04`), because NUnit rejects `-` in category names. The class carries the area's category (`TP_STD`, `TP_HUD`, and so on), so `-testCategory TP_STD` runs an area.
- **One test per test-plan case, named after it** (`TP_STD_04_SmallPairMergesToMedium`). The test plan's `Automated` row for each case names its test. A case that stays manual has `manual — <reason>` there instead and no test. A case whose expected result the game doesn't meet keeps its assertion and is marked `[Ignore("<issue id>: <reason>")]`, so the run stays green and the bug is visible.
- **Known boards and exact results.** Merge cases start from a board with `ResumeWith` (spawning off) and compare the whole board after the move. Cases that are about spawning start a new game from the menu. Extended play (`ExtendedPlay.Run`) covers "play until it happens" cases by checking the rules after every move instead of waiting for a board.
- **A move that is rejected makes no change.** Check `Driver.MoveCount` to tell an accepted move from a rejected one.
- **Any error logged during a test fails it** (Unity's default).
- Start from a known board with `ResumeWith`, not from a random game. Turn spawning off (the default) when the test needs an exact board.

### The driver API

**Setup** (the base class calls these)
| Call | What it does |
|---|---|
| `GameDriver.Begin(ui, reportFolder)` | Redirects saves, resets `GameManager`, adds the input devices, starts recording audio |
| `End()` | Unloads the scenes, restores input and the save path |
| `ReportFolder`, `SaveFolder` | Where screenshots go, and the temp save folder |
| `Keyboard`, `Gamepad`, `Touchscreen`, `Input` | The virtual devices and the `InputTestFixture`, for steps with no helper |

**Menus and UI**
| Call | What it does |
|---|---|
| `OpenMenu()` | Loads the main menu and attaches to its panel |
| `StartFromMenu(mode, width, height, spawnNextColour)` | Sets the controls and presses Start, then waits for gameplay |
| `Click(name)`, `Click(element)` | A simulated mouse click at the element's centre |
| `SelectDropdown(name, choice)` | Opens a dropdown and clicks the entry with that text |
| `SetSlider(name, value)` | Drags a `SliderInt` handle to the value |
| `SetToggle(name, value)` | Clicks a `Toggle` if it doesn't already have the value |
| `Find<T>(name)`, `Text(name)`, `IsShown(name)`, `Root`, `DescribeTree(...)` | Read the UI: find an element, read its text, check it is displayed, dump the element tree |
| `WaitForGameplay()` | Waits for the gameplay scene and its game state, then attaches to its panel |
| `SceneName`, `Simulate` | The active scene's name, and the UI simulator for steps with no helper |
| `WaitForMenu()` | Waits until a button has loaded the main menu, then attaches to its panel |
| `ReturnToMenu()` | Taps the gameplay scene's footer Main Menu button and waits for the menu |
| `SaveFiles()`, `SavePath(name)` | The file names in the temp save folder (backups, `.tmp`, `savegame.bad.*.json`), and a full path in it, for the save cases |

**Known boards**
| Call | What it does |
|---|---|
| `ResumeWith(board, mode, seed, spawnNextColour, moveCount, score)` | Writes a save for the board, opens the menu, clicks Resume and waits for gameplay. This is the real resume path |
| `WriteSave(board, mode, ...)` | Only writes the save file, for cases that start from the menu themselves |

`ResumeWith` takes the grid size from the board text. `seed` sets the random generator state, so spawns repeat. A board with a `?` throws, because `?` is only for expected boards. A save with a move count of 0 or 1 counts as a first save, which removes older backup files. That is harmless in a temp folder.

**Moves** (each waits until the board has handled the move)
| Call | What it does |
|---|---|
| `Move(direction)` | Arrow key. A move that ends the game also waits for the game-over sequence (the tiles dim and the grid flickers, about 0.9 s, CC-018.6), so the game-over panel is up when it returns |
| `MoveWithoutSettling(direction)` | The same arrow key, returning as soon as the board has handled the move even if it ended the game; for tests that watch the game-over sequence |
| `MoveWasd(direction)` | W, A, S or D |
| `Swipe(direction, distance)` | A touch from the screen centre. The game ignores swipes under 50 pixels, so `distance: 10` makes no move |
| `GamepadDpad(direction)` | A d-pad press |
| `GamepadStick(direction, holdSeconds)` | The left stick pushed fully over, held, then released. A held stick makes one move |

**Readouts**
| Call | What it does |
|---|---|
| `Board()` | The board in notation, top row first |
| `AssertBoard(expected, message)` | Fails with the first differing cell when the board differs. `?` allowed |
| `MoveCount`, `Score`, `Mode`, `GridWidth`, `GridHeight` | Game state from the ECS world |
| `IsGameOver`, `WaitingForInput` | Game state flags |
| `MovesText`, `ScoreText`, `StatusText` | The HUD labels (`move-count`, `score-label`, `status-label`), trimmed |
| `IsGameOverPanelShown` | Whether `game-over-panel` is displayed |

**Screenshots and audio**
| Call | What it does |
|---|---|
| `Screenshot(name, settleSeconds)` | Saves `<name>.png` in the report folder after waiting for the tiles to stop animating (`WaitForVisualsIdle`) and then `settleSeconds`. The path is in `LastScreenshotPath` |
| `WaitForVisualsIdle(timeoutSeconds)` (static) | Since CC-018.4: waits, on real time, until no tile is sliding, popping, appearing or shrinking away (`GameRenderer.VisualsIdle`); throws after the timeout (5 s by default) |
| `AudioEvents()` | The FMOD event paths raised since the last call, from `AudioEventRecorderSystem`, which runs before `AudioSystem`. FMOD still plays them |

**Waiting**
| Call | What it does |
|---|---|
| `WaitUntil(condition, what, timeoutFrames)` | Waits for a condition, or throws naming what it waited for |
| `Frames(count)` | Waits that many frames |

### Board notation
The same notation is used by the manual [test plan](../test-plan.md), the driver and the EditMode `TestBoards` helper (all through `BoardNotation`). Cells are separated by spaces and rows by `|`. **The first row is the top row**, so x grows to the right and y grows upwards.

| Token | Meaning |
|---|---|
| `.` | Empty cell |
| `i` | The white next-colour indicator |
| `Rs` | A colour letter (`R Y B O P G A`: Red, Yellow, Blue, Orange, Purple, Green, Rainbow; before CC-075 `R G B Y M C W` in light names, [ADR-012](../decisions/ADR-012-paint-colour-names.md)) and a size letter (`s m l`) |
| `?` | In an expected board only: a freshly resolved indicator, a Small Red, Yellow or Blue block |

`BoardNotation` also builds and reads boards in tests:

| Call | What it does |
|---|---|
| `Build(width, height, (x, y, token), ...)` | A board with only the listed cells filled, `y = 0` the bottom row |
| `BottomRow(row, height)` | The test plan's one-row example as a board: the row at the bottom, the other rows empty |
| `Count(board, token)`, `TokenAt(board, x, y)` | How many cells hold a token, and the token in one cell |

`ExtendedPlay.Run(driver, mode, maxMoves, report)` plays a new game with a shuffled cycle of directions (a fixed order seed) and, after every move, checks that the move was counted, the indicator resolved in place, one new indicator appeared whenever a cell is empty, the score rose by a multiple of 10, and the game is over exactly when the board is full with no merge possible. The report (`Summary()`) lists the score deltas and the blocks seen, so a test can print which tiers were reached.

Remember that a block moves one cell per move and merges only when the cell ahead is occupied when it is processed ([merge-rules](merge-rules.md)).

### What can't be automated
- Device performance and touch feel: frame rate, input latency, how a swipe feels under a thumb.
- How audio sounds. A test sees which events were raised, not the sound.
- Visual polish beyond screenshots. A screenshot is saved for a person or agent to look at; a test does not judge it.
- Project tracking cases (GitHub board, labels): they are about GitHub, not the game.
- FMOD Studio checks: the project's events and banks are edited and checked in FMOD Studio.
- Inspecting the editor's Hierarchy.

### Editor-only parts and device notes
Everything in `Assets/Tests/Support` and the PlayMode tests uses runtime APIs only, so the same tests can run in an Android player ([CC-047](https://github.com/rtumelty/Cathartic-Colours/issues/102)). The parts that behave differently in the editor are behind `Application.isEditor`:
- **Panel size:** a batchmode editor's screen is 640x480, where the menu's controls overlap. In the editor the driver points each panel at a 1080x1920 render texture for the test. On a device the real screen is used.
- **Screenshots:** a batchmode editor never reaches the end of a frame, so the driver renders the camera and the UI into textures and composites them. On a device it reads the screen at the end of the frame.
- **Camera framing for the screenshot** is also editor-only.

Device test builds must be development builds, because `InputTestFixture` saves and restores input state only there. Swipes start at the real screen's centre.

### The state probe (development builds)
Development builds (the Android Development profile and every test app) contain a read-only probe, `Gameplay.Dev.DevStateProbe` ([ADR-007](../decisions/ADR-007-device-test-automation.md), CC-047.3). Release builds don't: the whole file is inside `#if DEVELOPMENT_BUILD || UNITY_EDITOR`, `ReleaseBuildProbeTests` checks the guard and the release profile, and `tools/check-probe.ps1 -Apk <apk> -Expect Absent` checks a built APK.

- **Where:** in an Android player the probe's folder is `cc-probe` in the app's internal files folder (`/data/user/0/<package>/files/cc-probe`), reached with `adb shell run-as <package>`, which works because development builds are debuggable. Before CC-069 it was the external files folder (`/storage/emulated/0/Android/data/<package>/files/cc-probe`), but on Android 17 the app doesn't see files adb's shell user writes there ([CC-069](https://github.com/rtumelty/Cathartic-Colours/issues/161), [ADR-007](../decisions/ADR-007-device-test-automation.md)). In the editor it is `Application.persistentDataPath/cc-probe`.
- **Ask:** write any text (a request id) to `files/cc-probe/request`: `adb shell "echo <id> | run-as <package> tee files/cc-probe/request"`.
- **Answer:** within about 0.25 s the probe deletes the request and writes `cc-probe/state.json` next to it. Read it with `adb shell "run-as <package> cat files/cc-probe/state.json > /data/local/tmp/cc-probe-state.json"`, then `adb pull` that copy (`device.ps1` does both). It only reads the game.
- **`state.json`:** `requestId`, `utc`, `frame`, `scene`, `screenWidth`, `screenHeight`;
  - `game`: `present` (false on the menu), `mode`, `width`, `height`, `board` (the notation above), `blocks`, `score`, `moves`, `gameOver`, `waitingForInput`. Since CC-035.5 it also has `spawnPolicy` (`Uniform` or `NeedBiased`), `danger` (0 to 100, as the colour policy measures it; under `Uniform`, measured with the default danger settings; -1 with no game) and `spawnWeights` (`primaryA`, `primaryB`, `primaryC` since CC-075.3; `red`, `yellow`, `blue` in CC-075.1 and .2, and `red`, `green`, `blue` before: the weights of the next colour draw, (1, 1, 1) under `Uniform`). The weights are for the current indicator's cell, or the centre cell when there is no indicator; the cell only matters for the `Local` need measure;
  - `ui`: every named UI Toolkit element with `name`, `type`, `document`, `text` (a label's text or a field's value), `visible`, and its rectangle in screen pixels (`x`, `y`, `width`, `height`, top-left origin) with the centre `cx`, `cy` to tap;
  - `audio`: the last 20 FMOD event paths the board raised, each prefixed with its frame number.
  - `view` (CC-049): where the board is drawn. `present` (false without a gameplay renderer), `visuals` (block visuals the renderer holds, to compare with `game.blocks`), `animating` (true while tiles are still moving, since CC-018.4), `gridColor` and `backgroundColor` (RRGGBB), `cellPixels` (one cell's width on screen) and `cells`: for each cell, rows top first, `x`, `y`, the board `token` there and `sx`, `sy`, its centre in screen pixels with a top-left origin, as screenshots and `adb input` use. TP-DROID-15 samples a screenshot at those points. Since CC-018.3 it measures the empty-cell colour on the screen (the median of the cells the game says are empty) instead of using `gridColor`, which still reports the colour profile's grid colour that the neon board no longer draws.
  - `tilt` (CC-059.3): the camera's tilt. `present`, `x`, `y` (degrees; x positive = camera above the board, y positive = camera to the left), `overrideActive`, `enabled` (the style's `tiltEnabled`), `source` (`attitude`, `gravity` or `none`), `hasReading`, `phoneX`, `phoneY` (the phone's angles: top leaning away, right edge lowered), `restX`, `restY` (the angle the view treats as straight on) and `downX`, `downY`, `downZ` (gravity in the device frame).
- **Setting the tilt (CC-059.3):** a request text of `tilt <x> <y>` (degrees, `.` as the decimal point) holds the camera at that tilt, clamped to the style's limit, and `tilt off` gives it back to the phone. The request id echoed in `state.json` is the whole text (`tilt 10 0`). Any other text is a plain request id, as before. The probe applies it when it answers, and the camera follows on the next frame, so ask a second time to read the new tilt (`device.ps1 tilt` does both). It only exists in development builds, like the rest of the probe; it is the test override (`GameRenderer.TiltOverride`), which applies even with `tiltEnabled` off.
- `tools/device.ps1 state` (CC-047.4) does all of this in one call; see [On the phone](#on-the-phone-cc-047).

### Known behaviour worth knowing
- The tests redirect `SaveGameManager.SaveFilePathOverride`, which Core makes visible to the test-support assembly with `InternalsVisibleTo`. No game code was added for tests.
- Only one Unity process can open the project at a time, so run test batches one after another.

## Agent guide
Run the automated test-plan cases with `tools/run-playthrough.ps1`, and read the report it writes.

### Running cases
Run from the repo root, in the agent sandbox (`E:\Projects\Cathartic-Colours`), with the Unity editor closed:

- One case or a few: `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\run-playthrough.ps1 -Case TP-STD-04` (comma-separate several ids).
- One area: `... -Area STD` (codes as in the test plan: MENU, STD, CM, ACM, HUD, OVER, SAVE, AUDIO).
- Everything automated: `... -All`.

A whole run takes about 2 minutes once Unity has started. Unity start-up adds about a minute. Only one Unity process can open the project, so run batches one after another.

The script writes `TestResults\playthrough\<yyyyMMdd-HHmmss>\`. It refuses to run (exit 2) if the editor has the project open.

### Reading the report
`report.md` starts with the date, branch and commit, the selection, Unity's exit code, the totals, the duration, and links to `results.xml`, `unity.log` and `screenshots\`. Then there is one row per case:

| Result | Meaning |
|---|---|
| PASS | The test ran and its assertions held |
| FAIL | An assertion failed or an error was logged. The details show the first line of the message |
| SKIPPED | The test is marked `[Ignore]` for a known bug. The details give the issue |
| NOT RUN | The test was selected but has no result in `results.xml` |
| NOT AUTOMATED | The test plan says `manual`. The details give the reason |
| UNKNOWN CASE | The id is not in the test plan |

Each case row links to its screenshots (`screenshots\TP-STD-04-after.png`). Open the PNG files to look at the board yourself. Failed tests that are not test-plan cases are listed at the end.

Exit codes: 0 nothing failed, 1 a test failed, 2 usage or setup error. For exit 2 from Unity itself (compile errors), search `unity.log` for `error CS`.

### Running a manual case
A manual case has no test. To check one, write a scratch test:

1. Create a new file in `Cathartic Colours\Assets\Tests\PlayMode\Scratch\`, for example `ScratchCase.cs`. Derive from `PlaythroughTest`, and use category `TP_SCRATCH`:

   ```csharp
   using System.Collections;
   using NUnit.Framework;
   using Simulation;
   using TestSupport;
   using UnityEngine.TestTools;

   namespace PlayModeTests
   {
       [Category("TP_SCRATCH")]
       public class ScratchCase : PlaythroughTest
       {
           [UnityTest, Category("TP_SCRATCH")]
           public IEnumerator Scratch()
           {
               yield return Driver.ResumeWith(". . . .|. . . .|. . Rs Rs|. . . .", GameMode.Standard);
               yield return Driver.Move(Direction.Right);
               Driver.AssertBoard(". . . .|. . . .|. . . Rm|. . . .");
               yield return Driver.Screenshot("SCRATCH-after");
           }
       }
   }
   ```

2. Run only that category (the editor closed):

   ```
   . .\tools\unity-editor.ps1; & (Get-UnityEditorPath) -batchmode -projectPath "Cathartic Colours" -runTests -testPlatform PlayMode -testCategory TP_SCRATCH -testResults "TestResults\scratch\results.xml" -logFile "TestResults\scratch\unity.log"
   ```

   To keep the screenshot with the other run files, set `$env:CC_PLAYTHROUGH_REPORT_DIR` to a folder first. Without it the screenshot goes to a temp folder, and the log says where.

3. Read the `result` attribute of the `test-case` in `results.xml`, and the failure message if there is one.
4. Delete the scratch file afterwards. Do not commit it.

### When a case fails
1. Read the message in `report.md`, then look at the case's screenshots.
2. If the game disagrees with the test plan's expected result, that is a bug. File a bug issue (project `CLAUDE.md` §6) and mark the test `[Ignore("<issue id>: <reason>")]`, as the plan describes. Do not change the test or the plan to match the game.
3. If the test itself is wrong (a step or board that does not match the plan), fix the test and say why in the commit.

### On the phone (CC-047)
**Before a run:** an Android phone (any model) on USB with USB debugging on and this computer authorised, the screen on and unlocked (Developer options > Stay awake keeps it on while charging). Every script checks this first and stops with exit 3 if the phone isn't ready; it never waits or retries.

**Automated cases on the phone:** add `-Device` to the same commands: `tools\run-playthrough.ps1 -Device -Case TP-STD-04`, `-Device -Area STD`, `-Device -All`. The runner builds a separate test app (`com.eggspree.colors.tests`) with the chosen tests (about 1 minute when the code hasn't changed, about 14 after a clean checkout), installs it beside the game, runs it and pulls the results ([ADR-007](../decisions/ADR-007-device-test-automation.md)). The report adds a `Platform: device (...)` line and links `logcat.txt`. `-SkipBuild <apk>` reuses an earlier test app; it runs the tests built into that app. `device-tests.ps1` refuses a file that is really an App Bundle (it has `BundleConfig.pb`) and says how to recover ([CC-079](https://github.com/rtumelty/Cathartic-Colours/issues/182)). A case whose Automated field says `— editor; device skipped (CC-nnn)` is reported SKIPPED on the phone. **Palette sheet (CC-075):** `tools\device-tests.ps1 -Filter PaletteSheet` runs the explicit `PaletteSheet` test, which stages an Advanced Color Merge board with every colour at every size and a Color Merge board (before and just after a clear) under each candidate palette and screenshots them; the screenshots come back in the run's `screenshots` folder.

**Time limit and the adb server (CC-053):** the runner waits for `device-tests.ps1` with a hard limit, `-DeviceTimeoutMinutes` (default 120). When it passes, the runner stops the child and its children, writes the report with the problem and exits 2. It does not use `Start-Process -Wait`, which also waits for every process the child started, such as an adb server that outlives it. `device-tests.ps1` and `device.ps1` start the adb server detached (`adb start-server`, no redirected output) before their first adb call, and `device-tests.ps1` does it again after the Unity build, which can restart adb. So a run right after `adb kill-server` still returns.

**Device-only cases:** `tools\run-playthrough.ps1 -Device -Area DROID` (or `-Case TP-DROID-12`) runs the driver scripts in `tools/device-cases/` against the installed development build. Their log is `<case>.log` in the run folder. The scripts that make moves back up the save on the phone first (`save-backup`) and restore it afterwards (`save-restore`), so the owner's game is left as it was.

#### The device driver, `tools/device.ps1`
It drives the installed development build through adb and the [state probe](#the-state-probe-development-builds). Every call appends a row to `report.md` in the current run folder (`TestResults\device-runs\<stamp>\`, set by `new-run`, or `-Run <dir>`).

| Command | Does |
|---|---|
| `new-run [name]` | Starts a run folder with `report.md` |
| `install [apk]` | Installs the newest `*-dev.apk` (or the one given) with `adb install -r`. Only the game or the test app; never uninstalls |
| `launch` / `stop` | Starts the app and waits for the probe (reports `TotalTime` and `ready` ms) / force-stops it. Since CC-059.4, `launch -Fov <degrees> -TiltArg <x,y>` starts a development build with that camera field of view and a fixed tilt (intent extras `cc_fov` and `cc_tilt`, read once by `DevLaunchSettings`, logged as `CC-LAUNCH`), and `-NoProbe` skips the probe wait (added for [CC-069](https://github.com/rtumelty/Cathartic-Colours/issues/161), when the probe didn't answer on Android 17; fixed since). Stop the app first: a running app keeps its first intent. Quote the tilt in PowerShell (`-TiltArg '10,0'`) |
| `state` | Asks the probe; prints the scene, the board, Moves, Score and every visible named element with its tap point; saves `state-<n>.json` and `state-latest.json` |
| `wait-for <scene or element>` | Polls `state` until the scene is shown or the element is visible |
| `tap <element>` / `tap <x>,<y>` | Taps a visible element by name (its centre) or a point |
| `swipe up\|down\|left\|right [-Distance 600]` | A finger swipe from the screen centre |
| `key back\|home` | The only keys it sends |
| `tilt <x> <y>` / `tilt off` | Holds the camera's tilt at x, y degrees through the probe (or gives it back to the phone), then prints the tilt, whether the override is active, the sensor source and the phone's angles (`tilt 10,0` also works). Repeatable screenshots at a known tilt; development builds only (CC-059.3) |
| `screenshot <name>` | An Android screenshot (`screencap`): exactly what the player sees |
| `logcat [-Tag Unity]` | The app's log since the run's first launch. In a game, development builds log `CC-TILT` lines every 2 s with the tilt sensor's source, down vector, phone angles and camera tilt (CC-059.3) |
| `save-backup` / `save-restore` | Copies the game's `savegame*` files off the phone / puts them back and checks their md5 |

#### Running a manual case on the phone, step by step
1. `device.ps1 new-run TP-XXX-nn`. If the case makes moves, `save-backup` before anything else.
2. `launch`, then `state` to see where you are and which elements are visible.
3. Do each step of the case with `tap <element>`, `swipe <direction>` and `key back|home`. After each step, `state`: compare the board, Moves and Score with what the step should do.
4. `screenshot <case>-<step>` where the case's expected result is about what the player sees.
5. `logcat -Tag Unity` and search it for `Exception` and `Error`.
6. `stop`, then `save-restore` if you backed up.
7. Write PASS or FAIL against the case's Expected text, with the run folder, in your report.

#### Example: TP-DROID-04 run by an agent (2026-11-28)
TP-DROID-04 stays manual because of sound and touch feel, but its play steps were run this way on the S23 with development build 8805:

| Step | Command | Saw |
|---|---|---|
| 1 | `new-run TP-DROID-04-example`, `save-backup` | The owner's save backed up (md5 `c5ea8f32…`) |
| 2 | `launch`, `state` | Cold start, menu ready after 16.8 s (CC-050); Start at 540,1700, Resume at 540,1810 |
| 3 | `tap gamemode-dropdown`, `screenshot` | The list opened; its items aren't named elements, so they were tapped by point from the screenshot (Standard 359,1022, Color Merge 386,1078, Advanced 470,1133) |
| 4 | Standard: `tap start-button`, `wait-for "Gameplay scene"`, `swipe left/up/right`, `state` | A new 6x6 game; Moves 3 after three swipes |
| 5 | `tap footer-main-menu-button`, the same for Color Merge and Advanced Color Merge with `swipe left/down` | Each mode's board and Moves 2 in the probe; the screenshot of the Advanced game shows exactly the probe's blocks (Bs, Gs and the indicator) |
| 6 | Main menu, `tap resume-game-button`, `state`, `screenshot` | The Advanced game resumed with the same board and Moves 2, **but no blocks drawn**: CC-049, reproduced in the same session, not only after a cold start |
| 7 | `logcat -Tag Unity` | No exceptions apart from the known `AssetPackManager` notice at start-up |
| 8 | `stop`, `save-restore` | The owner's save restored and checked (md5 the same) |

Verdict against the case's Expected: the app starts without a debugger, swipes move blocks and each mode plays: PASS for those parts. Resume restores the game state but shows an empty board: FAIL, filed as CC-049. Sound and feel weren't judged.

#### Judging screenshots
- The Android screenshot is the truth for what a player sees. The probe's state is the truth for what the game holds. A difference between the two is a bug worth reporting (as [CC-049](https://github.com/rtumelty/Cathartic-Colours/issues/110) was found).
- Take a screenshot at least half a second after a move: blocks grow in and slide over 0.25 s.
- Check: the HUD text matches the probe; every block in the probe's board is drawn in its cell, with the right colour and size; nothing overlaps the header or footer; the "Development Build" mark in the bottom-right corner is normal.
- Known today: a game resumed from a save draws no blocks on Android (CC-049). Report it as that bug, not as a new one.

#### Phone safety
Never uninstall the game, clear its data or change phone settings. Install only the development APK or the test app. Back up the save before any move on the owner's game, and restore it afterwards.

## Spawn tuning (CC-035.4)
A headless tool for tuning the need-biased spawn colour policy ([merge rules](merge-rules.md), [ADR-009](../decisions/ADR-009-spawn-colour-policy.md)). A greedy bot plays seeded games on the pure simulation, for every profile in a list, and the tool reports how each profile changes the game. It never runs in the normal suites.
- **Run:** `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\run-spawn-tuning.ps1 [-Games 200] [-Modes AdvancedColorMerge,ColorMerge,Standard] [-Profiles tools\spawn-tuning\profiles.txt] [-TimeoutMinutes 20]`. Close the editor first: the script refuses to run while the project is open. It has a hard time limit, stops Unity when it passes, and exits non-zero. From Git Bash, quote the path with forward slashes (`-File 'tools/run-spawn-tuning.ps1'`).
- **Output:** `TestResults\spawn-tuning\<timestamp>\report.md` (one table per mode, with Uniform first, then each profile's settings and a "How to read this" section), plus `games.csv` (one row per game), `results.xml` and `unity.log`.
- **Profiles:** `tools/spawn-tuning/profiles.txt`, one per line: `<name> key=value ...`. Keys: `measure=MergePotential|Local depth= fill= merges= mergecap= help= helpexp= helpcap= comfort=on|off comfortat= comfortexp= comfortcap=`. Missing keys take the defaults in the file's header. `uniform` is today's game and is always reported first.
- **How a game is played:** each mode's real board size (Advanced Color Merge 6x6, Color Merge 4x4, Standard 6x6). It starts as a new game does: an empty board, the first indicator in the centre cell, then one settle. The bot tries each direction on a copy of the board and the random state, and takes the one with the most merges; ties are broken by its own seeded random state. Every profile plays the same seeds 1..N. A game stops at game over, with no valid move, or at 1000 moves.
- **Measures:**
  - At each spawn the tool recomputes need and danger on the board the policy saw (the step's final board with the new indicator's cell cleared).
  - **Drought:** the longest run of spawns that weren't the single most-needed colour.
  - **Danger mean.**
  - **Spawns near cap %:** help at 75% or more of its maximum. The maximum itself needs 100% danger, so it is never reached in practice.
  - **Spawns helped %.**
  - **Hopeless %:** games that end in game over with one colour making up at least half the blocks.
  - **Move cap %.**
- **Code:** `Assets/Tests/EditMode/SpawnTuning/` in `CatharticColours.Simulation.Tests`:
  - `GreedyBot`, `SpawnTuningRunner`, `SpawnTuningProfile` (the parser), `SpawnTuningReport`.
  - `SpawnTuningTests`. The long run is `RunTuning`, which is Explicit and also needs `CC_SPAWN_TUNING=1`, so a class-wide filter can't start it. The fast tests run in the normal suite: the bot is deterministic, the report has a row per profile, a 10-game run stays within its time limit (a PC regression guard, not phone evidence), the parser, and Uniform equals the plain rules.
- **Limits:** the bot isn't a person. It plays long Advanced Color Merge games, and some reach the move cap. Use the report to compare profiles against Uniform, not as absolute numbers. Phone feel is judged by Ronan (CC-035 MANUAL 2).

## Related
- [ADR-006](../decisions/ADR-006-official-test-tools.md): why the official packages, and the gaps the support code fills.
- [Assemblies](assemblies.md): the test assemblies and the command lines that run them.
- [Input](input.md): the input path the driver exercises.
- [Merge rules](merge-rules.md): what a move does, with worked examples.
- [Save system](save-system.md): the save schema `ResumeWith` writes.
