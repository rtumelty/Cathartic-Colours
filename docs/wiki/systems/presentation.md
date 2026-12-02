# Presentation

## Purpose
Describes the MonoBehaviours and helpers that turn ECS state into what the player sees: `GameRenderer` (grid, tile visuals, camera, and the creation of the ECS singletons), the tile visual pool (`TileVisualPool`, since CC-018.3) and `PointsParticleSpawner` (score particles on a merge). For each, which ECS state it reads and what it writes. UI Toolkit layout is in [ui-layout.md](ui-layout.md). The look itself is decided in [ADR-008](../decisions/ADR-008-neon-board-rendering.md).

All paths are relative to the Unity project folder (`Cathartic Colours/`).

## Key files
| File | Role |
|---|---|
| `Assets/Scripts/Gameplay/GameRenderer.cs` | Grid, block visuals, camera, singleton creation |
| `Assets/Scripts/Gameplay/Board/TileVisualPool.cs`, `TileVisual.cs` | Makes, reuses and draws the tile visuals (since CC-018.3) |
| `Assets/Scripts/Gameplay/Board/TileMeshBuilder.cs`, `TileOutlines.cs`; `Assets/Scripts/Data/TileShape.cs` | Procedural bevelled tile meshes from one outline per shape; the neutral indicator's rounded-square outline |
| `Assets/Scripts/Gameplay/PointsParticleSpawner.cs` | Emits score particles (global namespace) |
| `Assets/Scripts/Gameplay/Dev/DevStateProbe.cs` | **Development builds only** (`#if DEVELOPMENT_BUILD \|\| UNITY_EDITOR`): the read-only state probe agents read over adb (CC-047.3, [test-automation](test-automation.md)). Starts itself only in development players |
| `Assets/Prefabs/GameManager.prefab` | Root object: `GameRenderer`, `GameInputHandler`, `SwipeDetector`; child `GameUI` |
| `Assets/Prefabs/ScoreParticles.prefab` | Placed visual |
| `Assets/Shaders/NeonGrid.shader`, `NeonBackground.shader` | The grid quad and the background gradient (since CC-018.2, [ADR-008](../decisions/ADR-008-neon-board-rendering.md)) |
| `Assets/Shaders/NeonTile.shader`, `NeonHalo.shader`, `NeonPing.shader`, `NeonShapes.hlsl` | Lit tiles with glow and a shared slow pulse, the glow behind each tile, the next-spawn indicator; shared outline-distance helpers (since CC-018.3) |

## How it works

### `GameRenderer`
`Assets/Scripts/Gameplay/GameRenderer.cs`. Serialised fields (prefab values, `Assets/Prefabs/GameManager.prefab`): `fallbackConfiguration` = `Default.asset`, `fallbackColorProfile` = `DefaultColorProfile.asset`, `boardStyle` = `DefaultBoardStyle.asset` (since CC-018.2), `cellSize` = 1, `cellSpacing` = 0.1.

**Lifecycle.** `Awake` registers `PresentationRegistry.ActiveGameRenderer`, caches `Camera.main` and loads fallback configuration if none ([configuration.md](configuration.md)). `Start` runs `SetupUI` (camera background colour from the colour profile, then `GameUIManager.SetupUI`) and `InitializeGame`. `OnEnable` subscribes to the UI events ([ui-layout.md](ui-layout.md)). `Update` runs `UpdateVisuals` then `UpdateUI` every frame. `OnDestroy` clears the static reference and runs `CleanUp`.

**Singletons.** `InitializeGame` creates the grid, game-state, score, game-mode and scoring-config entities, then the visual grid, then either `NewGameSetup.PlaceFirstIndicator` (CC-007) or `SaveGameManager.RestoreWorldState`. This is documented in [configuration.md](configuration.md#starting-a-game) and [ecs-frame-order.md](ecs-frame-order.md#singletons) and is not repeated here. `RestartGame` = `CleanUp` + `InitializeGame`.

**Neon look (since CC-018.2).** `SetupLook` (in `Start`) builds what lasts for the whole scene from `BoardStyle`: a background quad (`NeonBackground`, a gradient with a vignette) parented to the camera near its far plane and refitted to the view in `UpdateCamera` and before each camera render; a global Bloom `Volume` with a runtime profile; and post-processing on the main camera. `DestroyLook` (in `OnDestroy`) destroys them.

**Visual grid.** One quad named `NeonGrid` (`GameRenderer.GridObjectName`) drawn by `NeonGrid.shader`, which draws every line and its glow. `CreateVisualGrid` makes it on the first game and on later games only resizes it and resets its material values (cell count, origin, pitch = `cellSize + cellSpacing`, and the colours and widths from `BoardStyle`), so a restart never stacks grids (CC-029). The quad sits at z = 0 and reaches 1.5 units past the outer lines for the glow.

**Key light (since CC-018.3).** `SetupLook` also restyles the scene's directional light from `BoardStyle` (rotation, colour, intensity, no shadows), or creates one if the scene has none; the tile shader is lit by this main light only.

**Tile visuals (`UpdateVisuals`, every frame, since CC-018.3).**
1. Writes the game time once to the global shader value `_NeonTime` (`TileVisualPool.SetTime`); every tile's slow pulse and the indicator's animation run in the shaders from it, so nothing animates per tile on the CPU.
2. Builds an `EntityQuery` for `BlockComponent` and copies the entity and component arrays.
3. For each block entity, takes its `TileVisual` from the dictionary, or acquires one from the pool (`TileVisualPool.Acquire`; a visual is a root object with a tile mesh, a halo quad and a ping quad).
4. `TileVisualPool.Apply` moves it to `CellCentre(x, y)` (z = -1) and, only if something changed, sets its look. A block draws as a **tile**: the mesh for its colour's shape (`BoardStyle.ShapeFor`, one mesh per shape built on first use), scaled by its size's width and depth, with its size style (body tint, face glow, edge glow, halo strength; Small dark glass with a bright outline, Medium solid, Large lit; Small and Medium swapped at Ronan's review) set through a reused `MaterialPropertyBlock`, plus a halo behind it. The colour is `ColorProfile.GetColor(block.Color)`.
5. Any dictionary entry whose entity no longer has a block leaves the dictionary and animates away (below); the animator returns it to the pool when it ends.

**Motion (since CC-018.4, feature D7).** `BoardAnimator` (`Assets/Scripts/Gameplay/Board/BoardAnimator.cs`) runs it; each visual carries a `TileMotion` (pure timed tracks on `Time.time`: move, landing squash, scale, flash, flip, a look to switch to part-way, and "back to the pool at the end"), eased by `Easing` (`Easing.cs`, in-house: linear, out-cubic, in-cubic, out-back). `UpdateVisuals` compares `GameStateComponent.MoveCount` with the count it drew last; when a move has happened it first **finishes every running animation at once** (`FinishAll`), then plans the move's animations from what changed:
- a block in a new cell **slides** there (`slideSeconds` 0.12, ease out) and squashes a little on landing;
- a **merge**: `MergeEffectsSystem` queues the mover's and target's cells (`MergeEventComponent.From`, `Position`) with `GameRenderer.QueueMerge` after the step, and the renderer reads them on its next `Update` with the new state. The mover's visual (its entity is gone) slides into the target cell and shrinks away; the target keeps its old look until the mover arrives, then switches and pops from its old width with an overshoot and a white flash;
- a **clear** (the target is gone too): the target shrinks once the mover arrives and a shockwave ring (a halo quad drawn as a ring, pooled) spreads from its cell;
- a **new block** (spawn) grows in from nothing with an overshoot, flips in and flashes, once the slides have landed; the **indicator turning into a block** does the same at once; a new or moved indicator restarts its ping reveal;
- anything else removed shrinks away while its glow flares.
A new or resumed board (no move yet) **cascades** (since CC-018.5, D8): every tile grows in, but each one waits for its cell, `CascadeTiming.Delay` (`Assets/Scripts/Gameplay/Board/CascadeTiming.cs`, pure and allocation-free). It is a diagonal sweep from the bottom-left cell, `(x + y) * step`, with `step` = `cascadeStepSeconds` (0.025) shortened on big boards to `(cascadeCapSeconds - appearSeconds) / (width + height - 2)`, so the last tile has finished appearing within `cascadeCapSeconds` (0.6) on any board size. The step is 0 on a 1 x 1 board or when the cap is shorter than the appear. Spawns after a move are not delayed this way, and a move made during a cascade finishes it at once like any other animation (`FinishAll`). `CleanUp` finishes everything before a restart. `GameRenderer.VisualsIdle` is true when nothing animates; the probe reports it as `view.animating` and `GameDriver.WaitForVisualsIdle()` waits for it. All timings are `BoardStyle` values ([configuration.md](configuration.md)).

**Juice (since CC-018.6).** Presentation-only extras on top of the motion, each with an on/off switch and its tuning values in `BoardStyle` under the header "Juice (CC-018.6)" ([configuration.md](configuration.md)). `UpdateVisuals` plays a move's merges (`PlayMergeJuice`) once the move's slides are planned; every effect starts at `landed` (when the mover arrives), not at the key press. `MergeEffectsSystem` now hands `QueueMerge` the merge's tier and result colour as well as its cells.
- **Tier mapping** (`MergeJuice`, pure): Tier1 0.35, Tier2 0.55, Tier3 0.8, Tier4 1.0 strength (a merge without a tier counts as Tier1). Ripple reach and brightness, and the haptic's length and amplitude, scale with it. "Heavy" feedback starts at `juiceHeavyFromTier` (3, so Tier3 and Tier4): the shockwave ring, 14 instead of 5 particles, and the camera shake. In Standard mode Tier3 is Large + Large, which clears both tiles and already drew its own ring, so a clear's ring is not drawn twice (`shockwaveCells`); in Advanced Color Merge, Tier3 (Large + the missing Medium primary) and Tier4 get the ring. `tierFeedbackEnabled` off treats every merge as Tier1.
- **Grid ripple** (`GridRipples`, `NeonGrid.shader`): a fixed set of four slots, two `float4` arrays (`_RippleA`: centre in grid units, start time, reach in cells; `_RippleB`: strength, seconds, front width) handed to the grid's `MaterialPropertyBlock` only when a ripple starts or ends, so nothing allocates per frame. The shader adds a travelling bright front to the line and glow brightness, timed against the shared `_NeonTime` clock (`Time.time`). With every slot busy the oldest is replaced. Ripples are not part of `VisualsIdle` (they are light only; they can still be fading when a screenshot is taken).
- **Camera shake** (`CameraShake`, pure): offsets the camera from its rest position with a decaying wobble. `GameRenderer` remembers the rest position when a shake starts, sets `rest + offset` each frame and puts the camera back on `rest` exactly when it ends. `UpdateCamera` during a shake moves the rest position, so a layout change never leaves the camera off the layout; the background quad is parented to the camera, so it needs no refit. The shake is part of `VisualsIdle`, and a new move or a restart ends it at once.
- **Shaped particles** (`ShapedParticles`, `NeonParticle.shader`): one `ParticleSystem` per tile shape, made in code on the shape's first burst. It renders its particles in Mesh mode with a flat mesh of the shape's outline (`TileOutlines`, filled with a fan) and an additive HDR material, so they glow through Bloom. A burst emits particles one at a time with their own position, velocity, colour, size and spin (a small xorshift, not `UnityEngine.Random`), so it allocates nothing once its system exists. The shape and colour are the merge's result colour (a clear's `None` counts as White). The bursts wait for the merge to land. The points digits from `PointsParticleSpawner` are unchanged.
- **Haptics** (`Haptics`): `Haptics.Pulse(ms, amplitude)` once per move, for the strongest tier of the move. Android only: `VibrationEffect.createOneShot` through `AndroidJavaObject` on API 26 and later with amplitude control (cached effects), a plain timed vibrate below that, and `Handheld.Vibrate()` if anything throws. Everywhere else, and in the editor, it only counts the pulse. The `VIBRATE` permission comes from the `Handheld.Vibrate()` call in the Android build, which Unity detects and adds to the manifest (no custom manifest exists); check it with the first APK built after CC-018.6 (`aapt2 dump permissions`).
- **Game over** (`GameOverSequence`, pure timings): when `GameState.GameOver` turns true, from the moment the ending move has landed, the tiles dim one by one along the diagonals from the bottom-left (`gameOverDimSpreadSeconds` 0.35, each taking 0.25 s down to level 0.2, through the tile and halo `_Brightness` and the ping's intensity) and the grid flickers and settles at level 0.15 (through the grid's `_Intensity`). The game-over panel waits for `gameOverPanelDelaySeconds` (0.8 s): `GameRenderer.GameOverPanelReady` is false until then, and `GameUIManager.UpdateGameState` only shows the panel when it is true (the status label says "Grid Full!" at once). The sequence counts as animating (`VisualsIdle`, the probe's `view.animating`) until it ends, which is never before the panel shows. A game that loads already over (the resumed save has `gameOver` set) shows the panel and the final dim straight away, with no sequence. A restart, which finds `GameOver` false again, puts every tile and the grid back to full brightness.

**Frame rate (since CC-018.4).** `Gameplay.FrameRate` sets `Application.targetFrameRate` to 60 on phones at start-up (Android's default is 30). The editor and desktop keep their own pacing.

**The indicator (since CC-018.3).** A block with `IsNextColorIndicator` draws as the **ping**: on a quad 1.6 cells wide, a dim, flat Small core with three thin rings spreading out to 1.45 cells and fading, When it appears or moves to a new cell, a bright ring bursts out and it flashes for 0.35 s (`_RevealStart` is set once per reveal). Since [CC-007](https://github.com/rtumelty/Cathartic-Colours/issues/19) the indicator's `BlockComponent.Color` is the colour it will become, and `TileVisualPool.ApplyPingLook` draws the ping as the incoming tile: the colour's shape (`BoardStyle.ShapeFor`, the outline in `_Verts`), its render colour, the size's width and the size's style (`PingCoreStyle`: Small outline, Medium solid, Large lit). Each ping has its own property block (read, changed, written back), so a reveal keeps the look. A **wildcard** indicator (White, from a save made before CC-007) keeps the neutral look: pale grey (`BoardStyle.pingColor`) in a rounded-square outline no tile uses (`TileOutlines.IndicatorOutline`). `TileVisual.Shape` is the shown shape (null when neutral) and `TileVisual.PingColour` the ping's colour, for tests.

**Sizes.** Width as a fraction of the cell: Small 0.52, Medium 0.70, Large 0.88; depth 0.7, 1.0 and 1.35 times the tile depth. All values are in `BoardStyle` ([configuration.md](configuration.md)).

**Camera.** `SetupUI` sets `mainCamera.backgroundColor` once. The scene camera is orthographic, clear flags solid colour, size 5 (`Assets/Scenes/Gameplay scene.unity`). `UpdateCamera(headerHeight, footerHeight)` re-fits size and position when the UI reports a layout change; the maths is described in [ui-layout.md](ui-layout.md#layoutobserver-and-the-camera).

**Cleanup.** `CleanUp` destroys all block entities, the cached game-state and score entities, and the `GridConfigComponent`, `GameModeComponent` and `GameRulesComponent` entities, then destroys every visual object and clears the dictionary, The entity part runs only if `InitializeGame` has created the entities (`entitiesCreated`) and `World.DefaultGameObjectInjectionWorld` is non-null and created, so `OnDestroy` after world disposal or before initialisation skips it (CC-025); the visual cleanup always runs.

### `PointsParticleSpawner`
`Assets/Scripts/Gameplay/PointsParticleSpawner.cs` (global namespace). `Awake` registers `PresentationRegistry.ActivePointsParticleSpawner`; `OnDestroy` clears it. `MergeEffectsSystem` calls `Emit(points, mergeColor, worldPosition)` once per `MergeEventComponent` (points are carried on the event), with the world position computed from the grid position and `GameRenderer.cellSize`/`cellSpacing`, pushed back in z by 5. If the spawner or renderer is missing it skips the effect but still destroys the event (`Assets/Scripts/Gameplay/MergeEffectsSystem.cs`, Presentation assembly since CC-002).

`Emit` branches on `spawnMode`:
- `Text`: `SpawnPoints` splits the points into digits and emits one particle from `digitParticleSystems[digit]` per digit, spaced `particleWidth * spacingMultiplier` apart and centred if `centerAlignment`. Skips if `points <= 0`.
- `ParticleCount`: `SpawnBlobParticles` emits `max(1, points / pointsPerBlobParticle)` particles from `blobParticleSystem`, with start colour from `ColorProfile.GetColor(mergeColor)`; a `None` colour (the Advanced Color Merge White Large clear, whose result colour is `None`) is drawn as `White` instead of the profile's transparent `None` (since CC-032).

Current wiring: `ScoreParticles.prefab` has `spawnMode: 1` (`ParticleCount`); the scene instance (named `BlobParticles`) overrides `blobParticleSystem` and `pointsPerBlobParticle` = 2 and `InitialModule.startLifetime` = 0.6 (`Assets/Scenes/Gameplay scene.unity`). All ten `digitParticleSystems` slots in the prefab are empty (`fileID: 0`). Since CC-032 `Text` mode skips an unassigned digit system (one warning, then silent) instead of throwing, and the stale serialised fields (`particleSystem`, `minAngle`, `maxAngle`, `minSpeed`, `maxSpeed`) were removed from the prefab. The prefab on its own still has no `blobParticleSystem`; the scene instance supplies it, and a missing one is skipped.

### ECS state read and written, per component
| Component | Reads | Writes |
|---|---|---|
| `GameRenderer` | `BlockComponent` (all, per frame); `GameStateComponent` and `ScoreComponent` (via cached entities, per frame, for the UI); `GameManager.ActiveConfiguration`, `ActiveColorProfile` | Creates `GridConfigComponent`, `GameStateComponent`, `ScoreComponent`, `GameModeComponent` and `GameRulesComponent` (`InitializeGame`, via `GameRulesComponent.From`); draws tiles through `TileVisualPool`; calls `NewGameSetup.PlaceFirstIndicator` (Core) for a new game's first indicator, which draws its colour from the game's random state (CC-007); destroys blocks and singletons (`CleanUp`); `GameManager.TakeResumeRequest()` (the menu's resume choice) |
| `PointsParticleSpawner` | none (receives points, colour and position from `MergeEffectsSystem`); `ColorProfile` colours | none |

### Prefabs, materials and shaders
| Item | Path | Notes |
|---|---|---|
| Merge particles (CC-018.6) | `Assets/Shaders/NeonParticle.shader` | Additive HDR shader for the shaped merge particles; the systems and meshes are made in code |
| Score particles | `Assets/Prefabs/ScoreParticles.prefab` | `PointsParticleSpawner` plus a `ParticleSystem` (default particle material) |
| Game manager | `Assets/Prefabs/GameManager.prefab` | See Key files |

### Draw order (CC-049)
- **Since CC-018.3:** tiles are opaque and write depth (`NeonTile`, queue 2000), so they hide whatever is behind them whatever order things draw in. The grid (`NeonGrid`, additive, Transparent-10), halos and the ping draw after the opaque queue with depth testing, so the grid's glow is hidden behind tiles. `BlockRenderOrderTests` (EditMode) checks these queues, and TP-DROID-15 checks the screen on the phone.
- **History (CC-049):** the old jelly blocks wrote no depth, so on Android a resumed game drew the grid cells over them; the blocks' material was moved to queue 2450 to force the order. CC-018.2 briefly forced the grid quad into queue 2000 for the same reason. Both workarounds are gone.

## Interactions with other systems
- Reads ECS state and creates singletons: [ecs-frame-order.md](ecs-frame-order.md), [configuration.md](configuration.md).
- Driven by state and events only: `MergeEffectsSystem`, a Presentation-group system, turns merge events into particles (using `GameRenderer.cellSize`); see [ecs-frame-order.md](ecs-frame-order.md) and [merge-rules.md](merge-rules.md).
- UI text, panels and camera fitting: [ui-layout.md](ui-layout.md).
- Resume restores block entities that this system then draws: [save-system.md](save-system.md).

## Known issues
- A reduce-motion setting for the shake and the cascades is planned. [CC-058](https://github.com/rtumelty/Cathartic-Colours/issues/121)
- `GameRenderer` still builds a new `EntityQuery` and arrays every frame (the per-block `MaterialPropertyBlock` and visual creation went in CC-018.3); profiling is planned. [CC-017](https://github.com/rtumelty/Cathartic-Colours/issues/29)
- Dead ECS code ([CC-024](https://github.com/rtumelty/Cathartic-Colours/issues/36)) was removed in CC-006.3.

## Related test cases
- [HUD](../test-plan.md#gameplay-hud-hud): TP-HUD-02 (camera fit), TP-HUD-06 (move, merge and juice feedback, by eye), TP-HUD-07 (neon grid), TP-HUD-08 (tile look), TP-HUD-09 (fast moves).
- [Android build](../test-plan.md#android-build-droid): TP-DROID-15 (every block drawn, on resume and in a new game, CC-049).
- [Color Merge](../test-plan.md#color-merge-mode-cm): TP-CM-04 (white clear particles). [Advanced Color Merge](../test-plan.md#advanced-color-merge-mode-acm): TP-ACM-07 (white clear particles, CC-032). [Game over](../test-plan.md#game-over-over): TP-OVER-04 (restart), TP-OVER-05 (duplicate grid, CC-029), TP-OVER-08 (game-over sequence).
