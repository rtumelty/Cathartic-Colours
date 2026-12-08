# CC-059 — Perspective camera that tilts with the phone

| Field | Value |
|---|---|
| Issue | [#122](https://github.com/rtumelty/Cathartic-Colours/issues/122) (status and fields live on the [board](https://github.com/users/rtumelty/projects/1)) |
| Branch | `feature/CC-059-tilt-camera` (from `develop`, created by the planning session on approval) |
| PR | — |
| Sub-issues | CC-059.1 [#156](https://github.com/rtumelty/Cathartic-Colours/issues/156) · .2 [#157](https://github.com/rtumelty/Cathartic-Colours/issues/157) · .3 [#158](https://github.com/rtumelty/Cathartic-Colours/issues/158) · .4 [#159](https://github.com/rtumelty/Cathartic-Colours/issues/159) · .5 [#160](https://github.com/rtumelty/Cathartic-Colours/issues/160) |
| Related | [ADR-008](../decisions/ADR-008-neon-board-rendering.md) (neon board), [presentation](../systems/presentation.md), [ui-layout](../systems/ui-layout.md#layoutobserver-and-the-camera), [input](../systems/input.md), [test-automation](../systems/test-automation.md), [CC-058](https://github.com/rtumelty/Cathartic-Colours/issues/121) (reduce-motion setting, later) |

## Goal
- **Tilt (Ronan, 2026-12-07):** a perspective camera whose angle follows how the phone is held. Moving the phone tilts the view of the board, up to about 10° from straight on, so the tiles' thickness shows and the board feels physical.
- **FOV:** Ronan chooses the field of view from screenshots of several values, taken on the phone.
- **First frames (Ronan, 2026-12-07, part of this feature):** at the start of a game the camera isn't on the board for the first few frames. From now on no wrongly framed frame is ever shown.

## Today (verified on `develop`, 2026-12-07)
- **Camera:** orthographic, size 5, in `Gameplay scene.unity`. The Universal (3D) renderer with one directional light ([ADR-008](../decisions/ADR-008-neon-board-rendering.md)), so a perspective camera needs no renderer change. Tiles are extruded slabs with bevels and sides (`TileMeshBuilder`). Looking straight on, the thickness shows only through the bevel light and the side glow.
- **Fit:** `GameRenderer.UpdateCamera(header, footer)` sets `orthographicSize` and the position, so the board fits the screen area between header and footer, with margins. It runs only when `GameUIManager.OnLayoutRecalculated` fires.
- **Why the first frames are wrong:** `LayoutObserver` waits 100 ms before it registers for layout changes. Until the first report, the camera keeps its scene framing, centred on cell (0,0) at size 5. This is a different problem from [CC-054](https://github.com/rtumelty/Cathartic-Colours/issues/116), where the fit never ran; that one was closed as fixed by CC-018.
- **Other code that assumes an orthographic camera:**
  - the background quad's size (`GameRenderer`, from `orthographicSize`);
  - the test driver's framing maths (`GameDriver`, lines 728 and 793);
  - `DevStateProbeTests`;
  - the look-dev board (`LookDevBoard`).

  The camera shake moves the position, and `DevStateProbe` uses `WorldToScreenPoint`; both work with any projection.
- **Sensors:** none are used yet. Input goes through the Input System ([input](../systems/input.md)).

## Decisions (proposed)
- **D1 — Fit from the first layout, hidden until then** (Ronan, 2026-12-07).
  - `LayoutObserver` registers at once and reports the first layout pass, with no 100 ms wait.
  - Until the first fit, the board, tiles and grid aren't drawn: only the background shows. After the fit they fade in over about 0.15 s (a `BoardStyle` value).
  - **Fallback:** if no layout arrives within 0.5 s, the camera fits with zero header and footer, so the board never stays hidden.
  - This applies to a new game, a resumed game and a restart.
- **D2 — Fit maths as pure helpers.** The fit moves out of `GameRenderer` into pure classes in Presentation (no MonoBehaviour), so EditMode tests can check them:
  - `CameraFit.Orthographic` gives today's result, and is used by CC-059.1;
  - `CameraFit.Perspective` is added by CC-059.2.

  `GameDriver` and the probe use the same helpers instead of copies of the maths.
- **D3 — The fit covers the whole tilt range.** The board's size on screen must not breathe as the phone moves. So the perspective fit chooses one camera distance that keeps every corner of the board, tile thickness included, inside the free area at every tilt within the clamp (the four extreme tilts plus straight on). The tilt then turns the camera round the board's centre at that fixed distance.
  - The cost is that the board is slightly smaller than a straight-on fit.
  - **Rejected:** refitting every frame, because the board would zoom as the phone moves.
- **D4 — The tilt follows the phone's movement, not its absolute angle.**
  - The rest angle is how the phone is held when the game starts. The view tilts as the phone moves away from it, both up and down and side to side, clamped to ±10° (a `BoardStyle` value) on each axis.
  - The rest angle slowly follows the phone (a few seconds), so lying on a sofa or holding the phone flat soon looks straight on again. Only movement shows as tilt.
  - The sensor reading is smoothed, so hand shake doesn't jitter the view.
  - **Sensor:** the Input System's `AttitudeSensor`, falling back to `GravitySensor`. A phone with neither, the editor, and a game with the tilt turned off all stay straight on.
  - **Your call at review:** an absolute angle (phone upright means straight on, with no drift) is the alternative. Drift is proposed because a puzzle game is played in many positions.
- **D5 — One tilt value for everything else.** The tilt is one pure `CameraTilt` value (rest, smoothing, clamp), separate from the sensor. Tests and device runs set it directly through a test override, so screenshots and checks are repeatable. The probe reports the current tilt. The camera shake adds to the tilted position as it does today.
- **D6 — Swipes don't change.** They're read in screen space. A 10° tilt doesn't change which way is up on the board, so swipe directions stay as they are.
- **D7 — On and off, and battery.** `BoardStyle` gets `tiltEnabled` (on), the clamp, the smoothing and the drift time. The sensor is turned on only in the gameplay scene and off when it unloads. CC-058's reduce-motion setting will turn the tilt off later; that setting isn't part of this feature.
- **D8 — FOV from screenshots** (Ronan, 2026-12-07). The session takes phone screenshots of the board at several FOVs: 15°, 25°, 35°, 45° and 60°. Each FOV is shown at four tilts: straight on, +10° up, +10° to the side, and +10° on both. The camera distance is fitted per FOV (D3), so the board fills the same area. They go on one comparison sheet. Ronan picks the FOV, and can ask for values in between.
- **D9 — ADR-010** records the perspective camera, the fit over the tilt range, and using the phone's sensors. This is a new pattern: the first sensor input.

## Deliverables
Approval stop after each one, as usual.

### CC-059.1 ([#156](https://github.com/rtumelty/Cathartic-Colours/issues/156)) — The board is never shown unfitted
**Risk:** Medium · **Worker:** Sonnet · **Review:** primary
- D1 and D2 (orthographic only): `LayoutObserver` without the 100 ms wait, the hide-then-fade, the 0.5 s fallback, and `CameraFit.Orthographic`. `GameDriver` uses the helper.
- **Tests:**
  - EditMode: `CameraFit.Orthographic` matches today's results for 4x4, 6x6 and non-square grids, at phone and tablet screen sizes.
  - PlayMode:
    - the board isn't drawn before the first fit;
    - the camera is fitted within a few frames of the scene loading;
    - with no layout events, the 0.5 s fallback fits it;
    - a resume and a restart are fitted too.
- **Device:** none required. CC-059.4 takes phone screenshots anyway.
- **Pages:** ui-layout (the observer and the fit), presentation. **Test plan:** TP-HUD-02 adds "no unfitted frame at the start".

### CC-059.2 ([#157](https://github.com/rtumelty/Cathartic-Colours/issues/157)) — Perspective camera and the fit over the tilt range
**Risk:** High · **Worker:** primary (no delegation): the camera maths and everything that relies on it.
- D2 and D3: `CameraFit.Perspective` (FOV, tilt clamp, board bounds including thickness, free area, giving the distance and position).
- The scene camera becomes perspective, straight on, with a placeholder FOV of 30°. The background quad is sized from the frustum at its depth. `GameDriver`, `DevStateProbeTests` and the look-dev board are updated. There's no tilt yet, so the game looks almost the same, with slight edge perspective.
- ADR-010 (D9).
- **Tests:**
  - EditMode: for each FOV in D8, each grid size and a phone and a tablet aspect, every board corner projects inside the free area at all five extreme tilts. The board fills the free area along at least one axis at its tightest tilt, so the fit isn't needlessly small.
  - PlayMode: after a fit, the probe's on-screen cell positions fall inside the free area.
- **Pages:** ui-layout, presentation.

### CC-059.3 ([#158](https://github.com/rtumelty/Cathartic-Colours/issues/158)) — The phone's tilt turns the camera
**Risk:** Medium · **Worker:** Sonnet · **Review:** primary
- D4 to D7:
  - `CameraTilt` (pure: rest, drift, smoothing, clamp);
  - a small Presentation component that reads the sensor, with fallbacks;
  - the `BoardStyle` values;
  - the test override;
  - the probe field.
- **Tests:**
  - EditMode: the clamp at ±10°, the smoothing, the drift back to rest, no sensor meaning straight on, and the override taking priority.
  - PlayMode: with an override tilt the camera turns round the board centre at the fitted distance, and the board stays inside the free area. With `tiltEnabled` off it stays straight on.
- **Device:** a quick check that the sensor responds on the connected phone, logged through the probe.
- **Pages:** input (the sensor), presentation, configuration (`BoardStyle`).

### CC-059.4 ([#159](https://github.com/rtumelty/Cathartic-Colours/issues/159)) — FOV comparison and choice
**Risk:** Low · **Worker:** Sonnet · **Review:** primary
- D8: the screenshots on the phone using the test override, put together on one comparison sheet sent to Ronan.
- MANUAL 1 (Ronan picks). The chosen FOV goes into `BoardStyle` (the session sets it).

### CC-059.5 ([#160](https://github.com/rtumelty/Cathartic-Colours/issues/160)) — Wrap-up
**Risk:** Low · **Worker:** Haiku · **Review:** primary
- The feature test plan folded into the test plan (HUD area, plus a new **Camera tilt** subsection). Device run of `-Area HUD`, the Android development build installed on the phone, the PR into `develop` with `Closes #122`, and the quiz.

## Definition of Done (each deliverable, template plus)
- [ ] Recorded-game hashes unchanged (nothing here touches the simulation)
- [ ] Device screenshots linked from this page where the deliverable takes them

## Workflow
- **Stop and tell Ronan over Remote Control if:**
  - the fit over the tilt range (D3) makes the board noticeably smaller than today at the chosen FOV, say more than 10% narrower on the phone;
  - the Input System sensors don't work on the phone;
  - hiding the board until the fit needs more than turning its renderers off and on.
- Every batchmode, build, playthrough and device run has a hard time limit. Ronan's save is backed up and restored around device runs on the installed game.
- Runs in the sandbox (`E:\Projects\Cathartic-Colours`), as the only feature session.

## Risk and model routing
| Deliverable | Risk | Worker | Notes |
|---|---|---|---|
| CC-059.1 | Medium | Sonnet | Contained change to the layout and fit timing |
| CC-059.2 | High | Primary | Camera maths that every framing check relies on |
| CC-059.3 | Medium | Sonnet | Pure tilt logic plus a thin sensor reader |
| CC-059.4 | Low | Sonnet | Screenshots and a comparison sheet |
| CC-059.5 | Low | Haiku | Wrap-up housekeeping |

## MANUAL (Ronan)
1. **CC-059.4: pick the FOV** from the comparison sheet. How much perspective looks right is a judgement of taste.
2. **At PR review: play with the phone moving.** Judge whether the tilt range, the smoothing and the drift feel natural or distracting, and whether the start of a game looks clean. That's a feel judgement that tests can't make.

## Divergences
- **CC-059.1 (minor, implementation specifics):**
  - Hiding uses `Renderer.forceRenderingOff` on tiles, halos, pings, rings, particle systems and the grid. Each renderer's own `enabled` flag is left alone, so it's still "renderers off and on" and the stop rule didn't apply. The background quad is never hidden.
  - The fade scales brightness through the existing controls, with no shader changes. `TileVisual.Brightness` and `GameRenderer.GridBrightness` now mean the object's own brightness (the game-over dim). The new `DrawnBrightness` and `GridDrawnBrightness` include the fade.
  - Two static test hooks: `LayoutObserver.SuppressNotifications` and `GameRenderer.LayoutFallbackSeconds`. Tests put both back in TearDown.
  - `LayoutObserver` listens on the root, the header and the footer, because `GeometryChangedEvent` doesn't bubble. It reports only once all three have a size.
  - `GameRenderer` now subscribes to the layout event in `Start`. The old coroutine could subscribe a frame late, which the 100 ms delay had hidden.
  - A restart keeps the fit and doesn't hide the board again. A restart before the first fit still keeps the new tiles hidden.
  - `VisualsIdle` also waits for the fit and the fade, so driver screenshots never catch a half-faded board.
- **CC-059.2 (minor, implementation specifics):**
  - **Tiles moved from z = -1 to just in front of the grid**, `BoardStyle.tileLift` = 0.15 cells. Under perspective a full unit of lift made tiles float off their cells, by up to a tenth of a cell at the board's edge (more at wide FOVs). The lift isn't 0, so a tile flipping in (90°) doesn't dip behind the grid. Ronan can judge it in the CC-059.4 screenshots.
  - The fit samples the tilt range 9 times per axis, not only the four extremes plus straight on: a corner's worst case can fall between the extremes (about 7° for a 6x6 board at 30°). The tests check a finer 21-per-axis grid.
  - The camera's field of view and the tilt clamp are `BoardStyle` fields now (`cameraFieldOfView` 30°, `tiltMaxDegrees` 10°), because the fit needs the clamp before CC-059.3 adds the rest of the tilt settings.
  - `GameRenderer.FitFor` gives the test driver the game's own fit. The background quad is sized from the frustum with 10% overscan.
  - **Width check (stop rule):** on a phone the board is 1–7% narrower than the orthographic fit across 15°–60°. The narrowest is a 5x7 board at 60°, at 92.8%. That is inside the 10% limit.
- **CC-059.3 (minor, implementation specifics):**
  - **Phone angles come from the direction of gravity in the phone's frame**, from the attitude sensor or the gravity sensor. Both sensors are turned on while the gameplay scene runs. The attitude reading is used only when it agrees with gravity about which way is down (within about 60°), to guard against a convention mismatch that can't be checked without the phone.
  - **Limitation:** gravity can't see a turn about the phone's vertical axis while it is upright, like a door. Side to side responds to lowering one edge of the phone. If that feels dead on a phone, a follow-up can turn the camera from the attitude sensor's own rotation instead.
  - The test and device override (`GameRenderer.TiltOverride`, probe request `tilt <x> <y>` / `tilt off`, `device.ps1 tilt`) applies even when `tiltEnabled` is off, because it isn't the player's tilt.
  - `TiltSensor.TestReading` is a static test hook that stands in for the phone, reset in TearDown like the CC-059.1 hooks.
  - **Device check (2026-12-07, Pixel 7, Android 17, development build 10704):** the probe can't receive requests on Android 17 ([CC-069](https://github.com/rtumelty/Cathartic-Colours/issues/161), new backlog item), so the check reads logcat instead. Development builds log `CC-TILT source=… down=… phone=… tilt=… override=…` every 2 s, from `GameRenderer.LogTilt`. Result: `source=attitude` (it agrees with gravity), `down=0.11,-0.16,-0.98` and phone angles 80.9°, 6.4° with the phone lying almost flat, and tilt 0.0, 0.0 while it was still, as designed. The board was framed and centred. The response to movement is part of MANUAL 2 at PR review. The save was backed up and restored, with matching md5.
  - **Finding, not changed:** the player settings allow auto-rotation to landscape (all four orientation flags on), although the default orientation is portrait. The tilt maths works in either, because the Input System compensates the sensors for screen orientation.
- **CC-059.4 (minor, implementation specifics):**
  - **Ronan chose 35°** (2026-12-07) from the comparison sheet: 20 phone screenshots, FOV 15°, 25°, 35°, 45° and 60°, each straight on, +10° up, +10° to the side and +10° on both, with his own game resumed. `BoardStyle.cameraFieldOfView`, the scene camera, `GameRenderer`'s fallback and the look-dev board are now 35°.
  - **Shots set up through the launch intent, not the probe**, because the probe doesn't receive requests on Android 17 ([CC-069](https://github.com/rtumelty/Cathartic-Colours/issues/161)). Development builds read `--ef cc_fov <degrees>` and `--es cc_tilt <x>,<y>` once, from the activity's intent (`Gameplay.Dev.DevLaunchSettings`, logged as `CC-LAUNCH fov=… tilt=…`). `device.ps1 launch -Fov <v> -TiltArg <x,y> -NoProbe` passes them. Force-stop before each launch: a running app keeps its first intent. Release builds don't contain the class; `check-probe.ps1` looks for it.
  - Taken on a Pixel 7 (development build 10705). The save was backed up and restored, with matching md5.
- **Fix after CC-059.3 (bug found on the phone, Ronan asked for the fix 2026-12-07):** logcat showed "Exceeded budget for maximum input event throughput per InputSystem.Update()", about 2.6 MB each from the gravity sensor and the game rotation vector (attitude) in one update. Causes: both sensors on, no sampling rate set, and nothing pausing them while the app was in the background. `TiltSensor` now turns on only the attitude sensor (gravity only when there is none, as D4 planned), sets 60 Hz, and is off while the app is paused. This drops the CC-059.3 cross-check between the two sensors; the device check had shown them agreeing. The Input System's event budget is unchanged. Two PlayMode tests use virtual sensors and check which one the reader uses, and that it lets go of it while paused. They leave the virtual sensors enabled, because enabling one that a test disabled crashes the editor in batchmode (a segfault inside `InputManager.ResetDevice`); that the phone's sensor really goes off and on is checked on the phone. **Device check (2026-12-07, Pixel 7, development build 10707):** `dumpsys sensorservice` shows only the Game Rotation Vector sensor on while playing (the earlier build turned on Gravity too), at a selected period of 16.67 ms (60 Hz; events about 17 ms apart), off while the app is in the background and on again when it resumes; no "Exceeded budget" line in logcat across play, 20 s in the background and resume; `CC-TILT` reports `source=attitude` after resume. The save was backed up and restored, with matching md5. Done by the primary model, not the Sonnet worker that CC-059.3 was routed to, because it is a short fix found during CC-059.4.

## Feature test plan
1. Start a new game, resume one, and restart: the board appears already framed, with a short fade and never off-centre.
2. Tilt the phone slowly up, down and to each side: the view tilts up to the clamp and no further, and no row or column goes under the header or footer.
3. Hold the phone still at an angle for a few seconds: the view drifts back to straight on.
4. Swipe in all four directions while tilted: each swipe moves the board the expected way.
5. Turn `tiltEnabled` off in `BoardStyle` (development build): the view stays straight on.

Folded into [test-plan.md](../test-plan.md#camera-tilt-cc-059) as TP-HUD-02 (case 1, updated in CC-059.1) and TP-HUD-10 to TP-HUD-13 (cases 2 to 5).

## Status log
- 2026-12-07: Planned. Ronan's scope: tilt follows the phone up to about 10°, FOV chosen from screenshots, and the first-frames fix with fit early and hide until fitted
- 2026-12-07: Approved by Ronan as drafted (drift in D4 kept); sub-issues #156-#160
- 2026-12-07: CC-059.1 to CC-059.4 approved (FOV 35); CC-059.5 wrap-up started
- 2026-12-07: CC-059.5 device run of the HUD area on a Pixel 7 (test app built from b32e117): 7 automated cases passed, 2 manual (TP-HUD-02, TP-HUD-06); report in `TestResults/playthrough/20261207-221108/`
