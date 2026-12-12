# CC-075 — Mix colours like paint (red, yellow, blue) instead of light

| Field | Value |
|---|---|
| Issue | [#178](https://github.com/rtumelty/Cathartic-Colours/issues/178) (status and fields live on the [board](https://github.com/users/rtumelty/projects/1)) |
| Branch | `feature/CC-075-paint-colour-mixing` |
| PR | — |
| Sub-issues | CC-075.1 [#191](https://github.com/rtumelty/Cathartic-Colours/issues/191) · .2 [#192](https://github.com/rtumelty/Cathartic-Colours/issues/192) · .3 [#193](https://github.com/rtumelty/Cathartic-Colours/issues/193) · .4 [#194](https://github.com/rtumelty/Cathartic-Colours/issues/194) · .5 [#195](https://github.com/rtumelty/Cathartic-Colours/issues/195) · .6 [#197](https://github.com/rtumelty/Cathartic-Colours/issues/197) · bug found on the way: CC-083 [#196](https://github.com/rtumelty/Cathartic-Colours/issues/196) |
| Release | v0.0.2 (before [CC-076](https://github.com/rtumelty/Cathartic-Colours/issues/179) shaped Advanced Color Merge blocks and [CC-078](https://github.com/rtumelty/Cathartic-Colours/issues/181) onboarding) |
| Related | [ADR-012](../decisions/ADR-012-paint-colour-names.md) (paint names, superseded in part), [ADR-013](../decisions/ADR-013-palette-maps.md) (palette maps), [ADR-008](../decisions/ADR-008-neon-board-rendering.md) (neon board, amended for the rainbow tile), [merge-rules](../systems/merge-rules.md), [configuration](../systems/configuration.md), [presentation](../systems/presentation.md), [save-system](../systems/save-system.md), [test-automation](../systems/test-automation.md), [CC-056](https://github.com/rtumelty/Cathartic-Colours/issues/119) (tap popup, not landed) |

## Goal
- Every mode shows **paint** colours and mixes instead of light:

  | Bit value (unchanged) | Today | After CC-075 |
  |---|---|---|
  | 1 | Red | Red |
  | 2 | Green | Yellow |
  | 4 | Blue | Blue |
  | 3 (1+2) | Yellow | Orange |
  | 5 (1+4) | Magenta | Purple |
  | 6 (2+4) | Cyan | Green |
  | 7 (all three) | White | **Rainbow** (Ronan, 2026-12-11) |

- The help text and main-menu descriptions use paint names.
- Rules, recorded-game hashes, spawn bias and saves don't change. A game saved before the change resumes in the new colours.
- Why: players find paint mixing intuitive; Red + Green = Yellow surprises them. The 2026-12-11 design review found light mixing the main barrier to learning Color Merge.

## Today (verified on `develop` at `44200ca`, 2026-12-11)
- **Enum and helpers.** `Simulation/BlockColor.cs`: `None 0, Red 1, Green 2, Blue 4, Yellow 3, Magenta 5, Cyan 6, White 7` (byte). `Simulation/ColorBits.cs` works on bits only (`IsPrimary`, `IsSecondary`, `IsMissingPrimary`, `Combine`); its doc comment names Red/Green/Blue/White. The rules (`ColorMergeRules`, `AdvancedColorMergeRules`), spawn policies and `SpawnNeed` use bit values plus a few named members.
- **Size of a rename.** About 350 `BlockColor.<name>` references in 34 files: 13 in Scripts (Simulation 10, ECS components, `SaveData`, `BoardStyle`, `ColorProfile`, `GameRenderer`, `TileVisualPool`, `PointsParticleSpawner`, `DevStateProbe`, `LookDevBoard`, board animation) and 21 test files.
- **Notation.** Board strings use colour letters `R G B Y M C W` plus size `s m l` (`Tests/EditMode/TestBoards.cs`, `Tests/Support/BoardNotation.cs`, `Tests/EditMode/Core/BoardStepTestWorld.cs`), in hundreds of test boards (EditMode and PlayMode, e.g. `CascadeTests` uses `"Gs"`). The state probe emits the same letters (`DevStateProbe.ColorLetter`), and the test plan's notation paragraph defines them. The device-case scripts (`tools/device-cases/`) don't parse colour letters.
- **Render colours.** `Data/ColorProfile.cs`: a `BlockColorMapping[]` (enum value → `Color`); the asset `Assets/Data/Color Profiles/DefaultColorProfile.asset` stores the values as numbers: 1 (1, 0.15, 0.2), 2 (0.2, 1, 0.35), 4 (0.15, 0.35, 1), 3 (1, 0.92, 0.02), 5 (1, 0.2, 0.95), 6 (0, 1, 1), 7 (1, 1, 1). The code defaults are Unity's named colours. `GameRenderer.RenderColour` has a fallback switch by name.
- **Shapes.** `Data/BoardStyle.cs` has one serialized field per colour, named by colour: `redShape` Circle, `greenShape` Triangle, `blueShape` Square, `yellowShape` Star, `magentaShape` Plus, `cyanShape` Diamond, `whiteShape` Hexagon, read through `ShapeFor(BlockColor)`. Stored by field name in `Assets/Data/Board Styles/DefaultBoardStyle.asset`. `LookDevBoard` (dev only) has its own copy of the shape table and a hard-coded "neon palette" by name.
- **How a tile is drawn** (CC-018, [ADR-008](../decisions/ADR-008-neon-board-rendering.md)): `TileVisualPool.ShowAsTile` puts the render colour in `_BaseColor` of `NeonTile.shader` (lit body + HDR emission, Bloom) and `NeonHalo.shader`; the shared pulse comes from the global `_NeonTime`. One colour per tile; nothing in the shaders varies the hue across a tile.
- **Indicator.** Value 7 (and None) as an indicator is the *wildcard* (only from saves before CC-007) and draws as the neutral ping (`TileVisualPool.IsNeutralPing`). A rainbow indicator never exists.
- **Where value 7 shows as a tile:** Large tiles in Advanced Color Merge; the old pre-CC-007 wildcard block in resumed games. In Color Merge a mix plus its missing primary makes 7 and clears both at once, so 7 is never on the board there but its **particles and shockwave** are.
- **Merge effects.** `GameRenderer.FlushMerges` (around line 800): a clear's `None` result is drawn as value 7; the shockwave ring (`BoardAnimator.Shockwave`) and the shaped particle burst (`ShapedParticles.Burst`, one colour per burst, per-particle emit) take `RenderColour`. The older `PointsParticleSpawner` (via `MergeEffectsSystem`) also emits blob particles in the profile colour, with the same `None`→7 rule.
- **Help text.** `GameUIManager.UpdateInstructions` (line ~181): Color Merge "Combine primary colors / (R+G=Yellow, R+B=Magenta, G+B=Cyan) / Secondary + missing primary = White (clears)"; Advanced Color Merge "… Large secondary + missing medium primary -> White / White + White → Clear". `MainMenuController.UpdateGameModeDescription` (line ~268) also says "White". Standard's text names no colours.
- **CC-056 tap popup:** not landed; nothing to change.
- **Saves:** `SaveData.BlockSaveData.color` is a `BlockColor` written by `JsonUtility`, i.e. as an integer. No `Enum.Parse` or `ToString()` of a colour anywhere. Names never reach a save.
- **Recorded games:** `RecordedGamesTests` hash bytes (boards, results, events, random state) into FNV-1a; `recorded-games.txt` holds only mode, spawn, seed, moves and hash. Unaffected by names or render colours.
- **Pixel checks:** TP-DROID-15 only checks that a cell with a block differs from an empty cell; a rainbow tile passes.
- **Wiki naming colours:** `merge-rules` (23 mentions), `configuration` (colour profile table and asset values), `presentation` (particles, `None`→White), `save-system` (indicator colours), `test-automation`, ADR-008 (shape list), `CC-018`/`CC-035` feature pages (history; left as they are), and the test plan: the notation paragraph and the Color Merge, Advanced Color Merge, Standard, HUD and Save cases (TP-CM-02, -04, -05, -07, -08; TP-ACM-04…11; TP-STD-11; TP-HUD-06 and TP-HUD-08, the shapes; TP-SAVE-12, TP-SAVE-14). Some automated case names contain "White" in the old wildcard sense (TP-MENU-05, TP-MENU-07, TP-STD-03, TP-CM-06, TP-OVER-07, TP-SAVE-03).
- **Look-dev app** (`com.catharticcolours.game.lookdev`, CC-018.1) uses its own drawing code, not `TileVisualPool`, so it isn't a faithful palette preview any more.

## Decisions
- **D1 — Rename the enum to the paint names** (Ronan, 2026-12-11; [ADR-012](../decisions/ADR-012-paint-colour-names.md)). `Red 1, Yellow 2, Blue 4, Orange 3, Purple 5, Green 6, Rainbow 7`. Notation letters become `R Y B O P G A` (`A` for all three, since `R` is Red). Done first and alone (CC-075.1), with no visual change, so the hashes and the whole suite prove it changed nothing.
  - The trap: **Green moves from value 2 to 6.** Names and notation are converted by one-pass, value-keyed scripts, never by sequential search and replace. `BoardStyle`'s shape fields are renamed and the asset's YAML keys rewritten in the same commit; `[FormerlySerializedAs]` is not used, because the old key `greenShape` would bind straight to the new `greenShape` (value 6).
  - `ColorBits` keeps its bit-based helpers; "secondary" becomes "mix" in comments and text only where it reads better. Method names stay (`IsPrimary`, `IsSecondary`).
  - Rejected: keeping the light names with a display map (code and screen disagree for every later feature); neutral bit names (as wide, harder to read).
- **D2 — Rainbow tile: hue bands that drift** (Ronan, 2026-12-11).
  - `NeonTile.shader` and `NeonHalo.shader` get a per-tile `_Rainbow` (0 or 1) and shared `_RainbowBands`, `_RainbowSpeed`, `_RainbowSaturation`. With `_Rainbow` 1 the base colour is replaced by a hue that varies across the face (by angle round the tile's centre, in object space, so it turns with the tile) and slowly drifts with `_NeonTime`. Lighting, glow levels, flash, pulse and the game-over dim work as for any tile.
  - At any instant the tile shows several hues, so it is never mistaken for an Orange, Green or Purple tile. `_RainbowSpeed` 0 makes it still.
  - The halo uses the same hue sweep, so the glow behind it is rainbow too.
  - **Particles:** a Rainbow burst (shaped particles and the older blob particles) gives each particle its own hue, spread evenly round the hue circle from a random start, through the existing per-particle emit. The clear in Color Merge and the White + White clear in Advanced Color Merge therefore burst in rainbow.
  - **Shockwave ring:** a bright, near-white ring for Rainbow (the ring is brief and a clear's flash reads as "light"). Your call at PR review if you'd rather have it rainbow (MANUAL 2).
  - Values live in `BoardStyle` (new "Rainbow tile" header): bands, drift speed, saturation. The render colour of value 7 in `ColorProfile` stays (white) as the fallback and for any UI that needs one colour.
  - A pure helper (`RainbowHue`, Presentation) gives the particle hues and the "is this a rainbow colour" check (`value == 7`, never `None`), so the renderer, particles and tests agree.
  - The wildcard indicator (value 7 as an indicator) stays the neutral ping.
  - Recorded in an amendment section of ADR-008 (a per-tile shader mode, not a new pattern).
- **D3 — Palette chosen from a phone comparison sheet** (Ronan, 2026-12-11).
  - An EditMode test guards the profile: the OKLab distance between every pair of non-None render colours is at least a threshold (start at 0.10, calibrated by the session from the candidates and recorded here), with orange–red, orange–yellow and yellow–green reported by name on failure. Value 7 is excluded (it is drawn as rainbow).
  - The session prepares **2 or 3 candidate palettes** (each a `ColorProfile` asset or an override), all passing the test. Starting point for candidate A: Red (1, 0.12, 0.18), Yellow (1, 0.88, 0.1), Blue (0.15, 0.35, 1), Orange (1, 0.48, 0.05), Purple (0.62, 0.2, 1), Green (0.15, 1, 0.3). Other candidates vary orange (towards amber) and red (towards crimson), the risky pairs.
  - The sheet: on the phone, in the real game renderer, a staged Advanced Color Merge board with every colour at every size plus a Rainbow Large, and a staged Color Merge board, screenshotted under Bloom per candidate, with a deuteranopia/protanopia simulation of each screenshot beside it for information (shapes are the colour-blind cue; not a pass/fail). Put together into one comparison sheet, like the CC-059 FOV sheet.
  - You pick (MANUAL 1). The pick goes into `DefaultColorProfile.asset` and the `ColorProfile` code defaults.
- **D4 — Shapes stay keyed by value.** Red circle, Yellow triangle, Blue square, Orange star, Purple plus, Green diamond, Rainbow hexagon: each value keeps today's shape. CC-076 redesigns the Advanced Color Merge shapes next, so no shape work here.
- **D5 — Help text.** Proposed wording (US "color" spelling, as the UI uses today):
  - Color Merge (in-game): "Mix colors like paint / (Red+Yellow=Orange, Red+Blue=Purple, Yellow+Blue=Green) / Mix + its missing color = Rainbow (clears)".
  - Advanced Color Merge (in-game): "Small same color → Medium / Medium different colors → Large mix / Large mix + its missing Medium color → Rainbow / Rainbow + Rainbow → Clear".
  - Main menu: Color Merge "Mix colors like paint.\nMix + its missing color = Rainbow (clears)"; Advanced Color Merge "Merge by size and color.\nBuild up to Rainbow blocks, then clear". Standard unchanged.
  - You can change the wording at review of CC-075.4.
- **D6 — Test names.** Case methods about the all-three tile are renamed (`TP_ACM_06_…MakesWhite` → `…MakesRainbow`, `TP_ACM_07_TwoLargeWhiteBlocksClear` → `…TwoLargeRainbowBlocksClear`). Names using "White" for the old wildcard block or indicator (TP-MENU-05, TP-MENU-07, TP-STD-03, TP-CM-06, TP-OVER-07, TP-SAVE-03) are renamed to say "Wildcard" or "Indicator" in the same pass, so no "White" is left in code. The test plan's "Automated" lines are updated in the same commit.

## Amendment: paint and light as a setting (approved by Ronan, 2026-12-12)
Ronan picked **palette candidate C** (lemon yellow, deeper green) from the phone sheet, and asked for paint or light colours to be a **setting**, with palette maps instead of paint names in code ([ADR-013](../decisions/ADR-013-palette-maps.md)). His answers (2026-12-12): value 7 is the rainbow tile in both schemes; paint is the default; the toggle's place and storage are decided in the menu overhaul (CC-055), not here; test letters stay `R Y B O P G A`.

This replaces D1's naming and deliverables CC-075.3 to CC-075.5 below; CC-075.1 and CC-075.2 stand as done.

### Revised deliverables
- **CC-075.3 — Neutral colour names in code (no visible change).** Risk High · Worker primary (a wide rename again, done like CC-075.1).
  - `BlockColor`: `PrimaryA 1, PrimaryB 2, PrimaryC 4, MixAB 3, MixAC 5, MixBC 6, All 7`. Every reference, `BoardStyle` shape fields and asset keys, `ColorProfile` defaults, `RainbowHue` (`IsRainbow` becomes value `All`), `LookDevBoard`, the probe. Test letters unchanged.
  - Tests: `ColorNamesTests` updated (each name has its value, letters still parse); save fixtures unchanged; full suites pass, hashes unchanged.
  - The work already done for the old CC-075.3 lands first, in its own commits: the CC-083 fix (the on-phone test app now includes the game's scenes, [#196](https://github.com/rtumelty/Cathartic-Colours/issues/196)), the OKLab distance test and the phone palette sheet.
- **CC-075.4 — Paint and light palette maps and the colour scheme setting.** Risk Medium · Worker Sonnet · Review primary.
  - `ColorProfile` gains a display name per value and holds both maps (`paintMappings` with candidate C's colours, `lightMappings` with the pre-CC-075 colours and light names) in the one `DefaultColorProfile.asset` (Ronan, 2026-12-12: no second asset, so no scene or prefab wiring, and saves are unaffected).
  - `ColorScheme` (`Paint`, `Light`) and a setting in `GameManager`, default Paint, that picks the active map; changing it restyles the board on the next frame. No menu control yet.
  - Tests: the OKLab distance test runs over both maps (light's closest pair today: 0.181); every map names and colours every value; switching the scheme restyles a staged board's tiles (PlayMode); full suites pass.
  - Device: none; the palette sheet already showed both palettes on the phone.
- **CC-075.5 — Colour names on screen from the active palette, and the test plan.** Risk Low · Worker Sonnet · Review primary (player-facing text).
  - Help text and menu descriptions (D5 wording for paint) are built from the active map's names, so light shows "Red+Green=Yellow" and paint "Red+Yellow=Orange"; the all-three colour is "Rainbow" in both.
  - Test plan: colour wording for paint (the default), plus a case per scheme for the help text; PlayMode tests that each mode's text matches each scheme.
- **CC-075.6 — Wrap-up** (was CC-075.5, unchanged). Risk Low · Worker Haiku.

### Tracking
- Sub-issues #193, #194 and #195 are retitled to the new CC-075.3 to .5, and a new sub-issue is made for CC-075.6.
- A note on [CC-055](https://github.com/rtumelty/Cathartic-Colours/issues/118): add the paint/light toggle to the menus and store the setting.

## Deliverables
Approval stop after each one, as usual.

### CC-075.1 — Rename the colours to paint names in code and tests (no visible change)
**Risk:** High · **Worker:** primary (no delegation): a wide rename where one name changes value; a mistake would pass quietly in places.
- D1 and D6: the enum, every reference, `ColorBits` comments, `BoardStyle` fields and asset keys, `ColorProfile` code defaults' names, `GameRenderer.RenderColour` fallback, `LookDevBoard` tables, the notation letters (`TestBoards`, `BoardNotation`, `BoardStepTestWorld`, every test-board string), the probe letters, and test method names.
- One-pass, value-keyed conversion scripts (kept out of the repo; described on this page under Divergences if they differ). Grep afterwards for any `Magenta`, `Cyan`, `White` and light-sense `Green` left in code and tools.
- ADR-012 accepted.
- **Tests:**
  - EditMode (new, `ColorNamesTests` in Simulation.Tests): each enum name has its byte value (Red 1, Yellow 2, Blue 4, Orange 3, Purple 5, Green 6, Rainbow 7); each notation letter parses to that value and formats back; `BoardStyle.ShapeFor` gives each value today's shape (2 Triangle, 3 Star, 5 Plus, 6 Diamond, 7 Hexagon …), read from the real `DefaultBoardStyle.asset`.
  - EditMode: a save fixture written before the change (JSON with colour integers 1–7, including a value-7 indicator) restores to the same values (`SaveRestoreTests`).
  - The full EditMode and PlayMode suites pass; `RecordedGamesTests` hashes unchanged.
- **Device:** none. Nothing looks different.
- **Pages:** ADR-012; merge-rules (names/values table, every colour name), configuration (shape fields, colour profile table), presentation, save-system, test-automation (notation and probe letters); the test plan's notation paragraph and Automated lines. Colour *descriptions* of what a tester sees change in CC-075.4 with the help text, since the screen still shows light colours until CC-075.3.

### CC-075.2 — The rainbow tile, halo and particles
**Risk:** Medium · **Worker:** Sonnet · **Review:** primary
- D2: `_Rainbow` mode in `NeonTile.shader` and `NeonHalo.shader`; `BoardStyle` rainbow settings and `_RainbowBands`/`_RainbowSpeed`/`_RainbowSaturation` set as globals once per game; `TileVisualPool.ShowAsTile` sets `_Rainbow` per tile; `RainbowHue` helper; `ShapedParticles.Burst` and `PointsParticleSpawner` per-particle hues for Rainbow; near-white shockwave for Rainbow. ADR-008 amendment.
- **Tests:**
  - EditMode: `RainbowHue` — only value 7 is rainbow (not None, not the others); N particle hues are spread round the circle (no two closer than 1/(2N) of a turn) and differ between bursts.
  - PlayMode (`TileVisualTests`, `JuiceTests`): a staged Rainbow Large has `_Rainbow` 1 on its tile and halo, every other colour 0; a Rainbow + Rainbow clear bursts particles with at least 3 distinct hues; a Color Merge clear (mix + missing primary) does too; a Rainbow tile still dims at game over and flashes on appear (brightness values as for other tiles); the wildcard indicator still draws as the neutral ping.
- **Device:** none required; CC-075.3's sheet shows the rainbow tile on the phone.
- **Pages:** presentation (rainbow mode, particles), configuration (`BoardStyle` rainbow values), ADR-008 amendment.

### CC-075.3 — Paint palette: candidates, distance test, phone comparison sheet, your pick
**Risk:** Medium · **Worker:** Sonnet · **Review:** primary
- D3: the OKLab distance test (`ColorProfileTests`, Core.Tests) against the shipped profile; 2–3 candidate palettes passing it; an `[Explicit]` PlayMode test (`PaletteSheet`) that stages the boards per candidate (through `GameDriver`, with the candidate profile passed to `GameManager.Initialize`) and takes screenshots; the sheet (screenshots side by side, with colour-blind simulations) sent to you.
- After MANUAL 1: the chosen values in `DefaultColorProfile.asset` and the `ColorProfile` code defaults; the distance threshold recorded on this page.
- **Tests:**
  - EditMode: every non-None, non-Rainbow pair of the shipped profile is at least the threshold apart in OKLab; the profile maps every enum value (today only a warning in `OnValidate`).
  - Full suites pass.
- **Device build — needed:** the screenshots must come from the phone's GPU and display under Bloom, which the editor doesn't reproduce. It uses the on-phone test app (CC-047, `com.catharticcolours.game.tests`), so the installed game and its save aren't touched.
- **Pages:** configuration (profile values), this page (threshold, candidates, the pick, sheet link).

### CC-075.4 — Paint names on screen and in the test plan
**Risk:** Low · **Worker:** Sonnet · **Review:** primary (player-facing text)
- D5: `GameUIManager.UpdateInstructions` and `MainMenuController.UpdateGameModeDescription`.
- Test plan: every case that names colours a tester sees (TP-MENU-05, TP-STD-11, TP-CM-*, TP-ACM-*, TP-HUD-06, TP-HUD-08 with the shapes, TP-SAVE-12, TP-SAVE-14) says Red/Yellow/Blue, Orange/Purple/Green, Rainbow, and the shapes list matches D4. New cases from the feature test plan below folded in.
- **Tests:**
  - PlayMode: in each mode the instruction label's text matches D5, and contains none of "Magenta", "Cyan", "White" (`HudCases` or a new small test); the main menu's description likewise.
  - Full suites pass.
- **Pages:** test plan, ui-layout (if it quotes the text), merge-rules' player-facing summary.

### CC-075.5 — Wrap-up
**Risk:** Low · **Worker:** Haiku · **Review:** primary
- Feature test plan folded into the test plan (done in .4; check nothing is missing). Device run on the phone: `-Device -Area CM`, `-Area ACM`, `-Area DROID` (TP-DROID-15 with rainbow tiles on screen). The Android development build installed on the phone (the feature's one required device build). PR `feature/CC-075-paint-colour-mixing` → `develop` with `Closes #178`, and the quiz.

## Definition of Done (each deliverable, template plus)
- [ ] `RecordedGamesTests` hashes unchanged (nothing here changes the rules)
- [ ] No `Magenta`, `Cyan` or `White` colour names left in code after CC-075.1, or on screen after CC-075.4
- [ ] Screenshots and the comparison sheet linked from this page (CC-075.3)

## Workflow
- **Stop and tell Ronan over Remote Control if:**
  - any recorded-game hash changes, at any step;
  - after CC-075.1 any test needs its expected *board* changed (rather than its letters): that means a name moved to the wrong value;
  - no candidate palette reads as paint colours and also passes a 0.10 OKLab threshold, so the threshold or the mixes need your call;
  - the on-phone test app can't stage a board and take the screenshots for the sheet (no fallback to editor screenshots without asking);
  - the rainbow shader costs a noticeable frame time on the phone (more than about 0.5 ms GPU with a board full of Rainbow tiles, if the session measures it while taking the sheet).
- Every batchmode, build, playthrough and device run has a hard time limit. Ronan's save is backed up and restored around device runs on the installed game.
- Runs in the sandbox (`E:\Projects\Cathartic-Colours`), as the only feature session.

## Risk and model routing
| Deliverable | Risk | Worker | Notes |
|---|---|---|---|
| CC-075.1 | High | Primary | Wide rename where Green changes value; asset keys; must be exact |
| CC-075.2 | Medium | Sonnet | Two shader modes, particle hues, contained Presentation changes |
| CC-075.3 | Medium | Sonnet | Distance test, candidates, phone screenshots and sheet |
| CC-075.4 | Low | Sonnet | Player-facing text and test-plan wording; primary reviews the wording |
| CC-075.5 | Low | Haiku | Wrap-up housekeeping |

## MANUAL (Ronan)
1. **CC-075.3: pick the palette** from the comparison sheet (and say if a candidate needs tweaking: e.g. "orange more amber"). Whether the colours read as paint and look good under the neon glow is a judgement of taste only you can make.
2. **At PR review: play Color Merge and Advanced Color Merge on the phone.** Judge whether the rainbow tile's drifting bands feel right or distracting, whether the rainbow clear bursts feel cathartic (and whether the shockwave ring should be rainbow instead of near-white), and whether orange/red and yellow/green are easy to tell apart in real play at speed. That's a feel judgement the screenshots and tests can't make.

## Feature test plan (shortest path)
Folded into the test plan in CC-075.4.
1. **TP-CM-02 (updated):** Color Merge 4x4. Merge Red+Yellow → Orange star, Red+Blue → Purple plus, Yellow+Blue → Green diamond. +10 each.
2. **TP-CM-04 (updated):** a mix next to its missing primary (Orange+Blue, Purple+Yellow, Green+Red) clears both with **rainbow** particles. +100.
3. **TP-ACM-06 and TP-ACM-07 (updated):** Advanced Color Merge: Large mix + its missing Medium primary → Large **Rainbow** hexagon with drifting hue bands and a rainbow halo; two Rainbow Large clear with rainbow particles and the ring.
4. **TP-HUD-08 (updated) and a new HUD case (palette, device):** TP-HUD-08 lists the new colour names with today's shapes. The new case: on the phone under Bloom, in a board with every colour, Orange is easy to tell from Red and Yellow, and Yellow from Green, at every size; the Rainbow tile never looks like a single colour.
5. **New HUD case (help text):** each mode's instruction text names paint colours (D5); no "Magenta", "Cyan" or "White" anywhere on screen; main-menu descriptions likewise.
6. **New SAVE case (resume across the change, like TP-SAVE-12):** a game saved by a build from before CC-075, with secondaries and a Large White on the board, resumes with every block in place in the new colours (Yellow where Green was, Orange where Yellow was, Rainbow where White was), and play continues normally.
7. **TP-DROID-15 (re-run):** every block, including Rainbow tiles, is drawn on the phone's screen.

## Divergences
- **Sessions (Ronan, 2026-12-11):** the planning session implements the feature itself instead of a new feature session, to save cost. The workflow is otherwise unchanged.
- **CC-075.1 (minor, implementation specifics):**
  - **How the rename was done.** Three one-off scripts in the session's scratchpad, not in the repo: (1) every qualified `BlockColor.<name>` and every all-notation string literal, in one value-keyed pass (197 references, 204 literals); (2) the light-sense words left in identifiers, test names, messages and comments, in one pass that protects the already-renamed `BlockColor.<name>` and Unity's `Color.<name>`; (3) camel-case words (`RedGreen`, `largeMagenta`) that the second pass skipped. Then by hand: the letter switches in `BoardNotation`, `BoardStepTestWorld` and `DevStateProbe`, the `BoardStyle` field names and asset keys, and four expected boards with the `?` token that the first script didn't recognise as notation. A check against the original sources confirmed no other literal with a light letter was skipped.
  - **Help text untouched.** The second pass also changed the on-screen help text in `GameUIManager` and `MainMenuController`; that was reverted. The help text changes in CC-075.4, so CC-075.1 changes nothing on screen.
  - **The state probe's JSON:** `spawnWeights.green` is now `spawnWeights.yellow` (the weight for value 2). No tool script reads it; [test-automation](../systems/test-automation.md) says so.
  - **Test names:** cases named after the old wildcard "White block" now say "Indicator" (TP-MENU-05, TP-MENU-07, TP-STD-03, TP-CM-01, TP-CM-06, TP-OVER-07, TP-SAVE-03, and the pre-CC-007 save test says "OldIndicator"). TP-CM-01 was added to D6's list: its name used "White block" for the indicator too.
  - **Names and values were already pinned** by `SimulationAssemblySmokeTests.BlockColor_ValuesAreStable`, so `ColorNamesTests` pins the letters and checks that the names describe the mixes (Red + Yellow = Orange …). Shapes are pinned by number against the real asset in `BoardStyleTests`.
  - **Test plan:** only the renamed method names and a note on the new letters changed. Its colour names and board notation for testers switch with the paint palette in CC-075.4, as planned.
- **CC-075.2 (minor, implementation specifics):**
  - **Test accessors:** `TileVisual.TileProperty(name)` and `HaloProperty(name)` read a tile's real property blocks, because its renderers aren't visible to the PlayMode tests. They are small public read-only methods, in the style of the existing "read by tests" members.
  - **The flash and the dim keep `_Rainbow`:** the test calls `SetFlash` and `SetBrightness` on the pool directly, at the game-over dim level, rather than staging a whole game over; both write through the property blocks the real sequence uses.
  - **Shockwave colour isn't tested:** the animator exposes only the number of rings, not their colour. The code path is two small helpers in `GameRenderer`; you judge the ring on the phone (MANUAL 2).
  - **Standard clears unchanged:** Standard's Large + Large clear reports the tiles' own colour, so only Color Merge's clear and Advanced Color Merge's Rainbow + Rainbow clear take the rainbow particles and the near-white ring.
  - **Worker:** Sonnet wrote the code and tests as routed. It stopped twice before its PlayMode run finished; the primary model reviewed every change and checked the results itself.
- **CC-075.3 (amended plan, minor specifics):**
  - One-pass, value-keyed script (`BlockColor.<paint name>` to the neutral name, and the `BoardStyle` shape fields in code and in `DefaultBoardStyle.asset`): 406 enum references and 21 shape-field uses. Notation letters untouched.
  - Also renamed: the state probe's spawn weights (`red`, `yellow`, `blue` to `primaryA`, `primaryB`, `primaryC`), with the EditMode and PlayMode probe tests; comments in the rules (`Simulation`) that named paint colours or Rainbow for value 7. Presentation comments still say Rainbow for the look of value 7, which is the same in every palette.
  - Test locals and fixture names that describe a board in paint letters (`smallRed`, `PurpleBoard`) stay: the notation is paint.
  - Help text is unchanged until CC-075.5.
- **CC-075.4 (minor, implementation specifics):**
  - The light map keeps the asset's own old colours (for example red (1, 0.15, 0.2)), not Unity's pure colours, which only stay as the code defaults of `lightMappings`.
  - `TileVisual.TileColour` reads a tile's drawn colour for the restyle test, as `TileProperty` does for CC-075.2.
  - The palette sheet's `Current` pass became `PaintScheme` and `LightScheme` (the shipped profile in each scheme); candidates still override colours only.
  - The scheme survives menu reloads and resets only at a new play session; tests reset it to Paint in their shared teardown.
  - Worker: Sonnet as routed; one first-draft restyle test compared colours exactly and failed on float round-trip, fixed with a 1e-3 tolerance; primary reviewed the change and checked the results.
- **CC-075.5 (minor, implementation specifics):**
  - The help strings are built by `Data.ColorHelpText` (Core, pure, from a name lookup and the scheme), used by `GameUIManager` and `MainMenuController`.
  - The Color Merge mixes line grew from 35 to 54 characters (paint; 53 light). An editor screenshot at 1080 wide shows it fits edge to edge on one line; judge it on the phone at PR review.
  - Test methods that say "Secondary" (`TP_CM_02`, `TP_CM_04`, `TP_ACM_04`, `TP_ACM_06`) keep their names: D6 only renamed the White ones, and the player-facing text no longer says secondary.
  - `ToolSpikeTests.Q1` asserted the old menu text; updated to the new wording.
  - New test-plan cases: TP-HUD-14 (palette legibility, device), TP-HUD-15 (help text per scheme, automated; light only automated until CC-055), TP-SAVE-16 (resume a pre-CC-075 save).
  - Worker: Sonnet as routed; primary reviewed the wording and checked the results and screenshots.
