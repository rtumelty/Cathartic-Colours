# Input

## Purpose
Describes how player input (keyboard, gamepad, and touch or mouse swipes) becomes a move command in the ECS world: which Unity Input System objects are used, how raw input is turned into one of four grid directions, and the lifecycle of the `MoveDirectionComponent` entity that carries the command. What a move does once accepted is in [ecs-frame-order.md](ecs-frame-order.md) and [merge-rules.md](merge-rules.md).

All paths are relative to the Unity project folder (`Cathartic Colours/`).

## Key files
| File | Role |
|---|---|
| `Assets/Scripts/Gameplay/GameInputHandler.cs` | Reads `Gameplay/Move` from the assigned actions asset, one-tilt-one-move arming, `SendMoveCommand`, `OnSwipe` |
| `Assets/Scripts/ECS/Utilities/InputDirection.cs` | Pure direction rule (dead zone, dominant axis) |
| `Assets/Scripts/Gameplay/SwipeDetector.cs` | Touch or mouse-drag swipe detection, calls `GameInputHandler.OnSwipe` |
| `Assets/Scripts/ECS/Components/MoveDirectionComponent.cs` | The command component (`int2 Direction`) |
| `Assets/Scripts/ECS/Systems/BoardStepSystem.cs` | Accepts or rejects the command and runs the move |
| `Assets/Scripts/ECS/Systems/ClearMoveDirectionSystem.cs` | Destroys the command |
| `Assets/Scripts/Gameplay/TiltSensor.cs` | The phone's sensors (CC-059.3): attitude with a gravity fallback, turned on only in the gameplay scene; gives the phone's two angles |
| `Assets/Scripts/Gameplay/CameraTilt.cs` | Pure: phone angles to the camera's tilt (rest angle, drift, smoothing, clamp, override), and `PhoneAngles` (gravity or attitude to angles) |
| `Assets/Prefabs/GameManager.prefab` | Carries `GameInputHandler` (with the `actions` reference) and `SwipeDetector` |
| `Assets/Input/GameControls.inputactions` | Project-wide Input Actions asset; `Gameplay/Move` drives keyboard and gamepad input |

## How it works

### Input System setup
- Package: `com.unity.inputsystem` 6.7.0. Since Unity 6.7 (CC-072) it's a core package, shipped with the editor and versioned with it (lock file source `builtin`); before that it was 1.20.1 from the registry. The upgrade needed no code change.
- Project setting `activeInputHandler: 1` (the new Input System only) (`ProjectSettings/ProjectSettings.asset`).
- `Assets/Input/GameControls.inputactions` has no generated wrapper class (`generateWrapperCode: 0` in its `.meta`). It is registered as the **project-wide actions** asset (`ProjectSettings/ProjectSettings.asset` preloaded assets and `ProjectSettings/EditorBuildSettings.asset` key `com.unity.input.settings.actions`). Contents:

| Action map | Actions | Bindings |
|---|---|---|
| `UI` | `Navigate`, `Submit`, `Cancel`, `Point`, `Click`, `RightClick`, `MiddleClick`, `ScrollWheel`, `TrackedDevicePosition`, `TrackedDeviceOrientation` | The standard Unity UI action set (gamepad, joystick, keyboard WASD/arrows for Navigate, mouse, pen, touch, XR) |
| `Gameplay` | `Move` (Value, `Vector2`) | Gamepad left stick and D-pad; a `2DVector` composite on the arrow keys; a second `2DVector` composite on W/A/S/D |

  Control schemes: Keyboard&Mouse, Gamepad, Touch, Joystick. Referenced by `GameManager.prefab` (`GameInputHandler.actions`).
- **The game uses that asset** (CC-030). `GameInputHandler` has `[SerializeField] private InputActionAsset actions`, assigned to `GameControls.inputactions` on `Assets/Prefabs/GameManager.prefab` (main asset object `fileID: -944628639613478452`, the same reference `ProjectSettings` uses for the project-wide actions). `OnEnable` does `actions.FindAction("Gameplay/Move", throwIfNotFound: false)`; if the asset or the action is missing it logs one `Debug.LogError` and input handling stays off (no exception). It subscribes `performed` and `canceled`, then enables the action; `OnDisable` unsubscribes and disables it. No `PlayerInput` component is created or needed (nothing else used it). Because the bindings come from the asset, keyboard (arrows, WASD), gamepad (left stick, D-pad) all work and any binding change is made in the asset.

### The direction rule (`ECS.Utilities.InputDirection.Resolve`)
One pure function (`Assets/Scripts/ECS/Utilities/InputDirection.cs`, no Input System types, tested in `Assets/Tests/EditMode/Core/InputDirectionTests.cs`) used by keyboard, gamepad and swipe:
- If the vector's magnitude is below the dead zone (`DeadZone = 0.5`) there is no direction, `(0, 0)`.
- Otherwise the dominant axis wins: `|x| > |y|` gives left/right, else up/down. An exact tie (a perfect diagonal) resolves to vertical.

Directions are grid directions: `(1, 0)` right, `(-1, 0)` left, `(0, 1)` up, `(0, -1)` down. The renderer places y increasing upwards (`GameRenderer.UpdateVisuals`), so "up" on the keyboard and "up" on screen agree.

### Keyboard, D-pad and stick path (`GameInputHandler.OnMove`)
One tilt (or key press) sends one move:
1. Reads the `Vector2` from `Move` (key composites give magnitude 1, or about 0.707 per axis with two keys; a stick gives analogue values).
2. While **armed**, it calls `InputDirection.Resolve`; a direction other than `(0, 0)` disarms the handler and calls `SendMoveCommand`.
3. While **disarmed**, further values send nothing. It re-arms when the magnitude drops below `ReleaseZone = 0.25` (stick back near centre) or when the action is `canceled` (all keys released).
Consequences: a held key or stick does not repeat; a wobbling stick that stays past 0.25 does not spam moves; pressing a second key while the first is still held does not change direction or fire (release everything, then press again). A move that `SendMoveCommand` drops because one is already pending is not retried.

### Swipe path (`SwipeDetector` and `GameInputHandler.OnSwipe`)
`Assets/Scripts/Gameplay/SwipeDetector.cs`:
- Declared as `Gameplay.CatharticColours.SwipeDetector`: the class sits in a namespace `CatharticColours` **nested inside** `namespace Gameplay`. The prefab's serialised type is `Assembly-CSharp::Gameplay.CatharticColours.SwipeDetector` (`Assets/Prefabs/GameManager.prefab`), so this is how it is actually referenced and the name must not change.
- Fields: `swipeThreshold` (default 50, prefab value 50, in pixels) and `inputHandler` (`GameInputHandler`, assigned to the same object's handler in the prefab; `Update` does nothing if it is null).
- Pointer source: the touchscreen's `primaryTouch` while a touch is pressed or just pressed/released; otherwise the mouse (`leftButton` and `position`). So a left-button mouse drag swipes in the editor and on desktop.
- On press it stores the start position and sets `isSwiping`. On release while swiping it computes `end - start`; if its magnitude is at least `swipeThreshold` it calls `inputHandler.OnSwipe(swipe.normalized)`. There is no time limit and no mid-swipe trigger. A click without movement is below the threshold, so clicking UI buttons with the mouse does not move the board.
- `GameInputHandler.OnSwipe(Vector2)` passes the normalised vector through `InputDirection.Resolve` (always above the dead zone) and calls `SendMoveCommand`.
- Pointer input is read directly from the device, not through the UI: a swipe that starts on a UI button or over the game-over panel still counts if it travels far enough.

### The phone's tilt sensor (CC-059.3)
The first sensor input in the game ([ADR-010](../decisions/ADR-010-perspective-tilt-camera.md)). It only turns the camera ([presentation.md](presentation.md)); it never makes a move, and swipes are read in screen space as before (a tilt of 10 degrees doesn't change which way is up on the board).
- **Which sensors.** `AttitudeSensor.current` first, `GravitySensor.current` as the fallback, both from the Input System (a core package shipped with the editor since Unity 6.7, version 6.7.0; 1.20.1 from the registry before CC-072). `TiltSensor` (a MonoBehaviour that `GameRenderer.Start` adds to its own object, so the scene isn't edited) calls `InputSystem.EnableDevice` on one of them when it is enabled: the attitude sensor if the phone has one, the gravity sensor only if it doesn't. It sets the sensor's `samplingFrequency` to 60 Hz (`TiltSensor.SamplingHz`), and calls `DisableDevice` when it is disabled or destroyed and while the app is paused (`OnApplicationPause`), turning it back on when the app resumes. A sensor that was already on is left on. So the sensor runs only while the gameplay scene is loaded and the app is in front (D7): not in the menu or the background. Before this fix (found on the phone after CC-059.3) both sensors ran at the platform's default rate, and readings queued while loading or in the background arrived in one update, about 5 MB, over the Input System's per-update event budget ("Exceeded budget for maximum input event throughput"), which can drop touches with them. The budget (`maxEventBytesPerUpdate`) is left at its default.
- **Choosing the source.** Each frame `TiltSensor.Sample` reads the sensor that is on. The attitude reading is turned into "which way is down in the device frame" (`PhoneAngles.DownFromAttitude`, world z up, as Android's rotation vector and iOS's attitude report it); without an attitude sensor the gravity sensor's reading is used. (CC-059.3 first ran both and used attitude only when it agreed with gravity, as a guard against a convention mismatch. The phone check showed attitude agreeing with gravity, and the guard doubled the sensor traffic, so it was removed with the flood fix.) `Source` is `attitude`, `gravity` or `none` (no sensor, or no reading yet: the editor, batchmode, a phone without sensors). The Input System's Android layer reports gravity in units of g with the sign of the legacy `Input.gravity` (upright portrait is (0, -1, 0), pointing down).
- **Angles.** From the down direction `d` (device frame: x right, y up the screen, z out of the screen): `pitch = atan2(-d.z, -d.y)` (0 upright, 90 flat on its back, positive = the top leans away from the player) and `roll = atan2(d.x, sqrt(d.y^2 + d.z^2))` (positive = the right edge is lowered). The roll's denominator keeps it well defined when the phone is near flat.
- **Limitation.** Gravity alone can't see a turn about the phone's own vertical axis while the phone is upright (it shows only once the phone is leaning back, and then as roll). The view's side-to-side tilt therefore responds to the right edge being lowered, including when the phone leans back and is turned. If it feels dead upright on the phone, a follow-up can use the full attitude quaternion.
- **Orientation.** The project's default orientation is portrait but auto-rotation to all four orientations is on. The Input System compensates gravity and attitude for the screen orientation (`InputSettings.compensateForScreenOrientation`, default on, not overridden in the project), so the angles are in the screen's own frame in landscape too.
- **Editor and tests.** No sensor in the editor or batchmode: no errors, no reading, straight on. `TiltSensor.TestReading` (static `Func<Vector2?>`, tests put it back to null) stands in for the phone, and `GameRenderer.TiltOverride` holds the tilt itself (also set by the probe's `tilt` request, see [test-automation.md](test-automation.md#the-state-probe-development-builds)).

### `SendMoveCommand` and the `MoveDirectionComponent` lifecycle
`GameInputHandler.SendMoveCommand(int2)`:
1. Returns if `World.DefaultGameObjectInjectionWorld` is null.
2. Creates an `EntityQuery` for `MoveDirectionComponent`, checks whether it is empty and disposes the query; if any such entity exists it returns (a command already pending is never replaced or queued).
3. Otherwise creates a new entity with `MoveDirectionComponent { Direction = direction }`.

Lifecycle:

| Stage | Where | What happens |
|---|---|---|
| Create | `SendMoveCommand`, from `Update`-time input callbacks (outside ECS) | Entity created if none exists |
| Accept / reject and use | `BoardStepSystem` | Rejects without effect or sound if `!WaitingForInput` or `GameOver` (and `BoardSimulation.Step` rejects any direction other than the four unit vectors). Otherwise runs the move, sets `WaitingForInput = false`, increments `MoveCount` and records `LastMoveDirection` |
| Destroy | `ClearMoveDirectionSystem` (after `BoardStepSystem`) | Destroys the command entity every frame it exists, whether accepted or not |

The full per-frame order is in [ecs-frame-order.md](ecs-frame-order.md#one-player-move-frame-by-frame). Consequences: at most one move per frame; input received while the game is not waiting (during the move frame) or after game over is discarded at the end of that frame, not buffered; a held key or tilted stick does not repeat (see the arming rule above).

### Input blocking while UI is open
There is none in the input code. `GameInputHandler` and `SwipeDetector` do not check for open panels, `UIDocument` focus, or pointer-over-UI. The only blocking is the simulation's: `BoardStepSystem` ignores commands once `GameOver` is true, and the game-over panel (`GameUIManager.UpdateGameState`) is a full-screen overlay for pointer events on UI but does not stop keyboard or touch swipes reaching the handler. The level-complete panel can never show ([CC-019](https://github.com/rtumelty/Cathartic-Colours/issues/31)). See [ui-layout.md](ui-layout.md).

## Interactions with other systems
- Command entity consumed by [ecs-frame-order.md](ecs-frame-order.md) systems; move rules in [merge-rules.md](merge-rules.md).
- Input code does not call presentation; `GameRenderer` draws whatever the ECS state holds ([presentation.md](presentation.md)).
- Panels that overlay the board: [ui-layout.md](ui-layout.md).
- The handler lives on the `GameManager` prefab with `GameRenderer` ([configuration.md](configuration.md)).

## Known issues
- `SwipeDetector` sits in the nested namespace `Gameplay.CatharticColours`, unlike every other gameplay class (`Assets/Scripts/Gameplay/SwipeDetector.cs`); renaming it would break the prefab's serialised type reference.
- Input is not blocked while UI panels are open (see above).

## Related test cases
- [Standard](../test-plan.md#standard-mode-std): TP-STD-02 (keyboard), TP-STD-08 (swipe), TP-STD-09 (gamepad, CC-030).
- [Game over](../test-plan.md#game-over-over): TP-OVER-03 (input ignored after game over).
