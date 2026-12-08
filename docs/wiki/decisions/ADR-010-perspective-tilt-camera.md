# ADR-010 — A perspective camera fitted over the tilt range, turned by the phone's sensors

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-07 |
| Roadmap id | [CC-059](https://github.com/rtumelty/Cathartic-Colours/issues/122) |
| Supersedes | — |

## Context
The board was drawn by an orthographic camera, fitted between the header and the footer by `CameraFit.Orthographic`. Seen straight on, the tiles' thickness showed only through the bevel light and the side glow. CC-059 makes the board feel physical: the view tilts, up to about 10° on each axis, as the phone moves.

This needs:
- a perspective camera, because an orthographic one shows no depth when turned;
- a fit that keeps the whole board inside the free area while the view tilts;
- the first sensor input in the game (CC-059.3).

Constraints:
- The board's size on screen must not breathe as the phone moves.
- Framing checks (the test driver's screenshots, the device probe's cell positions) must use the same maths as the game.
- No row or column may go under the header or the footer at any tilt.

## Options

### Option A — Refit every frame at the current tilt
- **Description:** at each tilt, find the closest camera that keeps the board inside.
- **Pros:** the board is as large as it can be at every moment.
- **Cons:** the board zooms in and out as the phone moves, which reads as a bug, not a tilt.

### Option B — One fit for the whole tilt range, turned round the board's centre (chosen)
- **Description:** `CameraFit.Perspective` takes the board as a box (its cells, from the grid at z = 0 to the front of the thickest tile) and the tilt clamp. It finds one camera distance, and one sideways offset in the camera's own frame, that keep every corner of the box inside the free area at every tilt within the clamp. A tilt then turns the camera round the box's centre at that distance (`CameraFitResult.PositionAt` and `RotationAt`), so the board keeps its place and size on screen.
- **Pros:**
  - Steady size; only the angle changes.
  - The maths is closed form: each corner's on-screen tangent is linear in the offset and distance, so the smallest distance is a max/min over corners and tilts. There is no iteration.
  - The fit is pure (no `Screen`, no `Camera` reads), so EditMode tests check it through a real camera.
- **Cons:** the board is a little smaller than a straight-on fit. On a phone it is 1–7% narrower than the orthographic fit across FOVs from 15° to 60°.

### Option C — Keep orthographic and fake depth in the shaders
- **Cons:** the sides and the parallax that make the tilt feel physical don't exist under an orthographic projection.

## Decision
Option B.
- **The tilt range is sampled.** The worst case for a corner can fall between the extreme tilts, so the fit samples 9 tilts per axis across the clamp (`CameraFit.TiltSamples`). Tests check a 21-per-axis grid to within a pixel.
- **The board box** is from `GameRenderer.BoardFrontZ` (the tile lift plus the thickest size's thickness) to the grid at z = 0.
- **Tiles sit just in front of the grid.** The lift is `BoardStyle.tileLift`, 0.15 cells (it used to be z = -1). Under perspective a full unit of lift shows as tiles floating off their cells, by up to a tenth of a cell at the board's edge. The lift isn't 0, so a tile flipping in doesn't dip behind the grid.
- **Field of view and clamp** come from `BoardStyle` (`cameraFieldOfView`, 35°, chosen by Ronan from phone screenshots in CC-059.4; `tiltMaxDegrees`, 10°).
- **The test driver** frames its editor screenshots with `GameRenderer.FitFor` for the panel's size, the same fit the game uses.
- **The background quad** is sized from the frustum at its depth, with 10% overscan so a tilted or shaken camera never shows its edge.
- **Sensors** (CC-059.3): the Input System's `AttitudeSensor`, falling back to `GravitySensor`. The sensor is turned on only in the gameplay scene. A pure `CameraTilt` turns the reading into a tilt within the clamp. Tests and device runs can set the tilt directly.

## Consequences
- **Positive:**
  - The tilt can never push the board under the header or footer, and the board never changes size while the phone moves.
  - One copy of the fit serves the game, the test driver and the tests.
- **Negative:**
  - The board is slightly smaller than before.
  - Every framing check must think in perspective: a world size no longer maps to one pixel size at every depth.
- **Follow-ups:**
  - CC-059.3 adds the tilt and the sensor.
  - CC-059.4 picks the FOV from phone screenshots.
  - CC-058's reduce-motion setting will turn the tilt off.
