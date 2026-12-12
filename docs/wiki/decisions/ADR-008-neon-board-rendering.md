# ADR-008 — How the neon board is drawn

| Field | Value |
|---|---|
| Status | Accepted (2026-12-01) |
| Date | 2026-12-01 |
| Roadmap id | [CC-018](https://github.com/rtumelty/Cathartic-Colours/issues/30) |
| Supersedes | — |

> **Note (2026-12-08, [CC-070](../features/CC-070-package-id.md)):** the app ids changed from `com.catharticcolours.game` to `com.eggspree.colors` (Egg Spree Games, Ronan's Google Play account). This page uses the new ids; the decision is unchanged.

## Context
CC-018 replaces the prototype board (a cube per cell, jelly spheres, no motion) with a dark neon board: glowing grid lines, thick bevelled tiles with a silhouette per colour, glow, and code-driven animation ([feature page](../features/CC-018-neon-board.md)). Ronan decided the main lines on 2026-12-01: URP Bloom for the glow (D5), the Universal (3D) Renderer with one directional light and no shadow maps (D6), procedural meshes and in-house tweens (D2), and a `BoardStyle` ScriptableObject for every tunable value (D3).

Open before CC-018.1:
1. Can a full-screen Bloom pass hold 60 fps on the target phone (Galaxy S23, Adreno 740, Vulkan)?
2. Do the depth and opaque texture copies (both requested in `UniversalRP.asset`) cost anything, and does anything need them?
3. How are the tile and grid shaders written, and how are the tile meshes made?
4. Which look: how much of the tile body is lit colour, and how much is glow?

Constraints: Android first; no new dependencies without a reason; everything an agent can build and test from the command line; release builds don't carry dev tools.

## The spike
- **Look-dev scene** `Assets/Scenes/Dev/LookDev.unity` (not in the game's build list). One object with `Gameplay.Dev.LookDevBoard` (Presentation, compiled only in the editor and development builds), which builds the whole scene in code: camera, light, Bloom volume, background, grid and a 5x5 board with every colour in Large, Medium and Small, plus the indicator.
- **Look-dev app.** `CatharticColours.Build.LookDevBuild.CommandLine` builds it as its own app, `com.eggspree.colors.lookdev` ("CC Look-dev"), so it installs beside the game and never touches the game or its save. Frame timing stats are on for this app only. Command:
  `Unity.exe -batchmode -quit -projectPath "Cathartic Colours" -buildTarget Android -executeMethod CatharticColours.Build.LookDevBuild.CommandLine -logFile <log>` (first build 14 min, then about 6 min).
- **On start** the app runs a benchmark: four settings, 3 s warm-up and 8 s (480 frames) measured each, with the GPU time from `FrameTimingManager`, logged to logcat under `LOOKDEV`. Then it shows each look for 5 s, and a script takes a screenshot over adb (`screencap`; the project has no screen capture module). After that, taps cycle the looks (middle), Bloom (top fifth) and the texture copies (bottom fifth), with the numbers on screen.

## Measurements (Galaxy S23, SM-S911B, Adreno 740, Vulkan, 1080x2340, 60 fps target)
Look B (the strongest glow; every look costs the same to draw). Second run, after the halo and bevel changes, 2026-12-01.

| Bloom | Depth and opaque copies | Frame rate | Frame time p95 | GPU time avg (p95) |
|---|---|---|---|---|
| off | on (today's setting) | 59.9 | 16.69 ms | 2.20 ms (2.22) |
| on | on | 59.9 | 16.69 ms | 3.35 ms (3.36) |
| **on** | **off** | **59.9** | **16.69 ms** | **2.88 ms (2.90)** |
| off | off | 59.9 | 16.69 ms | 1.74 ms (1.75) |

The first run (before the changes) gave the same picture: 2.07 / 3.22 / 2.75 / 1.61 ms.

- **Bloom costs about 1.1 ms of GPU time** and holds 60 fps with a wide margin (2.9 ms of a 16.7 ms frame). No fallback to glow drawn in the shaders is needed.
- **The two texture copies cost about 0.5 ms** together. Nothing on the board reads them (no refraction, soft particles or depth effects), so CC-018.2 turns them off in `UniversalRP.asset`.
- **The game runs at 30 fps on Android today.** No script sets `Application.targetFrameRate`, and Android's default is 30. The look-dev app sets 60. Slides and pops need 60, so CC-018.4 sets it for the game (with the motion work it is for).

## Options

### Tile and grid shaders
- **A. Shader Graph (URP Lit graph with emission)**, as the plan said. Pros: editable in the editor by a technical artist. Cons: a `.shadergraph` is generated JSON that agents can't write or review reliably; per-part effects (edge glow from vertex colour) need custom nodes anyway.
- **B. Hand-written URP HLSL shaders** using URP's `Core.hlsl` and `Lighting.hlsl` (`GetMainLight`). Pros: short (about 100 lines each), reviewable in a diff, SRP Batcher compatible, no graph tooling. Cons: changes need a programmer; must keep up with URP's include files on upgrades.
- **Chosen: B.** Four shaders in `Assets/Shaders/`: `NeonTile` (lit: Lambert plus Blinn-Phong from the main light, small ambient, HDR emission that is stronger on the bevel and sides, plus flash and brightness inputs for animation), `NeonGrid` (the whole grid on one additive quad: lines in the gaps and round the border, with an exponential glow), `NeonHalo` (an additive radial glow quad: the contact glow behind each tile, later flashes and rings), `NeonBackground` (gradient with a vignette). This diverges from "URP Lit Shader Graph" in D6; the lighting model is the same (one real directional light, no shadow maps). **Needs Ronan's OK at the CC-018.1 stop.**

### Tile meshes
`Gameplay.Board.TileMeshBuilder` extrudes a 2D outline (`TileOutlines`, one per `TileShape`) into a slab with a 45° bevel round the front: front face inset by the bevel, bevel out to the full outline, straight sides, back face. Optional frame (hollow) for the indicator. Vertex colour red marks face (0), bevel (1) and sides (0.6) for the shader's edge glow. Corners sharper than 30° get hard edges; the circle's shade smoothly. Every outline is star-shaped round the centre, so faces are a fan. Meshes are built once per shape at start; size is the object's scale (width, and depth separately, so larger tiles are thicker). EditMode tests (`TileMeshBuilderTests`) check that each mesh is closed and wound outward, the bounds, corner counts and part marks.

### Shapes (D4)
Red circle, Green triangle, Blue square, Yellow star, Magenta plus, Cyan diamond, White hexagon (confirmed by Ronan, 2026-12-01). *Since CC-075 the colours have paint names ([ADR-012](ADR-012-paint-colour-names.md)) and each number kept its shape: Red circle, Yellow triangle, Blue square, Orange star, Purple plus, Green diamond, Rainbow hexagon.* The indicator is not a hollow square any more: see [The indicator](#the-indicator-third-and-fourth-spikes).

### Looks
| Look | Tile body | Glow | Grid | Screenshot |
|---|---|---|---|---|
| **A — Lit body, glowing edge** | solid colour, lit (bevels catch the light) | soft rim, weak halo | cool blue | ![Look A](ADR-008/look-A.jpg) |
| **B — Hot neon** | colour mostly emissive | strong; whole tile glows | violet | ![Look B](ADR-008/look-B.jpg) |
| **C — Dark glass, neon palette** | dark, tinted glass | bright neon outline only (the bevel and sides) | cyan | ![Look C](ADR-008/look-C.jpg) |

Look A with Bloom off, for comparison: ![Look A without Bloom](ADR-008/look-A_nobloom.jpg)

- Look C also tries a **"neon palette"**: blue, red, magenta and green lifted with a little white, because pure blue (0, 0, 1) glows far darker than yellow or cyan (visible in A and B). That would be a change to `DefaultColorProfile`'s colours, not to the shapes.
- **Thickness:** with the orthographic camera looking straight at the board, thickness reads only through the bevel's light and the glow on the sides. Tilts and flips in CC-018.4 will show it more; a slight perspective camera is CC-059.

### Ronan's first choice (2026-12-01)
- **Look A with Bloom**; B (hot neon) is too much. **C's colours** (the neon palette) read better, so they go into the colour profile.
- **Shapes:** fine, but **size doesn't read on a busy board** by scale alone. Try a style per size: Small solid, Medium outline, Large lit with a glowing edge.
- **HLSL shaders instead of Shader Graph:** agreed.
- **Every block pulses very slowly**; the indicator keeps its pulse (0.9 Hz).

### Size styles (second spike)
The same board in three looks, all with Look A's grid and Bloom and the neon palette, plus a busy board (sizes and colours drawn at random, shuffled). All blocks breathe together: brightness ±12% at 0.2 Hz (one cycle in 5 s). Cost unchanged (2.89 ms GPU with Bloom, copies off).

| Look | Small | Medium | Large | Tidy | Busy |
|---|---|---|---|---|---|
| **A** | Look A | Look A | Look A | ![A](ADR-008/size-A.jpg) | ![A busy](ADR-008/size-A_busy.jpg) |
| **D** | solid, flat glow | dark glass with a bright outline (look C's tile) | Look A (lit, glowing edge) | ![D](ADR-008/size-D.jpg) | ![D busy](ADR-008/size-D_busy.jpg) |
| **E** | solid, flat glow | hollow outline (a frame mesh, no face) | Look A | ![E](ADR-008/size-E.jpg) | ![E busy](ADR-008/size-E_busy.jpg) |

- D and E make the three sizes readable at a glance on the busy board; in A, Medium and Large are easy to confuse.
- D and E look almost the same; E (true hollow) lets the grid show through.
- **The indicator now looks like a Medium outline** (a square frame). With D or E it needs its own look, for example a dashed or corner-bracket frame, or a soft glowing dot.

### Ronan's size choice (2026-12-01)
**D** reads best: Small solid, Medium dark glass with a bright outline, Large lit with a glowing edge. *Amended at PR review (Ronan, 2026-12-01): Small and Medium swapped, so Small is the dark-glass outline and Medium is solid, which is less confusing on the board. The ping's core follows the Small style.*

### The indicator (third and fourth spikes)
The indicator is negative feedback: it shows where a block will appear, and that can force the player to change plans. Ronan's requirement: it must be **instantly readable**, and it must say **what the new block will be**, by shape, colour or ideally both.

- **Third spike:** five approaches, each drawn procedurally by `NeonIndicator.shader` from the tile's own outline (a polygon signed distance): brackets with a ghost of the tile, marching dashes, ping, hazard stripes, hologram. Shown for every colour, then the two favourites (brackets + ghost, ping) on a busy board.
- Both favourites had a flaw with sizes. The ping's resting outline looked like a Medium tile; the ghost looked like a Small tile but was sized like a Medium one. Only Small tiles spawn today, but that may change, so the indicator must work for any size.
- **Fourth spike, chosen: the size-aware ping** (Ronan, 2026-12-01). The centre is a dim, flat copy of the incoming tile in its size's own style (Small solid, Medium outline, Large lit with a bright edge), breathing at 0.9 Hz. Three thin rings in the tile's shape keep spreading from the tile out to 1.45 cells and fading, so even a still frame can't be read as a real tile. On a reveal a bright ring bursts out and the whole indicator flashes. The quad is 1.6 cells wide so the rings can cross onto neighbouring cells.
- **Before CC-007** the game picks a spawned block's colour only when it spawns, so the indicator can't know it yet. Until then the ping is **neutral**: pale grey, Small, with rings in a rounded outline that no tile uses. CC-007 ([#19](https://github.com/rtumelty/Cathartic-Colours/issues/19)) chooses the colour in advance; the ping then shows the colour and shape.

## Decision
- Bloom (URP post-processing, one global volume) for the glow: measured at 2.9 ms GPU per frame on the S23 with the copies off.
- Turn off the depth and opaque texture copies (CC-018.2).
- Hand-written URP HLSL shaders (option B) and procedural tile meshes from `TileMeshBuilder`.
- Look A with Bloom, the neon palette and the agreed shapes (Ronan, 2026-12-01).
- Size style D. These numbers become `BoardStyle`'s defaults in CC-018.3:

  | Size | Body tint | Face glow | Edge glow | Halo |
  |---|---|---|---|---|
  | Small | 0.15 | 1.2 | 1.5 | 0.2 |
  | Medium | 0.1 | 0.12 | 4.5 | 0.1 |
  | Large | 0.6 | 0.3 | 2.2 | 0.12 |

  All blocks breathe together: brightness ±12% at 0.2 Hz.
- The size-aware ping indicator, neutral until CC-007. Its rate (0.9 Hz), ring speed (0.55 per second), reach (1.45 cells) and reveal (0.35 s) become `BoardStyle` values too.

## Consequences
- Every tile, grid and glow value lives in a shader property, so `BoardStyle` can drive all of it with `MaterialPropertyBlock`s; one material per kind of object.
- Tiles write depth (opaque, queue 2000), so the CC-049 render-queue workaround and its test change in CC-018.3.
- The game's frame rate goes from Android's default 30 to 60 in CC-018.4.
- The look-dev scene and app stay as a dev tool for later look work (CC-055, CC-059).
- Shader edits need a programmer; the shaders are short and commented.
- The other indicator approaches stay in `NeonIndicator.shader` for the look-dev app only; CC-018.3 keeps just the ping in the game's shader.

## Amendment: the rainbow tile (CC-075.2, 2026-12-12)
CC-075 renamed the colours after paint ([ADR-012](ADR-012-paint-colour-names.md)) and Ronan decided that value 7, all three primaries, is a **rainbow** rather than white or paint's brown. One flat colour can't show a rainbow, so the tile and halo shaders gained a per-tile mode: `_Rainbow` 1 replaces the base colour with hue bands round the tile's centre that slowly drift (`_RainbowBands`, `_RainbowSpeed`, `_RainbowSaturation`, set once per game from `BoardStyle`). Everything else in this decision (lit body, HDR glow through Bloom, size styles, the pulse) applies unchanged. A still multi-colour face and a whole tile cycling one hue were considered: the first looks like a sticker beside the pulsing tiles, and the second looks like an Orange, Green or Purple tile at any instant. Rainbow bursts give each particle its own hue, and a Rainbow ring is near-white. This is a mode of the existing shaders, not a new pattern. See [presentation](../systems/presentation.md#the-rainbow-tile-since-cc-0752).

## Status
Accepted by Ronan, 2026-12-01: Look A with Bloom and the neon palette, the shapes, HLSL shaders, size style D, the slow pulse and the size-aware ping.
