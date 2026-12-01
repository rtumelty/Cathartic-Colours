using Simulation;
using System.Collections.Generic;
using Data;
using ECS.Components;
using Gameplay.Board;
using SaveSystem;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Gameplay
{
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

        private void Awake()
        {
            PresentationRegistry.ActiveGameRenderer = this;
            mainCamera = Camera.main;

            LoadConfigs();
        }

        private void Start()
        {
            SetupUI(); 
            SetupLook();
            InitializeGame();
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

            // Subscribe to UI manager events
            PresentationRegistry.ActiveGameUIManager.OnRestartRequested += RestartGame;
            PresentationRegistry.ActiveGameUIManager.OnNextLevelRequested += OnNextLevel;
            PresentationRegistry.ActiveGameUIManager.OnLayoutRecalculated += UpdateCamera;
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
            entityManager.AddComponentData(rulesEntity, GameRulesComponent.From(config));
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
                // Spawn initial block for new game
                SpawnInitialBlock();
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
            float height = mainCamera.orthographicSize * 2f;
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
        }

        private void SpawnInitialBlock()
        {
            var entity = entityManager.CreateEntity();
            entityManager.AddComponentData(entity, new BlockComponent
            {
                Color = BlockColor.White,
                Size = BlockSize.Small,
                GridPosition = new int2(gridWidth / 2, gridHeight / 2),
                IsNextColorIndicator = true
            });
        }

        private void Update()
        {
            UpdateVisuals();
            UpdateUI();
        }

        private void UpdateVisuals()
        {
            if (tilePool == null) return;
            tilePool.SetTime(Time.time);

            var query = entityManager.CreateEntityQuery(typeof(BlockComponent));
            var entities = query.ToEntityArray(Allocator.Temp);
            var blocks = query.ToComponentDataArray<BlockComponent>(Allocator.Temp);

            existingEntities.Clear();

            for (int i = 0; i < entities.Length; i++)
            {
                Entity entity = entities[i];
                BlockComponent block = blocks[i];
                existingEntities.Add(entity);

                if (!blockVisuals.TryGetValue(entity, out TileVisual visual))
                {
                    visual = tilePool.Acquire();
                    blockVisuals[entity] = visual;
                }

                tilePool.Apply(visual, block.Color, block.Size, block.IsNextColorIndicator,
                    RenderColour(block.Color), CellCentre(block.GridPosition.x, block.GridPosition.y));
            }

            removedEntities.Clear();
            foreach (var kvp in blockVisuals)
            {
                if (!existingEntities.Contains(kvp.Key))
                    removedEntities.Add(kvp.Key);
            }
            foreach (var entity in removedEntities)
            {
                tilePool.Release(blockVisuals[entity]);
                blockVisuals.Remove(entity);
            }

            entities.Dispose();
            blocks.Dispose();
        }

        /// <summary>Where a block in cell (x, y) is drawn: the cell's centre, in front of the grid (z = -1).</summary>
        public Vector3 CellCentre(int x, int y) => new Vector3(x * (cellSize + cellSpacing), y * (cellSize + cellSpacing), -1);

        /// <summary>The visual drawing each block entity (read by tests).</summary>
        public IReadOnlyDictionary<Entity, TileVisual> TileVisuals => blockVisuals;

        /// <summary>The pool the visuals come from; null until the look is set up (read by tests).</summary>
        public TileVisualPool TilePool => tilePool;

        /// <summary>How many block visuals the renderer holds (read by the development state probe, CC-049).</summary>
        public int BlockVisualCount => blockVisuals.Count;

        // The colour a block is drawn in: the active profile's, or a plain fallback if there is no profile.
        private static Color RenderColour(BlockColor blockColor)
        {
            if (GameManager.ActiveColorProfile != null)
                return GameManager.ActiveColorProfile.GetColor(blockColor);

            return blockColor switch
            {
                BlockColor.Red => Color.red,
                BlockColor.Green => Color.green,
                BlockColor.Blue => Color.blue,
                BlockColor.Yellow => Color.yellow,
                BlockColor.Cyan => Color.cyan,
                BlockColor.Magenta => Color.magenta,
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

            // Hand the visuals back to the pool for the next game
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
            
            var gridMarginInPixels = PresentationRegistry.ActiveGameUIManager.GridMarginInPixels;
            
            float actualGridWidth = (gridWidth - 1) * (cellSize + cellSpacing) + cellSize;
            float actualGridHeight = (gridHeight - 1) * (cellSize + cellSpacing) + cellSize;
            
            float effectiveScreenWidth = Screen.width - gridMarginInPixels.x - gridMarginInPixels.z;
            float effectiveScreenHeight = Screen.height - headerHeight - footerHeight 
                                          - gridMarginInPixels.y - gridMarginInPixels.w;
            
            float effectiveAspectRatio = effectiveScreenWidth / effectiveScreenHeight;
            float gridAspectRatio = actualGridWidth / actualGridHeight;
            bool verticallyConstrained = gridAspectRatio < effectiveAspectRatio;
            
            if (verticallyConstrained)
            {
                mainCamera.orthographicSize = (actualGridHeight * Screen.height) / (2 * effectiveScreenHeight);
            }
            else
            {
                mainCamera.orthographicSize = (actualGridWidth * Screen.height) / (2 * effectiveScreenWidth);
            }

            float worldUnitsPerPixel = (mainCamera.orthographicSize * 2) / Screen.height;
    
            float spaceBelow = footerHeight + gridMarginInPixels.w;
            float spaceAbove = headerHeight + gridMarginInPixels.y;
            float verticalShiftInPixels = (spaceBelow - spaceAbove) / 2f;
            float verticalShiftInWorldUnits = verticalShiftInPixels * worldUnitsPerPixel;
            
            Vector3 gridCenter = new Vector3(
                (gridWidth - 1) * (cellSize + cellSpacing) / 2f,
                (gridHeight - 1) * (cellSize + cellSpacing) / 2f,
                -10
            );
            
            mainCamera.transform.position = gridCenter + new Vector3(0, -verticalShiftInWorldUnits, 0);
            FitBackground();
        }
    }
}