# CC-018 — Neon board: visual overhaul of gameplay

| Field | Value |
|---|---|
| Issue | [#30](https://github.com/rtumelty/Cathartic-Colours/issues/30) (status and fields live on the [board](https://github.com/users/rtumelty/projects/1)) |
| Branch | `feature/CC-018-neon-board` (from `develop`, created by the planning session on approval) |
| PR | — |
| Decision | [ADR-008](../decisions/ADR-008-neon-board-rendering.md), how the board is drawn (glow, tile shader, meshes), with the CC-018.1 measurements |
| Related | [presentation](../systems/presentation.md), [ui-layout](../systems/ui-layout.md), [test-automation](../systems/test-automation.md), [CC-017](https://github.com/rtumelty/Cathartic-Colours/issues/29) (performance), [CC-007](https://github.com/rtumelty/Cathartic-Colours/issues/19) (next-spawn preview) |

## Goal
Replace the prototype look with a dark, neon board that feels alive:
- glowing grid lines instead of a cube per cell;
- blocks as thick, domino-like tiles that glow in their colour;
- a different silhouette per colour, so players with colour blindness can tell them apart;
- moves, merges, spawns and game starts that are animated and satisfying ("juicy").

**Scope:** the board only (Ronan, 2026-12-01). The menus and HUD get a matching restyle in [CC-055](https://github.com/rtumelty/Cathartic-Colours/issues/118), to run once the new screens from the Gameplay and Platform phases exist.

## Today (verified on `develop`, 2026-11-30)
- **Cells:** a `Cell` prefab per cell, a cube with the URP Unlit material, tinted by `ColorProfile.GridBackgroundColor`.
- **Blocks:** a sphere (`Block.prefab`) with `JellyShader` (Shader Graph, vertex wobble, no depth writes, render queue 2450 since CC-049). Size is shown by scale through an `Animator` (`Appear`, `Small_to_Medium`, `Medium_to_Large`, `Disappear` clips). `JellyManager` wobbles all blocks after a move.
- **Motion:** none. A block jumps to its new cell in the frame the move happens. A merged-away block shrinks where it stood rather than travelling into the target.
- **Entities:** `BoardStepSystem` keeps a block's entity when it slides or is merged into, so a visual can follow its entity from cell to cell. `MergeEventComponent` carries the target cell, tier, colour and points, but **not the mover's cell**; the simulation's `Merged` event has it.
- **Renderer:** both scenes already render with the **Universal (3D) Renderer** (`ForwardRenderer.asset`, index 0 in `UniversalRP.asset`). `Renderer2D.asset` is in the list but no camera uses it, and the main menu's global `Light2D` does nothing. HDR is on. The depth texture and opaque texture are both requested, and each costs a copy on mobile. The orthographic camera looks straight at the board, with no post-processing.
- **Colours:** 7 block colours (Red, Green, Blue primaries; Yellow, Magenta, Cyan secondaries; White) plus the white indicator, which looks the same as a real White block.
- **Cost:** `GameRenderer` allocates every frame and creates and destroys visuals without pooling (CC-017's list).
- **Tests that look at the screen:** TP-DROID-15 samples pixels at each cell and compares them with the probe; CC-046 cases take screenshots right after a move.

## Approach
- **D2 — Code-driven, not hand-authored.**
  - Tile meshes are generated in code from a polygon per shape: extruded, with a bevelled edge.
  - Animations are code tweens with easing, not Animator clips.
  - Effects are parameters on one `ScriptableObject`.
  - So the agent can build and test it all, and you can tune it in the Inspector without new art.
- **D3 — Board style as configuration.** A new `BoardStyle` ScriptableObject (menu `CatharticColors/…`), next to `ColorProfile`:
  - the shape for each colour;
  - glow strength;
  - grid line colour, width and glow;
  - animation timings and easing.

  `ColorProfile` keeps the colours. Shapes stay separate from the palette, so a future colour-blind palette keeps the same shapes.
- **D4 — Silhouette per colour (proposal, your call):**

  | Colour | Shape | Why |
  |---|---|---|
  | Red | circle | primaries get the three simplest shapes |
  | Green | triangle | |
  | Blue | square | |
  | Yellow | 5-point star | secondaries get pointier, busier shapes |
  | Magenta | plus / cross | |
  | Cyan | diamond (rotated square) | |
  | White | hexagon | |
  | Indicator | size-aware ping (since CC-018.1): the incoming tile, dim, with rings spreading out; neutral until CC-007 | distinct from a real White block for the first time |

  - Engraving each secondary with its primaries' shapes was rejected as too busy on large grids (Ronan, 2026-12-01). Merge information comes instead from a tap popup, [CC-056](https://github.com/rtumelty/Cathartic-Colours/issues/119).
  - Size (Small, Medium, Large) stays as scale. Larger tiles also get a thicker body and a brighter glow, so size reads without comparing tiles.
- **D5 — Glow is URP Bloom** (Ronan, 2026-12-01).
  - Tiles and grid lines get an HDR emissive colour, and the gameplay camera gets a Bloom volume.
  - The scene has little else to draw, so a full-screen bloom pass should hold even on older phones. CC-018.1 confirms the cost on the S23.
  - CC-018.1 also turns off the depth and opaque texture copies if nothing needs them.
  - The grid is one quad with a line shader, not a mesh per cell.
- **D6 — Stay on the Universal (3D) Renderer, with real lighting** (Ronan, 2026-12-01). The game already uses it, not the 2D one.
  - Stay on it, and remove the unused `Renderer2D.asset` and the menu's `Light2D`;
  - tiles use a URP Lit Shader Graph with emission, lit by one directional light, so the bevel catches real highlights;
  - no real-time shadow maps; a soft contact glow under each tile instead.

  With the orthographic camera, a tile's thickness shows through the bevel's lighting and through tilts and flips during animations. A perspective camera is [CC-059](https://github.com/rtumelty/Cathartic-Colours/issues/122), for later.
- **D7 — Motion model.**
  - Every visual follows its entity. On a move it **slides** to its new cell (ease-out, about 0.12 s) and squashes a little on arrival.
  - **Merge** (your point 6): the mover slides into the target cell and scales to 0. The target pops to its new size with an overshoot and a flash of glow. For this, `MergeEventComponent` gains the mover's cell. That's a small Core change, and the simulation already has the data.
  - **Clear** (both blocks destroyed): both shrink, with a shockwave ring.
  - **Appear** (spawn, indicator reveal): scale from 0 with an overshoot and a short glow flash, and the tile flips in.
  - **Disappear:** shrink with an ease-in, while the glow flares and fades.
  - **A new move during an animation** finishes the running animations at once, then animates the new move. Input is never blocked or delayed, so fast players aren't slowed down.
  - The jelly wobble (`JellyManager`, `JellyShader`), the `Animator` and its clips are removed.
- **D8 — Cascades** (your point 7): when many tiles appear at once (resume, restart, a preset board), each one starts after a delay set by its position. The default is a diagonal sweep from bottom-left, about 25 ms per step, with the whole cascade capped at 0.6 s on any board size. Moves made during the cascade finish it at once.
- **D9 — Pooling.** Tile visuals come from a pool instead of `Instantiate` and `Destroy`, because cascades and merges now create many short-lived visuals. The per-frame `MaterialPropertyBlock` allocation goes too. The rest of CC-017's profiling stays in CC-017.
- **D10 — Tests stay reliable.**
  - `GameDriver` gains `WaitForVisualsIdle()`, and screenshots and TP-DROID-15 wait for it.
  - The probe reports whether animations are still running.
  - Animation timing logic (easing, cascade delays, "finish on a new move") is plain C# with EditMode tests.
  - The recorded-game hashes don't change: no rule code is touched.

## Other suggestions for look and juice
Ronan's choices, 2026-12-01.

| Suggestion | Where |
|---|---|
| **Grid ripple:** a merge sends a pulse of light along the grid lines from its cell; bigger tiers travel further | Yes (.6) |
| **Tier-scaled feedback:** Tier 1 a small pop; Tier 3 and 4 add a shockwave, more particles and a short, small camera shake | Yes (.6) |
| **Particles in the tile's shape:** merge particles use the merged tile's silhouette instead of round blobs | Yes (.6) |
| **Background:** deep dark gradient with a faint vignette, and a slow "breathing" glow on the grid when idle | Yes (.2) |
| **Haptics:** a short vibration on merges, stronger for higher tiers (Android) | Yes (.6), with a setting to turn it off |
| **Game over:** the tiles dim one by one and the grid flickers out, before the panel appears | Yes (.6) |
| **Combo pitch:** several merges in one move raise the merge sound's pitch | Backlog: [CC-057](https://github.com/rtumelty/Cathartic-Colours/issues/120) (needs an FMOD Studio parameter) |
| **Reduce motion setting:** turns off shake and cascades for players who need it | Backlog: [CC-058](https://github.com/rtumelty/Cathartic-Colours/issues/121) |
| **Slight perspective camera** for real depth (D6) | Backlog: [CC-059](https://github.com/rtumelty/Cathartic-Colours/issues/122) |
| **Merge info popup** on tapping a tile (instead of engravings) | Backlog: [CC-056](https://github.com/rtumelty/Cathartic-Colours/issues/119) |
| **Menu and HUD restyle** to match | Backlog: [CC-055](https://github.com/rtumelty/Cathartic-Colours/issues/118) |

## Deliverables

### CC-018.1 ([#123](https://github.com/rtumelty/Cathartic-Colours/issues/123)) — Look-dev spike on the phone, and ADR-008
**Risk:** High · **Worker:** primary · **Review:** primary
1. A dev-only look-dev scene with a fixed board showing every colour, size and the indicator.
2. The procedural tile mesh, the lit tile shader with emission, the grid line shader and the Bloom volume (D5, D6). Two or three looks to compare (glow strength, tile body tint).
3. On the S23: GPU frame time with and without Bloom, and with the depth and opaque texture copies off (Unity's frame timing), plus screenshots.
4. ADR-008 records the measurements and the recommendation.

**Stop:** you choose the look and confirm the shapes from the screenshots and a development APK (MANUAL 1). If Bloom misses 60 fps on the S23, the session stops and tells you before falling back to glow drawn in the shaders.

**Tests:** EditMode tests for the mesh generator (closed mesh, expected bounds, the right number of sides for each shape).

**Definition of Done** (template plus):
- [ ] Measurements, screenshots and recommendation in ADR-008
- [ ] Development APK with the look-dev scene sent to you

### CC-018.2 ([#124](https://github.com/rtumelty/Cathartic-Colours/issues/124)) — Neon grid and background
**Risk:** Medium · **Worker:** Sonnet · **Review:** primary
- One grid quad with the line shader replaces the `Cell` prefabs, sized to the grid. The camera fit is unchanged.
- The background gradient and the idle grid glow; colours and widths come from `BoardStyle`.
- The `Cell` prefab and `CellMaterial` are removed. TP-OVER-05 (duplicate grid cells) is updated to the new grid.

**Tests:** a PlayMode check that one grid object exists after a restart and covers the board; the CC-046 STD cases still pass; TP-DROID-15 still passes on the phone.

### CC-018.3 ([#125](https://github.com/rtumelty/Cathartic-Colours/issues/125)) — Tiles: shapes, glow and the indicator
**Risk:** Medium · **Worker:** Sonnet · **Review:** primary
- `BoardStyle` (D3) with the chosen shapes.
- Tile visuals from the pool (D9), using the chosen tile shader, with size shown by scale, thickness and glow.
- The indicator's size-aware ping ([ADR-008](../decisions/ADR-008-neon-board-rendering.md#the-indicator-third-and-fourth-spikes)), neutral (pale grey, Small) until CC-007 picks the colour in advance.
- `JellyManager`, `JellyShader`, `Block.controller` and its clips are removed, and the render-queue workaround is replaced (tiles write depth). `BlockRenderOrderTests` is updated to the new order.

**Tests:**
- EditMode: every colour has a shape and no two colours share one.
- PlayMode: every block entity has exactly one visual with the right shape, after a move and after a resume.
- TP-DROID-15 still passes on the phone.

### CC-018.4 ([#126](https://github.com/rtumelty/Cathartic-Colours/issues/126)) — Motion: slide, merge, appear, disappear
**Risk:** High · **Worker:** primary (sets the timing model every later effect uses, and touches Core) · **Review:** primary
- A small tween and easing module in Presentation (no third-party library; see Decisions).
- Slide, merge-into-target, clear, appear and disappear as in D7, with "finish at once on a new move".
- `MergeEventComponent` gains the mover's cell.
- `GameDriver.WaitForVisualsIdle()`; the probe's animation flag; screenshots wait for it.

**Tests:**
- EditMode: the easing functions, and an animation timeline that finishes at once on a new move.
- PlayMode: after a move and `WaitForVisualsIdle`, every visual sits at its entity's cell with full scale; a merged-away visual is returned to the pool.
- A PlayMode test that fires moves faster than the animations and checks nothing is left mid-way.

### CC-018.5 ([#127](https://github.com/rtumelty/Cathartic-Colours/issues/127)) — Cascades for many new tiles
**Risk:** Medium · **Worker:** Sonnet · **Review:** primary
- Cascade ordering and the cap (D8) for resume, restart and preset boards (`Driver.ResumeWith`).
- The timing parameters live in `BoardStyle`.

**Tests:** EditMode tests for the delay order and the cap on 3×3 to 8×8 boards; a PlayMode resume of a full board finishes within the cap.

### CC-018.6 ([#128](https://github.com/rtumelty/Cathartic-Colours/issues/128)) — Extra juice
**Risk:** Medium · **Worker:** Sonnet · **Review:** primary
- The in-scope suggestions you keep: grid ripple, tier-scaled feedback and camera shake, shaped particles, haptics (with an on/off in `BoardStyle` for now), and the game-over sequence.
- Each effect can be turned off in `BoardStyle`.

**Stop:** you play a development APK and give your verdict on the feel, then the timings are tuned (MANUAL 2).

**Tests:** PlayMode checks that each effect triggers on its event (a ripple on a merge, a shake only from Tier 3); the game-over panel still appears (TP-OVER cases).

### CC-018.7 ([#129](https://github.com/rtumelty/Cathartic-Colours/issues/129)) — Wrap-up and PR
**Risk:** Low · **Worker:** Haiku · **Review:** primary
- Rewrite the [presentation](../systems/presentation.md) page, and update the test plan's HUD, OVER and DROID cases for the new look and motion.
- Index and log.
- A device build at the PR; the PR and the quiz.

## Workflow
- **Two approval stops, both for judgement only you can give:** after CC-018.1 (the look) and during CC-018.6 (the feel). Between stops, no approval stops; sub-issues go to In review on push.
- Long builds don't hold up commits, and every build, test or device run has a hard time limit (project `CLAUDE.md` §4).
- **Stop and tell Ronan** if:
  - Bloom doesn't hold 60 fps on the S23;
  - a change is needed in the simulation beyond the mover's cell on the merge event;
  - the scope grows (for example, into the menus).

## Risk and model routing
| Deliverable | Risk | Worker | Notes |
|---|---|---|---|
| CC-018.1 | High | primary | Sets the rendering approach; measured on the device |
| CC-018.2 | Medium | Sonnet | Shader and prefab work against the spike |
| CC-018.3 | Medium | Sonnet | Integration of the spike's tile; removes the old visuals |
| CC-018.4 | High | primary | Timing model, Core event change, test waits |
| CC-018.5 | Medium | Sonnet | Clear spec |
| CC-018.6 | Medium | Sonnet | Effects against the motion model |
| CC-018.7 | Low | Haiku | Docs, build, PR |

## MANUAL (Ronan)
1. **After CC-018.1: choose the look.** Install the look-dev APK, compare the looks and the shapes, and pick one. Only you can judge the art direction.
2. **During CC-018.6: judge the feel.** Play a few games on the development APK and say what feels too slow, too fast, too much or too little. The agent then tunes `BoardStyle`. Feel can't be checked by a test.

## Decisions
- **D1 — Workflow** (Ronan, 2026-12-01): two stops (look, feel), otherwise as CC-046.
- **D2 to D10** as in Approach. D4 (without engravings), D5 (Bloom), D6 (3D renderer) and the suggestions agreed by Ronan, 2026-12-01.
- **Tween library:** in-house easing and tweens (about 200 lines, testable, no dependency) rather than LitMotion, PrimeTween or DOTween. The animations are few, and the project prefers no new dependencies without a reason. (approved with the plan, 2026-12-01)


## Divergences
- **CC-018.1 — shaders are hand-written URP HLSL, not Shader Graph** (D6 said "URP Lit Shader Graph"). Same lighting model (one directional light, no shadow maps, HDR emission); written as code so agents can write and review them. Agreed by Ronan, 2026-12-01. See [ADR-008](../decisions/ADR-008-neon-board-rendering.md).
- **CC-018.1 — the look-dev app is its own package** (`com.catharticcolours.game.lookdev`), built by `CatharticColours.Build.LookDevBuild`, so it installs beside the game without touching it or its save. Screenshots are taken over adb, because the project has no screen capture module.
- **CC-018.1 — size by style, not only scale** (Ronan, 2026-12-01, changes D4's "size stays as scale"): Small solid, Medium outline, Large lit with a glowing edge, still scaled by size; every block pulses slowly. Look A with the neon palette. Spiked as looks D and E in [ADR-008](../decisions/ADR-008-neon-board-rendering.md); Ronan chose D.
- **CC-018.1 — the indicator is a size-aware ping, not a hollow outline** (Ronan, 2026-12-01). It must show what the new block will be and work for any size. It is neutral until CC-007, which picks the spawned colour in advance. See [ADR-008](../decisions/ADR-008-neon-board-rendering.md#the-indicator-third-and-fourth-spikes).
- **CC-018.2 — the grid drew in queue 2000** for one deliverable, so the old blocks (which wrote no depth) drew over its glow. CC-018.3 made tiles write depth and put the grid back in its shader's own queue.
- **CC-018.2 — TP-HUD-07 now checks the grid's `BoardStyle` values** (line colour, fill, widths, cell count), since there are no cells to tint; `ColorProfile.gridBackgroundColor` is unused. The test plan's wording was updated in CC-018.7.
- **CC-018.2 — "idle grid glow" is the grid's static glow**; it doesn't breathe. A pulse is a one-line change if wanted at the feel stop.
- **CC-018.2 — the background is refitted just before each camera render** as well as on layout changes, because the test screenshots reframe the camera.
- **CC-018.2 and .3 — one phone run for TP-DROID-15 after CC-018.3**, instead of a device build per deliverable (Ronan, 2026-11-20: device builds only where needed). Both change what draws on the phone; the check covers both.
- **CC-018.3 — a glow multiplier per size** (0.8, 1.0, 1.3) and two extra `BoardStyle` values (tile specular, halo size), because look D multiplies its glows by size; the ADR table alone wouldn't reproduce it.
- **CC-018.3 — the slow pulse and the ping run in the shaders** from one global time value, so nothing animates per tile on the CPU.
- **CC-018.3 — the key light is restyled in code** from `BoardStyle` (the scene's light was warm, intensity 1); the scene isn't edited.
- **CC-018.3 — the neutral ping uses a rounded-square outline** that no tile uses, pale grey, Small core, until CC-007. It sits at the tiles' depth, so neighbouring tiles hide the parts of its rings behind them.
- **CC-018.3 — the global `Block` MonoBehaviour is gone** with the jelly blocks, so the name-clash note in `CLAUDE.md` §3 is stale; flagged to Ronan rather than edited here.
- **CC-018.4 — merges reach the renderer through `MergeEffectsSystem`.** It runs after the step in the same frame and already consumes the merge events, so it passes each merge's cells to `GameRenderer.QueueMerge`; the renderer reads them on its next `Update` together with the new block state. The Core change is the one planned: `MergeEventComponent.From`.
- **CC-018.4 — 60 fps on phones only** (`Gameplay.FrameRate`, `Application.isMobilePlatform`), so the editor and the batchmode tests keep their own pacing.
- **CC-018.4 — a visual shrinking away stays drawn** until its animation ends, so after a merge the pool may make one extra visual the first time; CC-018.3's "a move makes no new visuals" test now allows one. Tests that check visual positions wait for `WaitForVisualsIdle` first.
- **CC-018.6 — the tier mapping.** Tier1 0.35, Tier2 0.55, Tier3 0.8, Tier4 1.0 strength; "heavy" feedback (shockwave ring, 14 instead of 5 particles, camera shake) starts at Tier3 (`juiceHeavyFromTier`). In Standard mode Tier3 is Large + Large, which clears both tiles and already drew a ring, so it isn't drawn twice. Tier1 still gets a small ripple, shaped particles and a light buzz as well as the pop, because the brief's "Tier 1 just the pop" applies to the heavy extras only.
- **CC-018.6 — effects start when the mover lands,** not at the key press, so the ripple, ring, particles and shake line up with the pop. The haptic is the exception and fires at once (responsiveness), once per move for the strongest tier.
- **CC-018.6 — `VIBRATE` permission:** no manifest is edited. The haptics code calls `Handheld.Vibrate()` (the fallback), which makes Unity add the permission. Not yet verified on an APK; the check is in CC-018.7's device build.
- **CC-018.6 — ripples are not part of `VisualsIdle`.** The shake and the game-over sequence are; the ripple is light only, and including it would add 0.8 s to every wait.
- **CC-018.6 — the game-over panel delay is 0.8 s from when the ending move lands,** with the dim and flicker inside it (about 0.92 s from the key press in all). `GameDriver.Move` waits for it when a move ends the game, so existing TP-OVER cases and the driver's waits are unchanged; `MoveWithoutSettling` exists for the tests that watch the sequence. A game that loads already over skips the sequence.
- **CC-018.6 — a new shader, `NeonParticle`,** for the shaped particles (additive and HDR, so Bloom picks them up), and a `_Brightness` property on `NeonHalo` for the dim. The "Juice" settings are in `BoardStyle`; haptics have a switch there, not yet in a settings screen.
- **PR review — Small and Medium styles swapped** (Ronan, 2026-12-01): Small tiles are now the dark-glass outline and Medium tiles solid, which reads less confusingly; scale, thickness and glow multiplier per size are unchanged. The neutral ping's core follows the Small style (an outline). Recorded as an amendment in [ADR-008](../decisions/ADR-008-neon-board-rendering.md).
- **CC-018.1 — found: the game runs at 30 fps on Android** (no `targetFrameRate`; Android's default is 30). CC-018.4 sets 60, since smooth slides need it. Recorded in ADR-008.

## Feature test plan
1. A new game in each mode: the neon grid, the tile shapes and the indicator look as chosen.
2. Move: tiles slide and land; a merge slides the mover into the target, shrinks it and pops the target; a clear shrinks both with a shockwave.
3. Fast swipes: no tile is left mid-animation or out of its cell.
4. Resume a full board: the tiles cascade in within 0.6 s.
5. Game over: the dim and flicker sequence, then the panel.
6. TP-DROID-15 passes on the phone; frame rate holds on the S23.

## Status log
- 2026-11-30: Planned
- 2026-12-01: Approved by Ronan (board only, no engravings, Bloom, 3D renderer); sub-issues #123-#129; follow-ups CC-055 to CC-059 (#118-#122)
- 2026-12-01: CC-018.1 spike done; Bloom 2.9 ms GPU on the S23 at 60 fps; waiting for Ronan's look choice (MANUAL 1)
- 2026-12-01: MANUAL 1 done: Look A with the neon palette, size style D, slow pulse, size-aware ping; ADR-008 Accepted
- 2026-12-01: CC-018.2 and CC-018.3 done; TP-DROID-15 passes on the S23 (30 blocks of the owner's resumed game, and a new game), after it was changed to measure the empty-cell colour on screen
- 2026-12-01: CC-018.7: test plan updated (TP-HUD-06, TP-HUD-07, TP-OVER-05 and the game-over cases; the feature's cases folded in)
- 2026-12-01: CC-018.6 done; feel stop (MANUAL 2): Ronan played build 9413 on the S23 and judged the feel right, so the BoardStyle timings stay as committed. TP-DROID-15 passed on that build; it carries the VIBRATE permission
- 2026-12-01: CC-018.5 done: resumed, restarted and preset boards cascade in diagonally from the bottom-left within 0.6 s
- 2026-12-01: CC-018.4 done: slides, merges, clears with a shockwave, appears and disappears, finished at once by a new move; 60 fps on phones
