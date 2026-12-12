# Manual test plan — Cathartic Colours

Comprehensive manual test plan, organised by area. Each feature folds its cases in when it completes ([feature pages](features/README.md)).

## How to use

1. Run the areas **in the order listed below**. Each area is ordered so one pass covers its cases without retreading paths.
2. Within an area, run the cases top to bottom.
3. For each case, record **pass or fail, the date, and the build** (version or build number) you tested. Note any defect with its case id.
4. A failed case that is a known issue names its roadmap id (each id links to its issue in [roadmap.md](roadmap.md#id-to-issue)). A new defect becomes a new Backlog issue (project `CLAUDE.md` §6).

## Case format

Each case has an id and these fields:

| Field | Content |
|---|---|
| Id | `TP-<area>-<nn>`, where `<area>` is one of the codes below and `<nn>` is a two-digit number, unique within the area |
| Preconditions | State the tester must start from |
| Steps | Numbered actions |
| Expected | The observable result that means pass |
| Automated | The PlayMode test that runs the case (class and test name), then where it runs, or `manual — <reason>`. `` `<test name>` — editor, device `` runs in the editor and on a phone; `` `<test name>` — editor; device skipped (CC-<nnn>) `` runs in the editor and is skipped on the phone until bug CC-<nnn> is fixed; `` `<test name>` — editor `` runs in the editor only (add a reason after a colon, `— editor: <reason>`); `` `<script path>` — device `` is a device-only driver script (CC-047). `tools/run-playthrough.ps1` runs the automated cases in the editor (CC-046.4), or on a connected phone with `-Device` (CC-047). A case marked "(skipped: bug, see test)" has a test that is skipped until its bug is fixed |
| Roadmap id | The roadmap item the case covers, or `—` for existing behaviour |

**Area codes:** `MENU` Main menu · `STD` Standard mode · `CM` Color Merge mode · `ACM` Advanced Color Merge mode · `HUD` Gameplay HUD · `OVER` Game over · `SAVE` Save/Resume · `AUDIO` Audio · `DROID` Android build · `TOOL` Editor and tooling · `TRACK` Project tracking (GitHub)

**Example template (not a real case):**

| Field | Content |
|---|---|
| Id | `TP-<AREA>-<nn>` |
| Preconditions | <state before the test> |
| Steps | 1. <action> 2. <action> |
| Expected | <observable result> |
| Automated | <`test name` — editor, device (or `— editor`, or `— editor; device skipped (CC-<nnn>)`, or a driver script `— device`), or `manual — <reason>`> |
| Roadmap id | — |

---

**Notation used in the cases.** Grid cells are `(column, row)` counted from 0, column 0 at the left and row 0 at the bottom. "Up" is towards the top of the screen. `R`, `Y`, `B` are Red, Yellow, Blue; `O`, `P`, `G` are Orange, Purple, Green; `A` is Rainbow. The game mixes colours like paint: Red+Yellow gives Orange, Red+Blue gives Purple, Yellow+Blue gives Green, and a mix plus its missing colour (Orange+Blue, Purple+Yellow, Green+Red) gives Rainbow. Each colour has a fixed shape: Red a circle, Yellow a triangle, Blue a square, Orange a five-point star, Purple a plus, Green a diamond, Rainbow a hexagon whose hue bands drift. *Since CC-075 the colours come from a palette setting: paint is the default and all the cases here use it. A light scheme (Red, Green, Blue mixing to Yellow, Magenta, Cyan; the all-three colour is still Rainbow) exists too, but has no menu control until [CC-055](https://github.com/rtumelty/Cathartic-Colours/issues/118) adds one, so only the automated TP-HUD-15 checks it. The board letters follow each colour's value, so they stay `R Y B O P G A` in both schemes ([ADR-012](decisions/ADR-012-paint-colour-names.md), [ADR-013](decisions/ADR-013-palette-maps.md)).* `s`, `m`, `l` are Small, Medium, Large (Large is the biggest visual size). The **indicator** shows where the next block will appear and, since CC-007, what it will be: a dim, ringed copy of the incoming tile in its colour and shape (a Red circle, Yellow triangle or Blue square, Small). On the next move it becomes a Small block of exactly that colour. A **neutral indicator** (pale grey, a rounded outline no tile uses) is one whose colour isn't known yet; it only appears when resuming a game saved before CC-007, and takes a random Red, Yellow or Blue on the next move. In the automated cases' board notation `iR`, `iY`, `iB` are indicators showing that colour and `i` a neutral one. Block movement is **one cell per move** by design (it matches the PuzzleScript prototype). A block only merges when the cell ahead is occupied at the moment it is processed, so to merge two blocks, push them along their line until the front block is against a wall or an unmergeable block, then press once more. Random spawns mean a tester cannot script a board: play until the situation described arises, and mark the case "not reached" if it does not within a reasonable number of moves.

## Main menu (MENU)

Pass setup: fresh launch on the main menu with no save file (delete `savegame.json` from the app's persistent data folder first). Make no moves in the game started in TP-MENU-05, so no save is written.

### TP-MENU-01 — Menu defaults on first launch

| Field | Content |
|---|---|
| Id | `TP-MENU-01` |
| Preconditions | Fresh launch, no save file |
| Steps | 1. Look at the main menu without touching anything. |
| Expected | The menu shows a preset dropdown, a game mode dropdown with a mode description, a width slider and a height slider with value labels, and a Start button. Mode is Standard and both sliders read 6. There is no Resume button. |
| Automated | `PlayModeTests.MenuCases.TP_MENU_01_MenuShowsItsControlsWithStandardAndSixBySixByDefault` — editor, device |
| Roadmap id | — |

### TP-MENU-02 — Mode dropdown and description

| Field | Content |
|---|---|
| Id | `TP-MENU-02` |
| Preconditions | Main menu showing |
| Steps | 1. Open the game mode dropdown. 2. Select each entry in turn. |
| Expected | The dropdown lists "Standard", "Color Merge" and "Advanced Color Merge". The description label shows text for the selected mode and the text changes when the mode changes. In the default paint scheme the texts read: Standard "Match color and size to merge." then "Small → Medium → Large → Clear"; Color Merge "Mix colors like paint." then "Mix + its missing color = Rainbow (clears)"; Advanced Color Merge "Merge by size and color." then "Build up to Rainbow blocks, then clear". No text says White, Secondary, Magenta or Cyan. |
| Automated | `PlayModeTests.MenuCases.TP_MENU_02_ModeDropdownListsThreeModesAndTheDescriptionFollowsTheMode` — editor, device |
| Roadmap id | — |

### TP-MENU-03 — Size sliders range and labels

| Field | Content |
|---|---|
| Id | `TP-MENU-03` |
| Preconditions | Main menu showing |
| Steps | 1. Drag the width slider fully left, then fully right. 2. Do the same for the height slider. 3. Set width to 5 and height to 7. |
| Expected | Each slider ranges from 4 to 10. The value label next to each slider shows the slider's current value. The two sliders are independent. After step 3 the labels read 5 and 7. |
| Automated | `PlayModeTests.MenuCases.TP_MENU_03_SizeSlidersRangeFourToTenWithLabelsAndAreIndependent` — editor, device |
| Roadmap id | — |

### TP-MENU-04 — Presets set mode and size

| Field | Content |
|---|---|
| Id | `TP-MENU-04` |
| Preconditions | Main menu showing |
| Steps | 1. Open the preset dropdown. 2. Select the Color Merge 4x4 preset. 3. Select the Advanced Color Merge 6x6 preset. 4. Select the Standard 6x6 preset. 5. Set the sliders back to 5 and 7. |
| Expected | The dropdown offers "Custom" plus the three presets. After each preset the mode and the grid size are the preset's (Color Merge 4x4, Advanced Color Merge 6x6, Standard 6x6), and the mode dropdown, the sliders and their value labels update to show them (confirmed by the CC-046 test). |
| Automated | `PlayModeTests.MenuCases.TP_MENU_04_PresetsSetModeAndSizeAndTheControlsFollow` — editor, device |
| Roadmap id | — |

### TP-MENU-05 — Start loads a board of the chosen size

| Field | Content |
|---|---|
| Id | `TP-MENU-05` |
| Preconditions | Main menu showing, mode Standard, width 5 and height 7 |
| Steps | 1. Tap Start. 2. Count the columns and rows of the board. 3. Watch the centre cell without touching the screen. |
| Expected | The gameplay scene loads with a board of 5 columns and 7 rows. The score label reads "Score: 0" and the move label "Moves: 0". The game starts with an indicator at (2, 3), the cell at half the width and half the height, rounded down. Without any input it turns into a Small Red, Yellow or Blue block, and a new indicator appears elsewhere, showing the colour and shape of the next block (CC-007, CC-061). The move label still reads "Moves: 0". |
| Automated | `PlayModeTests.MenuCases.TP_MENU_05_StartLoadsABoardOfTheChosenSizeWithTheIndicatorInTheMiddle` — editor, device |
| Roadmap id | — |

### TP-MENU-06 — Footer Main Menu keeps the settings

| Field | Content |
|---|---|
| Id | `TP-MENU-06` |
| Preconditions | The game from TP-MENU-05 is running and no move has been made |
| Steps | 1. Tap the Main Menu button in the footer. 2. Look at the dropdowns and sliders. |
| Expected | The main menu loads. The mode and sliders still show Standard, width 5, height 7 (the last runtime settings are kept). There is no Resume button, because no move was made. |
| Automated | `PlayModeTests.MenuCases.TP_MENU_06_FooterMainMenuKeepsTheSettingsAndOffersNoResumeWithoutAMove` — editor, device |
| Roadmap id | — |

### TP-MENU-07 — Next colour indicator toggle

| Field | Content |
|---|---|
| Id | `TP-MENU-07` |
| Preconditions | Main menu open (after TP-MENU-06) |
| Steps | 1. Choose the Standard 6x6 preset and look at the "Next colour indicator" toggle. 2. Untick it and tap Start. 3. Make three moves. 4. Return to the menu with the footer Main Menu button and tick the toggle again. |
| Expected | Step 1: the toggle is ticked (the preset enables it). Step 3: the starting indicator shows a colour and turns into a block of that colour on its own, before any input (CC-061); no new indicator ever appears. Step 4: the toggle is unticked when you return, then ticked after you tick it. |
| Automated | `PlayModeTests.MenuCases.TP_MENU_07_NextColourIndicatorToggleOffMeansNoNewIndicator` — editor, device |
| Roadmap id | CC-027, CC-008 (re-run for CC-008: with the toggle off, the starting indicator resolves on the first move and no new block spawns), CC-007 (the starting indicator shows its colour even with the toggle off) |

### TP-MENU-08 — Resuming a game does not change the menu settings

| Field | Content |
|---|---|
| Id | `TP-MENU-08` |
| Preconditions | A saved game exists in Color Merge 4x4 (start the Color Merge 4x4 preset, make one move, return to the menu) |
| Steps | 1. On the menu, choose Standard and set width 5, height 7. 2. Tap Resume. 3. Check the resumed game is Color Merge 4x4. 4. Tap the footer Main Menu button. 5. Look at the mode and sliders. 6. Tap Start. |
| Expected | Step 5: the menu still shows Standard, 5 x 7 (not the resumed game's settings). Step 6: a new Standard 5 x 7 game starts. |
| Automated | `PlayModeTests.MenuCases.TP_MENU_08_ResumingAGameDoesNotChangeTheMenuSettings` — editor, device |
| Roadmap id | CC-027 |

## Standard mode (STD)

Pass setup: start on the main menu, choose the Standard 6x6 preset and tap Start. Keep the same game for TP-STD-01 to TP-STD-07 (return to the menu only if the board becomes full). TP-STD-08 and TP-STD-09 need a touch device and a gamepad. Since CC-006 the colour of each new block and the cell of the next indicator come from separate random draws, so they are independent: do not expect any pattern linking them. (Not reliably observable by hand, so there is no case for it.)

### TP-STD-01 — A new game's indicator resolves on its own

| Field | Content |
|---|---|
| Id | `TP-STD-01` |
| Preconditions | New Standard 6x6 game, no moves made |
| Steps | 1. Watch the board as the game starts, without pressing anything. 2. Press the left arrow key once. |
| Expected | Step 1: the game starts with one indicator at (3, 3) showing the colour and shape of the block that will appear there (CC-007). Without any input it turns into a Small block of exactly that colour, with the usual appear animation, and a new indicator appears in a different, previously empty cell, showing its own colour (CC-061: a board of only indicators resolves on its own). Moves reads 0, Score reads 0. Step 2: the block moves one cell left, the new indicator stays in its cell and becomes its block, another indicator appears in an empty cell, and Moves reads 1. |
| Automated | `PlayModeTests.StandardCases.TP_STD_01_ANewGamesIndicatorResolvesOnItsOwn` — editor, device |
| Roadmap id | CC-021 (fixed in CC-006), CC-007 (the indicator shows the incoming colour) |

### TP-STD-02 — One cell per move, all four directions

| Field | Content |
|---|---|
| Id | `TP-STD-02` |
| Preconditions | After TP-STD-01; a coloured block has an empty cell next to it in the direction you press |
| Steps | 1. Press an arrow key towards an empty neighbouring cell of a coloured block. 2. Repeat with the other three arrow keys, then with W, A, S and D. |
| Expected | Each coloured block moves exactly one cell per key press, never all the way to the wall. Up/Down/Left/Right arrows and W/A/S/D move blocks up/down/left/right on screen respectively. The block that was white before the press changes colour but does not move on that press. |
| Automated | `PlayModeTests.StandardCases.TP_STD_02_ABlockMovesOneCellPerPressInAllFourDirectionsWithArrowsAndWasd` — editor, device |
| Roadmap id | — |

### TP-STD-03 — Walls and the indicator stop movement

| Field | Content |
|---|---|
| Id | `TP-STD-03` |
| Preconditions | A game in progress with a coloured block on the board |
| Steps | 1. Press one direction repeatedly until a coloured block is against the wall. 2. Press the same direction again and note the Moves label. 3. Set up a coloured block with the indicator directly ahead of it in its line, and press towards the indicator. |
| Expected | A block at the wall does not move or leave the board. If no block can slide or merge in that direction, the extra press changes nothing: Moves, Score and the indicator stay the same, and no new indicator appears (CC-061). The camera shakes briefly along the swipe (sideways for left and right, up and down for up and down) and settles back, and the invalid-move sound plays once the FMOD event exists (CC-064). A block next to the indicator does not move into it and does not merge with it, even when the indicator shows the same colour. On a press that moves another block, the indicator stays in its cell and turns into the block it showed, as on every valid move. |
| Automated | `PlayModeTests.StandardCases.TP_STD_03_WallsAndTheIndicatorStopMovement` (board and move count only; the shake is checked in `PlayModeTests.JuiceTests`) — editor, device |
| Roadmap id | CC-061, CC-064 |

### TP-STD-04 — Small pair merges to Medium

| Field | Content |
|---|---|
| Id | `TP-STD-04` |
| Preconditions | Two Small blocks of the same colour in one row or column, with the front one against a wall or a block that cannot merge with it |
| Steps | 1. Note the Score. 2. Press once towards the front block (for example `[. . Rs Rs]` pressing right). |
| Expected | The moving block disappears. The block it moved into becomes a Medium block (visibly larger) of the same colour: `[. . . Rm]`. Score increases by 10 and Moves by 1. Particles in that colour appear at the merge cell. |
| Automated | `PlayModeTests.StandardCases.TP_STD_04_SmallPairMergesToMedium` — editor, device |
| Roadmap id | — |

### TP-STD-05 — Blocks that must not merge

| Field | Content |
|---|---|
| Id | `TP-STD-05` |
| Preconditions | Two adjacent blocks in a line pressed against a wall that differ in colour (for example Rs next to Bs) or in size (a Small next to a Medium of the same colour) |
| Steps | 1. Note the Score. 2. Press towards the wall, along the line of the pair. |
| Expected | Neither block merges or changes. Score does not change. If nothing else on the board could slide or merge, the press is invalid and Moves does not change (CC-061). |
| Automated | `PlayModeTests.StandardCases.TP_STD_05_BlocksThatMustNotMergeStayAsTheyAre` — editor, device |
| Roadmap id | — |

### TP-STD-06 — Only one merge per block in a move

| Field | Content |
|---|---|
| Id | `TP-STD-06` |
| Preconditions | Three same-colour Small blocks in a row with the front one against a wall, with no other block in that row, for example `[. Rs Rs Rs]` |
| Steps | 1. Note the Score. 2. Press once towards the wall. |
| Expected | Only one merge happens: `[. . Rs Rm]`. The middle block merges into the front block and the back block moves up one cell. Score increases by 10 once. |
| Automated | `PlayModeTests.StandardCases.TP_STD_06_OnlyOneMergePerBlockInAMove` — editor, device |
| Roadmap id | — |

### TP-STD-07 — Medium pair and Large pair

| Field | Content |
|---|---|
| Id | `TP-STD-07` |
| Preconditions | Extended play. Two same-colour Medium blocks, front one against a wall; later two same-colour Large blocks, front one against a wall |
| Steps | 1. Press towards the Medium pair. 2. Later, press towards the Large pair. |
| Expected | Step 1: `[. . Rm Rm]` becomes `[. . . Rl]`, Score +50. Step 2: `[. . Rl Rl]` becomes `[. . . .]`, both blocks disappear, Score +100. If that clear leaves only the indicator on the board, the indicator turns into its block on its own, without another press, and a new indicator appears (CC-061). |
| Automated | `PlayModeTests.StandardCases.TP_STD_07_MediumPairMakesLargeAndLargePairClears` — editor, device |
| Roadmap id | — |

### TP-STD-08 — Swipe on a touch device

| Field | Content |
|---|---|
| Id | `TP-STD-08` |
| Preconditions | Game in progress on a touch device, or in the editor using the mouse (left-button drag works as a swipe since CC-030). A coloured block has an empty neighbouring cell |
| Steps | 1. Swipe a long distance (at least 50 pixels) in each of the four directions. 2. Make a short touch drag of about 10 pixels. |
| Expected | Each long swipe makes the same move as the matching arrow key and Moves increases by 1. The short drag makes no move and Moves does not change. |
| Automated | `PlayModeTests.StandardCases.TP_STD_08_SwipesMoveLikeArrowKeysAndAShortDragDoesNot` — editor, device |
| Roadmap id | CC-030 |

### TP-STD-09 — Gamepad moves blocks

| Field | Content |
|---|---|
| Id | `TP-STD-09` |
| Preconditions | Game in progress; a gamepad is connected |
| Steps | 1. Push the left stick in each direction, hold it for a second, then let it return to the centre. 2. Press each D-pad direction. |
| Expected | Each push or press moves blocks one cell in that direction and Moves increases by exactly 1; holding the stick does not repeat the move. |
| Automated | `PlayModeTests.StandardCases.TP_STD_09_GamepadStickAndDpadMoveOneCellPerPush` — editor, device |
| Roadmap id | CC-030 |

### TP-STD-10 — All eight keys move, with no Console errors (editor)

| Field | Content |
|---|---|
| Id | `TP-STD-10` |
| Preconditions | Running in the Unity editor (Play mode), Console cleared, Standard game in progress |
| Steps | 1. Press the up, down, left and right arrows, then W, S, A and D, letting each move finish. 2. Look at the Console. |
| Expected | Each key moves blocks one cell in its direction. The Console shows no `InvalidOperationException` (the up arrow used to throw one on every press) and no "Game saved to" or "Save game loaded from" lines. |
| Automated | `PlayModeTests.StandardCases.TP_STD_10_AllEightKeysMoveWithNoConsoleErrors` — editor, device |
| Roadmap id | CC-037, CC-038 |

### TP-STD-11 — Regression after the rules framework

| Field | Content |
|---|---|
| Id | `TP-STD-11` |
| Preconditions | Extended play. Start a new Standard 6x6 game from the menu (preset Standard 6x6, Start) and make no move yet |
| Steps | 1. Make a move and check the board, repeating until a few merges of different tiers have happened (a Small pair to Medium, then a Medium pair to Large; see TP-STD-04 and TP-STD-07). 2. After every move, check the indicator. 3. Play to game over if it is reached (see TP-OVER-02). |
| Expected | Merges, results and points match the Standard rules on [merge rules](systems/merge-rules.md): a Small pair gives Medium (+10), a Medium pair gives Large (+50) and a Large pair clears (+100). After every move a new indicator appears in an empty cell, showing a Red, Yellow or Blue tile, and on the next move it becomes a Small block of exactly that colour. Game over shows only when the board is full with no merge possible. Mark a tier "not reached" if it does not arise. |
| Automated | `PlayModeTests.StandardCases.TP_STD_11_RegressionExtendedPlayFollowsTheStandardRules` — editor, device |
| Roadmap id | CC-008 |

### TP-STD-12 — Standard stays uniform (CC-035)

| Field | Content |
|---|---|
| Id | `TP-STD-12` |
| Preconditions | Development build with the state probe (it reports `spawnPolicy`, `danger` and `spawnWeights` primaryA, primaryB and primaryC (Red, Yellow and Blue)). New Standard 6x6 game from the menu (preset Standard 6x6, Start), no moves made |
| Steps | 1. Read the probe. 2. Make 10 moves, reading the probe after each move. |
| Expected | Every reading shows `spawnPolicy` Uniform and `spawnWeights` 1, 1, 1. No colour is favoured. Indicators stay Red, Yellow or Blue, as in TP-STD-11. |
| Automated | manual — reads the development build's state probe |
| Roadmap id | [CC-035](https://github.com/rtumelty/Cathartic-Colours/issues/55) |

## Color Merge mode (CM)

Pass setup: return to the main menu with the footer Main Menu button, choose the Color Merge 4x4 preset and tap Start. Blocks are always Small and only Red, Yellow or Blue spawn.

### TP-CM-01 — 4x4 board and first move

| Field | Content |
|---|---|
| Id | `TP-CM-01` |
| Preconditions | New Color Merge 4x4 game, no moves made |
| Steps | 1. Count the cells. 2. Find the indicator. 3. Press any direction once. |
| Expected | The board is 4 by 4. The game starts with an indicator at (2, 2) showing a colour, which turns into a Small block of that colour on its own, without input; a new indicator appears in an empty cell (CC-061). After the press the block has moved one cell if it could (press another direction if it couldn't: an invalid press changes nothing), and Moves reads 1. |
| Automated | `PlayModeTests.ColorMergeCases.TP_CM_01_FourByFourBoardIndicatorAtTwoTwoAndFirstMove` — editor, device |
| Roadmap id | — |

### TP-CM-02 — Two different primaries make a mix

| Field | Content |
|---|---|
| Id | `TP-CM-02` |
| Preconditions | Two Small blocks of different primary colours adjacent in a line, front one against a wall or a block that cannot merge with it |
| Steps | 1. Note the Score. 2. Press along the line towards the front block (for example `[Rs Ys . .]` pressing left). |
| Expected | The moving block disappears and the block it moved into takes the combined colour: Red+Yellow gives an Orange star (`[Os . . .]`), Red+Blue a Purple plus and Yellow+Blue a Green diamond. Score +10. Try at least two of the three pairs. |
| Automated | `PlayModeTests.ColorMergeCases.TP_CM_02_TwoDifferentPrimariesMakeASecondary` — editor, device |
| Roadmap id | — |

### TP-CM-03 — Equal colours do not merge

| Field | Content |
|---|---|
| Id | `TP-CM-03` |
| Preconditions | Two same-colour primaries adjacent in a line against a wall (`[Rs Rs . .]`) |
| Steps | 1. Note the Score. 2. Press towards the wall. |
| Expected | Nothing merges and the blocks stay as they are. Score does not change. If nothing else on the board could slide or merge, the press is invalid and Moves does not change (CC-061). |
| Automated | `PlayModeTests.ColorMergeCases.TP_CM_03_EqualColoursDoNotMerge` — editor, device |
| Roadmap id | — |

### TP-CM-04 — A mix plus its missing primary clears both

| Field | Content |
|---|---|
| Id | `TP-CM-04` |
| Preconditions | A mix block adjacent to the primary it lacks (Orange and Blue, Purple and Yellow, or Green and Red), front one against a wall or unmergeable block |
| Steps | 1. Note the Score. 2. Press along the line towards the front block (for example `[Os Bs . .]` pressing left). |
| Expected | Both blocks disappear. Score +100. The particles at the merge cell are rainbow: several hues in one burst, not a single colour. |
| Automated | `PlayModeTests.ColorMergeCases.TP_CM_04_SecondaryPlusItsMissingPrimaryClearsBoth` — editor, device |
| Roadmap id | — |

### TP-CM-05 — Pairs that do not merge

| Field | Content |
|---|---|
| Id | `TP-CM-05` |
| Preconditions | Either two different mixes adjacent (for example Orange and Purple), or a mix next to a primary it already contains (for example Orange and Red), against a wall |
| Steps | 1. Note the Score. 2. Press towards the wall along the line. |
| Expected | Nothing merges. Score does not change. |
| Automated | `PlayModeTests.ColorMergeCases.TP_CM_05_PairsThatDoNotMergeStayAsTheyAre` — editor, device |
| Roadmap id | — |

### TP-CM-06 — The indicator never merges

| Field | Content |
|---|---|
| Id | `TP-CM-06` |
| Preconditions | A coloured block with the indicator directly ahead in its line, and another block that can slide in that direction |
| Steps | 1. Press towards the indicator. |
| Expected | The coloured block does not move into or merge with the indicator, and Score does not change. The other block slides, so the move is valid: the indicator then becomes the block it showed on that same move (resolved by the move), and a new indicator appears elsewhere. (If nothing else could slide or merge, the press would change nothing; CC-061.) |
| Automated | `PlayModeTests.ColorMergeCases.TP_CM_06_IndicatorNeverMerges` — editor, device |
| Roadmap id | — |

### TP-CM-07 — Regression after the rules framework

| Field | Content |
|---|---|
| Id | `TP-CM-07` |
| Preconditions | Extended play. Start a new Color Merge 4x4 game from the menu (preset Color Merge 4x4, Start) and make no move yet |
| Steps | 1. Make moves until two different primaries have made a mix and a mix has cleared with its missing primary (see TP-CM-02 and TP-CM-04). 2. After every move, check the indicator. 3. Play to game over if it is reached (see TP-OVER-02). |
| Expected | Merges, results and points match the Color Merge rules on [merge rules](systems/merge-rules.md): two different primaries make a mix (+10), a mix with its missing primary clears both (+100), and equal colours or other pairs do not merge. After every move a new indicator appears in an empty cell, showing a Red, Yellow or Blue tile, and on the next move it becomes a Small block of exactly that colour. Game over shows only when the board is full with no merge possible. |
| Automated | `PlayModeTests.ColorMergeCases.TP_CM_07_RegressionExtendedPlayFollowsTheColorMergeRules` — editor, device |
| Roadmap id | CC-008 |

### TP-CM-08 — A long game favours the colour the board needs (CC-035)

| Field | Content |
|---|---|
| Id | `TP-CM-08` |
| Preconditions | Development build with the state probe (`spawnPolicy`, `danger`, `spawnWeights` primaryA, primaryB and primaryC (Red, Yellow and Blue)). New Color Merge 4x4 game (preset Color Merge 4x4, Start), no moves made |
| Steps | 1. Play on, reading the probe after each move, until `danger` is above 20. Stop if the game ends. 2. For the next 20 moves, note the colour of each new indicator and the probe's `spawnWeights`. |
| Expected | While `danger` is above 20, `spawnPolicy` is NeedBiased. The colour with the largest weight is the one the board needs, and that colour appears clearly more often than an even split (more than one indicator in three). Mark "not reached" if `danger` does not pass 20. |
| Automated | manual — needs a long game and reads the development build's state probe |
| Roadmap id | [CC-035](https://github.com/rtumelty/Cathartic-Colours/issues/55) |

## Advanced Color Merge mode (ACM)

Pass setup: return to the main menu, choose the Advanced Color Merge 6x6 preset and tap Start. Cases 04 to 07 need extended play to build Medium and Large blocks; mark "not reached" if they do not arise.

### TP-ACM-01 — 6x6 board and first move

| Field | Content |
|---|---|
| Id | `TP-ACM-01` |
| Preconditions | New Advanced Color Merge 6x6 game, no moves made |
| Steps | 1. Press any direction once. |
| Expected | Before any input, the indicator at (3, 3) becomes a Small block of the colour it showed and a new indicator appears; Moves reads 0 (CC-061). After the press the block has moved one cell if it could (an invalid press changes nothing; press another direction), and Moves reads 1. |
| Automated | `PlayModeTests.AdvancedColorMergeCases.TP_ACM_01_SixBySixBoardAndFirstMove` — editor, device |
| Roadmap id | — |

### TP-ACM-02 — Small pair of one colour grows to Medium

| Field | Content |
|---|---|
| Id | `TP-ACM-02` |
| Preconditions | Two Small blocks of the same primary colour adjacent in a line, front one against a wall or unmergeable block |
| Steps | 1. Note the Score. 2. Press towards the front block (`[. . Rs Rs]` pressing right). |
| Expected | `[. . . Rm]`: one block disappears and the other becomes a larger Medium block of the same colour. Score +10. |
| Automated | `PlayModeTests.AdvancedColorMergeCases.TP_ACM_02_SmallPairOfOneColourGrowsToMedium` — editor, device |
| Roadmap id | — |

### TP-ACM-03 — Small blocks that do not merge

| Field | Content |
|---|---|
| Id | `TP-ACM-03` |
| Preconditions | Against a wall: two Small blocks of different colours (`[. . Rs Ys]`), or a Small next to a Medium (`[. . Rs Rm]`) |
| Steps | 1. Note the Score. 2. Press towards the wall. |
| Expected | Nothing merges and Score does not change. (Intended: these pairs never merge.) |
| Automated | `PlayModeTests.AdvancedColorMergeCases.TP_ACM_03_SmallBlocksThatDoNotMergeStayAsTheyAre` — editor, device |
| Roadmap id | — |

### TP-ACM-04 — Two different Medium primaries make a Large mix

| Field | Content |
|---|---|
| Id | `TP-ACM-04` |
| Preconditions | Two Medium blocks of different primary colours adjacent in a line, front one against a wall or unmergeable block |
| Steps | 1. Note the Score. 2. Press towards the front block (`[. . Rm Bm]` pressing right). |
| Expected | `[. . . Ml]`: one block disappears and the other becomes a Large Purple plus (Red+Blue). Red+Yellow gives an Orange star and Yellow+Blue a Green diamond the same way. Score +50. |
| Automated | `PlayModeTests.AdvancedColorMergeCases.TP_ACM_04_TwoDifferentMediumPrimariesMakeALargeSecondary` — editor, device |
| Roadmap id | — |

### TP-ACM-05 — Same-colour Medium blocks do not merge

| Field | Content |
|---|---|
| Id | `TP-ACM-05` |
| Preconditions | Two Medium blocks of the same colour adjacent in a line against a wall (`[. . Rm Rm]`) |
| Steps | 1. Note the Score. 2. Press towards the wall. |
| Expected | Nothing merges and Score does not change. (Intended.) |
| Automated | `PlayModeTests.AdvancedColorMergeCases.TP_ACM_05_SameColourMediumBlocksDoNotMerge` — editor, device |
| Roadmap id | — |

### TP-ACM-06 — Large mix plus its missing Medium primary makes Rainbow

| Field | Content |
|---|---|
| Id | `TP-ACM-06` |
| Preconditions | A Large mix block adjacent to a Medium block of the primary it lacks (Orange with Blue, Purple with Yellow, Green with Red), in either order |
| Steps | 1. Note the Score. 2. Press along the line so one is blocked by the wall or the other block (`[. . Ym Pl]` pressing right, or `[. . Pl Ym]` pressing right). |
| Expected | One block disappears and the other becomes a Large Rainbow hexagon (`[. . . Al]`) whose hue bands drift, with a rainbow halo behind it. Score +100. |
| Automated | `PlayModeTests.AdvancedColorMergeCases.TP_ACM_06_LargeSecondaryPlusItsMissingMediumPrimaryMakesRainbow` — editor, device |
| Roadmap id | — |

### TP-ACM-07 — Two Large Rainbow blocks clear

| Field | Content |
|---|---|
| Id | `TP-ACM-07` |
| Preconditions | Two Large Rainbow blocks adjacent in a line, front one against a wall or unmergeable block |
| Steps | 1. Note the Score. 2. Press towards the front block (`[. . Al Al]` pressing right). |
| Expected | Both blocks disappear and Score +200. Rainbow particles (several hues in one burst) and a bright ring are visible at the merge cell. |
| Automated | `PlayModeTests.AdvancedColorMergeCases.TP_ACM_07_TwoLargeRainbowBlocksClear` — editor, device |
| Roadmap id | CC-032 |

### TP-ACM-08 — Regression after the rules framework

| Field | Content |
|---|---|
| Id | `TP-ACM-08` |
| Preconditions | Extended play. Start a new Advanced Color Merge 6x6 game from the menu (preset Advanced Color Merge 6x6, Start) and make no move yet |
| Steps | 1. Make moves until several merges of different tiers have happened (Small pair to Medium, two Medium primaries to Large, a Large mix with its missing Medium primary to Large Rainbow; see TP-ACM-02, TP-ACM-04 and TP-ACM-06). 2. After every move, check the indicator. 3. Play to game over if it is reached (see TP-OVER-02). |
| Expected | Merges, results and points match the Advanced Color Merge rules on [merge rules](systems/merge-rules.md): a Small pair gives Medium (+10), two Medium primaries give Large (+50), a Large mix with its missing Medium primary gives Large Rainbow (+100), and two Large Rainbow blocks clear (+200). After every move a new indicator appears in an empty cell, showing a Red, Yellow or Blue tile, and on the next move it becomes a Small block of exactly that colour. Game over shows only when the board is full with no merge possible. Mark a tier "not reached" if it does not arise. |
| Automated | `PlayModeTests.AdvancedColorMergeCases.TP_ACM_08_RegressionExtendedPlayFollowsTheAdvancedColorMergeRules` — editor, device |
| Roadmap id | CC-008 |

### TP-ACM-09 — A new game's colours look evenly mixed (CC-035)

| Field | Content |
|---|---|
| Id | `TP-ACM-09` |
| Preconditions | Development build with the state probe (`spawnPolicy`, `danger`, `spawnWeights` primaryA, primaryB and primaryC (Red, Yellow and Blue)). New Advanced Color Merge 6x6 game (preset Advanced Color Merge 6x6, Start), no moves made |
| Steps | 1. Read the probe before any move. 2. Make the first 5 moves, reading the probe after each move and noting the colour of each new indicator. |
| Expected | The probe shows `spawnPolicy` NeedBiased, `danger` near 0 and `spawnWeights` close to even. The colours of the new indicators look evenly mixed, with no one colour dominating. |
| Automated | manual — reads the development build's state probe; the colour balance is judged by eye |
| Roadmap id | [CC-035](https://github.com/rtumelty/Cathartic-Colours/issues/55) |

### TP-ACM-10 — Yellow comes more often beside Purple (CC-035)

| Field | Content |
|---|---|
| Id | `TP-ACM-10` |
| Preconditions | Development build with the state probe. An Advanced Color Merge 6x6 game in progress, with Large Purple blocks in the row or the column of the indicator (reach it by play, or resume a game that has them). Mark "not reached" if the board does not arise |
| Steps | 1. Read the probe and note `spawnPolicy` and `spawnWeights`. 2. Make moves for about 20 spawns, reading the probe after each move and counting the colour of each new indicator. Keep the Purple blocks in that row or column where you can. |
| Expected | `spawnPolicy` is NeedBiased. Whenever the indicator's row or column holds Purple blocks, Yellow has the largest weight (the profile is Local). Over the spawns Yellow comes clearly more often than an even split (more than one indicator in three). |
| Automated | manual — needs a particular board and about 20 spawns, read with the development build's state probe |
| Roadmap id | [CC-035](https://github.com/rtumelty/Cathartic-Colours/issues/55) |

### TP-ACM-11 — A long game: the missing primary comes more as the board tightens (CC-035)

| Field | Content |
|---|---|
| Id | `TP-ACM-11` |
| Preconditions | Development build with the state probe. New Advanced Color Merge 6x6 game (preset Advanced Color Merge 6x6, Start), no moves made |
| Steps | 1. Play a long game (to game over if it is reached), reading the probe after each move. 2. Note the stretches where one mix dominates the board (for example several Large Purple blocks, which lack Yellow). 3. In those stretches, as the board gets tighter, note how often the missing primary appears among the new indicators. |
| Expected | When one mix dominates, its missing primary comes noticeably more often as the board gets tighter, but not every time. Early in the game the colours look mixed. The probe's `spawnWeights` shift towards the missing primary as `danger` rises. |
| Automated | manual — a long game judged by eye, with the development build's state probe |
| Roadmap id | [CC-035](https://github.com/rtumelty/Cathartic-Colours/issues/55) |

## Gameplay HUD (HUD)

Pass setup: return to the main menu, choose the Standard 6x6 preset, tap Start and make no move yet.

### TP-HUD-01 — Header and footer content at start

| Field | Content |
|---|---|
| Id | `TP-HUD-01` |
| Preconditions | New Standard 6x6 game, no moves made |
| Steps | 1. Read the header and footer. |
| Expected | The header shows the title, "Moves: 0", "Score: 0" and the status line "Your turn...". The footer shows an instruction line describing the mode, the text "Swipe / Arrow Keys / WASD to Move" and a Main Menu button. |
| Automated | `PlayModeTests.HudCases.TP_HUD_01_HeaderAndFooterShowTheirContentAtStart` — editor, device |
| Roadmap id | — |

### TP-HUD-02 — Board fits between header and footer

| Field | Content |
|---|---|
| Id | `TP-HUD-02` |
| Preconditions | A saved game exists (for the resume) |
| Steps | 1. Start a new game, resume one and restart one, and watch the first moment of each: the board must never show off-centre or the wrong size. 2. Look at the full board. 3. Check that every edge row and column is visible. |
| Expected | No unfitted frame at the start: the board appears already framed, with a short fade (about 0.15 s) after only the background. The whole board is visible and centred in the free area between header and footer, with a margin around it. No row or column is hidden behind the header or footer. |
| Automated | manual — board framing depends on the real screen size; the editor lays the UI out in a render texture, so only a device run (CC-047) shows it |
| Roadmap id | CC-059 |

### TP-HUD-03 — Status label shows whose turn it is

| Field | Content |
|---|---|
| Id | `TP-HUD-03` |
| Preconditions | Game waiting for input |
| Steps | 1. Look for a status line in the HUD. |
| Expected | A status line reading "Your turn..." is visible in the header, under the score, while the game waits for input. It reads "Grid Full!" when the game is over. |
| Automated | `PlayModeTests.HudCases.TP_HUD_03_StatusLabelShowsYourTurnWhileWaitingAndGridFullAtGameOver` — editor, device |
| Roadmap id | CC-028 |

### TP-HUD-04 — Move counter

| Field | Content |
|---|---|
| Id | `TP-HUD-04` |
| Preconditions | New game, "Moves: 0" |
| Steps | 1. Press an arrow key in which a block can move. 2. Press the same direction repeatedly until nothing on the board can move. 3. Press once more. |
| Expected | Moves reads 1 after step 1 and rises by exactly 1 per key press that moves or merges a block. A press where no block moves or merges doesn't count (CC-061): at step 3 Moves stays the same. |
| Automated | `PlayModeTests.HudCases.TP_HUD_04_MoveCounterRisesByOnePerMoveThatMovesABlock` — editor, device |
| Roadmap id | — |

### TP-HUD-05 — Score label shows the running total

| Field | Content |
|---|---|
| Id | `TP-HUD-05` |
| Preconditions | Game in progress, score 0 |
| Steps | 1. Play until two merges have happened (see TP-STD-04). 2. Compare the score after each. |
| Expected | Score stays unchanged on moves with no merge. Each Small-pair merge adds 10 and the label shows the running total (for example 10, then 20), not the last gain. |
| Automated | `PlayModeTests.HudCases.TP_HUD_05_ScoreLabelShowsTheRunningTotal` — editor, device |
| Roadmap id | — |

### TP-HUD-06 — Move, merge and juice feedback

| Field | Content |
|---|---|
| Id | `TP-HUD-06` |
| Preconditions | Game in progress with blocks on the board |
| Steps | 1. Press a direction and watch the blocks: each slides to its new cell (about 0.12 s, ease-out) and squashes a little on landing. 2. Cause a Small pair merge (Tier 1): the mover slides into the target and shrinks, the target pops to its new size with a brief glow flash, a light ripple runs out along the grid lines from the merge cell, and particles burst in the merged tile's shape. 3. Cause a Tier 3 merge (in Standard mode, a Large pair, which clears both tiles): both shrink with a shockwave ring, the burst is larger, and the camera gives a short shake. 4. After each move, watch the blocks settle. |
| Expected | Slides end exactly on the cell. A merge pops the target, and the particles take the tile's shape (round for Red, triangle for Yellow, and so on). Tier 1 gives only the pop, the ripple and the small burst, with no ring or shake. Tier 3 adds the ring, more particles and the shake. No block wobbles or jiggles after a move. A move with no merge makes no ripple. |
| Automated | manual — the look, feel and timing are judged by eye. The effects are checked in the editor by `PlayModeTests.JuiceTests` (ripple, Tier 1 camera still, Tier 3 shake and ring, shaped particles) and `PlayModeTests.MotionTests` (slides and merges finish on their cells) |
| Roadmap id | CC-018 (CC-018.4, CC-018.6) |

### TP-HUD-07 — Neon grid uses the BoardStyle values

| Field | Content |
|---|---|
| Id | `TP-HUD-07` |
| Preconditions | New 4x4 Standard game just loaded |
| Steps | 1. Look at the grid: thin glowing lines on a dark background, evenly spaced cells. 2. Compare it with the board style asset (`DefaultBoardStyle`): the line colour, cell fill, line width and glow strength match its values, and the grid is 4 cells wide and 4 high. |
| Expected | The grid is one object, the `NeonGrid` quad, drawn with the BoardStyle's grid line colour, cell fill, line width and glow strength, and it covers exactly the 4x4 board. No per-cell tint from the colour profile is used. |
| Automated | `PlayModeTests.HudCases.TP_HUD_07_GridUsesTheBoardStylesColours` — editor, device (checks the grid material's values, not the pixels) |
| Roadmap id | CC-018 (CC-018.2) |

### TP-HUD-08 — The neon board's look in each mode

| Field | Content |
|---|---|
| Id | `TP-HUD-08` |
| Preconditions | A new game in each mode: Standard 4x4, Color Merge 4x4 and Advanced Color Merge 6x6 |
| Steps | 1. In each mode, play until tiles of several colours are on the board (Red, Yellow, Blue; Orange, Purple, Green; Rainbow). 2. Check each colour's shape: Red a circle, Yellow a triangle, Blue a square, Orange a five-point star, Purple a plus, Green a diamond, Rainbow a hexagon whose hue bands drift and whose halo is rainbow too. 3. Check the sizes: Small outlined, Medium solid, Large lit with a glowing edge; bigger tiles look thicker and glow more. 4. Check the next-colour indicator: a dim copy of the incoming tile (its colour and shape, Small style) with rings in that shape spreading out, clearly unlike a real tile (CC-007). 5. Check the background is a dark gradient and the grid glows faintly. |
| Expected | Every colour has its own shape, and no two colours share one. The sizes and glow read as in the look chosen at MANUAL 1 (Look A, size style D). The indicator shows the colour and shape of the block that will appear; only an indicator from a save made before CC-007 is neutral (pale grey). |
| Automated | `PlayModeTests.TileVisualTests.AfterAResume_EveryColourAndSizeHasItsOwnVisual` — editor, device (checks one correctly shaped visual per block; the look itself is judged by eye) |
| Roadmap id | CC-018 (CC-018.1, CC-018.3) |

### TP-HUD-09 — Fast moves leave no tile part-way

| Field | Content |
|---|---|
| Id | `TP-HUD-09` |
| Preconditions | Standard 6x6 game with blocks on the board |
| Steps | 1. Press or swipe the directions quickly, several times a second, for about 20 moves, mixing merges and plain slides. 2. Stop and wait one second. 3. Check every block sits in its own cell at full size, with none half-way, half-shrunk or missing. |
| Expected | No block is left mid-slide, mid-shrink or outside its cell, and no block is duplicated. A new move finishes the running animations at once and starts its own; no press is ignored or delayed. |
| Automated | `PlayModeTests.MotionTests.MovesFasterThanTheAnimations_FinishTheRunningOnesAtOnce_AndLeaveNothingPartWay` — editor, device |
| Roadmap id | CC-018 (CC-018.4) |

### Camera tilt (CC-059)

Pass setup: on the phone (a development build), start a Standard 6x6 game and make a few moves so there are blocks on the board. Tilt is read from the phone's motion sensors, so these cases need a real phone.

### TP-HUD-10 — The view tilts with the phone, up to a limit

| Field | Content |
|---|---|
| Id | `TP-HUD-10` |
| Preconditions | Game in progress, phone held in front of you |
| Steps | 1. Tilt the phone slowly away from you and back, then towards you. 2. Lower the left edge, then the right edge. 3. Keep tilting further than about 20°. |
| Expected | The board view tilts the same way as the phone, smoothly, up to about 10° and no further. At every angle the whole board stays visible: no row or column goes under the header or footer. |
| Automated | manual — the sensors and the feel need a real phone. The tilt maths and the fit over the tilt range are checked in the editor by `PlayModeTests.TiltTests` and `PlayModeTests.PerspectiveFitTests` |
| Roadmap id | CC-059 |

### TP-HUD-11 — Holding the phone still drifts the view back to straight on

| Field | Content |
|---|---|
| Id | `TP-HUD-11` |
| Preconditions | Game in progress |
| Steps | 1. Tilt the phone about 10° and hold it still for 5 seconds. |
| Expected | The view tilts, then drifts back to straight on within a few seconds while the phone stays at the angle. Moving the phone again tilts the view again. |
| Automated | manual — needs the phone's sensors. The drift is checked in the editor by `PlayModeTests.TiltTests` |
| Roadmap id | CC-059 |

### TP-HUD-12 — Swipes move the board the expected way while tilted

| Field | Content |
|---|---|
| Id | `TP-HUD-12` |
| Preconditions | Game in progress |
| Steps | 1. Hold the phone tilted about 10°, away from you and to one side. 2. Swipe up, down, left and right. |
| Expected | Each swipe moves the blocks in the swiped direction on screen, exactly as with the phone held straight. The tilt never changes which way a swipe goes. |
| Automated | manual — needs the phone's sensors |
| Roadmap id | CC-059 |

### TP-HUD-13 — With tilt turned off the view stays straight on

| Field | Content |
|---|---|
| Id | `TP-HUD-13` |
| Preconditions | Editor, the `DefaultBoardStyle` asset open in the Inspector |
| Steps | 1. Untick Tilt Enabled on `DefaultBoardStyle`. 2. Make a development build, install it and start a game. 3. Tilt the phone in every direction. 4. Tick Tilt Enabled again afterwards and don't commit the change. |
| Expected | The view stays straight on at every phone angle, framed and centred as in TP-HUD-02. |
| Automated | manual — needs a build with a changed asset and the phone's sensors |
| Roadmap id | CC-059 |

### TP-HUD-14 — Every palette colour is easy to tell apart on the phone (CC-075)

| Field | Content |
|---|---|
| Id | `TP-HUD-14` |
| Preconditions | The phone, with a development build installed. An Advanced Color Merge 6x6 game that holds every colour at several sizes, including a Large Rainbow (reach it by play, or resume a staged board). The default paint scheme |
| Steps | 1. Look at the board at arm's length under the game's glow. 2. Compare Orange with Red and with Yellow, and Yellow with Green, at Small, Medium and Large. 3. Look at the Rainbow tile for a few seconds. |
| Expected | Orange is easy to tell from Red and from Yellow, and Yellow from Green, at every size. The Rainbow tile never looks like a single colour: its hue bands drift and its halo is rainbow too. The shapes (TP-HUD-08) agree with the colours. |
| Automated | manual — device: the glow, the colours and how easy they are to tell apart on the phone's own screen are judged by eye. `ColorProfileTests` (EditMode) keeps every pair of palette colours a minimum OKLab distance apart, and the `PaletteSheet` PlayMode sheet shows both palettes on the phone |
| Roadmap id | CC-075 |

### TP-HUD-15 — Help text names the active scheme's colours (CC-075)

| Field | Content |
|---|---|
| Id | `TP-HUD-15` |
| Preconditions | The default paint scheme. The light scheme has no menu control until CC-055, so it can only be checked by the automated test |
| Steps | 1. Start a new Color Merge game and read the footer text. 2. Start a new Advanced Color Merge game and read it. 3. Start a Standard game and read it. 4. Check the main menu's description for each mode (TP-MENU-02). 5. Automated test only: switch the scheme to light during each game and read the footer again. |
| Expected | Color Merge: "Mix colors like paint", then "(Red+Yellow=Orange, Red+Blue=Purple, Yellow+Blue=Green)", then "Mix + its missing color = Rainbow (clears)". Advanced Color Merge: "Small same color → Medium", "Medium different colors → Large mix", "Large mix + its missing Medium color → Rainbow", "Rainbow + Rainbow → Clear". Standard: "Merge matching tiles", "Small → Medium → Large → Clear". No text says White, Secondary, Magenta or Cyan, and no game text names a light colour in the paint scheme. In the light scheme (automated only) Color Merge reads "Mix colors like light" and "(Red+Green=Yellow, Red+Blue=Magenta, Green+Blue=Cyan)", names no Orange or Purple, and the footer changes the moment the scheme does; Advanced Color Merge still says Rainbow. |
| Automated | `PlayModeTests.HudCases.TP_HUD_15_HelpTextNamesTheActiveSchemesColoursAndFollowsASchemeChange` — editor, device (both schemes, every mode, and a change mid-game); `ColorHelpTextTests` in EditMode checks the wording against the shipped palette |
| Roadmap id | CC-075 |

## Game over (OVER)

Pass setup: from the main menu choose Standard mode, width 4 and height 4 (a small board fills fastest), tap Start and play until the board is full. No save file should exist when the pass starts. TP-OVER-07 is checked on the way, while the 4x4 board fills up, before TP-OVER-01.

### TP-OVER-07 — A free cell always gets the new indicator

| Field | Content |
|---|---|
| Id | `TP-OVER-07` |
| Preconditions | Standard 4x4 game, played as in TP-OVER-01 while the board fills up. Repeat every time a move leaves exactly one empty cell |
| Steps | 1. Make a move that slides or merges so that exactly one cell is empty just before the new indicator is placed (in practice: the board has one empty cell before the move, and your move merges nothing; sliding never changes the number of empty cells). 2. Check the board after that move. 3. If the board is now full but a merge is still possible, press a direction in which nothing merges (for example, towards a wall the blocks are already against) and check the board. |
| Expected | Step 2: the new indicator appears in the one free cell, every time (before CC-021 it sometimes failed to appear). When two or more cells are free after a move, the indicator is in one of them, and over many moves it appears in different cells (not always the same one). Step 3: on a full board no block can slide, so a press that merges nothing changes nothing (CC-061): Moves, Score and the indicator stay the same. A merging move then always frees a cell for the next indicator, and play continues while a merge is possible. Mark "not reached" if the board never has exactly one free cell after a move. |
| Automated | `PlayModeTests.GameOverCases.TP_OVER_07_AFreeCellAlwaysGetsTheNewIndicator` — editor, device |
| Roadmap id | CC-021 (fixed in CC-006) |

### TP-OVER-01 — Full board with a merge available keeps playing

| Field | Content |
|---|---|
| Id | `TP-OVER-01` |
| Preconditions | Standard 4x4 game; play until all 16 cells are occupied (the indicator counts as occupied; the board usually becomes full when a new indicator takes the last free cell, see TP-OVER-07) |
| Steps | 1. When the board becomes full, check whether two same-colour, same-size blocks touch. 2. If so, press along them to merge. |
| Expected | While the board is full but at least one adjacent pair can merge, the game-over panel does not appear and the move that merges is accepted. If the board fills with no mergeable pair the game ends instead: continue with TP-OVER-02. |
| Automated | `PlayModeTests.GameOverCases.TP_OVER_01_FullBoardWithAMergeAvailableKeepsPlaying` — editor, device |
| Roadmap id | — |

### TP-OVER-02 — Game over appears when full and no merge exists

| Field | Content |
|---|---|
| Id | `TP-OVER-02` |
| Preconditions | Continuing from TP-OVER-01; keep pressing directions until the board is full and no adjacent pair can merge |
| Steps | 1. Make the move that fills the last cell with no merge available. 2. Watch the status label and the board for about a second. |
| Expected | The status label reads "Grid Full!" at once. The game-over panel is not up at once: after the dim-and-flicker sequence (see TP-OVER-08, about 0.9 s after the move) a full-screen game-over panel appears over the board with a Restart button and a Main Menu button. Score and Moves keep their final values. |
| Automated | `PlayModeTests.GameOverCases.TP_OVER_02_GameOverAppearsWhenFullAndNoMergeExists` — editor, device |
| Roadmap id | CC-018 (CC-018.6) for the sequence before the panel |

### TP-OVER-08 — Game over dims the tiles, flickers the grid, then shows the panel

| Field | Content |
|---|---|
| Id | `TP-OVER-08` |
| Preconditions | Continuing from TP-OVER-02 (the same ending move), on a board with tiles on it |
| Steps | 1. Make the move that ends the game. 2. Watch the tiles and the grid for about a second before the panel shows. |
| Expected | The tiles dim one after another, not all at once, and end dimmed. The grid flickers out and stays dimmed. The panel is not up the moment the game ends; it appears after the sequence, about 0.8 s after the ending move lands, and the whole sequence is well under 1.2 s. Restart (TP-OVER-04) brings the tiles and grid back to full brightness. |
| Automated | `PlayModeTests.JuiceTests.GameOver_DimsTheTilesAndFlickersTheGrid_ThenShowsThePanel_AndARestartBringsItAllBack` — editor, device |
| Roadmap id | CC-018 (CC-018.6) |

### TP-OVER-09 — A game that loads already over shows the panel at once

| Field | Content |
|---|---|
| Id | `TP-OVER-09` |
| Preconditions | A save of a finished game. No play path leaves one (the save is deleted at game over, see TP-OVER-06), so only the automated case builds one |
| Steps | Not done by hand. The automated case writes a finished-game save, starts the game and taps Resume. |
| Expected | The game-over panel is up straight away, with the tiles already dimmed and the grid at its dimmed level. There is no sequence to wait for. |
| Automated | `PlayModeTests.JuiceTests.AGameThatLoadsAlreadyOver_ShowsThePanelAtOnce_WithTheTilesDimmed` — editor, device |
| Roadmap id | CC-018 (CC-018.6) |

### TP-OVER-03 — Moves, sound and Moves counter are unchanged after game over

| Field | Content |
|---|---|
| Id | `TP-OVER-03` |
| Preconditions | Game-over panel showing ("Grid Full!", after TP-OVER-08), sound audible |
| Steps | 1. Note Score, Moves and the board. 2. Press the up, down, left and right arrow keys, then W, A, S and D, one at a time. 3. Swipe in all four directions if on a touch device. |
| Expected | No move sound or any other sound plays. The board, Score and Moves do not change (Moves does not rise). The panel stays up. |
| Automated | `PlayModeTests.GameOverCases.TP_OVER_03_NothingChangesAfterGameOverWhateverIsPressed` — editor, device |
| Roadmap id | CC-023 (fixed in CC-006) |

### TP-OVER-04 — Restart starts a fresh game

| Field | Content |
|---|---|
| Id | `TP-OVER-04` |
| Preconditions | Game-over panel showing |
| Steps | 1. Tap Restart once. |
| Expected | The panel disappears. The new board starts with one indicator at (2, 2), showing a colour, which turns into its block on its own, and a new indicator appears (CC-061). Score reads 0 and Moves reads 0. The game accepts moves again. One click restarts once. |
| Automated | `PlayModeTests.GameOverCases.TP_OVER_04_RestartStartsAFreshGame` — editor, device |
| Roadmap id | CC-028 |

### TP-OVER-05 — Restart does not duplicate the grid

| Field | Content |
|---|---|
| Id | `TP-OVER-05` |
| Preconditions | Game-over panel showing, after TP-OVER-02 (the Standard 4x4 game) |
| Steps | 1. In the editor, in the Hierarchy, type `NeonGrid` in the search box and count the results. 2. Tap Restart. 3. Count the results again. |
| Expected | Exactly one `NeonGrid` object before the restart and exactly one after it. The grid is one quad that covers the board (since CC-018.2 there are no per-cell objects), so a restart reuses it rather than adding one. |
| Automated | `PlayModeTests.GameOverCases.TP_OVER_05_RestartDoesNotDuplicateTheGrid` — editor, device |
| Roadmap id | CC-029, CC-018 (CC-018.2) |

### TP-OVER-06 — No resume offered after a finished game

| Field | Content |
|---|---|
| Id | `TP-OVER-06` |
| Preconditions | The game restarted in TP-OVER-04 (and checked in TP-OVER-05), no move made since |
| Steps | 1. Tap the footer Main Menu button. 2. Look at the main menu. |
| Expected | The main menu shows no Resume button, because the save file is deleted when the game ends and no move has been made since. |
| Automated | `PlayModeTests.GameOverCases.TP_OVER_06_NoResumeIsOfferedAfterAFinishedGame` — editor, device |
| Roadmap id | — |

## Save/Resume (SAVE)

Pass setup: start on the main menu with no Resume button (the state after TP-OVER-06). Use the Standard 6x6 preset. TP-SAVE-06 needs a build running on a device. TP-SAVE-10 and TP-SAVE-11 need access to the save folder (editor, or `adb` on a device); run them last.

### TP-SAVE-01 — Resume button appears after a move

| Field | Content |
|---|---|
| Id | `TP-SAVE-01` |
| Preconditions | Main menu with no Resume button |
| Steps | 1. Choose Standard 6x6 and tap Start. 2. Make one move. 3. Tap the footer Main Menu button. |
| Expected | The main menu now shows a Resume button. |
| Automated | `PlayModeTests.SaveCases.TP_SAVE_01_ResumeButtonAppearsAfterAMove` — editor, device |
| Roadmap id | — |

### TP-SAVE-02 — Resume restores the saved game

| Field | Content |
|---|---|
| Id | `TP-SAVE-02` |
| Preconditions | Resume button showing; first start a new game, make several moves until you have a score above 0, and write down the Moves, Score and the position, colour and size of every coloured block, then tap Main Menu |
| Steps | 1. On the menu select the Color Merge 4x4 preset. 2. Tap Resume. |
| Expected | The saved game loads as a Standard 6x6 game, not as Color Merge 4x4. Moves and Score equal the noted values and every coloured block is in its noted position with its colour and size. The board is fitted to the screen under the header from the first frame, not drawn at the wrong size and then corrected (CC-054). |
| Automated | `PlayModeTests.SaveCases.TP_SAVE_02_ResumeRestoresTheSavedGame` — editor, device (check the device screenshot for the framing) |
| Roadmap id | CC-054 |

### TP-SAVE-03 — The indicator is unchanged after resume

| Field | Content |
|---|---|
| Id | `TP-SAVE-03` |
| Preconditions | The game resumed in TP-SAVE-02; you noted the indicator's cell and colour before leaving |
| Steps | 1. Without pressing any key, compare the indicator's cell and colour with the noted values. |
| Expected | The indicator is in the same cell as before leaving, still shows the same colour and shape (CC-007), and no additional indicator appeared. |
| Automated | `PlayModeTests.SaveCases.TP_SAVE_03_IndicatorIsUnchangedAfterResume` — editor, device |
| Roadmap id | CC-022 (fixed in CC-006) |

### TP-SAVE-07 — Nothing changes after resume until the first move

| Field | Content |
|---|---|
| Id | `TP-SAVE-07` |
| Preconditions | The game resumed in TP-SAVE-02; you noted Moves, Score and the board before leaving |
| Steps | 1. Without pressing any key, wait 5 seconds and compare Moves, Score, every block and the indicator with the noted values. 2. Make one move. |
| Expected | Step 1: everything matches the noted values and no sound plays. Step 2: Moves rises by exactly 1, the indicator turns into the block it showed (it does not move), and one new indicator appears. |
| Automated | `PlayModeTests.SaveCases.TP_SAVE_07_NothingChangesAfterResumeUntilTheFirstMove` — editor, device |
| Roadmap id | CC-022 (fixed in CC-006) |

### TP-SAVE-04 — Play continues and later moves are saved

| Field | Content |
|---|---|
| Id | `TP-SAVE-04` |
| Preconditions | Resumed game from TP-SAVE-02 |
| Steps | 1. Make two moves and note Moves, Score and the board. 2. Tap Main Menu. 3. Tap Resume. |
| Expected | Moves continues from the resumed count (it rises by 1 per move). The second resume shows the state after the two further moves, not the earlier save. |
| Automated | `PlayModeTests.SaveCases.TP_SAVE_04_PlayContinuesAndLaterMovesAreSaved` — editor, device |
| Roadmap id | — |

### TP-SAVE-05 — A new game keeps the old save until its first move

| Field | Content |
|---|---|
| Id | `TP-SAVE-05` |
| Preconditions | Main menu with a Resume button |
| Steps | 1. Tap Start (a new game). 2. Without moving, tap Main Menu. 3. Tap Resume and note the board. 4. Tap Main Menu, tap Start, make one move, tap Main Menu, tap Resume. |
| Expected | Step 3 shows the old saved game from TP-SAVE-04. In step 4 the Resume button loads the new game's state (Moves 1) instead of the old one. |
| Automated | `PlayModeTests.SaveCases.TP_SAVE_05_ANewGameKeepsTheOldSaveUntilItsFirstMove` — editor, device |
| Roadmap id | — |

### TP-SAVE-06 — Force-closing the app keeps the last move

| Field | Content |
|---|---|
| Id | `TP-SAVE-06` |
| Preconditions | Build installed on a device; game in progress with at least 3 moves made |
| Steps | 1. Note Moves and Score. 2. Make one more move and note the new values. 3. Force-close the app from the system app switcher. 4. Relaunch and tap Resume. |
| Expected | The Resume button shows. The game loads with the Moves and Score from after the last completed move in step 2. |
| Automated | manual — force-closing the app needs a device (CC-047) |
| Roadmap id | — |

### TP-SAVE-08 — An unusable save is set aside (editor)

| Field | Content |
|---|---|
| Id | `TP-SAVE-08` |
| Preconditions | Running in the Unity editor. A saved game exists from a new game with exactly one move (so there is no backup to fall back to), then stop Play mode. Know the save folder: `Application.persistentDataPath` (on Windows `%USERPROFILE%\AppData\LocalLow\<company>\<product>`) |
| Steps | 1. Open `savegame.json` in a text editor and change `"version": "1.0"` to `"version": "99.0"`; save. 2. Enter Play mode on the main menu. 3. Look at the menu and the Console. 4. Look in the save folder. |
| Expected | No Resume button. The Console shows one warning, `Save rejected: reason=UnknownVersion file=savegame.json detail=99.0 movedTo=savegame.bad.<timestamp>.json`. The folder has that `savegame.bad.<timestamp>.json` file (with your edit) and no `savegame.json`. Repeat with a file cut off half-way: same result. |
| Automated | `PlayModeTests.SaveCases.TP_SAVE_08_AnUnusableSaveIsSetAside` — editor, device |
| Roadmap id | CC-031 |

### TP-SAVE-09 — Saving leaves no temporary file

| Field | Content |
|---|---|
| Id | `TP-SAVE-09` |
| Preconditions | A game in progress (any device or the editor) |
| Steps | 1. Make several moves. 2. Look in the save folder (editor: as in TP-SAVE-08). |
| Expected | `savegame.json`, `savegame.1.json` and `savegame.2.json` are there (the last three moves; only `savegame.json` after a new game's first move), and no `savegame.json.tmp`. Resume restores the last move as in TP-SAVE-02. |
| Automated | `PlayModeTests.SaveCases.TP_SAVE_09_SavingLeavesNoTemporaryFile` — editor, device |
| Roadmap id | CC-031, CC-042 |

### TP-SAVE-12 — Resume a game saved by the previous build

| Field | Content |
|---|---|
| Id | `TP-SAVE-12` |
| Preconditions | Device with the develop build from before CC-008 (any develop build from before the CC-008 PR) and a game in progress with at least 3 moves. Note Moves, Score, the board, the mode and the next-colour indicator toggle, then tap Main Menu. Have the CC-008 APK ready |
| Steps | 1. Run `adb devices` and check the phone is listed as `device`. 2. Run `adb install -r <CC-008 apk>` over the old build (keeps the save data). 3. Launch the app and tap Resume. 4. Compare with the noted values. 5. Make one move. 6. Make two more moves, tap Main Menu, then tap Resume. |
| Expected | `adb` prints `Success`. Step 3: the game loads in the noted mode with the noted toggle, and Moves, Score and every block (colour, size and cell) and the indicator match the noted values. Step 5: the indicator resolves to a Small Red, Yellow or Blue block and, with the toggle on, a new indicator appears in an empty cell; Moves rises by exactly 1. *For a build from before CC-007:* at step 3 the indicator is neutral (pale grey), at step 5 it takes a random Red, Yellow or Blue, and the new indicator shows its colour. Step 6: play continues, Moves rises by 1 per move, and the second Resume shows the state after those moves. |
| Automated | manual — needs the previous develop build installed on a device (CC-047) |
| Roadmap id | CC-008, CC-007 (an indicator saved before CC-007 resumes neutral) |

### TP-SAVE-13 — A resumed full board cascades in within 0.6 s

| Field | Content |
|---|---|
| Id | `TP-SAVE-13` |
| Preconditions | A saved game whose board is full of blocks, so the Resume button shows. The automated cases build one; by hand, play a 6x6 Standard game until every cell holds a block, then close the app |
| Steps | 1. Tap Resume. 2. Watch the blocks appear: they come in as diagonals, starting from the bottom-left cell. 3. Time it: the last block is in place within about 0.6 s. 4. Repeat, and press an arrow while the blocks are still appearing. |
| Expected | Blocks appear one diagonal after another from the bottom-left, and every block is in place within 0.6 s on any board size. A move during the cascade finishes it at once: the move is made and no block is left half-grown. |
| Automated | `PlayModeTests.CascadeTests.ResumingAFullBoard_CascadesFromTheBottomLeft_AndFinishesWithinTheCap` and `PlayModeTests.CascadeTests.AMoveDuringTheCascade_FinishesItAtOnce_AndLeavesEveryVisualAtRest` — editor, device |
| Roadmap id | CC-018 (CC-018.5) |

### TP-SAVE-14 — A save from before CC-007 resumes with a neutral indicator

| Field | Content |
|---|---|
| Id | `TP-SAVE-14` |
| Preconditions | A saved Standard game whose indicator was saved before CC-007 (the old all-colours wildcard). The automated case writes one; by hand, use TP-SAVE-12 with a build from before CC-007 |
| Steps | 1. Tap Resume. 2. Look at the indicator. 3. Make one move. |
| Expected | Step 2: the indicator is neutral: pale grey, with a rounded outline no tile uses. Step 3: it becomes a Small Red, Yellow or Blue block in place, and the new indicator shows its colour and shape. |
| Automated | `PlayModeTests.SaveCases.TP_SAVE_14_ASaveFromBeforeCC007ResumesWithANeutralIndicator` — editor, device |
| Roadmap id | CC-007 |

### TP-SAVE-15 — An Advanced Color Merge game keeps its bias after resume (CC-035)

| Field | Content |
|---|---|
| Id | `TP-SAVE-15` |
| Preconditions | Development build with the state probe. An Advanced Color Merge 6x6 game in progress with at least 3 moves and `danger` above 0 |
| Steps | 1. Read the probe and note `spawnPolicy`, `danger` and `spawnWeights` (red, green, blue). 2. Tap Main Menu. 3. Tap Resume. 4. Without moving, read the probe again. 5. Make one move and read the probe again. |
| Expected | Step 4: `spawnPolicy` is NeedBiased and `danger` and `spawnWeights` equal the values noted in step 1. Step 5: the policy stays NeedBiased and the weights change as the board changes. The bias continues after resume: the profile is not saved, so the resumed game uses the current Advanced Color Merge profile. |
| Automated | manual — reads the development build's state probe before and after resume |
| Roadmap id | [CC-035](https://github.com/rtumelty/Cathartic-Colours/issues/55) |

### TP-SAVE-10 — A broken newest save resumes one move earlier

| Field | Content |
|---|---|
| Id | `TP-SAVE-10` |
| Preconditions | Editor or device. A game in progress with at least 3 moves; note Moves, Score and the board before the last move and after it. Know the save folder (editor: as in TP-SAVE-08; device: `/sdcard/Android/data/com.eggspree.colors/files/`, read and written with `adb pull` and `adb push`) |
| Steps | 1. Return to the main menu and quit (editor: stop Play mode). 2. Replace the contents of `savegame.json` with `broken`. 3. Launch again (editor: enter Play mode) and look at the menu. 4. Tap Resume. 5. Look in the save folder. |
| Expected | Step 3: the Resume button shows. Step 4: the game resumes with the Moves, Score and board from before the last move. No message is shown. Step 5: a `savegame.bad.<timestamp>.json` file holds `broken`, and `savegame.json` holds the earlier move. The Console (editor) shows one warning, `Save rejected: reason=Unreadable file=savegame.json detail=<parser message> movedTo=savegame.bad.<timestamp>.json`. |
| Automated | `PlayModeTests.SaveCases.TP_SAVE_10_ABrokenNewestSaveResumesOneMoveEarlier` — editor, device |
| Roadmap id | CC-042 |

### TP-SAVE-11 — Backups belong to one game

| Field | Content |
|---|---|
| Id | `TP-SAVE-11` |
| Preconditions | A game in progress with at least 3 moves (the save folder has `savegame.json`, `.1` and `.2`) |
| Steps | 1. Tap Main Menu, then Start (a new game), and make one move. 2. Look in the save folder. 3. Play the new game to game over. 4. Look in the save folder and at the main menu. |
| Expected | Step 2: only `savegame.json` (the new game's first move); no `.1` or `.2` from the old game. Step 4: no `savegame.json`, `.1`, `.2` or `.tmp` remains (`savegame.bad.<timestamp>.json` files from earlier tests may stay, at most three), and the menu shows no Resume. |
| Automated | `PlayModeTests.SaveCases.TP_SAVE_11_BackupsBelongToOneGame` — editor, device |
| Roadmap id | CC-042 |

### TP-SAVE-16 — Resume a game saved before the paint colours (CC-075)

| Field | Content |
|---|---|
| Id | `TP-SAVE-16` |
| Preconditions | Device with a build from before CC-075 and an Advanced Color Merge 6x6 game in progress that holds a Small block of each of the three light colours and several mixes, at least one Large White block among them. Note each block's cell, colour and size, then tap Main Menu. Have the CC-075 APK ready (`adb install -r` keeps the save) |
| Steps | 1. Install the CC-075 APK over the old build. 2. Launch the app and tap Resume. 3. Compare each block with the noted board. 4. Make two moves. |
| Expected | Every block is in place with the same size, in the new colours: where the old build showed Green the game shows Yellow, where it showed Yellow it shows Orange (Magenta becomes Purple, Cyan becomes Green, Red and Blue stay), and a White block is a Rainbow hexagon. Moves, Score and the indicator match the noted values. Play continues normally and a Large Rainbow still pairs with another Large Rainbow to clear. |
| Automated | manual — device: needs a save written by a build from before CC-075. The numbers-not-names behaviour behind it is checked by `SaveRestoreTests.ASaveFromBeforeThePaintRename_LoadsEveryColourByItsNumber` (EditMode) |
| Roadmap id | CC-075 |

## Audio (AUDIO)

Pass setup: start on the main menu, choose the Standard 4x4 settings (custom width and height 4) and tap Start with speakers or headphones on and the device volume up. The Color Merge and Advanced Color Merge clear sounds are the same as the Standard Large pair sound; test them only if time allows. TP-AUDIO-06 starts from a fresh clone and plays the game in the Unity editor. TP-AUDIO-05 is a separate check in FMOD Studio and needs no game running.

### TP-AUDIO-01 — Move sound on each move

| Field | Content |
|---|---|
| Id | `TP-AUDIO-01` |
| Preconditions | New game, sound audible |
| Steps | 1. Press an arrow key once. 2. Repeat four more times. |
| Expected | A move sound plays on each key press, at the moment of the press (the merge sound for a move also plays with that move, not later). |
| Automated | `PlayModeTests.AudioCases.TP_AUDIO_01_MoveSoundOnEachMove` — editor, device. Since CC-048 it starts from a known board (a red and a green Small block, spawning off), so no random spawn can add a merge sound |
| Roadmap id | CC-048 |

### TP-AUDIO-02 — Merge sound follows the moving block's size

| Field | Content |
|---|---|
| Id | `TP-AUDIO-02` |
| Preconditions | Game in progress; extended play for Medium and Large merges |
| Steps | 1. Merge two Small blocks (see TP-STD-04). 2. Later merge two Medium blocks (TP-STD-07). 3. Later clear two Large blocks (TP-STD-07). |
| Expected | A merge sound plays in each merge. The sound is picked by the size of the moving block, not the block produced: the small merge sound for Small + Small, the medium merge sound for Medium + Medium (although a Large block results), the large merge sound for Large + Large. If the three sounds are distinct to the ear, the tester can tell them apart. |
| Automated | `PlayModeTests.AudioCases.TP_AUDIO_02_MergeSoundFollowsTheMovingBlocksSize` — editor, device |
| Roadmap id | — |

### TP-AUDIO-03 — Game-over sound

| Field | Content |
|---|---|
| Id | `TP-AUDIO-03` |
| Preconditions | Game in progress on a 4x4 board, played until the board is full with no merge available |
| Steps | 1. Make the move that ends the game. 2. Listen. |
| Expected | The game-over sound plays once when the game-over panel appears and does not repeat. |
| Automated | `PlayModeTests.AudioCases.TP_AUDIO_03_GameOverSoundPlaysOnceAndDoesNotRepeat` — editor, device |
| Roadmap id | — |

### TP-AUDIO-04 — No move sound for a rejected move

| Field | Content |
|---|---|
| Id | `TP-AUDIO-04` |
| Preconditions | Game-over panel showing |
| Steps | 1. Press an arrow key. 2. Press it again. |
| Expected | No sound plays, because moves are ignored after game over. |
| Automated | `PlayModeTests.AudioCases.TP_AUDIO_04_NoSoundForARejectedMoveAfterGameOver` — editor, device |
| Roadmap id | CC-023 (fixed in CC-006) |

### TP-AUDIO-07 — Invalid-move sound

| Field | Content |
|---|---|
| Id | `TP-AUDIO-07` |
| Preconditions | A game in progress with a block against the left wall; sound audible |
| Steps | 1. Swipe left so nothing can slide or merge. 2. Swipe left again twice more. 3. Make a move that does slide a block. |
| Expected | Each rejected swipe plays the invalid-move sound once, with the short camera shake, and Moves and Score do not change. The valid move plays the normal move sound and no invalid-move sound. No `[Audio] Could not play` warning appears in the Console. |
| Automated | manual — the sound itself is not audible to a test; the event being raised is covered by `ECS.Tests.BoardStepSystemTests`, and the event being in every platform's banks by the EditMode test `Gameplay.Tests.FMODEventPathTests` (CC-068), and its being loaded at runtime by `PlayModeTests.InvalidMoveAudioTests.TheInvalidMoveEvent_IsInTheLoadedBanks` (CC-066) |
| Roadmap id | CC-064, CC-066, CC-068 |

### TP-AUDIO-06 — Editor plays all five events after a clean checkout

| Field | Content |
|---|---|
| Id | `TP-AUDIO-06` |
| Preconditions | A fresh clone of the repo; FMOD Studio not installed or not needed; the Unity editor named in `ProjectVersion.txt` (6000.7.0f1); sound audible |
| Steps | 1. Open the Unity project and open the Console. 2. Play from the main menu scene and start a game. 3. Make moves, including a small, medium and large merge if they arise. 4. Play until game over. |
| Expected | The move sound, each merge sound reached and the game-over sound all play. The Console shows no FMOD errors and no "Event not found" warnings. |
| Automated | `PlayModeTests.AudioCases.TP_AUDIO_06_AllFiveEventsAreRaisedWithNoErrorOrMissingEvent` — editor, device |
| Roadmap id | CC-003 |

### TP-AUDIO-05 — FMOD project contains the six game events

| Field | Content |
|---|---|
| Id | `TP-AUDIO-05` |
| Preconditions | A fresh clone of the repo; FMOD Studio 2.04 installed |
| Steps | 1. Open `Cathartic Colours - FMOD/Cathartic Colours - FMOD.fspro` in FMOD Studio. 2. Open the Events browser. 3. Open the platforms list (Project, Platforms). |
| Expected | No migration prompt appears. Both the Desktop and Mobile platforms are present. The Events browser lists the folder `SFX` with the six events `BlockMove`, `BlockMergeSmall`, `BlockMergeMedium`, `BlockMergeLarge`, `GameOver` and `InvalidMove`, all assigned to the Master bank. |
| Automated | manual — FMOD Studio check with no game running |
| Roadmap id | CC-003, CC-066 |

## Android build (DROID)

Pass setup: a clean checkout of the branch under test in the agent sandbox, the Unity editor closed, and the editor named in `ProjectVersion.txt` (6000.7.0f1) installed with Android Build Support; the scripts find it through `tools/unity-editor.ps1`. TP-DROID-01 and TP-DROID-02 run the build script; TP-DROID-03 and TP-DROID-04 need a phone with USB debugging on (see [Android build](systems/build-android.md)). TP-DROID-05 times rebuilds, and TP-DROID-06 builds the other profiles last, because each profile switch costs a full C++ rebuild. Run them in that order. TP-DROID-07 needs no build and can run any time, since `-PrintVersionCode` doesn't start Unity. TP-DROID-08 needs a phone and a develop build made after a feature branch merged. TP-DROID-09 to TP-DROID-15 need a phone with a development build installed and run from `tools/device-cases/` (`tools\run-playthrough.ps1 -Device -Area DROID`, CC-047); the scripts that make moves back up the save on the phone first and restore it afterwards. Rotation has no case: the game is locked to portrait.

### TP-DROID-01 — Script build on a clean checkout

| Field | Content |
|---|---|
| Id | `TP-DROID-01` |
| Preconditions | Sandbox on the branch under test, editor closed |
| Steps | 1. From the repo root run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\build-android.ps1`. 2. Note the `APK:` path printed at the end. 3. Run `aapt dump badging <apk>` from the Android SDK's `build-tools` folder. |
| Expected | Exit code 0 and the APK path is printed. The file is in `Cathartic Colours/Builds/Android/`. `aapt` shows package `com.eggspree.colors` and `versionCode` equal to the code that `-PrintVersionCode` shows (`base × 100 + ahead`, see TP-DROID-07). `git status` shows no modified files after the build. |
| Automated | manual — runs the Android build script and inspects the APK; a build step, not gameplay |
| Roadmap id | CC-004, CC-002, CC-040 |

### TP-DROID-02 — Failed build exits non-zero

| Field | Content |
|---|---|
| Id | `TP-DROID-02` |
| Preconditions | Editor closed |
| Steps | 1. Run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\build-android.ps1 -SkipVersionCode`. 2. Check the exit code and the log (its path is printed by the script). |
| Expected | Exit code 2. The log contains "Missing required argument -versionCode". No APK is written. |
| Automated | manual — checks the build script's exit code and log; a build step, not gameplay |
| Roadmap id | CC-004 |

### TP-DROID-03 — Install over an older build

| Field | Content |
|---|---|
| Id | `TP-DROID-03` |
| Preconditions | An older APK installed on the phone with a saved game in progress; a newer APK from TP-DROID-01 |
| Steps | 1. Run `adb devices` and check the phone is listed as `device`. 2. Run `adb install -r <newer apk>`. 3. Launch the app and tap Resume. |
| Expected | `adb` prints `Success`. The app keeps its saved game: Resume loads it with the same Moves and Score. |
| Automated | `tools/device-cases/TP-DROID-08.ps1` — device (the same steps as TP-DROID-08, on any newer build; CC-047) |
| Roadmap id | CC-004 |

### TP-DROID-04 — Launch and play on the phone

| Field | Content |
|---|---|
| Id | `TP-DROID-04` |
| Preconditions | The newer build installed (TP-DROID-03), sound audible |
| Steps | 1. Launch the app from the phone's launcher. 2. Start a Standard game, play a few swipe moves, then go back to the menu. 3. Repeat in Color Merge and Advanced Color Merge. 4. Resume a game. |
| Expected | The app starts without waiting for a debugger. Swipes move blocks, merge sounds play, each mode plays, and Resume restores the saved game. Report any difference from the editor. |
| Automated | manual — needs a phone: touch feel and audible sound (CC-047). The play steps can be run with `tools/device.ps1`; see the example in [test-automation](systems/test-automation.md#example-tp-droid-04-run-by-an-agent-2026-11-28) |
| Roadmap id | CC-004, CC-002, CC-043 |

### TP-DROID-05 — Rebuild times

| Field | Content |
|---|---|
| Id | `TP-DROID-05` |
| Preconditions | TP-DROID-01 just built the development profile on this commit (warm `Library/`), editor closed |
| Steps | 1. Run `tools\build-android.ps1` again with no changes and note `Elapsed`. 2. Change one string literal in a C# script (for example a log message), run it again, note `Elapsed`, then revert the change. 3. Open `Cathartic Colours/Library/Bee/buildreport.json` in `ui.perfetto.dev` and find `Building Gradle project`. |
| Expected | The unchanged rebuild takes about 1 minute, and the one-line change about 2 minutes (well under 5). The trace opens and shows the build steps. If a run is much slower, check the log's `PostProcess task ... took` lines ([Reading a slow build](systems/build-android.md#reading-a-slow-build)). |
| Automated | manual — times Android builds |
| Roadmap id | CC-043 |

### TP-DROID-06 — Build the other profiles

| Field | Content |
|---|---|
| Id | `TP-DROID-06` |
| Preconditions | Editor closed. Allow about 30 minutes per step: each profile switch recompiles all C++. |
| Steps | 1. Run `tools\build-android.ps1 -Profile Debuggable`. 2. Install the APK and attach Rider or Visual Studio to the app on the phone (Unity debugger, Android player). 3. Optionally run `tools\build-android.ps1 -Profile Release`. 4. Run `tools\build-android.ps1` (the default profile) to switch back. 5. Check `git status`. |
| Expected | Step 1 writes `...-dev.apk` and the debugger can attach. Step 3 writes `...-release.aab`. Step 4 writes `...-dev.apk` again. No step changes tracked files. |
| Automated | manual — builds and debugs the other Android profiles on a phone |
| Roadmap id | CC-043 |

### TP-DROID-07 — Print the version code

| Field | Content |
|---|---|
| Id | `TP-DROID-07` |
| Preconditions | A feature branch with at least one commit ahead of `develop`, and a clean checkout of `develop` (e.g. a temporary worktree). No build needed |
| Steps | 1. On the feature branch, run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\build-android.ps1 -PrintVersionCode`. 2. Run the same command in the `develop` checkout. 3. Run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\build-android.ps1 -PrintVersionCode -VersionCode 5` on the branch. |
| Expected | Steps 1 and 2 exit 0 and print three lines: `Develop base`, `Commits ahead of develop` and `Version code`. No Unity starts. `develop` shows ahead 0 and a code equal to its base × 100. The branch's code is between `develop`'s code and `develop`'s code + 100. Step 3 prints `Version code: 5` as the override, and git is not used. |
| Automated | manual — checks a PowerShell script's output on git branches; not gameplay |
| Roadmap id | CC-039 |

### TP-DROID-08 — Develop build installs over a feature-branch build

| Field | Content |
|---|---|
| Id | `TP-DROID-08` |
| Preconditions | A feature-branch APK installed on the phone with a saved game in progress (built before the branch merged). A `develop` APK built after that branch merged, with a higher code. The phone is connected (see TP-DROID-03) |
| Steps | 1. Run `adb devices` and check the phone is listed as `device`. 2. Run `adb install -r <develop apk>`. 3. Launch the app and tap Resume. |
| Expected | `adb` prints `Success`, with no `INSTALL_FAILED_VERSION_DOWNGRADE` and no uninstall. Resume loads the saved game with the same Moves and Score. |
| Automated | `tools/device-cases/TP-DROID-08.ps1` — device |
| Roadmap id | CC-039 |

### TP-DROID-09 — Cold start reaches the menu

| Field | Content |
|---|---|
| Id | `TP-DROID-09` |
| Preconditions | A development build installed; the phone connected, awake and unlocked |
| Steps | 1. Stop the app (`tools\device.ps1 stop`). 2. Launch it (`launch`) and note `TotalTime` and `ready`. 3. Wait for the Start button. |
| Expected | The main menu shows with the Start button visible within 10 s of the launch (`ready` ≤ 10000 ms). On the S23 it's about 4.5 s. Before [CC-050](https://github.com/rtumelty/Cathartic-Colours/issues/111) it was about 14 to 17 s, because the development build waited 12 s for a profiler; a start over 10 s most likely means Autoconnect Profiler is back on in the Development build profile. Release builds don't wait. |
| Automated | `tools/device-cases/TP-DROID-09.ps1` — device |
| Roadmap id | CC-047, CC-050 |

### TP-DROID-10 — Home and return keep the game

| Field | Content |
|---|---|
| Id | `TP-DROID-10` |
| Preconditions | A game in progress on the phone |
| Steps | 1. Make a move. 2. Press Home. 3. Open the app again from the launcher or recent apps. 4. Make another move. |
| Expected | The app returns quickly (a hot start) to the same game: same board, Moves and Score. The next move counts as usual. |
| Automated | `tools/device-cases/TP-DROID-10.ps1` — device |
| Roadmap id | CC-047 |

### TP-DROID-11 — The Back key

| Field | Content |
|---|---|
| Id | `TP-DROID-11` |
| Preconditions | The phone on the main menu, then in a game |
| Steps | 1. On the main menu, press Back. 2. Start a game, make a move, press Back. |
| Expected | Back does nothing: the app keeps running, on the same screen, with the same board, Moves and Score. The game has no Back handling (current behaviour, not a design decision). |
| Automated | `tools/device-cases/TP-DROID-11.ps1` — device |
| Roadmap id | CC-047 |

### TP-DROID-12 — Real touch swipes

| Field | Content |
|---|---|
| Id | `TP-DROID-12` |
| Preconditions | A new game on the phone |
| Steps | 1. Swipe left, up, right and down across the screen with a finger (or `tools\device.ps1 swipe`). 2. Make a short drag of about 20 pixels. |
| Expected | Each long swipe counts as one move (Moves rises by 1 each time). The short drag makes no move. This is TP-STD-08 with the phone's own touch input instead of the Input System's test touchscreen. |
| Automated | `tools/device-cases/TP-DROID-12.ps1` — device |
| Roadmap id | CC-030, CC-047 |

### TP-DROID-13 — Save cost per move

| Field | Content |
|---|---|
| Id | `TP-DROID-13` |
| Preconditions | A development build (it logs a `SaveTiming` line per save, CC-042) |
| Steps | 1. Start a new game. 2. Make 20 moves. 3. Read the `SaveTiming ... totalMs=` lines from `adb logcat -s Unity`. |
| Expected | At least 10 saves logged. The median save takes no more than 8 ms and the 95th percentile no more than 16 ms (one frame at 60 Hz). CC-042 measured 2.84 ms median and 3.60 ms p95 on this phone. |
| Automated | `tools/device-cases/TP-DROID-13.ps1` — device |
| Roadmap id | CC-042, CC-047 |

### TP-DROID-14 — Start Game after a kill starts a new game

| Field | Content |
|---|---|
| Id | `TP-DROID-14` |
| Preconditions | A development build on the phone and a saved game with at least one move (the Resume button shows) |
| Steps | 1. Tap Resume. 2. Kill the app (`tools\device.ps1 stop`, or swipe it away in the recents list). 3. Open the game and tap Start Game. |
| Expected | The gameplay scene shows a new game with Moves at 0, not the old save. Before CC-051 a stale `LoadFromSave` setting kept by the killed app could resume the old save instead. |
| Automated | `tools/device-cases/TP-DROID-14.ps1` — device |
| Roadmap id | CC-051 |

### TP-DROID-15 — Every block the game holds is drawn, on resume and in a new game

| Field | Content |
|---|---|
| Id | `TP-DROID-15` |
| Preconditions | A development build on the phone (one with the state probe's board view, CC-049 or later) and a saved game with blocks on the board (the Resume button shows) |
| Steps | 1. Tap Resume and wait 2 s for the blocks to appear. 2. Take a screenshot and read the state probe. 3. Tap Main Menu, Start Game, and swipe left. 4. Take a screenshot and read the state probe again. |
| Expected | In both screenshots every cell that holds a block shows it, and every empty cell shows the empty-cell colour; the renderer holds one block visual per block. The empty-cell colour is measured on the screen: the median of the cells the game says are empty, or the probe's grid colour if none is empty (the neon board's empty cells are drawn by shaders, not in one profile colour). The script samples each cell's centre (the probe gives its screen position) and compares it with the empty-cell colour. Before CC-049 a resumed game on Android drew no blocks: they were drawn under the grid cells. |
| Automated | `tools/device-cases/TP-DROID-15.ps1` — device |
| Roadmap id | CC-049, CC-018 (CC-018.3) |

### TP-DROID-16 — Haptics and smooth motion on the phone

| Field | Content |
|---|---|
| Id | `TP-DROID-16` |
| Preconditions | A development build on the phone (with the VIBRATE permission, CC-018.6) and a new Standard game |
| Steps | 1. Make a Small pair merge (Tier 1) and feel the vibration. 2. Make a Tier 3 merge (a Large pair) and feel it again. 3. Play a few moves and watch the slides and the tile landings. |
| Expected | Each merge move gives one short vibration; the Tier 3 one is longer and stronger than the Tier 1 one. The first vibration comes at once, as the move is made, not after the animation. Slides look smooth on the phone, with no visible stutter (the phone runs at 60 fps; the target is set in code for phones). |
| Automated | manual — the vibration and the smoothness are felt on the phone. The pulse logic is checked in the editor by `PlayModeTests.JuiceTests.AMove_VibratesOnce_StrongerForAHigherTier_AndNotWithTheSwitchOff` — editor, device |
| Roadmap id | CC-018 (CC-018.6) |

## Editor and tooling (TOOL)

Pass setup: Unity Hub with the editor named in `ProjectSettings/ProjectVersion.txt` installed (**6000.7.0f1** since CC-072), a clean checkout of the branch under test, and the editor closed. These cases check the development tooling set up in CC-033, not the game. Run TP-TOOL-02 first, since the command-line runs need the editor closed. TP-TOOL-04 also needs FMOD Studio 2.04.00 installed (and closed).

### TP-TOOL-02 — Command-line test runs exit cleanly

| Field | Content |
|---|---|
| Id | `TP-TOOL-02` |
| Preconditions | Editor closed |
| Steps | 1. Run the EditMode `-runTests` command from project `CLAUDE.md` §4. 2. Run the same command with `-testPlatform PlayMode`. 3. Open each results XML and check the `<test-run>` result. |
| Expected | Each run exits with code 0 and writes its results XML, with no failed cases. The EditMode XML reports the Simulation (CC-006), Core and Build.Editor test cases, all passed. The PlayMode XML reports the two `CatharticColours.PlayMode.Tests` smoke tests (gameplay scene move, main menu start), both passed. Neither run creates, changes or deletes the player's real `savegame.json`. |
| Automated | manual — runs the test suites themselves; the playthrough runner (CC-046.4) covers the PlayMode run |
| Roadmap id | CC-033, CC-006, CC-002 |

### TP-TOOL-01 — Project opens on its editor version without errors

| Field | Content |
|---|---|
| Id | `TP-TOOL-01` |
| Preconditions | Editor closed |
| Steps | 1. Open the project from Unity Hub with the editor named in `ProjectVersion.txt` (6000.7.0f1). 2. Wait for the import to finish. 3. Check the Console. |
| Expected | No upgrade or version prompt. The Console has no compile errors, no missing-script warnings (open the main menu and gameplay scenes) and no "below the supported minimum" warnings about `.meta` files. (A first import of a fresh checkout may log two "Host type is not matching any asset type" errors from the URP package; they don't come back on the next open.) |
| Automated | manual — opens the project in Unity Hub and reads the editor Console |
| Roadmap id | CC-033, CC-002 |

### TP-TOOL-03 — Only the kept packages are installed

| Field | Content |
|---|---|
| Id | `TP-TOOL-03` |
| Preconditions | Project open (after TP-TOOL-01) |
| Steps | 1. Open **Window → Package Management → Package Manager**. 2. Select **In Project**. |
| Expected | The direct packages are Entities, Input System, In-App Purchasing, Universal RP, Test Framework, JetBrains Rider Editor and the embedded FMOD for Unity 2.04, matching the Kept table in the CC-033 feature page. Other entries are their dependencies (uGUI and 2D Physics come back this way, through In-App Purchasing). Collab, Visual Scripting, Timeline, the AI and multiplayer packages and the other removed packages are not listed. |
| Automated | manual — reads the editor's Package Manager window |
| Roadmap id | CC-033 |

### TP-TOOL-04 — Bank build script rebuilds identical banks

| Field | Content |
|---|---|
| Id | `TP-TOOL-04` |
| Preconditions | FMOD Studio 2.04.00 installed and closed; a fresh clone of the branch under test |
| Steps | 1. From the repo root run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\build-fmod-banks.ps1`. 2. Run `git status`. |
| Expected | The script exits with code 0 and lists the Desktop and Mobile banks as written. `git status` is clean (only the ignored `.cache/` is new), so the rebuilt banks are unchanged. |
| Automated | manual — needs FMOD Studio installed and compares rebuilt banks with git |
| Roadmap id | CC-003 |

### TP-TOOL-05 — Play mode does not change the project's assets

| Field | Content |
|---|---|
| Id | `TP-TOOL-05` |
| Preconditions | Editor open on a clean working tree |
| Steps | 1. Play a game of several moves in the editor and stop Play mode. 2. Run `git status`. |
| Expected | No tracked asset is modified: the tile visuals are made in code at runtime, and the old `BlockMaterial.mat` (which the jelly wobble used to change, CC-032) was removed in CC-018.3. The Console shows no CS0414 warning after a recompile. |
| Automated | manual — needs the editor open and git status after a play session |
| Roadmap id | CC-032 |

### TP-TOOL-06 — Playthrough script runs one case with evidence

| Field | Content |
|---|---|
| Id | `TP-TOOL-06` |
| Preconditions | Editor closed (this project), clean checkout of the branch under test |
| Steps | 1. Run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\run-playthrough.ps1 -Case TP-STD-04`. 2. Open the `report.md` path it prints. 3. Open the two screenshots linked on the TP-STD-04 line. |
| Expected | The script exits 0. The report shows TP-STD-04 as PASS with links to `TP-STD-04-before.png` and `TP-STD-04-after.png`. Before shows two Small red blocks side by side; after shows one Medium red block at the right wall and the score 10 higher. |
| Automated | manual — runs the playthrough script itself |
| Roadmap id | CC-046 |

### TP-TOOL-07 — Playthrough script runs every automated case

| Field | Content |
|---|---|
| Id | `TP-TOOL-07` |
| Preconditions | Editor closed (this project) |
| Steps | 1. Run `tools\run-playthrough.ps1 -All` as in TP-TOOL-06. 2. Read the report. |
| Expected | The script exits 0 within a few minutes. The report has one line for every case in the Main menu, Standard, Color Merge, Advanced Color Merge, HUD, Game over, Save/Resume and Audio areas: PASS for each automated case, and NOT AUTOMATED with its reason for the rest (TP-HUD-02, TP-HUD-06, TP-SAVE-06, TP-SAVE-12, TP-AUDIO-05). |
| Automated | manual — runs the playthrough script itself |
| Roadmap id | CC-046 |

### TP-TOOL-08 — A playthrough run leaves the real save untouched

| Field | Content |
|---|---|
| Id | `TP-TOOL-08` |
| Preconditions | A game in progress saved in the editor (play a move in Play mode, then stop), so `savegame.json` exists in the save folder (`Application.persistentDataPath`; on Windows `%USERPROFILE%\AppData\LocalLow\<company>\<product>`). Note its modified time. Editor closed |
| Steps | 1. Run `tools\run-playthrough.ps1 -Area SAVE`. 2. Look at `savegame.json` in the save folder. 3. Open the editor, play from the main menu and tap Resume. |
| Expected | `savegame.json` has the same modified time and no new `savegame.bad.*` files appeared. Resume loads the game you saved. |
| Automated | manual — checks the real save outside the test run |
| Roadmap id | CC-046 |

### TP-TOOL-09 — Automated cases run on the phone

| Field | Content |
|---|---|
| Id | `TP-TOOL-09` |
| Preconditions | Phone connected over USB, awake and unlocked, with this computer authorised for USB debugging. Editor closed. Clean checkout of the branch under test |
| Steps | 1. Run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\run-playthrough.ps1 -Device -Case TP-STD-04`. 2. Open the `report.md` path it prints. 3. Open the two screenshots linked on the TP-STD-04 line, and the `logcat.txt` link. |
| Expected | The script exits 0. `report.md` has a `Platform: device (SM-S911B ...)` line and TP-STD-04 as PASS, with links to `TP-STD-04-before.png` and `TP-STD-04-after.png` taken on the phone (before: two Small red blocks side by side; after: one Medium red block at the right wall, score 10 higher), and a link to `logcat.txt`. |
| Automated | manual — runs the device runner itself |
| Roadmap id | CC-047 |

### TP-TOOL-10 — Device driver drives the installed development build

| Field | Content |
|---|---|
| Id | `TP-TOOL-10` |
| Preconditions | Phone as in TP-TOOL-09, with a development build installed (`tools\device.ps1 install` if not). Run each command as `powershell.exe -NoProfile -ExecutionPolicy Bypass -File <command>` |
| Steps | 1. Run `tools\device.ps1 new-run TP-TOOL-10` and note the run folder it creates. 2. Run `tools\device.ps1 launch`. 3. Run `tools\device.ps1 tap start-button`. 4. Run `tools\device.ps1 swipe up`. 5. Run `tools\device.ps1 state`. |
| Expected | `state` shows the Gameplay scene and Moves: 1. The run folder's `report.md` has a row for each of launch, tap, swipe and state. |
| Automated | manual — exercises the device driver itself |
| Roadmap id | CC-047 |

### TP-TOOL-11 — Install keeps the save

| Field | Content |
|---|---|
| Id | `TP-TOOL-11` |
| Preconditions | Phone as in TP-TOOL-09, with the development build installed and a game saved on the phone (make a few moves, then tap Main Menu). Note Moves and Score |
| Steps | 1. Run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\run-playthrough.ps1 -Device -Case TP-DROID-08`. 2. Open the `report.md` path it prints. If the case fails, read its `TP-DROID-08.log`. |
| Expected | The case is PASS. The save file on the phone has the same md5 before and after, and Resume shows the saved Moves and Score. |
| Automated | manual — runs a device case through the runner |
| Roadmap id | CC-047 |

### TP-TOOL-12 — The release build has no state probe

| Field | Content |
|---|---|
| Id | `TP-TOOL-12` |
| Preconditions | Editor closed. Clean checkout of the branch under test. A clean release build takes about 14 minutes (CC-043). Run each script as `powershell.exe -NoProfile -ExecutionPolicy Bypass -File <script>` |
| Steps | 1. Run `tools\build-android.ps1 -Profile Release` and note the `AAB:` path it prints. 2. Run `tools\check-probe.ps1 -Apk <the .aab> -Expect Absent`. 3. Run `tools\build-android.ps1` (development profile) and note the `APK:` path. 4. Run `tools\check-probe.ps1 -Apk <newest -dev.apk> -Expect Present`. |
| Expected | Both checks exit 0: `OK: the state probe is absent` for the release `.aab`, and `OK: the state probe is present` for the development APK. |
| Automated | manual — builds and scans release and development packages (the EditMode `ReleaseBuildProbeTests` cover the profile and the source guard) |
| Roadmap id | CC-047 |

### TP-TOOL-13 — Device runs return when adb starts its server

| Field | Content |
|---|---|
| Id | `TP-TOOL-13` |
| Preconditions | Editor closed. Phone connected, awake and unlocked. Run each script as `powershell.exe -NoProfile -ExecutionPolicy Bypass -File <script>` |
| Steps | 1. Run `adb kill-server`. 2. Run `tools\run-playthrough.ps1 -Device -Case TP-STD-04` and wait. 3. Run `adb kill-server` again, then `tools\device.ps1 state`. |
| Expected | Step 2 returns on its own once the case has run (before CC-053 it could wait forever on the adb server it started) and writes `report.md`. Step 3 returns within seconds with the state, or with "No answer from the state probe" if the game isn't running. Neither leaves a hung window. A run that passes `-DeviceTimeoutMinutes` is stopped, exits 2 and still writes its report. |
| Automated | manual — needs the adb server stopped first |
| Roadmap id | CC-053 |

### TP-TOOL-14 — Tools find the editor from the project version

| Field | Content |
|---|---|
| Id | `TP-TOOL-14` |
| Preconditions | Editor closed. Run each script as `powershell.exe -NoProfile -ExecutionPolicy Bypass -File <script>` |
| Steps | 1. Run `tools\build-android.ps1 -PrintVersionCode`. 2. Run `tools\build-android.ps1 -UnityExe C:\nope\Unity.exe -VersionCode 1`. 3. Run `tools\run-playthrough.ps1 -Case TP-STD-04` with no `-UnityExe`. 4. In a new PowerShell window, set `$env:UNITY_EDITORS_DIR = 'D:\Editors'` and run `tools\build-android.ps1 -VersionCode 1`. |
| Expected | Step 1 prints the version code and exits 0. Step 2 exits 1 with "Unity.exe not found" and "Install Unity <version> (the version in ProjectSettings/ProjectVersion.txt)", where the version matches `ProjectVersion.txt`. Step 3 runs the case on the editor that `ProjectVersion.txt` names, with no path given. Step 4 exits 1, looking for `D:\Editors\<version>\Editor\Unity.exe`. |
| Automated | manual — checks the tools scripts themselves |
| Roadmap id | CC-072 |

### TP-TOOL-15 — The state probe answers on Android 17

| Field | Content |
|---|---|
| Id | `TP-TOOL-15` |
| Preconditions | A development build installed (`tools\device.ps1 install`). Phone on Android 17 or later, connected, awake and unlocked |
| Steps | 1. `tools\device.ps1 new-run`. 2. `tools\device.ps1 launch`. 3. `tools\device.ps1 state`. 4. `tools\device.ps1 tilt 10 0`, then `tilt off`. |
| Expected | Step 2 reports the probe ready in a few seconds (before CC-069: "the probe gave no state within 20 s"). Step 3 prints the scene and visible elements. Step 4 reports the tilt held, then released. `adb shell run-as com.eggspree.colors ls files/cc-probe` lists `state.json`. |
| Automated | `tools/device.ps1` — device |
| Roadmap id | CC-069 |

### TP-TOOL-16 — The on-phone test app is an APK after a release build

| Field | Content |
|---|---|
| Id | `TP-TOOL-16` |
| Preconditions | Editor closed. Phone connected, awake and unlocked |
| Steps | 1. `tools\build-android.ps1 -Profile Release`. 2. `tools\run-playthrough.ps1 -Device -Case TP-STD-04`. |
| Expected | Step 2 builds `CatharticColours-tests.apk` as a real APK, installs it and runs the case (before CC-079 it was an App Bundle, refused as "its package isn't com.eggspree.colors.tests", and the case was NOT RUN). If an App Bundle ever reaches the install step, the script says it is an App Bundle and how to recover. |
| Automated | manual — needs a release build first (about 14 min) |
| Roadmap id | CC-079 |

### TP-TOOL-17 — An on-phone test run leaves the working tree as it was

| Field | Content |
|---|---|
| Id | `TP-TOOL-17` |
| Preconditions | Editor closed. `git status` clean. Phone connected, awake and unlocked |
| Steps | 1. `tools\run-playthrough.ps1 -Device -Case TP-STD-04`. 2. `git status`. 3. Change one line of `ProjectSettings/ProjectSettings.asset` by hand, repeat step 1, then `git diff`. |
| Expected | Step 2 shows no changes (before CC-065: `ProjectSettings.asset` with `stripEngineCode: 0` and `managedCodeVariant: Android: 3`, and `UniversalRP.asset`). Step 3 shows only the hand change: the run put back what it found. Revert the hand change afterwards. |
| Automated | manual — checks the tools scripts themselves |
| Roadmap id | CC-065 |

### TP-TOOL-18 — Unattended test runs are silent

| Field | Content |
|---|---|
| Id | `TP-TOOL-18` |
| Preconditions | Editor closed. PC speakers on |
| Steps | 1. Run the command-line PlayMode suite (project `CLAUDE.md` §4). 2. `tools\run-playthrough.ps1 -Case TP-AUDIO-01`. 3. Open the project in the editor, press Play and make a move. 4. Run a PlayMode test from the Test Runner window. |
| Expected | Steps 1 and 2 make no sound and log `[Audio] Muted for an unattended test run (CC-081)`; all tests pass, including the FMOD event checks. Steps 3 and 4 play sound as before. |
| Automated | `TestRunAudioTests.UnattendedRun_IsMuted_AndARealEventStillPlays` — editor, device (the sound itself: manual) |
| Roadmap id | CC-081 |

## Project tracking (TRACK)

Pass setup: signed in to GitHub as a repo admin, with the [project board](https://github.com/users/rtumelty/projects/1) and the repo's Issues tab open. These cases check the tracking set up in CC-034 ([ADR-002](decisions/ADR-002-issue-tracking.md)), not the game.

### TP-TRACK-01 — Board columns match the items

| Field | Content |
|---|---|
| Id | `TP-TRACK-01` |
| Preconditions | Board view open |
| Steps | 1. Open the **Board** view. 2. Compare a few items with what you know of them (for example CC-001, CC-006, CC-033). |
| Expected | Columns are Backlog, Planning, Approved, In progress, In review, Done. Every `CC-nnn` item is in the right column. CC-001 (#3) and its four sub-issues are in Done and closed. |
| Automated | manual — checks the GitHub project board, not the game |
| Roadmap id | CC-034 |

### TP-TRACK-02 — Item issue has fields, sub-issues and working links

| Field | Content |
|---|---|
| Id | `TP-TRACK-02` |
| Preconditions | — |
| Steps | 1. Open issue #12 (CC-006). 2. Follow its feature page link. 3. Follow the `Depends on` links. |
| Expected | Labels `type:chore`, `severity:high`, `size:L`. Six sub-issues CC-006.1 to CC-006.6, with Risk and Worker in their bodies. The feature page opens once the CC-006 branch is merged (before that it shows 404). `Depends on` opens #46 (CC-034) and #45 (CC-033). |
| Automated | manual — checks GitHub issues and links, not the game |
| Roadmap id | CC-034 |

### TP-TRACK-03 — Closing an issue moves it to Done

| Field | Content |
|---|---|
| Id | `TP-TRACK-03` |
| Preconditions | — |
| Steps | 1. Create a scratch issue and add it to the board with Status Backlog. 2. Close it. 3. Check the board. 4. Delete the scratch issue. |
| Expected | After closing, the item moves to Done without any manual edit ("Item closed" workflow). |
| Automated | manual — checks a GitHub workflow, not the game |
| Roadmap id | CC-034 |

### TP-TRACK-04 — Merging a PR with `Closes #n` moves the item to Done

| Field | Content |
|---|---|
| Id | `TP-TRACK-04` |
| Preconditions | A PR whose body says `Closes #<issue>` for an item on the board (for example the CC-034 PR and #46) |
| Steps | 1. Merge the PR. 2. Check the issue and the board. |
| Expected | The issue is closed and its board item is in Done ("Pull request merged" / "Item closed" workflows). |
| Automated | manual — checks a GitHub workflow on a merged PR, not the game |
| Roadmap id | CC-034 |

## Regression passes

Record of manual passes run against a change. Add a line per pass.

- 2026-11-19 — CC-006.3 (BoardStepSystem swap): Standard, Color Merge, Advanced Color Merge, Game over, Save/Resume — passed (Ronan). CC-006.5: TP-SAVE-02, -03, -07 passed (Ronan).
