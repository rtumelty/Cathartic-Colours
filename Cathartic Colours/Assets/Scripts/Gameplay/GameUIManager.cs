using Data;
using Simulation;
using System;
using UnityEngine;
using UnityEngine.UIElements;
using ECS.Components;
using Unity.Entities;

namespace Gameplay
{
    public class GameUIManager : MonoBehaviour
    {
        [Header("UI Configuration")]
        [SerializeField] private UIDocument uiDocument;
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private Vector4 gridMarginInPixels = new(20, 20, 20, 20);

        // UI Elements
        private Label moveCountLabel;
        private Label scoreLabel;
        private Label statusLabel;
        private Label instructionLabel;
        private VisualElement gameOverPanel;
        private VisualElement levelCompletePanel;
        private Button gameOverRestartButton;
        private Button levelCompleteRestartButton;
        private Button nextLevelButton;
        private Button gameOverMainMenuButton;
        private Button levelCompleteMainMenuButton;
        private Button footerMainMenuButton;
        
        private LayoutObserver layoutObserver;
        private bool isSetup = false;
        private GameMode instructionMode;
        private bool hasInstructionMode;
        private ColorScheme drawnInstructionScheme;
        
        // Events for GameRenderer to subscribe to
        public event Action OnRestartRequested;
        public event Action OnNextLevelRequested;
        public event Action<float, float> OnLayoutRecalculated;

        private void Awake()
        {
            PresentationRegistry.ActiveGameUIManager = this;
        }

        private void OnDestroy()
        {
            PresentationRegistry.ActiveGameUIManager = null;
            UnhookEvents();
            
            if (layoutObserver != null)
            {
                layoutObserver.OnLayoutRecalculated -= HandleLayoutRecalculated;
            }
        }

        private void OnEnable()
        {
            if (layoutObserver != null && isSetup)
            {
                layoutObserver.OnLayoutRecalculated += HandleLayoutRecalculated;
            }
        }

        private void OnDisable()
        {
            if (layoutObserver != null)
            {
                layoutObserver.OnLayoutRecalculated -= HandleLayoutRecalculated;
            }
        }

        private void HandleLayoutRecalculated(float headerHeight, float footerHeight)
        {
            OnLayoutRecalculated?.Invoke(headerHeight, footerHeight);
        }

        public void SetupUI()
        {
            if (isSetup)
            {
                Debug.LogWarning("UI already setup, skipping.");
                return;
            }

            if (uiDocument == null)
            {
                uiDocument = GetComponent<UIDocument>();
            }

            if (uiDocument == null)
            {
                Debug.LogError("UIDocument not found! Please assign it in the inspector.");
                return;
            }

            // Set visual tree from color profile
            uiDocument.visualTreeAsset = GameManager.ActiveColorProfile.UITreeAsset;
            var root = uiDocument.rootVisualElement;

            // Create layout observer after setting visual tree
            layoutObserver = new LayoutObserver(uiDocument);
            
            // Cache UI elements
            CacheUIElements(root);
            
            // Hook up events
            HookUpEvents();
            
            // Initialize UI state
            InitializeUIState();

            isSetup = true;

            // Subscribe to layout events now that everything is set up
            if (enabled) // Only if the component is currently enabled
            {
                layoutObserver.OnLayoutRecalculated += HandleLayoutRecalculated;
            }
        }

        // Rest of your existing methods remain the same...
        private void CacheUIElements(VisualElement root)
        {
            moveCountLabel = root.Q<Label>("move-count");
            scoreLabel = root.Q<Label>("score-label");
            statusLabel = root.Q<Label>("status-label");
            instructionLabel = root.Query<Label>(className: "instruction-text").First();
            gameOverPanel = root.Q<VisualElement>("game-over-panel");
            levelCompletePanel = root.Q<VisualElement>("level-complete-panel");
            gameOverRestartButton = gameOverPanel?.Q<Button>("gameover-restart-button");
            levelCompleteRestartButton = levelCompletePanel?.Q<Button>("levelcomplete-restart-button");
            nextLevelButton = levelCompletePanel?.Q<Button>("next-level-button");
            gameOverMainMenuButton = gameOverPanel?.Q<Button>("main-menu-button");
            levelCompleteMainMenuButton = levelCompletePanel?.Q<Button>("main-menu-button");
            footerMainMenuButton = root.Q<Button>("footer-main-menu-button");
        }

        private void RaiseRestartRequested() => OnRestartRequested?.Invoke();

        private void RaiseNextLevelRequested() => OnNextLevelRequested?.Invoke();

        // Unhooks first so hooking more than once never subscribes a button twice.
        private void HookUpEvents()
        {
            UnhookEvents();

            if (gameOverRestartButton != null) gameOverRestartButton.clicked += RaiseRestartRequested;
            if (levelCompleteRestartButton != null) levelCompleteRestartButton.clicked += RaiseRestartRequested;
            if (nextLevelButton != null) nextLevelButton.clicked += RaiseNextLevelRequested;
            if (gameOverMainMenuButton != null) gameOverMainMenuButton.clicked += ReturnToMainMenu;
            if (levelCompleteMainMenuButton != null) levelCompleteMainMenuButton.clicked += ReturnToMainMenu;
            if (footerMainMenuButton != null) footerMainMenuButton.clicked += ReturnToMainMenu;
        }

        private void UnhookEvents()
        {
            if (gameOverRestartButton != null) gameOverRestartButton.clicked -= RaiseRestartRequested;
            if (levelCompleteRestartButton != null) levelCompleteRestartButton.clicked -= RaiseRestartRequested;
            if (nextLevelButton != null) nextLevelButton.clicked -= RaiseNextLevelRequested;
            if (gameOverMainMenuButton != null) gameOverMainMenuButton.clicked -= ReturnToMainMenu;
            if (levelCompleteMainMenuButton != null) levelCompleteMainMenuButton.clicked -= ReturnToMainMenu;
            if (footerMainMenuButton != null) footerMainMenuButton.clicked -= ReturnToMainMenu;
        }

        private void InitializeUIState()
        {
            if (gameOverPanel != null)
            {
                gameOverPanel.style.display = DisplayStyle.None;
            }

            if (levelCompletePanel != null)
            {
                levelCompletePanel.style.display = DisplayStyle.None;
            }
        }

        public void UpdateInstructionText(GameMode mode)
        {
            instructionMode = mode;
            hasInstructionMode = true;
            DrawInstructionText();
        }

        // The help text names the active palette's colours (CC-075.5), so it is drawn again when the scheme changes.
        private void DrawInstructionText()
        {
            if (instructionLabel == null || !hasInstructionMode) return;

            var scheme = GameManager.ColorScheme;
            var profile = GameManager.ActiveColorProfile;
            instructionLabel.text = ColorHelpText.InGame(instructionMode, scheme, color => profile.GetName(color, scheme));
            drawnInstructionScheme = scheme;
        }

        public void UpdateGameState(GameStateComponent gameState, ScoreComponent score)
        {
            if (hasInstructionMode && drawnInstructionScheme != GameManager.ColorScheme)
            {
                DrawInstructionText();
            }

            if (moveCountLabel != null)
            {
                moveCountLabel.text = $"Moves: {gameState.MoveCount}";
            }

            if (scoreLabel != null)
            {
                scoreLabel.text = $"Score: {score.TotalScore}";
            }

            if (statusLabel != null)
            {
                if (gameState.GameOver)
                {
                    statusLabel.text = "Grid Full!";
                }
                else if (gameState.LevelComplete)
                {
                    statusLabel.text = "Level Complete!";
                }
                else if (gameState.WaitingForInput)
                {
                    statusLabel.text = "Your turn...";
                }
                else
                {
                    statusLabel.text = "Processing...";
                }
            }

            // The panel waits for the renderer's game-over sequence (CC-018.6): the tiles dim and the grid flickers first.
            // The status label above already says "Grid Full!" at once.
            var renderer = PresentationRegistry.ActiveGameRenderer;
            bool panelReady = renderer == null || renderer.GameOverPanelReady;
            if (gameState.GameOver && panelReady && gameOverPanel != null)
            {
                gameOverPanel.style.display = DisplayStyle.Flex;
            }
            else if (gameOverPanel != null)
            {
                gameOverPanel.style.display = DisplayStyle.None;
            }

            if (gameState.LevelComplete && levelCompletePanel != null)
            {
                levelCompletePanel.style.display = DisplayStyle.Flex;
            }
            else if (levelCompletePanel != null)
            {
                levelCompletePanel.style.display = DisplayStyle.None;
            }
        }

        public Vector4 GridMarginInPixels => gridMarginInPixels;

        private void ReturnToMainMenu()
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(mainMenuSceneName);
        }
    }
}