using Simulation;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using Data;
using ECS.Components;
using SaveSystem;

namespace CatharticColours.UI
{
    public class MainMenuController : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private GameConfiguration defaultConfiguration;
        [SerializeField] private ColorProfile defaultColorProfile;
        [SerializeField] private GameConfiguration[] presetConfigurations;
        [SerializeField] private string gameSceneName = "Gameplay scene";
        
        [Header("UI")]
        [SerializeField] private UIDocument uiDocument;

        // UI Elements
        private DropdownField presetDropdown;
        private DropdownField gameModeDropdown;
        private Label gameModeDescription;
        private SliderInt widthSlider;
        private SliderInt heightSlider;
        private Label widthValue;
        private Label heightValue;
        private Toggle spawnToggle;
        private Button startButton;
        private Button resumeGameButton;

        private void Awake()
        {
            if (uiDocument == null)
            {
                uiDocument = GetComponent<UIDocument>();
            }

            // Initialize the static configuration manager with a runtime copy
            if (!GameManager.IsInitialized)
            {
                GameManager.Initialize(defaultConfiguration, defaultColorProfile);
            }

            SetupUI();
        }
        
        private void OnEnable()
        {
            // Update button visibility when returning to main menu
            if (resumeGameButton != null)
            {
                UpdateResumeButtonVisibility();
            }
        }

        private void SetupUI()
        {
            var root = uiDocument.rootVisualElement;

            // Query UI elements
            presetDropdown = root.Q<DropdownField>("preset-dropdown");
            gameModeDropdown = root.Q<DropdownField>("gamemode-dropdown");
            gameModeDescription = root.Q<Label>("gamemode-description");
            widthSlider = root.Q<SliderInt>("width-slider");
            heightSlider = root.Q<SliderInt>("height-slider");
            widthValue = root.Q<Label>("width-value");
            heightValue = root.Q<Label>("height-value");
            spawnToggle = root.Q<Toggle>("spawn-toggle");
            startButton = root.Q<Button>("start-button");
            
            resumeGameButton = root.Q<Button>("resume-game-button");
            if (resumeGameButton != null)
            {
                resumeGameButton.clicked += ResumeGame;
                UpdateResumeButtonVisibility();
            }

            // Setup preset dropdown
            SetupPresetDropdown();

            // Setup game mode dropdown
            SetupGameModeDropdown();

            // Setup sliders
            SetupSliders();

            // Setup button
            if (startButton != null)
            {
                startButton.clicked += StartGame;
            }

            // Load current configuration values
            LoadActiveConfiguration();
        }

        private void SetupPresetDropdown()
        {
            if (presetDropdown == null || presetConfigurations == null) return;

            List<string> presetNames = new List<string> { "Custom" };
            presetNames.AddRange(presetConfigurations.Select(p => p.name));

            presetDropdown.choices = presetNames;
            presetDropdown.value = presetNames[0];

            presetDropdown.RegisterValueChangedCallback(evt =>
            {
                int index = presetDropdown.index - 1;
                if (index >= 0 && index < presetConfigurations.Length)
                {
                    LoadPreset(presetConfigurations[index]);
                }
            });
        }

        private void SetupGameModeDropdown()
        {
            if (gameModeDropdown == null) return;

            gameModeDropdown.choices = new List<string>
            {
                "Standard",
                "Color Merge",
                "Advanced Color Merge"
            };

            gameModeDropdown.RegisterValueChangedCallback(evt =>
            {
                var config = GameManager.MenuConfiguration;
                if (config == null) return;

                config.gameMode = evt.newValue switch
                {
                    "Color Merge" => GameMode.ColorMerge,
                    "Advanced Color Merge" => GameMode.AdvancedColorMerge,
                    _ => GameMode.Standard
                };

                UpdateGameModeDescription(config.gameMode);
            });
        }

        private void SetupSliders()
        {
            if (widthSlider != null)
            {
                widthSlider.RegisterValueChangedCallback(evt =>
                {
                    var config = GameManager.MenuConfiguration;
                    if (config == null) return;

                    widthValue.text = evt.newValue.ToString();
                    config.gridWidth = evt.newValue;
                });
            }

            if (heightSlider != null)
            {
                heightSlider.RegisterValueChangedCallback(evt =>
                {
                    var config = GameManager.MenuConfiguration;
                    if (config == null) return;

                    heightValue.text = evt.newValue.ToString();
                    config.gridHeight = evt.newValue;
                });
            }

            if (spawnToggle != null)
            {
                spawnToggle.RegisterValueChangedCallback(evt =>
                {
                    var config = GameManager.MenuConfiguration;
                    if (config == null) return;

                    config.spawnNextColourSystem = evt.newValue;
                });
            }
        }

        private void UpdateResumeButtonVisibility()
        {
            if (resumeGameButton != null)
            {
                resumeGameButton.style.display = SaveGameManager.HasSaveGame() ? 
                    DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private void ResumeGame()
        {
            var saveData = SaveGameManager.LoadSaveGame();
            if (saveData != null)
            {
                // GameRenderer reads this choice (in memory only, CC-051) when the gameplay scene starts
                GameManager.RequestResume();

                SceneManager.LoadScene(gameSceneName);
            }
            else
            {
                Debug.LogError("Failed to load save game");
            }
        }

        private void LoadActiveConfiguration()
        {
            var config = GameManager.MenuConfiguration;
            if (config == null) return;

            // Set game mode
            gameModeDropdown.value = config.gameMode switch
            {
                GameMode.ColorMerge => "Color Merge",
                GameMode.AdvancedColorMerge => "Advanced Color Merge",
                _ => "Standard"
            };

            UpdateGameModeDescription(config.gameMode);

            // Set sliders
            widthSlider.value = config.gridWidth;
            heightSlider.value = config.gridHeight;
            widthValue.text = config.gridWidth.ToString();
            heightValue.text = config.gridHeight.ToString();

            // Set spawn toggle (without raising the change callback)
            if (spawnToggle != null)
            {
                spawnToggle.SetValueWithoutNotify(config.spawnNextColourSystem);
            }
        }

        private void LoadPreset(GameConfiguration preset)
        {
            if (preset == null) return;

            var config = GameManager.MenuConfiguration;
            if (config == null) return;

            // Copy every gameplay field of the preset to the menu configuration (runtime instance)
            config.gameMode = preset.gameMode;
            config.gridWidth = preset.gridWidth;
            config.gridHeight = preset.gridHeight;
            config.spawnNextColourSystem = preset.spawnNextColourSystem;
            config.tier1Points = preset.tier1Points;
            config.tier2Points = preset.tier2Points;
            config.tier3Points = preset.tier3Points;
            config.tier4Points = preset.tier4Points;
            // A profile only if the preset has one: an empty slot keeps the default configuration's profile (CC-035.5).
            config.CopySpawnBiasSlotsFrom(preset);

            // Update UI to reflect preset values
            LoadActiveConfiguration();

            Debug.Log($"Loaded preset: {preset.name}");
        }

        private void UpdateGameModeDescription(GameMode mode)
        {
            if (gameModeDescription == null) return;

            gameModeDescription.text = mode switch
            {
                GameMode.Standard => 
                    "Match color and size to merge.\nSmall → Medium → Large → Clear",
                
                GameMode.ColorMerge => 
                    "Combine primary colors to make secondary.\nSecondary + Primary = White (clears)",
                
                GameMode.AdvancedColorMerge => 
                    "Merge by size and color.\nBuild up to White blocks, then clear",
                
                _ => "Standard merge rules"
            };
        }

        private void StartGame()
        {
            // A new game uses the menu's settings, not those of a game that was resumed earlier
            GameManager.UseMenuConfiguration();
            GameManager.RequestNewGame();
            SceneManager.LoadScene(gameSceneName);
        }

        private void OnDestroy()
        {
            if (startButton != null)
            {
                startButton.clicked -= StartGame;
            }
        }
    }
}
