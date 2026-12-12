# UI layout

## Purpose
Describes the UI Toolkit assets (UXML, USS, panel settings, theme), which scene or component uses each, every element name the C# code looks up and whether it exists in the UXML, how the game-over and level-complete panels are shown and hidden, the events `GameUIManager` raises and who subscribes, and how `LayoutObserver` measures the header and footer so `GameRenderer` can fit the board between them.

All paths are relative to the Unity project folder (`Cathartic Colours/`).

## Key files
| File | Role |
|---|---|
| `Assets/UI/MainMenu.uxml` | Main-menu layout |
| `Assets/UI/GameUI.uxml` | In-game layout (header, panels, footer) |
| `Assets/UI/GameUI.uss` | The only stylesheet; referenced by both UXML files |
| `Assets/UI/GamEPanelSettings.asset` | Shared `PanelSettings` asset (the file name has a capital E; the object name is `GamePanelSettings`) |
| `Assets/UI Toolkit/UnityThemes/UnityDefaultRuntimeTheme.tss` | Theme used by the panel settings (`@import url("unity-theme://default");`) |
| `Assets/Scripts/Gameplay/GameUIManager.cs` | In-game UI controller |
| `Assets/Scripts/Gameplay/MainMenuController.cs` | Main-menu UI controller |
| `Assets/Scripts/Gameplay/LayoutObserver.cs` | Measures header and footer |
| `Assets/Scripts/Gameplay/CameraFit.cs` | Pure camera-fit maths: orthographic (CC-059.1) and perspective over the tilt range (CC-059.2) |
| `Assets/Scripts/Gameplay/GameRenderer.cs` | Subscribes to UI events, `UpdateCamera` |
| `Assets/Data/Color Profiles/DefaultColorProfile.asset` | `uiTreeAsset` = `GameUI.uxml` |

## How it works

### Assets and what uses them
| Asset | Used by |
|---|---|
| `MainMenu.uxml` | `UIDocument` on the `MainMenuUI` object in `Assets/Scenes/MainMenu.unity` (`sourceAsset`), driven by `MainMenuController` |
| `GameUI.uxml` | `UIDocument` on the `GameUI` child of `Assets/Prefabs/GameManager.prefab` (`sourceAsset`), driven by `GameUIManager`. At runtime `GameUIManager.SetupUI` overwrites `visualTreeAsset` with `GameManager.ActiveColorProfile.UITreeAsset`, which in the default profile is the same `GameUI.uxml` (`Assets/Scripts/Gameplay/GameUIManager.cs`, `Assets/Data/Color Profiles/DefaultColorProfile.asset`) |
| `GameUI.uss` | Both UXML files include it through a `<Style src="project://database/Assets/UI/GameUI.uss ...">` element. It holds menu classes (`menu-*`, `slider-*`, `tertiary-button`) and game classes (`header`, `footer`, `modal-*`, `*-button`, `hint-text`, `instruction-text`) in one file (340 lines) |
| `GamEPanelSettings.asset` | Both `UIDocument` components. `ScaleMode` is 0 (ConstantPixelSize, scale 1), sort order 0, theme `UnityDefaultRuntimeTheme.tss`; the 1920 x 1280 reference resolution is stored but unused in this scale mode |
| `UnityDefaultRuntimeTheme.tss` | The panel settings' theme |

The gameplay scene (`Assets/Scenes/Gameplay scene.unity`) has no `UIDocument` of its own: the UI arrives through the `GameManager` prefab instance.

### Element names queried by the C#
"In UXML" refers to the UXML file that the controller's `UIDocument` shows. **Mismatches are in bold.**

`GameUIManager.CacheUIElements` (`GameUIManager.cs`) against `GameUI.uxml`:

| Query | Type | Field | In UXML | Notes |
|---|---|---|---|---|
| `Q<Label>("move-count")` | Label | `moveCountLabel` | yes | in `header` |
| `Q<Label>("score-label")` | Label | `scoreLabel` | yes | in `header` |
| `Q<Label>("status-label")` | Label | `statusLabel` | yes | in `header`, below `score-label`; a plain label using the existing `.status-label` style (CC-028) |
| `Query<Label>(className: "instruction-text").First()` | Label (by class) | `instructionLabel` | yes | The Label in the footer. A different element, a `VisualElement` *named* `instruction-text`, wraps it and is not queried |
| `Q<VisualElement>("game-over-panel")` | VisualElement | `gameOverPanel` | yes | |
| `Q<VisualElement>("level-complete-panel")` | VisualElement | `levelCompletePanel` | yes | |
| `gameOverPanel?.Q<Button>("gameover-restart-button")` | Button | `gameOverRestartButton` | yes | game-over panel |
| `levelCompletePanel?.Q<Button>("levelcomplete-restart-button")` | Button | `levelCompleteRestartButton` | yes | level-complete panel |
| `levelCompletePanel?.Q<Button>("next-level-button")` | Button | `nextLevelButton` | yes | |
| `Q<Button>("footer-main-menu-button")` | Button | `footerMainMenuButton` | yes | in `footer` |

Main-menu buttons, also looked up inside the panels in `CacheUIElements` (fields `gameOverMainMenuButton`, `levelCompleteMainMenuButton`):

| Query | In UXML | Notes |
|---|---|---|
| `gameOverPanel?.Q<Button>("main-menu-button")` | yes | |
| `levelCompletePanel?.Q<Button>("main-menu-button")` | yes | |

Each button is hooked exactly once. `HookUpEvents` calls `UnhookEvents` first, and both use stored method delegates (`RaiseRestartRequested`, `RaiseNextLevelRequested`, `ReturnToMainMenu`), so unsubscribing works and repeated hooking is safe. There is no HUD restart button; the restart names are unique per panel (CC-028).

`LayoutObserver.CalculateAndNotifyLayout` (`LayoutObserver.cs`):

| Query | Type | In `GameUI.uxml` |
|---|---|---|
| `Q<VisualElement>("header")` | VisualElement | yes |
| `Q<VisualElement>("footer")` | VisualElement | yes |

`MainMenuController.SetupUI` (`MainMenuController.cs`) against `MainMenu.uxml`:

| Query | Type | Field | In UXML | UXML element |
|---|---|---|---|---|
| `Q<DropdownField>("preset-dropdown")` | DropdownField | `presetDropdown` | yes | `DropdownField` |
| `Q<DropdownField>("gamemode-dropdown")` | DropdownField | `gameModeDropdown` | yes | `DropdownField` |
| `Q<Label>("gamemode-description")` | Label | `gameModeDescription` | yes | `Label` |
| `Q<SliderInt>("width-slider")` | SliderInt | `widthSlider` | yes | `SliderInt` (low 4, high 10) |
| `Q<SliderInt>("height-slider")` | SliderInt | `heightSlider` | yes | `SliderInt` (low 4, high 10) |
| `Q<Label>("width-value")` | Label | `widthValue` | yes | `Label` |
| `Q<Label>("height-value")` | Label | `heightValue` | yes | `Label` |
| `Q<Toggle>("spawn-toggle")` | Toggle | `spawnToggle` | yes | `Toggle` labelled "Next colour indicator", in its own `menu-section` after the grid height section (CC-027) |
| `Q<Button>("start-button")` | Button | `startButton` | yes | `Button` |
| `Q<Button>("resume-game-button")` | Button | `resumeGameButton` | yes | `Button` |

All ten menu names match. No other script queries the UI (search of `Assets/Scripts` for `Q<`, `.Q(`, `Query`, `rootVisualElement`).

Elements in the UXML that no code queries: `root`, `header` (menu), `title`, `menu-content`, `controls-hint`, `instruction-text` (the container), `footer` (menu).

### Panels and how they are shown
- `GameUI.uxml` structure: `root` contains `header` (title, `move-count`, `score-label`, `status-label`), `game-over-panel`, `level-complete-panel`, then a wrapper holding `footer` (`instruction-text` container, `controls-hint`, `footer-main-menu-button`).
- Both panels use class `modal-panel` (`GameUI.uss`): `position: absolute`, full size, centred content, `rgba(0,0,0,0.8)` background, `display: none`.
- `InitializeUIState` sets both to `DisplayStyle.None` at set-up. After that `GameRenderer.Update` calls `UpdateUI`, which calls `GameUIManager.UpdateGameState(gameState, score)` **every frame** (`GameRenderer.cs`, `Update`/`UpdateUI`). That method sets `gameOverPanel.style.display` to `Flex` while `GameOver` is true and `None` otherwise, and the same for `levelCompletePanel` with `LevelComplete`.
- The game-over panel therefore appears the frame after `BoardStepSystem` sets `GameOver`, and disappears when a restart recreates the state. `LevelComplete` is never set by any system, so the level-complete panel never appears ([CC-019](https://github.com/rtumelty/Cathartic-Colours/issues/31)).
- Panels sit above the board (they are UI overlay); they do not block keyboard or touch input ([input.md](input.md)).

### Text updates
All in `GameUIManager`:

| Element | Text | Updated |
|---|---|---|
| `move-count` | `Moves: {MoveCount}` | each frame (`UpdateGameState`) |
| `score-label` | `Score: {TotalScore}` | each frame |
| `status-label` | "Grid Full!" / "Level Complete!" / "Your turn..." / "Processing..." (in that precedence) | each frame |
| `instruction-text` label | One of three mode descriptions from `UpdateInstructionText(GameMode)` (Standard, Color Merge, Advanced Color Merge; fallback "Merge matching tiles"). Since CC-075.5 the colour modes' text is built by `Data.ColorHelpText` from the active palette's colour names and scheme word ("Mix colors like paint" / "like light"); the Color Merge mixes line is the longest (54 characters) and just fits a 1080-wide screen at 36px | once per `GameRenderer.InitializeGame` (new game or restart), and again when `GameManager.ColorScheme` changes during a game (checked each frame in `UpdateGameState`) |
| Static labels | Title, "Swipe / Arrow Keys / WASD to Move", modal titles and messages | baked into the UXML |

The in-game score shown is `ScoreComponent.TotalScore`; `CurrentFrameScore` is not displayed.

### Events raised by `GameUIManager`
| Event | Raised when | Subscriber |
|---|---|---|
| `OnRestartRequested` (`Action`) | A hooked restart button is clicked | `GameRenderer.RestartGame` (runs `CleanUp` then `InitializeGame`) |
| `OnNextLevelRequested` (`Action`) | `next-level-button` clicked (inside the level-complete panel, which can never show) | `GameRenderer.OnNextLevel` (TODO; calls `RestartGame`) |
| `OnLayoutRecalculated` (`Action<float, float>`) | Forwarded from `LayoutObserver.OnLayoutRecalculated` (`HandleLayoutRecalculated`); first reported when the first layout is valid (CC-059.1) | `GameRenderer.UpdateCamera(headerHeight, footerHeight)` |

`GameRenderer.OnEnable` starts a coroutine that waits until `PresentationRegistry.ActiveGameUIManager` is non-null, then subscribes all three; `OnDisable` unsubscribes if the manager still exists (`GameRenderer.cs`). Main-menu buttons are not events: the three "main menu" buttons call `ReturnToMainMenu`, which loads the scene named by `mainMenuSceneName` (`"MainMenu"` in the prefab) directly.

### `LayoutObserver` and the camera
`Assets/Scripts/Gameplay/LayoutObserver.cs` (plain class, constructed by `GameUIManager.SetupUI` with the `UIDocument`):
1. Since CC-059.1 it registers a `GeometryChangedEvent` callback at once in the constructor, with no wait (it used to wait 100 ms, which left the camera at its scene framing for the first frames). The callback is on the document root and also on `header` and `footer`, because the event does not bubble and any of the three can be the last to get its size.
2. `CalculateAndNotifyLayout` reports as soon as the layout is valid, and on every later geometry change. It does nothing until the root has a positive height and `header` and `footer` (where they exist) have a positive height, so a half-built first pass never fits the board to the wrong space. It then finds:
   - `topPadding` = `header.worldBound.yMax` (if `yMax > 0`);
   - `bottomPadding` = `root.resolvedStyle.height - footer.worldBound.yMin` (if `yMin < rootHeight`);
   - and invokes `OnLayoutRecalculated(topPadding, bottomPadding)`.
   The values are UI pixels; with ConstantPixelSize at scale 1 these are used as screen pixels (not tested on high-DPI devices).
3. `LayoutObserver.SuppressNotifications` (static, false in a game) is a test hook that stops the reports.

`GameRenderer.UpdateCamera(headerHeight, footerHeight)` (`GameRenderer.cs`) takes `GridMarginInPixels` (`Vector4`: left, top, right, bottom, default 20 on each side, serialised on `GameUIManager`) and calls `FitCamera`. Since CC-059.2 the camera is **perspective** ([ADR-010](../decisions/ADR-010-perspective-tilt-camera.md)): `FitCamera` asks `GameRenderer.FitFor`, which calls `CameraFit.Perspective` (`Assets/Scripts/Gameplay/CameraFit.cs`, pure), applies the result at the current tilt (keeping a running camera shake on top) and refits the background:
1. The board is a box: its cells, `(n - 1) * (cellSize + cellSpacing) + cellSize` wide and high, from the grid (z = 0) to the front of the thickest tile (`GameRenderer.BoardFrontZ`: `BoardStyle.tileLift` plus `BoardStyle.MaxTileThickness`, in cells).
2. The free screen area is the screen less the margin, the header and the footer, at least 1 pixel each way.
3. For every corner of the box, at tilts sampled 9 per axis across ±`BoardStyle.tiltMaxDegrees` (10°), the corner's on-screen tangent must lie inside the free area's tangents at `BoardStyle.cameraFieldOfView` (vertical, 35° since CC-059.4). Both bounds are linear in the camera's distance and its sideways offset, so the smallest distance is found in closed form; the board then touches the free area's edges on its tightest axis at its tightest tilt, and is centred on the other axis.
4. The result (`CameraFitResult`) is a pivot (the box's centre), an offset in the camera's own frame and the FOV. `PositionAt(tilt)` and `RotationAt(tilt)` turn the camera round the pivot at that fixed distance, so a tilt never changes the board's size on screen.

`CameraFit.Orthographic` (the CC-059.1 maths: size from the constrained axis, camera at the board centre at z = -10, shifted by half the difference between the space below and above) stays as the reference the perspective fit is tested against.

On a phone the perspective board is 1–7% narrower than the orthographic fit was, across FOVs from 15° to 60° (narrowest at 60° on a tall 5x7 board, 92.8%); `CameraFitPerspectiveTests.ReportsHowMuchNarrowerTheBoardIsThanTheOrthographicFit` prints the numbers.

The first fit also ends the board's hidden state ([presentation.md](presentation.md#gamerenderer)): until the camera is fitted nothing but the background is drawn, then the board fades in. If no layout has been reported 0.5 s (unscaled) after the game starts, `GameRenderer.Update` calls `FitCamera(0, 0, margin)` itself, so the board never stays hidden; a layout that arrives later refits normally. `GameDriver.FrameBoardForEditorShot` uses the same `GameRenderer.FitFor` for the phone-sized editor screenshots, and puts the camera's projection, position and rotation back afterwards.

`RestartGame` does not refit: a restart keeps the grid size and so the earlier fit. `gridWidth`/`gridHeight` are set in `InitializeGame` (called from `Start`) before any layout is reported, because the observer's callbacks only run after `Start`.

## Interactions with other systems
- Colour profile supplies the in-game UXML ([configuration.md](configuration.md)).
- `GameRenderer` drives text and panel updates every frame and consumes the UI events ([presentation.md](presentation.md)).
- Input is not blocked by panels ([input.md](input.md)).
- The resume button depends on the save file ([save-system.md](save-system.md)).
- The three main-menu buttons and the menu flow: [configuration.md](configuration.md).

## Known issues
- The level-complete panel (and the next-level button) can never appear. [CC-019](https://github.com/rtumelty/Cathartic-Colours/issues/31)
- Aesthetic rework of gameplay and UI is planned. [CC-018](https://github.com/rtumelty/Cathartic-Colours/issues/30)

## Related test cases
- [Main menu](../test-plan.md#main-menu-menu): TP-MENU-01 to TP-MENU-04, TP-MENU-06 to TP-MENU-08 (TP-MENU-07 indicator toggle, CC-027). [HUD](../test-plan.md#gameplay-hud-hud): TP-HUD-01 to TP-HUD-05 (TP-HUD-03 status label, CC-028).
- [Game over](../test-plan.md#game-over-over): TP-OVER-02, TP-OVER-04 (game-over panel, restart).
