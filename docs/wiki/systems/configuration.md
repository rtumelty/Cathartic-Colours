# Configuration and game start

## Purpose
Describes the two ScriptableObject types that configure a game (`GameConfiguration`, `ColorProfile`), the asset instances in the project, the static `GameManager` that holds the runtime copies, and the path from the main menu to a running game (new game, restart and resume). The rules those settings feed are in [merge-rules.md](merge-rules.md); the ECS entities that start-up creates are in [ecs-frame-order.md](ecs-frame-order.md).

All paths are relative to the Unity project folder (`Cathartic Colours/`).

## Key files
| File | Role |
|---|---|
| `Assets/Scripts/Data/GameConfiguration.cs` | Game rules/size/scoring settings (ScriptableObject) |
| `Assets/Scripts/Data/ColorProfile.cs` | Colours and the in-game UI tree (ScriptableObject) |
| `Assets/Scripts/Data/BoardStyle.cs` | The neon board's look: grid, background and Bloom values and their shaders (ScriptableObject, since CC-018.2; menu `CatharticColors/Board Style`; asset `Assets/Data/Board Styles/DefaultBoardStyle.asset`, referenced by `GameRenderer` in `GameManager.prefab`). Since CC-018.3 also the tiles: shape per colour (`primaryAShape` … `mixBCShape`, `allShape`, keyed by value; named after paint colours in CC-075.1 and .2), size styles (`TileSizeStyle`: scale, depth, body tint, face and edge glow, halo, glow multiplier), tile depth, bevel, specular and halo size, the slow pulse, the ping indicator and the key light, and the tile, halo and ping shaders. Since CC-018.4 also the motion timings: slide, landing squash, merge pop, flash, appear (with flip), disappear and the clear's shockwave. Since CC-018.5 also the cascade timings: `cascadeStepSeconds` (0.025, seconds between diagonals) and `cascadeCapSeconds` (0.6, the longest a whole cascade takes). Since CC-018.6 also the juice (header "Juice (CC-018.6)", each effect with an on/off bool): grid ripple (`rippleEnabled`, `rippleReachCells` 8, `rippleSeconds` 0.8, `rippleWidthCells` 0.8, `rippleStrength` 3), tier feedback (`tierFeedbackEnabled`, `juiceHeavyFromTier` 3), camera shake (`shakeEnabled`, `shakeAmplitudeCells` 0.07, `shakeSeconds` 0.22, `shakeFrequencyHz` 22), shaped particles (`shapedParticlesEnabled`, `particleCount` 5, `heavyParticleCount` 14, size, speed, lifetime and intensity) and the `particleShader`, haptics (`hapticsEnabled`, light and strong length and amplitude) and the game-over sequence (`gameOverSequenceEnabled`, dim spread, dim time and level, flicker start, time and grid level, and `gameOverPanelDelaySeconds` 0.8). Since CC-059.1 also `boardFadeInSeconds` (0.15, the fade-in after the first camera fit). Since CC-059.2 the camera (header "Camera (CC-059.2, CC-059.3, ADR-010)"): `cameraFieldOfView` (35, vertical degrees, chosen by Ronan from phone screenshots in CC-059.4), `tiltMaxDegrees` (10, the clamp on each tilt axis, which the camera fit also covers) and `tileLift` (0.15 cells, how far in front of the grid the tiles sit). Since CC-059.3 also the tilt: `tiltEnabled` (true; off keeps the view straight on and ignores the phone), `tiltSmoothingSeconds` (0.12, the time constant of the smoothing that hides hand shake) and `tiltDriftSeconds` (3, the time constant of the rest angle's drift, so a phone held still looks straight on again). The default asset doesn't store the three CC-059.3 values: a missing field loads as its code default. Since CC-075.2 the rainbow tile (header "Rainbow tile (CC-075.2)"): `rainbowBands` (2, full hue cycles round a tile), `rainbowSpeed` (0.08 hue turns a second; 0 keeps the bands still), `rainbowSaturation` (0.85) and `rainbowRingColor` (HDR (1.6, 1.6, 1.6), the near-white ring of a Rainbow merge or clear); the default asset doesn't store them yet, so they load as their code defaults |
| `Assets/Scripts/Core/GameManager.cs` | Static holder of the runtime configuration copies (Core assembly) |
| `Assets/Scripts/Gameplay/PresentationRegistry.cs` | Static holder of the scene's presentation objects (Presentation assembly, since CC-002) |
| `Assets/Scripts/Gameplay/MainMenuController.cs` | Menu UI, edits the runtime configuration, starts or resumes |
| `Assets/Scripts/Gameplay/GameRenderer.cs` | Reads the configuration and creates the ECS state (`InitializeGame`) |
| `Assets/Scripts/SaveSystem/SaveGameManager.cs` | `InitializeFromSave`, `RestoreWorldState` (resume entry points) |
| `Assets/Data/Game Configs/*.asset`, `Assets/Data/Color Profiles/DefaultColorProfile.asset` | The asset instances |
| `Assets/Scenes/MainMenu.unity`, `Assets/Scenes/Gameplay scene.unity`, `Assets/Prefabs/GameManager.prefab` | Scene and prefab wiring |

## How it works

### GameConfiguration
`[CreateAssetMenu(fileName = "GameConfiguration", menuName = "CatharticColors/GameConfiguration")]` (`Assets/Scripts/Data/GameConfiguration.cs`).

| Field | Type | Default | Meaning |
|---|---|---|---|
| `gameMode` | `GameMode` (`Standard`, `ColorMerge`, `AdvancedColorMerge`) | `Standard` | Selects the merge rule through `GameRules.For` ([merge-rules.md](merge-rules.md)); `GameRulesComponent.From` builds the rules (CC-008.3). `GameModeComponent` still carries the mode for the UI and saves |
| `gridWidth` | int | 6 | Grid columns |
| `gridHeight` | int | 6 | Grid rows |
| `spawnNextColourSystem` | bool | true | Becomes `StepSettings.SpawnEnabled` (spawn rule `PreviewedPrimary` since CC-007, or `None` when off) in `GameRulesComponent.From`, called by `GameRenderer.InitializeGame`; when true, each move spawns the next indicator |
| `tier1Points` | int | 10 | Points for Tier1 merges |
| `tier2Points` | int | 50 | Tier2 |
| `tier3Points` | int | 100 | Tier3 |
| `tier4Points` | int | 200 | Tier4 |

`GetPointsForTier(ScoreTier)` maps a tier to those values (0 for `None`). Since CC-006.3 the game scores through `GameRulesComponent` (since CC-008.3, built from these fields at game start or resume by `GameRulesComponent.From`; before that, `ScoringConfigComponent`) instead, and `GetPointsForTier` has no callers.

**Spawn colour bias (since CC-035.5).** The header "Spawn colour bias (CC-035)" holds one `SpawnBiasProfile` slot per mode: `standardSpawnBias`, `colorMergeSpawnBias` and `advancedColorMergeSpawnBias`. `ProfileFor(GameMode)` reads a slot. An empty slot means the even colour split, as before.
- `GameRulesComponent.From` reads the slot for `gameMode`. If the slot holds a profile whose policy is `NeedBiased`, `From` sets `GameRules.SpawnColor` and builds `GameRules.Bias` with `SpawnBias.Create(profile.ToSettings())`. An empty slot or a `Uniform` profile leaves the even split.
- The profile is read on every start and resume and is never saved, the same as tier points. A resumed game uses the slot as it is now.
- `CopySpawnBiasSlotsFrom` copies only the preset's non-empty slots, so a preset without a profile never wipes one.

**`SpawnBiasProfile`** (`Assets/Scripts/Data/SpawnBiasProfile.cs`, ScriptableObject, menu `CatharticColors/Spawn Bias Profile`) holds:
- the policy (`Uniform` or `NeedBiased`);
- need: the measure (`MergePotential` or `Local`) and the depth (0 to 2);
- danger: the fill weight, the merge weight and the merge cap;
- help: the threshold, exponent and cap;
- comfort: on or off, with its threshold, exponent and cap.

Its defaults match the simulation's defaults. What each value does is in [merge rules](merge-rules.md) and the [CC-035 feature page](../features/CC-035-spawn-colour-bias.md).

### ColorProfile
`[CreateAssetMenu(fileName = "ColorProfile", menuName = "CatharticColors/ColorProfile")]` (`Assets/Scripts/Data/ColorProfile.cs`).

| Field | Type | Default | Meaning |
|---|---|---|---|
| `backgroundColor` | `Color` | light gray | Camera background (`GameRenderer.SetupUI`) |
| `gridBackgroundColor` | `Color` | light grey (0.66) in `DefaultColorProfile` | Unused since CC-018.2: the grid's colours come from `BoardStyle` |
| `uiTreeAsset` | `VisualTreeAsset` | none | In-game UI document assigned by `GameUIManager.SetupUI` |
| `paintMappings`, `lightMappings` | `BlockColorMapping[]` (`blockColor`, `renderColor`, `displayName`) | the two palette maps (since CC-075.4, ADR-013), one entry per `BlockColor`, keyed by number. Paint (Ronan's candidate C): Red (1, 0.12, 0.18), Yellow (1, 0.95, 0.35), Blue (0.15, 0.35, 1), Orange (1, 0.42, 0), Purple (0.62, 0.2, 1), Green (0.1, 0.85, 0.35), Rainbow (white, a fallback: value 7 draws as the rainbow tile). Light: the colours shipped before CC-075, named Red, Green, Blue, Yellow, Magenta, Cyan, Rainbow (the asset's old `colorMappings`, kept by `[FormerlySerializedAs]`) | `GetColor(BlockColor)` and `GetName(BlockColor)` read the map the runtime `Scheme` property picks (`ColorScheme.Paint` or `Light`); overloads take the scheme. A missing colour logs a warning and returns white. `OnValidate` checks both maps for colours and names. `ColorProfileTests` guard both maps: every value mapped and named, and every pair of values 1–6 at least 0.10 apart in OKLab |

**Colour scheme setting (CC-075.4, ADR-013).** `GameManager.ColorScheme` (default `Paint`) is a player preference held apart from the runtime profile copies; `GameManager.SetColorScheme` stores it and sets `Scheme` on the active profile, and `Initialize` and `StartResumedGame` give each new copy the stored scheme, so menu and scene reloads keep it. The board restyles on the next frame (`GameRenderer` reads each tile's render colour every frame). It isn't part of a save (blocks are saved by number) and is reset to Paint only when a play session starts (`ResetStatics`). The menu toggle and saving the setting between launches come with [CC-055](https://github.com/rtumelty/Cathartic-Colours/issues/118). Tests reset it to Paint in `PlayModeTestSupport.DestroyRuntimeConfigs` (every `GameDriver` begin and end).

Public accessors: `BackgroundColor`, `GridBackgroundColor`, `UITreeAsset`, `GetColor`.

### Asset instances
Found by matching the `.cs.meta` guids of the two scripts against `m_Script` in `.asset` files.

| Asset | Type | Key values |
|---|---|---|
| `Assets/Data/Game Configs/Default.asset` | GameConfiguration | Standard, 6x6, spawn on |
| `Assets/Data/Game Configs/Standard_6x6.asset` | GameConfiguration | Standard, 6x6, spawn on |
| `Assets/Data/Game Configs/ColorMerge_4x4.asset` | GameConfiguration | Color Merge, 4x4, spawn on |
| `Assets/Data/Game Configs/AdvancedColorMerge_6x6.asset` | GameConfiguration | Advanced Color Merge, 6x6, spawn on |
| `Assets/Data/Spawn Bias Profiles/AdvancedColorMerge.asset`, `ColorMerge.asset` | SpawnBiasProfile | The tuned profiles Ronan chose in CC-035.6, set on `Default.asset`. **AdvancedColorMerge:** `Local` need, help from danger 0, exponent 1, cap 60. **ColorMerge:** `MergePotential` need, help from danger 20, exponent 1, cap 60. Both: danger 50 / 50 / 4, comfort off. Standard's slot stays empty (Uniform). `ShippedSpawnBiasTests` pins these values. First created by `CatharticColours.SpawnBias.SpawnBiasProfileAssets.CreateDefaultProfiles` (`-executeMethod` or menu `CatharticColors/Create Default Spawn Bias Profiles`), which never overwrites an existing file |
| `Assets/Data/Color Profiles/DefaultColorProfile.asset` | ColorProfile | background (0.827, 0.827, 0.827), grid background (0.663, 0.663, 0.663), `uiTreeAsset` = `Assets/UI/GameUI.uxml`; by number: 1 Red (1, 0.15, 0.2), 2 Yellow (0.2, 1, 0.35), 4 Blue (0.15, 0.35, 1), 3 Orange (1, 0.922, 0.016), 5 Purple (1, 0.2, 0.95) (the neon palette since CC-018.3, ADR-008), 6 Green (0,1,1), 7 Rainbow (1,1,1), None transparent. The asset stores numbers, so the CC-075.1 rename didn't touch it; these are still the light colours (2 draws green, 3 yellow, 5 magenta, 6 cyan, 7 white) until CC-075.3 sets the paint palette |

None of the four configuration assets serializes the `tier*Points` fields, so they take the field defaults (10 / 50 / 100 / 200).

Where a spawn bias profile has to go: the menu's `defaultConfiguration` is `Default.asset`. `GameManager.Initialize` makes a runtime copy of it, and the resume path instantiates that copy as its template. So a profile set on `Default.asset` covers new games and resumes. The presets' slots are empty, so picking a preset keeps the profile set on `Default.asset` (CC-035.5). Since CC-035.6, `Default.asset` sets the Advanced Color Merge and Color Merge slots.

Wiring:
- `MainMenu.unity`: `MainMenuController.defaultConfiguration` = `Default.asset`, `defaultColorProfile` = `DefaultColorProfile.asset`, `presetConfigurations` = AdvancedColorMerge_6x6, ColorMerge_4x4, Standard_6x6 (in that order), `gameSceneName` = "Gameplay scene" (matches `Assets/Scenes/Gameplay scene.unity`; the field's code default is the same since CC-025).
- `Assets/Prefabs/GameManager.prefab` (carries `GameRenderer`): `fallbackConfiguration` = `Default.asset`, `fallbackColorProfile` = `DefaultColorProfile.asset`.
- Build settings list `Assets/Scenes/MainMenu.unity` then `Assets/Scenes/Gameplay scene.unity` (`ProjectSettings/EditorBuildSettings.asset`).

### Static GameManager
`Assets/Scripts/Core/GameManager.cs` (global namespace, `static class`, `CatharticColours.Core` assembly). Since CC-002 the four scene references live in `PresentationRegistry` (`Assets/Scripts/Gameplay/PresentationRegistry.cs`, global namespace, `CatharticColours.Presentation` assembly), so Core never references presentation types ([ADR-004](../decisions/ADR-004-core-presentation-assemblies.md)).

| Member | Holds | Set by |
|---|---|---|
| `MenuConfiguration` | the menu's runtime **copy** of a `GameConfiguration`; the menu reads and edits only this | `Initialize` |
| `ActiveConfiguration` | the configuration of the game being played: the same instance as `MenuConfiguration` after `Initialize` or `UseMenuConfiguration`, a separate runtime copy after `StartResumedGame` | `Initialize`, `StartResumedGame`, `UseMenuConfiguration` |
| `ActiveColorProfile` | runtime **copy** of a `ColorProfile` | `Initialize` |
| `PresentationRegistry.ActiveGameRenderer` | `GameRenderer` | `GameRenderer.Awake` (nulled in `OnDestroy`) |
| `PresentationRegistry.ActiveGameUIManager` | `GameUIManager` | `GameUIManager.Awake` (nulled in `OnDestroy`) |
| `PresentationRegistry.ActivePointsParticleSpawner` | `PointsParticleSpawner` | that component (nulled on teardown) |

- `Initialize(defaultConfig, defaultColorProfile)` logs an error and returns, leaving the current state unchanged, if the config or the colour profile is null (both are checked before either is replaced, CC-025); otherwise it stores `Object.Instantiate` copies so edits never touch the asset files.
- `Initialize` sets `MenuConfiguration` and `ActiveConfiguration` to the same instance, so a new game is played with the menu's settings.
- `StartResumedGame(resumedConfig, profile)` (CC-027) logs an error and changes nothing if either argument is null; otherwise it sets `ActiveConfiguration` and `ActiveColorProfile` to runtime copies and leaves `MenuConfiguration` alone (it only fills `MenuConfiguration` if that was never initialised, so nothing is null).
- `UseMenuConfiguration()` sets `ActiveConfiguration = MenuConfiguration`; the menu's Start handler calls it.
- `GameRenderer` and `SaveGameSystem` read `ActiveConfiguration` (the game being played); `MainMenuController` reads `MenuConfiguration`.
- The three getters log a warning when not initialized and return null. `IsInitialized` is `_menuConfiguration != null`.
- `ResetStatics` (`[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`) clears every field on play-mode entry (each of the two classes has its own), to support Fast Enter Play Mode.
- Because it is static, the runtime configuration survives scene loads: returning to the main menu keeps the menu's last mode, size and so on, even after a resumed game.

### Starting a game
1. **Main menu load.** `MainMenuController.Awake` calls `GameManager.Initialize(defaultConfiguration, defaultColorProfile)` only if `!IsInitialized`, then `SetupUI`, which queries the menu elements by name (`preset-dropdown`, `gamemode-dropdown`, `gamemode-description`, `width-slider`, `height-slider`, `width-value`, `height-value`, `spawn-toggle`, `start-button`, `resume-game-button`) and shows the current runtime values. The resume button is shown only if `SaveGameManager.HasSaveGame()`.
2. **Choosing mode and size.** All choices write straight into the runtime `MenuConfiguration` (the menu never touches `ActiveConfiguration`):
   - mode dropdown ("Standard", "Color Merge", "Advanced Color Merge") sets `gameMode`;
   - sliders set `gridWidth` and `gridHeight` (range 4 to 10 in `Assets/UI/MainMenu.uxml`);
   - the "Next colour indicator" toggle (`spawn-toggle`, since CC-027) sets `spawnNextColourSystem`;
   - the preset dropdown ("Custom" plus each preset asset's name) calls `LoadPreset`, which copies every gameplay field of the preset (`gameMode`, `gridWidth`, `gridHeight`, `spawnNextColourSystem`, `tier1Points` to `tier4Points`, and since CC-035.5 any non-empty spawn bias slot) into the menu's runtime copy and refreshes the controls (including the toggle).
   The menu does not expose the tier points or the colour profile.
3. **New game.** `StartGame` calls `GameManager.UseMenuConfiguration()` (so a new game after a resume uses the menu's settings), then `SceneManager.LoadScene(gameSceneName)`.
4. **Gameplay scene.** `GameRenderer.Awake` registers itself in `GameManager` and calls `LoadConfigs`, which initializes `GameManager` from the prefab's fallback assets if the menu was skipped (for example when running the gameplay scene directly in the editor). `GameRenderer.Start` calls `SetupUI` (camera background from the profile, then `GameUIManager.SetupUI`, which assigns `ActiveColorProfile.UITreeAsset` to its `UIDocument`) and `InitializeGame`.
5. **`GameRenderer.InitializeGame`** reads `gridWidth`/`gridHeight`, then creates the ECS state: `GridConfigComponent`, `GameStateComponent` (`WaitingForInput = true`, random seed from `DateTime.Now.Ticks`), `ScoreComponent`, `GameModeComponent` (from `gameMode`) and `GameRulesComponent` (built by `GameRulesComponent.From(config)` from `gameMode`, `spawnNextColourSystem` and the tier points, as unmanaged data for `BoardStepSystem`; CC-008.3, replacing `ScoringConfigComponent`). New and resumed games both use this builder, because a resume copies the saved mode and toggle into the runtime configuration first; then the visual grid cells, then either the initial indicator block or the restored save. Details of the entities are in [ecs-frame-order.md](ecs-frame-order.md).
6. **Restart.** The game-over Restart button raises `GameUIManager.OnRestartRequested` (once per click; the game-over and level-complete panels each have a uniquely named restart button); there is no restart button in the header; `GameRenderer.RestartGame` runs `CleanUp` then `InitializeGame` with the same runtime configuration. "Next level" also calls `RestartGame` (its handler is a TODO).

### Resume from save (entry point only)
- `MainMenuController.ResumeGame` loads the save file; if it loads, it calls `GameManager.RequestResume()` (an in-memory choice that `GameRenderer` takes once, CC-051) and loads the gameplay scene.
- In `GameRenderer.InitializeGame`, if that key is "true" it deletes the key, loads the save again, and calls `SaveGameManager.InitializeFromSave(saveData, MenuConfiguration, ActiveColorProfile, known profiles)`, which builds a configuration from the template (the current `ActiveConfiguration`, then `gameMode`, `gridWidth`, `gridHeight`, `spawnNextColourSystem` from the save) and passes it with the colour profile to `GameManager.StartResumedGame`. That sets only `ActiveConfiguration` and `ActiveColorProfile` (runtime copies); `MenuConfiguration` is untouched, so the menu still shows its own settings after the resumed game. Entity creation then proceeds as for a new game and `SaveGameManager.RestoreWorldState` overwrites game state, score and blocks instead of placing a new game's first indicator (`NewGameSetup.PlaceFirstIndicator`, CC-007).
- If the save cannot be loaded the game starts as a new one. Save format and triggers: [save-system.md](save-system.md).

## Interactions with other systems
- Merge rules, tier points and spawn toggle: [merge-rules.md](merge-rules.md).
- Entities, tags and systems created from the configuration: [ecs-frame-order.md](ecs-frame-order.md).
- `GameUIManager` uses the profile's UI tree ([ui-layout.md](ui-layout.md)); `PointsParticleSpawner` and `GameRenderer` use the profile's colours ([presentation.md](presentation.md)); resume restores configuration ([save-system.md](save-system.md)).

## Known issues
- The menu does not expose the tier points or the colour profile.

## Related test cases
- [Main menu](../test-plan.md#main-menu-menu): TP-MENU-01 to TP-MENU-06 (defaults, presets, sliders, start).
- [Game over](../test-plan.md#game-over-over): TP-OVER-04, TP-OVER-05 (restart builds one grid, CC-028 and CC-029). [Main menu](../test-plan.md#main-menu-menu): TP-MENU-07 (indicator toggle), TP-MENU-08 (resume keeps the menu settings), both CC-027. [Save/Resume](../test-plan.md#saveresume-save): TP-SAVE-02 (resume restores the saved configuration).
