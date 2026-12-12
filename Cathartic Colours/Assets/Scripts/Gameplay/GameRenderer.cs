using Simulation;
using System.Collections.Generic;
using Data;
using ECS.Components;
using ECS.Utilities;
using Gameplay.Board;
using SaveSystem;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Scripting.LifecycleManagement;

namespace Gameplay
{
    [NoAutoStaticsCleanup]
    public class GameRenderer : MonoBehaviour
    {
        // NeonGrid shader properties (CC-018.2).
        private static readonly int GridCellsId = Shader.PropertyToID("_Cells");
        private static readonly int GridOriginId = Shader.PropertyToID("_Origin");
        private static readonly int GridPitchId = Shader.PropertyToID("_Pitch");
        private static readonly int GridLineColorId = Shader.PropertyToID("_LineColor");
        private static readonly int GridLineWidthId = Shader.PropertyToID("_LineWidth");
        private static readonly int GridGlowWidthId = Shader.PropertyToID("_GlowWidth");
        private static readonly int GridGlowStrengthId = Shader.PropertyToID("_GlowStrength");
        private static readonly int GridCellFillId = Shader.PropertyToID("_CellFill");
        private static readonly int GridIntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int RippleAId = Shader.PropertyToID("_RippleA");
        private static readonly int RippleBId = Shader.PropertyToID("_RippleB");
        // NeonBackground shader properties.
        private static readonly int BackgroundTopId = Shader.PropertyToID("_TopColor");
        private static readonly int BackgroundBottomId = Shader.PropertyToID("_BottomColor");
        private static readonly int BackgroundVignetteId = Shader.PropertyToID("_Vignette");

        /// <summary>Name of the grid quad's GameObject; there is exactly one while a game runs.</summary>
        public const string GridObjectName = "NeonGrid";
        // World units of glow room around the grid's outer lines; the glow has faded to nothing by then.
        private const float GridGlowMargin = 1.5f;

        [Header("Configuration")]
        [Tooltip("Fallback configurations - used if GameConfigurationManager is not initialized")]
        [SerializeField] private GameConfiguration fallbackConfiguration;
        [SerializeField] private ColorProfile fallbackColorProfile;

        [Header("Board look")]
        [Tooltip("Grid, background, Bloom, tile and light values (CC-018).")]
        [SerializeField] private BoardStyle boardStyle;

        [Header("Grid Settings")]
        [SerializeField] public float cellSize = 1f;
        [SerializeField] public float cellSpacing = 0.1f;

        // One visual per block entity, taken from the pool and returned to it when the entity goes (CC-018.3).
        private readonly Dictionary<Entity, TileVisual> blockVisuals = new Dictionary<Entity, TileVisual>();
        private readonly HashSet<Entity> existingEntities = new HashSet<Entity>();
        private readonly List<Entity> removedEntities = new List<Entity>();
        private TileVisualPool tilePool;
        // Runs the motion (CC-018.4). A new move finishes every running animation before the next one is planned.
        private BoardAnimator animator;
        // The move count drawn last; -1 until the first frame of a game, so a new or resumed board appears without
        // counting as a move.
        private int seenMoveCount = -1;
        // Merges of the last move (mover's cell to target cell), queued by MergeEffectsSystem after the step and
        // read on the renderer's next Update, together with the new block state.
        private readonly List<MergeMove> pendingMerges = new List<MergeMove>();

        private struct MergeMove
        {
            public Vector2Int From;
            public Vector2Int To;
            public ScoreTier Tier;
            public BlockColor Colour;
        }

        // Particle bursts waiting for their merge to land (CC-018.6); the list is reused, so a merge allocates nothing.
        private struct PendingBurst
        {
            public TileShape Shape;
            public Color Colour;
            public Vector3 Centre;
            public int Count;
            public bool Rainbow; // each particle its own hue (CC-075.2)
            public float At;
        }
        private readonly List<PendingBurst> pendingBursts = new List<PendingBurst>();
        // Cells where a clear already drew its shockwave this move, so a heavy merge doesn't draw a second ring.
        private readonly List<Vector2Int> shockwaveCells = new List<Vector2Int>();

        // CC-018.6 juice: grid ripples, camera shake, shaped particles and the game-over sequence.
        private readonly GridRipples ripples = new GridRipples();
        private readonly CameraShake shake = new CameraShake();
        private MaterialPropertyBlock gridBlock;
        private ShapedParticles shapedParticles;
        private Vector3 cameraRest;       // where the camera sits without the shake
        private bool cameraShaking;       // cameraRest is valid and the camera is (or is about to be) offset from it
        private Vector2 cameraShakeOffset;
        private bool gameOverStarted;     // the game over has been seen for this game
        private bool gameOverRunning;     // its dim and flicker are still going
        private float gameOverStart;
        private float gameOverEnd;
        private bool gameOverPanelReady = true;
        private GameObject keyLightObject;
        private bool createdKeyLight;
        private Light keyLight;
        private int gridHeight;
        private int gridWidth;
        // The grid is one quad, made once and reconfigured for each game, so a restart can't stack grids (CC-029).
        private GameObject gridObject;
        private MeshRenderer gridRenderer;
        private Material gridMaterial;
        private Mesh gridMesh;
        private GameObject backgroundObject;
        private Material backgroundMaterial;
        private Mesh backgroundMesh;
        private GameObject bloomVolumeObject;
        private VolumeProfile bloomProfile;
        private EntityManager entityManager;
        private bool entitiesCreated; // set once InitializeGame has made the entities; CleanUp skips ECS work until then (CC-025)
        
        private Entity gameStateEntity;
        private Entity scoreEntity;

        private Camera mainCamera;

        // CC-059.1: the board is never shown unfitted. It is held back (rendering off, only the background shows) until
        // the camera has been fitted from the first layout, then fades in. A restart keeps the fit and does not hide it again.
        private bool cameraFitted;
        private float fitDeadline = float.PositiveInfinity; // unscaled time at which a fit with no layout is made; set once a game has started
        private bool boardHidden;
        private float boardFade = 1f;     // 0..1, how far the fade-in has got
        private float fadeStart;
        private float gridLevel = 1f;     // the grid's own brightness (the game-over flicker), before the fade scales it

        /// <summary>
        /// Seconds (unscaled) after a game starts that the camera is fitted without a layout if none has arrived, with
        /// no header or footer, so the board never stays hidden. Tests set it; the game never changes it.
        /// </summary>
        public static float LayoutFallbackSeconds = 0.5f;

        private void Awake()
        {
            PresentationRegistry.ActiveGameRenderer = this;
            mainCamera = Camera.main;

            LoadConfigs();
        }

        private void Start()
        {
            SetupUI(); 
            SubscribeToUIEvents();
            SetupLook();
            SetupTilt();
            InitializeGame();
            HoldBoardUntilFitted();
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            StartCoroutine(SubscribeToUIEventsWhenReady());
        }
        
        private System.Collections.IEnumerator SubscribeToUIEventsWhenReady()
        {
            // Wait until UI manager is available and set up
            while (PresentationRegistry.ActiveGameUIManager == null)
            {
                yield return null;
            }

            SubscribeToUIEvents();
        }

        // Subscribes to UI manager events. Safe to call more than once: it unsubscribes first. Start calls it right after
        // SetupUI, because the first layout is reported in the first frame (CC-059.1) and a subscription made a frame
        // later by the coroutine above would miss it.
        private void SubscribeToUIEvents()
        {
            var uiManager = PresentationRegistry.ActiveGameUIManager;
            if (uiManager == null) return;
            uiManager.OnRestartRequested -= RestartGame;
            uiManager.OnNextLevelRequested -= OnNextLevel;
            uiManager.OnLayoutRecalculated -= UpdateCamera;
            uiManager.OnRestartRequested += RestartGame;
            uiManager.OnNextLevelRequested += OnNextLevel;
            uiManager.OnLayoutRecalculated += UpdateCamera;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;

            // Unsubscribe from UI manager events
            if (PresentationRegistry.ActiveGameUIManager != null)
            {
                PresentationRegistry.ActiveGameUIManager.OnRestartRequested -= RestartGame;
                PresentationRegistry.ActiveGameUIManager.OnNextLevelRequested -= OnNextLevel;
                PresentationRegistry.ActiveGameUIManager.OnLayoutRecalculated -= UpdateCamera;
            }
        }

        private void OnDestroy()
        {
            PresentationRegistry.ActiveGameRenderer = null;
            CleanUp();
            DestroyLook();
        }

        void LoadConfigs()
        {
            // Get configuration from static manager
            GameConfiguration config = GameManager.ActiveConfiguration;
            
            // Fallback to serialized config if manager isn't initialized
            if (config == null && fallbackConfiguration != null)
            {
                Debug.LogWarning("GameConfigurationManager not initialized, using fallback configuration");
                GameManager.Initialize(fallbackConfiguration, fallbackColorProfile);
                config = GameManager.ActiveConfiguration;
            }
        }

        private void SetupUI()
        {
            // Set camera background color
            mainCamera.backgroundColor = GameManager.ActiveColorProfile.BackgroundColor;
            
            // Delegate UI setup to UI manager
            if (PresentationRegistry.ActiveGameUIManager != null)
            {
                PresentationRegistry.ActiveGameUIManager.SetupUI();
            }
            else
            {
                Debug.LogError("GameUIManager not found! Make sure it's attached to the scene.");
            }
        }

        private void InitializeGame()
        {
            var config = GameManager.ActiveConfiguration;
            if (config == null)
            {
                Debug.LogError("No configuration available!");
                return;
            }

            var loadFromSave = GameManager.TakeResumeRequest();
            SaveGameData saveData = null;
            if (loadFromSave)
            {
                saveData = SaveGameManager.LoadSaveGame();
        
                if (saveData != null)
                {
                    // Initialize configuration from save data
                    // The saved colour profile is used if it is one this scene knows (CC-031); otherwise the current one.
                    SaveGameManager.InitializeFromSave(saveData, GameManager.MenuConfiguration ?? config, GameManager.ActiveColorProfile,
                        new[] { GameManager.ActiveColorProfile, fallbackColorProfile });
                    config = GameManager.ActiveConfiguration; // Get updated config
                }
                else
                {
                    loadFromSave = false; // Fall back to normal initialization
                }
            }
            
            var world = World.DefaultGameObjectInjectionWorld;
            entityManager = world.EntityManager;

            gridWidth = config.gridWidth;
            gridHeight = config.gridHeight;

            // Create grid config
            var gridConfigEntity = entityManager.CreateEntity();
            entityManager.AddComponentData(gridConfigEntity, new GridConfigComponent
            {
                Width = gridWidth,
                Height = gridHeight
            });

            // Create game state
            gameStateEntity = entityManager.CreateEntity();
            entityManager.AddComponentData(gameStateEntity, new GameStateComponent
            {
                WaitingForInput = true,
                GameOver = false,
                LevelComplete = false,
                MoveCount = 0,
                Random = new Unity.Mathematics.Random((uint)System.DateTime.Now.Ticks)
            });

            // Create score entity and cache reference
            scoreEntity = entityManager.CreateEntity();
            entityManager.AddComponentData(scoreEntity, new ScoreComponent
            {
                TotalScore = 0,
                CurrentFrameScore = 0
            });

            var gameModeEntity = entityManager.CreateEntity();
            entityManager.AddComponentData(gameModeEntity, new GameModeComponent
            {
                Mode = config.gameMode
            });

            // The game's rules (mode, spawn toggle, tier points) as unmanaged data for BoardStepSystem.
            // New and resumed games both come through here, with the runtime configuration (CC-008.3).
            var rulesEntity = entityManager.CreateEntity();
            var rules = GameRulesComponent.From(config);
            entityManager.AddComponentData(rulesEntity, rules);
            entitiesCreated = true;

            // Update instruction text via UI manager
            if (PresentationRegistry.ActiveGameUIManager != null)
            {
                PresentationRegistry.ActiveGameUIManager.UpdateInstructionText(config.gameMode);
            }

            // Create visual grid
            CreateVisualGrid();

            if (loadFromSave && saveData != null)
            {
                // Restore world state from save
                SaveGameManager.RestoreWorldState(saveData);
            }
            else
            {
                // The new game's first indicator: placed in Core, its colour drawn from the game's own random state
                // by the spawn rule (CC-007), so Presentation never draws from it.
                NewGameSetup.PlaceFirstIndicator(entityManager, gameStateEntity, rules.Rules, gridWidth, gridHeight);
            }

            // Reset UI
            UpdateUI();
        }

        /// <summary>The grid quad's renderer (null before a game starts); its bounds cover every cell plus the glow margin.</summary>
        public Renderer GridRenderer => gridRenderer;

        /// <summary>The board style this renderer draws with (read by tests).</summary>
        public BoardStyle Style => boardStyle;

        // The neon look that lives for the whole scene: background, Bloom and the post-processing switch.
        private void SetupLook()
        {
            if (boardStyle == null)
            {
                Debug.LogError("GameRenderer has no BoardStyle assigned; the board keeps the plain camera background.");
                return;
            }

            BuildBackground();
            BuildTilesAndLight();

            bloomProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = bloomProfile.Add<Bloom>(true);
            bloom.intensity.Override(boardStyle.bloomIntensity);
            bloom.threshold.Override(boardStyle.bloomThreshold);
            bloom.scatter.Override(boardStyle.bloomScatter);
            bloomVolumeObject = new GameObject("Board Bloom Volume");
            bloomVolumeObject.transform.SetParent(transform, false);
            var volume = bloomVolumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = bloomProfile;

            mainCamera.allowHDR = true;
            mainCamera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            // Perspective from the start (CC-059.2, ADR-010), so the background is sized for it before the first fit.
            mainCamera.orthographic = false;
            mainCamera.fieldOfView = FieldOfViewSetting;
        }

        // The tile pool and the one directional light the tiles are lit by.
        private void BuildTilesAndLight()
        {
            if (boardStyle.tileShader == null || boardStyle.haloShader == null || boardStyle.pingShader == null)
            {
                Debug.LogError("The BoardStyle is missing a tile, halo or ping shader; no blocks will be drawn.");
                return;
            }
            tilePool = new TileVisualPool(boardStyle, transform, cellSize);
            animator = new BoardAnimator(tilePool, boardStyle, cellSize);
            if (boardStyle.particleShader != null)
                shapedParticles = new ShapedParticles(boardStyle, transform, cellSize);

            // The scene's own directional light is reused (and restyled) so there is exactly one main light.
            foreach (var candidate in FindObjectsByType<Light>())
            {
                if (candidate.type == LightType.Directional) { keyLight = candidate; break; }
            }
            if (keyLight == null)
            {
                keyLightObject = new GameObject("Board Key Light");
                keyLightObject.transform.SetParent(transform, false);
                keyLight = keyLightObject.AddComponent<Light>();
                keyLight.type = LightType.Directional;
                createdKeyLight = true;
            }
            keyLight.color = boardStyle.keyLightColor;
            keyLight.intensity = boardStyle.keyLightIntensity;
            keyLight.shadows = LightShadows.None;
            keyLight.transform.rotation = Quaternion.Euler(boardStyle.keyLightEuler);
        }

        private void BuildBackground()
        {
            if (boardStyle.backgroundShader == null) return;
            backgroundMaterial = new Material(boardStyle.backgroundShader) { name = "Board Background" };
            backgroundMaterial.SetColor(BackgroundTopId, boardStyle.backgroundTopColor);
            backgroundMaterial.SetColor(BackgroundBottomId, boardStyle.backgroundBottomColor);
            backgroundMaterial.SetFloat(BackgroundVignetteId, boardStyle.backgroundVignette);

            backgroundMesh = CreateUnitQuad("Board Background Quad");
            backgroundObject = CreateQuadObject("Board Background", backgroundMesh, backgroundMaterial);
            backgroundObject.transform.SetParent(mainCamera.transform, false);
            // Far behind everything, inside the camera's clip range. The shader ignores depth.
            backgroundObject.transform.localPosition = new Vector3(0f, 0f, mainCamera.farClipPlane * 0.9f);
            FitBackground();
        }

        // Keeps the background covering the camera's view; called whenever the camera changes.
        private void FitBackground()
        {
            if (backgroundObject == null || mainCamera == null) return;
            // Orthographic: the view's height. Perspective: the frustum's height at the quad's depth.
            float height = mainCamera.orthographic
                ? mainCamera.orthographicSize * 2f
                : 2f * backgroundObject.transform.localPosition.z * Mathf.Tan(mainCamera.fieldOfView * Mathf.Deg2Rad / 2f);
            // A little larger than the view, so a tilted or shaken camera never shows its edge.
            height *= BackgroundOverscan;
            backgroundObject.transform.localScale = new Vector3(height * mainCamera.aspect, height, 1f);
        }

        // The camera can change shape without the UI recalculating its layout (window resize, the test screenshots
        // that frame the board for a phone-sized panel), so the background is refitted just before each render.
        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera renderedCamera)
        {
            if (renderedCamera == mainCamera)
                FitBackground();
        }

        private void DestroyLook()
        {
            animator?.FinishAll();
            animator = null;
            shapedParticles?.Dispose();
            shapedParticles = null;
            pendingBursts.Clear();
            FinishShake();
            tilePool?.Dispose();
            tilePool = null;
            if (createdKeyLight) DestroyIfSet(keyLightObject);
            keyLightObject = null;
            keyLight = null;
            createdKeyLight = false;
            DestroyIfSet(gridObject);
            DestroyIfSet(gridMaterial);
            DestroyIfSet(gridMesh);
            DestroyIfSet(backgroundObject);
            DestroyIfSet(backgroundMaterial);
            DestroyIfSet(backgroundMesh);
            DestroyIfSet(bloomVolumeObject);
            DestroyIfSet(bloomProfile);
            gridObject = null;
            gridRenderer = null;
            gridMaterial = null;
            gridMesh = null;
            backgroundObject = null;
            backgroundMaterial = null;
            backgroundMesh = null;
            bloomVolumeObject = null;
            bloomProfile = null;
        }

        private static void DestroyIfSet(Object target)
        {
            if (target != null) Destroy(target);
        }

        // A 1 x 1 quad centred on the origin, with UVs 0..1 (the background shader's gradient runs on them).
        private static Mesh CreateUnitQuad(string meshName)
        {
            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(new[]
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f)
            });
            mesh.SetUVs(0, new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static GameObject CreateQuadObject(string objectName, Mesh mesh, Material material)
        {
            var quad = new GameObject(objectName);
            quad.AddComponent<MeshFilter>().sharedMesh = mesh;
            var meshRenderer = quad.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            return quad;
        }

        // One quad draws every grid line (NeonGrid shader). It is made on the first game and reused after a
        // restart, only resized for the new board.
        private void CreateVisualGrid()
        {
            if (boardStyle == null || boardStyle.gridShader == null) return;

            if (gridObject == null)
            {
                gridMaterial = new Material(boardStyle.gridShader) { name = "Board Grid" };
                gridMesh = CreateUnitQuad("Board Grid Quad");
                gridObject = CreateQuadObject(GridObjectName, gridMesh, gridMaterial);
                gridObject.transform.SetParent(transform, false);
                gridRenderer = gridObject.GetComponent<MeshRenderer>();
            }

            float pitch = cellSize + cellSpacing;
            // The lines run along the edges of the cells; cell (0, 0) is centred on CellCentre(0, 0).
            Vector3 firstCentre = CellCentre(0, 0);
            var origin = new Vector2(firstCentre.x - pitch / 2f, firstCentre.y - pitch / 2f);
            var size = new Vector2(gridWidth * pitch, gridHeight * pitch);

            gridObject.transform.position = new Vector3(origin.x + size.x / 2f, origin.y + size.y / 2f, 0f);
            gridObject.transform.localScale = new Vector3(size.x + GridGlowMargin * 2f, size.y + GridGlowMargin * 2f, 1f);

            gridMaterial.SetVector(GridCellsId, new Vector4(gridWidth, gridHeight, 0f, 0f));
            gridMaterial.SetVector(GridOriginId, new Vector4(origin.x, origin.y, 0f, 0f));
            gridMaterial.SetFloat(GridPitchId, pitch);
            gridMaterial.SetColor(GridLineColorId, boardStyle.gridLineColor);
            gridMaterial.SetFloat(GridLineWidthId, boardStyle.gridLineWidth);
            gridMaterial.SetFloat(GridGlowWidthId, boardStyle.gridGlowWidth);
            gridMaterial.SetFloat(GridGlowStrengthId, boardStyle.gridGlowIntensity);
            gridMaterial.SetColor(GridCellFillId, boardStyle.cellFill);
            gridLevel = 1f; // full brightness: a restart undoes the game-over flicker
            WriteGridIntensity();
            gridRenderer.forceRenderingOff = boardHidden;
            ripples.Clear();
            ApplyRipples(Time.time);
        }

        private void Update()
        {
            if (!cameraFitted && Time.unscaledTime >= fitDeadline && gridWidth > 0 && gridHeight > 0)
            {
                // No layout arrived in time: fit with no header or footer, so the board is never left hidden. A real
                // layout that comes later still refits through UpdateCamera.
                var uiManager = PresentationRegistry.ActiveGameUIManager;
                FitCamera(0f, 0f, uiManager != null ? uiManager.GridMarginInPixels : Vector4.zero);
            }
            UpdateTilt();
            gameOverPanelReady = true; // UpdateVisuals holds it back while the game-over sequence runs
            UpdateVisuals();
            UpdateFade();
            UpdateUI();
        }

        // ------------------------------------------------------------------ first fit (CC-059.1)

        // Called once a game has started: until the camera is fitted the board is not drawn, and the fallback clock starts.
        private void HoldBoardUntilFitted()
        {
            fitDeadline = Time.unscaledTime + LayoutFallbackSeconds;
            if (cameraFitted) return;
            SetBoardHidden(true);
            boardFade = 0f;
            ApplyFade();
        }

        // The camera has been fitted for the first time: the board is drawn again and starts to fade in.
        private void MarkFitted()
        {
            if (cameraFitted) return;
            cameraFitted = true;
            fitDeadline = float.PositiveInfinity;
            fadeStart = Time.unscaledTime;
            SetBoardHidden(false);
            UpdateFade();
        }

        // Turns rendering of everything drawn on the board (tiles, halos, pings, rings, particles, grid) off or on. The
        // renderers' own enabled flags are left alone, so a visual that is a tile or a ping keeps its look.
        private void SetBoardHidden(bool hidden)
        {
            boardHidden = hidden;
            tilePool?.SetHidden(hidden);
            shapedParticles?.SetHidden(hidden);
            if (gridRenderer != null) gridRenderer.forceRenderingOff = hidden;
        }

        // Moves the fade-in on (it runs on unscaled time, like the fallback) until the board is at full brightness.
        private void UpdateFade()
        {
            if (!cameraFitted || boardFade >= 1f) return;
            float seconds = boardStyle != null ? boardStyle.boardFadeInSeconds : 0f;
            boardFade = seconds <= 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - fadeStart) / seconds);
            ApplyFade();
        }

        // Scales the tiles' and the grid's brightness by the fade (their own dimming, the game-over look, stays underneath).
        private void ApplyFade()
        {
            tilePool?.SetFade(boardFade);
            WriteGridIntensity();
        }

        private void WriteGridIntensity()
        {
            if (gridMaterial != null)
                gridMaterial.SetFloat(GridIntensityId, gridLevel * boardFade);
        }

        /// <summary>
        /// Seconds a tile in this cell waits when many tiles appear with no move (a resumed, restarted or preset
        /// board): a diagonal sweep from the bottom-left that ends within the style's cap on any board size (CC-018.5).
        /// </summary>
        private float CascadeDelay(Vector2Int cell) =>
            CascadeTiming.Delay(cell.x, cell.y, gridWidth, gridHeight,
                boardStyle.cascadeStepSeconds, boardStyle.cascadeCapSeconds, boardStyle.appearSeconds);

        private void UpdateVisuals()
        {
            if (tilePool == null) return;
            float now = Time.time;
            tilePool.SetTime(now);

            // A new move finishes everything still animating at once, then animates itself (D7): input is never
            // blocked or delayed, and nothing is left part-way.
            int moveCount = seenMoveCount;
            bool gameOver = false;
            if (gameStateEntity != Entity.Null && entityManager.Exists(gameStateEntity))
            {
                var gameState = entityManager.GetComponentData<GameStateComponent>(gameStateEntity);
                moveCount = gameState.MoveCount;
                gameOver = gameState.GameOver;
            }
            bool firstFrame = seenMoveCount < 0;
            bool afterMove = !firstFrame && moveCount != seenMoveCount;
            if (afterMove)
            {
                animator.FinishAll();
                FlushBursts(true);
                FinishShake();
            }
            seenMoveCount = moveCount;
            shockwaveCells.Clear();
            float landed = now + boardStyle.slideSeconds; // when this move's slides and merges arrive

            var query = entityManager.CreateEntityQuery(typeof(BlockComponent));
            var entities = query.ToEntityArray(Allocator.Temp);
            var blocks = query.ToComponentDataArray<BlockComponent>(Allocator.Temp);

            existingEntities.Clear();

            for (int i = 0; i < entities.Length; i++)
            {
                Entity entity = entities[i];
                BlockComponent block = blocks[i];
                existingEntities.Add(entity);

                var cell = new Vector2Int(block.GridPosition.x, block.GridPosition.y);
                Vector3 centre = CellCentre(cell.x, cell.y);
                Color colour = RenderColour(block.Color);
                bool indicator = block.IsNextColorIndicator;

                if (!blockVisuals.TryGetValue(entity, out TileVisual visual))
                {
                    // A new block grows in where it is (a spawn waits for the move's slides to land). The indicator
                    // has its own reveal in its shader.
                    visual = tilePool.Acquire();
                    blockVisuals[entity] = visual;
                    visual.Root.transform.position = centre;
                    visual.Cell = cell;
                    tilePool.ApplyLook(visual, block.Color, block.Size, indicator, colour, true);
                    if (!indicator)
                        animator.Appear(visual, afterMove ? landed : now + CascadeDelay(cell));
                    continue;
                }

                bool moved = visual.Cell != cell;
                bool wasIndicator = visual.IsIndicator;
                bool lookChanged = wasIndicator != indicator ||
                    visual.Colour != block.Color || visual.Size != block.Size || visual.AppliedColour != colour;
                // A merge target waiting for its mover already has its new look queued.
                if (visual.Animating && visual.Motion.HasPendingLook)
                    lookChanged = false;

                if (moved)
                {
                    visual.Cell = cell;
                    if (afterMove && !indicator)
                        animator.Slide(visual, centre, now);
                    else
                        visual.Root.transform.position = centre;
                }

                if (lookChanged)
                {
                    if (wasIndicator && !indicator)
                    {
                        // The indicator became a real block: it flips in as a new tile.
                        tilePool.ApplyLook(visual, block.Color, block.Size, false, colour, false);
                        animator.Appear(visual, now);
                    }
                    else if (afterMove && !indicator && IsMergeTarget(cell))
                    {
                        // The target keeps its look until the mover arrives, then pops to the result.
                        animator.Pop(visual, landed, block.Color, block.Size, colour);
                    }
                    else
                    {
                        tilePool.ApplyLook(visual, block.Color, block.Size, indicator, colour, moved);
                    }
                }
                else if (moved && indicator)
                {
                    tilePool.StartReveal(visual);
                }
            }

            removedEntities.Clear();
            foreach (var kvp in blockVisuals)
            {
                if (!existingEntities.Contains(kvp.Key))
                    removedEntities.Add(kvp.Key);
            }
            foreach (var entity in removedEntities)
            {
                TileVisual visual = blockVisuals[entity];
                blockVisuals.Remove(entity);
                if (afterMove && TryMergeTarget(visual.Cell, out Vector2Int target))
                {
                    // The mover of a merge slides into the target and shrinks away there.
                    animator.MergeInto(visual, CellCentre(target.x, target.y), now);
                }
                else if (afterMove && IsMergeTarget(visual.Cell))
                {
                    // A clear: the target goes too, once the mover arrives, with a shockwave.
                    animator.Disappear(visual, landed);
                    animator.Shockwave(visual.Root.transform.position, ClearShockwaveColour(visual), landed);
                    shockwaveCells.Add(visual.Cell);
                }
                else
                {
                    animator.Disappear(visual, now);
                }
            }
            if (afterMove)
                PlayMergeJuice(now, landed);
            pendingMerges.Clear();

            animator.Update(now);
            UpdateBursts(now);
            ApplyRipples(now);
            UpdateShake(now);
            UpdateGameOver(now, gameOver, firstFrame, afterMove, landed);

            entities.Dispose();
            blocks.Dispose();
        }

        /// <summary>
        /// Records a merge of the move just made (CC-018.4): the mover's cell and the target's. Called by
        /// <c>MergeEffectsSystem</c> after the step; the next <see cref="UpdateVisuals"/> animates it.
        /// </summary>
        public void QueueMerge(int2 from, int2 to, ScoreTier tier, BlockColor colour)
        {
            pendingMerges.Add(new MergeMove
            {
                From = new Vector2Int(from.x, from.y),
                To = new Vector2Int(to.x, to.y),
                Tier = tier,
                Colour = colour,
            });
        }

        // ------------------------------------------------------------------ juice (CC-018.6)

        // Everything a move's merges add to the plain pop. Tiers map to a strength (MergeJuice): the ripple's reach and
        // brightness, the haptic and the particle count scale with it, and from the heavy tier up a merge also gets a
        // shockwave ring, more particles and a short camera shake. With tier feedback off every merge counts as Tier1.
        private void PlayMergeJuice(float now, float landed)
        {
            if (pendingMerges.Count == 0) return;
            ScoreTier strongest = ScoreTier.None;
            float shakeAmplitude = 0f;
            for (int i = 0; i < pendingMerges.Count; i++)
            {
                MergeMove merge = pendingMerges[i];
                ScoreTier tier = boardStyle.tierFeedbackEnabled ? merge.Tier : ScoreTier.Tier1;
                if (tier > strongest) strongest = tier;
                bool heavy = MergeJuice.IsHeavy(tier, boardStyle.juiceHeavyFromTier);
                float strength = MergeJuice.Strength(tier);
                Vector3 centre = CellCentre(merge.To.x, merge.To.y);
                BlockColor blockColour = merge.Colour == BlockColor.None ? BlockColor.All : merge.Colour; // a clear has no result colour

                if (boardStyle.rippleEnabled)
                {
                    ripples.Start(new Vector2(merge.To.x + 0.5f, merge.To.y + 0.5f), landed, MergeJuice.RippleReach(boardStyle, tier),
                        MergeJuice.RippleStrength(boardStyle, tier), boardStyle.rippleSeconds, boardStyle.rippleWidthCells, now);
                }

                if (heavy && !shockwaveCells.Contains(merge.To))
                    animator.Shockwave(centre, ShockwaveColour(blockColour), landed);

                if (boardStyle.shapedParticlesEnabled && shapedParticles != null)
                {
                    pendingBursts.Add(new PendingBurst
                    {
                        Shape = boardStyle.ShapeFor(blockColour),
                        Colour = RenderColour(blockColour),
                        Rainbow = RainbowHue.IsRainbow(blockColour),
                        Centre = new Vector3(centre.x, centre.y, -3f),
                        Count = MergeJuice.ParticleCount(boardStyle, tier),
                        At = landed,
                    });
                }

                if (heavy && boardStyle.shakeEnabled)
                    shakeAmplitude = Mathf.Max(shakeAmplitude, boardStyle.shakeAmplitudeCells * cellSize * strength);
            }

            if (shakeAmplitude > 0f)
                StartShake(landed, shakeAmplitude);
            if (boardStyle.hapticsEnabled && strongest != ScoreTier.None)
                Haptics.Pulse(MergeJuice.HapticMilliseconds(boardStyle, strongest), MergeJuice.HapticAmplitude(boardStyle, strongest));
        }

        // Emits the bursts whose merge has landed.
        private void UpdateBursts(float now)
        {
            for (int i = pendingBursts.Count - 1; i >= 0; i--)
            {
                if (now < pendingBursts[i].At) continue;
                PendingBurst burst = pendingBursts[i];
                pendingBursts.RemoveAt(i);
                shapedParticles?.Burst(burst.Shape, burst.Colour, burst.Centre, burst.Count, burst.Rainbow);
            }
        }

        // Emits every waiting burst now (a new move arrived first) or throws them away (a new game).
        private void FlushBursts(bool emit)
        {
            if (emit && shapedParticles != null)
            {
                for (int i = 0; i < pendingBursts.Count; i++)
                    shapedParticles.Burst(pendingBursts[i].Shape, pendingBursts[i].Colour, pendingBursts[i].Centre, pendingBursts[i].Count, pendingBursts[i].Rainbow);
            }
            pendingBursts.Clear();
        }

        // Hands the ripple arrays to the grid shader when they changed or a ripple has finished.
        private void ApplyRipples(float now)
        {
            if (gridRenderer == null || !ripples.NeedsUpdate(now)) return;
            ripples.Consume(now);
            gridBlock ??= new MaterialPropertyBlock();
            gridRenderer.GetPropertyBlock(gridBlock);
            gridBlock.SetVectorArray(RippleAId, ripples.A);
            gridBlock.SetVectorArray(RippleBId, ripples.B);
            gridRenderer.SetPropertyBlock(gridBlock);
        }

        /// <summary>
        /// A rejected swipe (CC-064): a short camera shake along the swipe's axis, so it reads as "can't go that way".
        /// Horizontal swipes shake on x only, vertical on y only. Does nothing with the style switch off.
        /// </summary>
        public void PlayInvalidMoveFeedback(int2 direction)
        {
            if (boardStyle == null || !boardStyle.invalidMoveShakeEnabled) return;
            StartShake(Time.time, boardStyle.invalidMoveShakeAmplitudeCells * cellSize, boardStyle.invalidMoveShakeSeconds,
                boardStyle.invalidMoveShakeFrequencyHz, new Vector2(direction.x, direction.y));
        }

        private void StartShake(float at, float amplitude) =>
            StartShake(at, amplitude, boardStyle.shakeSeconds, boardStyle.shakeFrequencyHz, Vector2.zero);

        private void StartShake(float at, float amplitude, float seconds, float frequencyHz, Vector2 axis)
        {
            if (mainCamera == null) return;
            if (!cameraShaking)
            {
                cameraRest = mainCamera.transform.position;
                cameraShakeOffset = Vector2.zero;
                cameraShaking = true;
            }
            shake.Start(at, seconds, amplitude, frequencyHz, axis);
        }

        // Moves the camera to rest + the shake's offset; when the shake ends the camera goes back to rest exactly.
        private void UpdateShake(float now)
        {
            if (!cameraShaking) return;
            if (shake.Tick(now))
            {
                cameraShakeOffset = shake.Offset(now);
                mainCamera.transform.position = cameraRest + new Vector3(cameraShakeOffset.x, cameraShakeOffset.y, 0f);
            }
            else
            {
                FinishShake();
            }
        }

        private void FinishShake()
        {
            if (cameraShaking && mainCamera != null)
                mainCamera.transform.position = cameraRest;
            cameraShaking = false;
            cameraShakeOffset = Vector2.zero;
            shake.Cancel();
        }

        // The game-over sequence: from when the ending move has landed, the tiles dim along the diagonals and the grid
        // flickers out; the panel waits for its delay. A game that is already over when it loads shows it all at once.
        private void UpdateGameOver(float now, bool gameOver, bool firstFrame, bool afterMove, float landed)
        {
            if (!gameOver)
            {
                if (gameOverStarted) ResetGameOver();
                return;
            }

            if (!gameOverStarted)
            {
                gameOverStarted = true;
                bool instant = firstFrame || !boardStyle.gameOverSequenceEnabled;
                gameOverStart = afterMove ? landed : now;
                gameOverRunning = !instant;
                gameOverEnd = instant ? now : gameOverStart + GameOverSequence.Duration(boardStyle.gameOverDimSpreadSeconds,
                    boardStyle.gameOverDimSeconds, boardStyle.gameOverFlickerStartSeconds, boardStyle.gameOverFlickerSeconds,
                    boardStyle.gameOverPanelDelaySeconds);
                gameOverPanelAt = instant ? now : gameOverStart + boardStyle.gameOverPanelDelaySeconds;
                if (instant && boardStyle.gameOverSequenceEnabled)
                    ApplyGameOverLook(FinishedAge); // loaded already over: the final dim at once (switched off: no dim at all)
            }

            if (gameOverRunning)
            {
                if (now >= gameOverEnd)
                {
                    ApplyGameOverLook(FinishedAge);
                    gameOverRunning = false;
                }
                else
                {
                    ApplyGameOverLook(now - gameOverStart);
                }
            }
            gameOverPanelReady = now >= gameOverPanelAt;
        }

        private const float FinishedAge = 1000f;
        private float gameOverPanelAt;

        // Dims every tile and the grid to how they look this long into the sequence.
        private void ApplyGameOverLook(float age)
        {
            foreach (var visual in blockVisuals.Values)
            {
                float delay = GameOverSequence.TileDelay(visual.Cell.x, visual.Cell.y, gridWidth, gridHeight, boardStyle.gameOverDimSpreadSeconds);
                tilePool.SetBrightness(visual, GameOverSequence.TileBrightness(age, delay, boardStyle.gameOverDimSeconds, boardStyle.gameOverTileLevel));
            }
            if (gridMaterial != null)
            {
                gridLevel = GameOverSequence.GridBrightness(age, boardStyle.gameOverFlickerStartSeconds,
                    boardStyle.gameOverFlickerSeconds, boardStyle.gameOverGridLevel);
                WriteGridIntensity();
            }
        }

        // Back to full brightness (a restart): tiles and grid.
        private void ResetGameOver()
        {
            gameOverStarted = false;
            gameOverRunning = false;
            gameOverPanelReady = true;
            if (tilePool != null)
            {
                foreach (var visual in blockVisuals.Values)
                    tilePool.SetBrightness(visual, 1f);
            }
            gridLevel = 1f;
            WriteGridIntensity();
        }

        private bool IsMergeTarget(Vector2Int cell)
        {
            for (int i = 0; i < pendingMerges.Count; i++)
                if (pendingMerges[i].To == cell) return true;
            return false;
        }

        private bool TryMergeTarget(Vector2Int moverCell, out Vector2Int target)
        {
            for (int i = 0; i < pendingMerges.Count; i++)
            {
                if (pendingMerges[i].From == moverCell)
                {
                    target = pendingMerges[i].To;
                    return true;
                }
            }
            target = default;
            return false;
        }

        /// <summary>True when no slide, pop, appear, disappear or shockwave is running and the board has been fitted and faded in (CC-018.4, CC-059.1; tests and the probe wait for it).</summary>
        public bool VisualsIdle => (animator == null || animator.IsIdle) && !shake.Active && !gameOverRunning && cameraFitted && boardFade >= 1f;

        /// <summary>
        /// False while the game-over sequence is still running, so <see cref="GameUIManager"/> keeps the game-over panel
        /// hidden until the tiles have dimmed and the grid has flickered out (CC-018.6). True when the game is not over.
        /// </summary>
        public bool GameOverPanelReady => gameOverPanelReady;

        /// <summary>True while the game-over dim and flicker are running.</summary>
        public bool GameOverSequenceRunning => gameOverRunning;

        /// <summary>Shockwave rings spreading or waiting to start (read by tests, CC-018.6).</summary>
        public int AnimatorRingCount => animator?.RingCount ?? 0;

        /// <summary>The grid's ripples (read by tests, CC-018.6).</summary>
        public GridRipples Ripples => ripples;

        /// <summary>The camera shake (read by tests, CC-018.6).</summary>
        public CameraShake Shake => shake;

        /// <summary>Where the camera sits without the shake: its current position while it is not shaking.</summary>
        public Vector3 CameraRestPosition => cameraShaking ? cameraRest : (mainCamera != null ? mainCamera.transform.position : Vector3.zero);

        /// <summary>The merge particles' systems; null if the style has no particle shader (read by tests, CC-018.6).</summary>
        public ShapedParticles ShapedParticles => shapedParticles;

        /// <summary>True once the camera has been fitted to the screen, from the first layout or the fallback (CC-059.1; read by tests).</summary>
        public bool IsCameraFitted => cameraFitted;

        /// <summary>True while the board is held back: its renderers are switched off and only the background shows (CC-059.1; read by tests).</summary>
        public bool BoardHidden => boardHidden;

        /// <summary>How far the board's fade-in has got after the first fit: 0 = not drawn yet, 1 = done (CC-059.1; read by tests).</summary>
        public float BoardFade => boardFade;

        /// <summary>The grid's own brightness (1 = full; the game-over flicker lowers it), without the board's fade-in.</summary>
        public float GridBrightness => gridLevel;

        /// <summary>The grid's brightness as drawn: <see cref="GridBrightness"/> times the fade-in (CC-059.1).</summary>
        public float GridDrawnBrightness => gridMaterial != null ? gridMaterial.GetFloat(GridIntensityId) : 1f;

        /// <summary>Where a block in cell (x, y) is drawn: the cell's centre, in front of the grid (z = -1).</summary>
        public Vector3 CellCentre(int x, int y) => new Vector3(x * (cellSize + cellSpacing), y * (cellSize + cellSpacing), TileZ);

        // Tiles sit just in front of the grid (z = 0), so under perspective they stay on their cells (CC-059.2). The
        // orthographic camera used z = -1, which a perspective camera would show as tiles floating off their cells.
        private float TileZ => -(boardStyle != null ? boardStyle.tileLift : DefaultTileLift) * cellSize;
        private const float DefaultTileLift = 0.15f;

        /// <summary>The front of the board's box for the camera fit (the front of the thickest tile); its back is the grid at z = 0.</summary>
        public float BoardFrontZ => TileZ - (boardStyle != null ? boardStyle.MaxTileThickness : 0.25f) * cellSize;

        /// <summary>The visual drawing each block entity (read by tests).</summary>
        public IReadOnlyDictionary<Entity, TileVisual> TileVisuals => blockVisuals;

        /// <summary>The pool the visuals come from; null until the look is set up (read by tests).</summary>
        public TileVisualPool TilePool => tilePool;

        /// <summary>How many block visuals the renderer holds (read by the development state probe, CC-049).</summary>
        public int BlockVisualCount => blockVisuals.Count;

        // The ring a merge sends out: the colour's own, except Rainbow, which gets the bright near-white ring (CC-075.2).
        private Color ShockwaveColour(BlockColor blockColor) =>
            RainbowHue.IsRainbow(blockColor) ? boardStyle.rainbowRingColor : RenderColour(blockColor);

        // The ring of a clear drawn from its target tile: a clear's effect is Rainbow (its merge colour is None), so the
        // near-white ring, whatever colour the tile was.
        private Color ClearShockwaveColour(TileVisual target)
        {
            for (int i = 0; i < pendingMerges.Count; i++)
            {
                if (pendingMerges[i].To != target.Cell) continue;
                BlockColor effect = pendingMerges[i].Colour == BlockColor.None ? BlockColor.All : pendingMerges[i].Colour;
                return RainbowHue.IsRainbow(effect) ? boardStyle.rainbowRingColor : target.AppliedColour;
            }
            return target.AppliedColour;
        }

        // The colour a block is drawn in: the active profile's, or a plain fallback if there is no profile.
        private static Color RenderColour(BlockColor blockColor)
        {
            if (GameManager.ActiveColorProfile != null)
                return GameManager.ActiveColorProfile.GetColor(blockColor);

            return blockColor switch
            {
                BlockColor.PrimaryA => Color.red,
                BlockColor.PrimaryB => Color.green,
                BlockColor.PrimaryC => Color.blue,
                BlockColor.MixAB => Color.yellow,
                BlockColor.MixBC => Color.cyan,
                BlockColor.MixAC => Color.magenta,
                _ => Color.white
            };
        }

        private void UpdateUI()
        {
            // Check if entities are valid before accessing them
            if (gameStateEntity == Entity.Null || !entityManager.Exists(gameStateEntity) ||
                scoreEntity == Entity.Null || !entityManager.Exists(scoreEntity))
                return;

            var gameState = entityManager.GetComponentData<GameStateComponent>(gameStateEntity);
            var score = entityManager.GetComponentData<ScoreComponent>(scoreEntity);

            // Delegate UI updates to UI manager
            if (PresentationRegistry.ActiveGameUIManager != null)
            {
                PresentationRegistry.ActiveGameUIManager.UpdateGameState(gameState, score);
            }
        }

        private void CleanUp()
        {
            // Entity work needs a live world: InitializeGame may never have run, and the world is already
            // disposed when the scene is torn down (CC-025). An EntityManager from a disposed world must not be touched.
            var world = World.DefaultGameObjectInjectionWorld;
            if (entitiesCreated && world != null && world.IsCreated)
            {
                entityManager = world.EntityManager;

                // Clean up existing entities
                var query = entityManager.CreateEntityQuery(typeof(BlockComponent));
                entityManager.DestroyEntity(query);

                // Clean up cached entities if they exist
                if (gameStateEntity != Entity.Null && entityManager.Exists(gameStateEntity))
                {
                    entityManager.DestroyEntity(gameStateEntity);
                    gameStateEntity = Entity.Null;
                }

                if (scoreEntity != Entity.Null && entityManager.Exists(scoreEntity))
                {
                    entityManager.DestroyEntity(scoreEntity);
                    scoreEntity = Entity.Null;
                }

                query = entityManager.CreateEntityQuery(typeof(GridConfigComponent));
                entityManager.DestroyEntity(query);

                query = entityManager.CreateEntityQuery(typeof(GameModeComponent));
                entityManager.DestroyEntity(query);

                query = entityManager.CreateEntityQuery(typeof(GameRulesComponent));
                entityManager.DestroyEntity(query);
            }
            entitiesCreated = false;

            // Finish every animation (shrinking visuals go back to the pool), then hand the rest back for the next game.
            animator?.FinishAll();
            pendingMerges.Clear();
            FlushBursts(false);
            shapedParticles?.Clear();
            ripples.Clear();
            ApplyRipples(Time.time);
            FinishShake();
            ResetGameOver();
            seenMoveCount = -1;
            if (tilePool != null)
            {
                foreach (var visual in blockVisuals.Values)
                    tilePool.Release(visual);
            }
            blockVisuals.Clear();
        }
        
        public void RestartGame()
        {
            CleanUp();
            InitializeGame();
        }

        private void OnNextLevel()
        {
            // TODO: Implement level progression logic
            RestartGame();
        }

        private void UpdateCamera(float headerHeight, float footerHeight)
        {
            if (PresentationRegistry.ActiveGameUIManager == null) return;
            FitCamera(headerHeight, footerHeight, PresentationRegistry.ActiveGameUIManager.GridMarginInPixels);
        }

        /// <summary>
        /// The perspective fit (CC-059.2, ADR-010) for this board on a screen of the given size: the board box from
        /// the front of the thickest tile to the grid, the style's field of view and tilt clamp. The test driver uses
        /// it to frame its editor screenshots the way the game does.
        /// </summary>
        public CameraFitResult FitFor(float screenWidth, float screenHeight, float headerHeight, float footerHeight, Vector4 gridMarginInPixels)
        {
            float fieldOfView = FieldOfViewSetting;
            float maxTilt = boardStyle != null ? boardStyle.tiltMaxDegrees : DefaultTiltMaxDegrees;
            return CameraFit.Perspective(gridWidth, gridHeight, cellSize, cellSpacing, BoardFrontZ, 0f,
                screenWidth, screenHeight, headerHeight, footerHeight, gridMarginInPixels, fieldOfView, maxTilt);
        }

        // CC-059.4: dev launch settings for the FOV comparison shots (development builds only).
        private float FieldOfViewSetting
        {
            get
            {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                if (Dev.DevLaunchSettings.FieldOfView.HasValue) return Dev.DevLaunchSettings.FieldOfView.Value;
#endif
                return boardStyle != null ? boardStyle.cameraFieldOfView : DefaultFieldOfView;
            }
        }

        private const float DefaultFieldOfView = 35f;
        private const float DefaultTiltMaxDegrees = 10f;
        private const float DefaultTiltSmoothingSeconds = 0.12f;
        private const float DefaultTiltDriftSeconds = 3f;
        private const float BackgroundOverscan = 1.1f;

        private CameraFitResult cameraFit;
        private Vector2 cameraTilt; // degrees; set every frame by UpdateTilt from the phone's tilt (CC-059.3)
        private readonly CameraTilt tiltController = new CameraTilt(DefaultTiltMaxDegrees, DefaultTiltSmoothingSeconds, DefaultTiltDriftSeconds);
        private TiltSensor tiltSensor;

        /// <summary>The camera's current fit (CC-059.2; read by tests and, later, the tilt).</summary>
        public CameraFitResult CurrentFit => cameraFit;

        /// <summary>The camera's tilt in degrees, x about the board's horizontal axis and y about its vertical axis.</summary>
        public Vector2 CameraTilt => cameraTilt;

        /// <summary>The tilt maths (rest angle, drift, smoothing, clamp, override); read by tests and the probe (CC-059.3).</summary>
        public CameraTilt TiltController => tiltController;

        /// <summary>The phone's sensor reader; null before the scene has started (CC-059.3).</summary>
        public TiltSensor TiltSensor => tiltSensor;

        /// <summary>
        /// A tilt that takes priority over the phone (degrees; null = follow the phone). A test and device tool: tests
        /// and the probe's <c>tilt</c> request set it so screenshots and checks are repeatable. It applies even when
        /// <see cref="BoardStyle.tiltEnabled"/> is off, because it is not the player's tilt. Tests put it back to null.
        /// </summary>
        public Vector2? TiltOverride
        {
            get => tiltController.Override;
            set => tiltController.Override = value;
        }

        // The sensor reader lives only as long as the gameplay scene: it turns the phone's sensors on and off with itself.
        private void SetupTilt()
        {
            tiltSensor = GetComponent<TiltSensor>();
            if (tiltSensor == null) tiltSensor = gameObject.AddComponent<TiltSensor>();
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            // CC-059.4: dev launch settings for the FOV comparison shots.
            if (Dev.DevLaunchSettings.Tilt.HasValue) TiltOverride = Dev.DevLaunchSettings.Tilt;
#endif
        }

        // Each frame: the phone's reading becomes the tilt, and the camera sits at the fitted pose for it. The shake
        // adds on top of that rest pose, so the rest follows the tilt while a shake runs (D5).
        private void UpdateTilt()
        {
            if (!cameraFitted || mainCamera == null) return;
            if (boardStyle != null)
            {
                tiltController.MaxDegrees = boardStyle.tiltMaxDegrees;
                tiltController.SmoothingSeconds = boardStyle.tiltSmoothingSeconds;
                tiltController.DriftSeconds = boardStyle.tiltDriftSeconds;
            }
            bool enabled = boardStyle == null || boardStyle.tiltEnabled;
            Vector2? angles = tiltSensor != null ? tiltSensor.Sample() : null;
            cameraTilt = tiltController.Step(angles, enabled, Time.unscaledDeltaTime);
            LogTilt(angles);

            Vector3 rest = cameraFit.PositionAt(cameraTilt);
            mainCamera.transform.rotation = cameraFit.RotationAt(cameraTilt);
            if (cameraShaking)
            {
                cameraRest = rest;
                rest += new Vector3(cameraShakeOffset.x, cameraShakeOffset.y, 0f);
            }
            mainCamera.transform.position = rest;
        }

        // Development builds log the sensor and the tilt every two seconds (tag CC-TILT), so a device check can read them
        // from logcat without the state probe.
        private float nextTiltLog;
        private void LogTilt(Vector2? angles)
        {
            if (!Debug.isDebugBuild || Application.isEditor || Time.unscaledTime < nextTiltLog) return;
            nextTiltLog = Time.unscaledTime + 2f;
            string source = tiltSensor != null ? tiltSensor.Source : TiltSensor.SourceNone;
            Vector3 down = tiltSensor != null ? tiltSensor.Down : Vector3.zero;
            string phone = angles.HasValue ? $"{angles.Value.x:F1},{angles.Value.y:F1}" : "none";
            Debug.Log($"CC-TILT source={source} down={down.x:F2},{down.y:F2},{down.z:F2} phone={phone} tilt={cameraTilt.x:F1},{cameraTilt.y:F1} override={tiltController.Override.HasValue}");
        }

        // Frames the board in the screen area between the header and the footer (CameraFit.Perspective).
        private void FitCamera(float headerHeight, float footerHeight, Vector4 gridMarginInPixels)
        {
            cameraFit = FitFor(Screen.width, Screen.height, headerHeight, footerHeight, gridMarginInPixels);
            cameraFit.ApplyTo(mainCamera, cameraTilt);

            Vector3 rest = mainCamera.transform.position;
            if (cameraShaking)
            {
                // A shake is running: the layout moves where the camera rests, the shake stays on top of it.
                cameraRest = rest;
                rest += new Vector3(cameraShakeOffset.x, cameraShakeOffset.y, 0f);
            }
            mainCamera.transform.position = rest;
            FitBackground();
            MarkFitted();
        }
    }
}