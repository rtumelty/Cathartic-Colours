#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Data;
using Gameplay.Board;
using Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Scripting.LifecycleManagement;

namespace Gameplay.Dev
{
    /// <summary>
    /// CC-018.1 look-dev spike (development builds and the editor only). Builds a fixed board showing every
    /// colour, size and the indicator with the neon tile, grid, halo and background shaders, lit by one
    /// directional light, with a URP Bloom volume. On start it runs a benchmark (Bloom and the depth/opaque
    /// texture copies on and off) and logs frame times to logcat with the tag "LOOKDEV", then shows each look for
    /// a few seconds (logged as "LOOKDEV show <name>") so a script can take screenshots over adb.
    /// After that: tap the middle of the screen to cycle the looks (its left third switches between the tidy
    /// and a busy board), the top fifth to toggle Bloom, the bottom fifth to toggle the texture copies.
    /// Everything is created in code so the scene file only holds this component (see ADR-008).
    /// </summary>
    [NoAutoStaticsCleanup]
    public class LookDevBoard : MonoBehaviour
    {
        public const string LogTag = "LOOKDEV";

        [SerializeField] private Shader tileShader;
        [SerializeField] private Shader gridShader;
        [SerializeField] private Shader haloShader;
        [SerializeField] private Shader backgroundShader;
        [SerializeField] private Shader indicatorShader;
        [SerializeField] private ColorProfile colorProfile;
        [SerializeField] private bool runBenchmarkOnStart = true;
        [SerializeField] private float warmUpSeconds = 3f;
        [SerializeField] private float measureSeconds = 8f;

        const float ShowSeconds = 5f;
        const float IndicatorShowSeconds = 16f;
        const float ContextRecordSeconds = 16f;
        const float IndicatorPulseHz = 0.9f;
        const float BlockPulseHz = 0.2f, BlockPulseDepth = 0.12f;
        const int Columns = 5, Rows = 5;
        const float CellSize = 1f, CellSpacing = 0.1f, Pitch = CellSize + CellSpacing;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int BodyTintId = Shader.PropertyToID("_BodyTint");
        static readonly int FaceGlowId = Shader.PropertyToID("_FaceGlow");
        static readonly int EdgeGlowId = Shader.PropertyToID("_EdgeGlow");
        static readonly int SpecularId = Shader.PropertyToID("_Specular");
        static readonly int BrightnessId = Shader.PropertyToID("_Brightness");
        static readonly int StrengthId = Shader.PropertyToID("_Strength");
        static readonly int LineColorId = Shader.PropertyToID("_LineColor");
        static readonly int GlowStrengthId = Shader.PropertyToID("_GlowStrength");
        static readonly int CellFillId = Shader.PropertyToID("_CellFill");
        static readonly int CellsId = Shader.PropertyToID("_Cells");
        static readonly int OriginId = Shader.PropertyToID("_Origin");
        static readonly int PitchId = Shader.PropertyToID("_Pitch");
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        static readonly int StyleId = Shader.PropertyToID("_Style");
        static readonly int AnimTimeId = Shader.PropertyToID("_AnimTime");
        static readonly int AppearId = Shader.PropertyToID("_Appear");

        static readonly int VertsId = Shader.PropertyToID("_Verts");
        static readonly int VertCountId = Shader.PropertyToID("_VertCount");
        static readonly int CoreSizeId = Shader.PropertyToID("_CoreSize");
        static readonly int CoreStyleId = Shader.PropertyToID("_CoreStyle");
        static readonly int QuadScaleId = Shader.PropertyToID("_QuadScale");
        const int PingStyle = 2;
        /// <summary>The ping's quad covers this many cells, so its rings can spread over the neighbours.</summary>
        const float PingQuadCells = 1.6f;

        /// <summary>
        /// Candidate indicator approaches (NeonIndicator shader styles). Each shows the incoming tile's shape and
        /// colour (Ronan, 2026-12-01), so the showcase draws every approach for every colour: one row per approach.
        /// </summary>
        static readonly string[] IndicatorNames = { "Brackets + ghost", "Marching dashes", "Ping", "Hazard stripes", "Hologram" };
        /// <summary>Showcase rows: the ping for each incoming size (Ronan, 2026-12-01: the indicator must work for any size).</summary>
        static readonly BlockSize[] ShowcaseSizes = { BlockSize.Small, BlockSize.Medium, BlockSize.Large };
        const float IndicatorRevealSeconds = 0.35f, IndicatorReplaySeconds = 3f;
        /// <summary>Where the showcase grid sits, well clear of the main board.</summary>
        static readonly Vector3 ShowcaseOrigin = new Vector3(30f, 0f, 0f);

        /// <summary>The shape proposed for each colour (feature page D4).</summary>
        static readonly Dictionary<BlockColor, TileShape> Shapes = new Dictionary<BlockColor, TileShape>
        {
            { BlockColor.PrimaryA, TileShape.Circle },
            { BlockColor.PrimaryB, TileShape.Triangle },
            { BlockColor.PrimaryC, TileShape.Square },
            { BlockColor.MixAB, TileShape.Star },
            { BlockColor.MixAC, TileShape.Plus },
            { BlockColor.MixBC, TileShape.Diamond },
            { BlockColor.All, TileShape.Hexagon },
        };

        static readonly BlockColor[] Colours =
        {
            BlockColor.PrimaryA, BlockColor.PrimaryB, BlockColor.PrimaryC, BlockColor.MixAB, BlockColor.MixAC, BlockColor.MixBC, BlockColor.All,
        };

        /// <summary>Width, depth and glow of each size, relative to the unit tile mesh.</summary>
        static readonly (BlockSize size, float scale, float depth, float glow)[] Sizes =
        {
            (BlockSize.Large, 0.88f, 1.35f, 1.3f),
            (BlockSize.Medium, 0.70f, 1.0f, 1.0f),
            (BlockSize.Small, 0.52f, 0.7f, 0.8f),
        };

        /// <summary>How a tile of one size is drawn (Ronan, 2026-12-01: try showing size by style, not only by scale).</summary>
        struct SizeStyle
        {
            public float BodyTint, FaceGlow, EdgeGlow, HaloStrength;
            public bool Frame;                // a hollow outline mesh instead of a solid tile

            public SizeStyle(float bodyTint, float faceGlow, float edgeGlow, float haloStrength, bool frame = false)
            {
                BodyTint = bodyTint;
                FaceGlow = faceGlow;
                EdgeGlow = edgeGlow;
                HaloStrength = haloStrength;
                Frame = frame;
            }
        }

        struct Look
        {
            public string Name;
            public SizeStyle Large, Medium, Small;
            public float Specular;
            public Color GridLine;            // HDR
            public float GridGlow;
            public Color CellFill;
            public float BloomIntensity, BloomThreshold, BloomScatter;
            public bool NeonPalette;          // lifts the darker primaries so they glow like the others

            public SizeStyle For(BlockSize size) => size switch
            {
                BlockSize.Large => Large,
                BlockSize.Medium => Medium,
                _ => Small,
            };
        }

        // Look A's lit tile with a glowing edge, which Ronan chose (2026-12-01).
        static readonly SizeStyle Lit = new SizeStyle(0.6f, 0.3f, 2.2f, 0.12f);
        // Look A's grid and Bloom, with look C's colours, which Ronan found more readable.
        static Look Base(string name, SizeStyle large, SizeStyle medium, SizeStyle small) => new Look
        {
            Name = name, Large = large, Medium = medium, Small = small, Specular = 0.9f,
            GridLine = new Color(0.25f, 0.55f, 1.6f), GridGlow = 0.25f, CellFill = new Color(0.012f, 0.016f, 0.035f),
            BloomIntensity = 0.8f, BloomThreshold = 1.0f, BloomScatter = 0.65f, NeonPalette = true,
        };

        static readonly Look[] Looks =
        {
            Base("A  Look A, neon palette (size by scale only)", Lit, Lit, Lit),
            Base("D  Small solid, Medium dark glass outline, Large lit",
                Lit,
                new SizeStyle(0.1f, 0.12f, 4.5f, 0.1f),
                new SizeStyle(0.15f, 1.2f, 1.5f, 0.2f)),
            Base("E  Small solid, Medium hollow outline, Large lit",
                Lit,
                new SizeStyle(0.1f, 0.6f, 3.5f, 0.06f, frame: true),
                new SizeStyle(0.15f, 1.2f, 1.5f, 0.2f)),
        };

        /// <summary>A wider bevel than the default, so the slab's thickness reads through the camera looking straight on.</summary>
        static TileMeshBuilder.Settings TileSettings
        {
            get
            {
                var settings = TileMeshBuilder.Settings.Default;
                settings.Bevel = 0.075f;
                return settings;
            }
        }

        struct Tile
        {
            public MeshRenderer Renderer;
            public MeshRenderer Halo;
            public MeshFilter Filter;
            public int Cell;
            public float Scale, Depth;
            public BlockColor Colour;
            public BlockSize Size;
            public float Glow;
            public bool Indicator;
        }

        readonly List<Tile> tiles = new List<Tile>();
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<Material> materials = new List<Material>();
        MaterialPropertyBlock block;
        Material tileMaterial, gridMaterial, haloMaterial, backgroundMaterial;
        Camera cam;
        UniversalAdditionalCameraData cameraData;
        VolumeProfile profile;
        Bloom bloom;
        int lookIndex;
        bool busyLayout;
        bool showingIndicators;
        // In context: one indicator on the busy board, moving to a new empty cell with a new colour on each
        // reveal, as after a move. -1 when off; otherwise the NeonIndicator style.
        int contextStyle = -1;
        int contextStep;
        MeshRenderer contextQuad;
        static readonly int[] ContextStyles = { PingStyle }; // Ronan's choice so far: the size-aware ping
        float revealStart;
        Material indicatorMaterial, showcaseGridMaterial;
        readonly List<MeshRenderer> showcaseObjects = new List<MeshRenderer>();
        bool bloomOn = true, texturesOn = false; // copies off, as decided in ADR-008
        bool benchmarkRunning;
        bool hideOverlay;
        string status = "";
        readonly FrameTiming[] timings = new FrameTiming[1];
        float smoothedFps, smoothedGpu;

        void Start()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            block = new MaterialPropertyBlock();

            BuildCameraLightAndVolume();
            BuildBackground();
            BuildGrid();
            BuildTiles();
            BuildIndicators();
            lookIndex = 1; // look D, which Ronan chose (2026-12-01)
            ApplyLook();
            ApplyRenderToggles();

            if (runBenchmarkOnStart)
                StartCoroutine(Benchmark());
            else
                StartCoroutine(ContextReel());
        }

        /// <summary>Shows each favourite indicator in context, logged so a script can screen-record each one.</summary>
        IEnumerator ContextReel()
        {
            foreach (int style in ContextStyles)
            {
                ShowContext(style);
                Debug.Log($"{LogTag} record context_ping_sizes");
                yield return new WaitForSecondsRealtime(ContextRecordSeconds);
            }
            Debug.Log($"{LogTag} done");
        }

        void OnDestroy()
        {
            foreach (var mesh in meshes) Destroy(mesh);
            foreach (var material in materials) Destroy(material);
            if (profile != null) Destroy(profile);
        }

        Material NewMaterial(Shader shader)
        {
            var material = new Material(shader);
            materials.Add(material);
            return material;
        }

        void BuildCameraLightAndVolume()
        {
            var cameraObject = new GameObject("LookDev Camera");
            cam = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
            // Perspective, like the game camera (CC-059.2, ADR-010).
            cam.orthographic = false;
            cam.fieldOfView = FieldOfView;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.allowHDR = true;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            FrameBoard();
            cameraData = cam.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;

            var lightObject = new GameObject("LookDev Key Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.3f;
            light.color = new Color(1f, 0.97f, 0.93f);
            light.shadows = LightShadows.None;
            // From the upper left, in front of the board, so bevels facing up and left catch the light.
            lightObject.transform.rotation = Quaternion.Euler(48f, 38f, 0f);

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            bloom = profile.Add<Bloom>(true);
            var volumeObject = new GameObject("LookDev Bloom Volume");
            var volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        void FrameBoard()
        {
            Frame(new Vector3((Columns - 1) * Pitch / 2f, (Rows - 1) * Pitch / 2f, 0f), Columns * Pitch + 0.4f, Rows * Pitch + 0.4f);
        }

        // The game camera's field of view, chosen by Ronan in CC-059.4.
        const float FieldOfView = 35f;

        // Puts the camera straight on in front of centre, far enough back that a width x height area at z = 0 fills the view.
        void Frame(Vector3 centre, float width, float height)
        {
            float tanY = Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2f);
            float distance = Mathf.Max(height / 2f / tanY, width / 2f / (tanY * cam.aspect));
            cam.transform.position = centre - new Vector3(0f, 0f, distance);
            cam.farClipPlane = Mathf.Max(cam.farClipPlane, distance * 2f + 10f);
            if (background != null) background.localPosition = new Vector3(0f, 0f, cam.farClipPlane * 0.9f);
            FitBackground();
        }

        Transform background;

        void FitBackground()
        {
            if (background == null) return;
            float height = 2f * background.localPosition.z * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2f);
            background.localScale = new Vector3(height * cam.aspect, height, 1f);
        }

        void BuildBackground()
        {
            backgroundMaterial = NewMaterial(backgroundShader);
            var quad = CreateQuad("Background", backgroundMaterial, 1f);
            quad.transform.SetParent(cam.transform, false);
            quad.transform.localPosition = new Vector3(0f, 0f, cam.farClipPlane * 0.9f);
            background = quad.transform;
            FitBackground();
        }

        void BuildGrid()
        {
            gridMaterial = NewMaterial(gridShader);
            float margin = 1.5f; // wide enough that the glow has faded to nothing at the quad's edge
            var origin = new Vector2(-Pitch / 2f, -Pitch / 2f);
            var size = new Vector2(Columns * Pitch, Rows * Pitch);
            var quad = CreateQuad("Grid", gridMaterial, 1f);
            quad.transform.position = new Vector3(origin.x + size.x / 2f, origin.y + size.y / 2f, 0f);
            quad.transform.localScale = new Vector3(size.x + margin * 2f, size.y + margin * 2f, 1f);
            gridMaterial.SetVector(CellsId, new Vector4(Columns, Rows, 0f, 0f));
            gridMaterial.SetVector(OriginId, new Vector4(origin.x, origin.y, 0f, 0f));
            gridMaterial.SetFloat(PitchId, Pitch);
        }

        readonly Dictionary<TileShape, Mesh> solidMeshes = new Dictionary<TileShape, Mesh>();
        readonly Dictionary<TileShape, Mesh> outlineMeshes = new Dictionary<TileShape, Mesh>();

        void BuildTiles()
        {
            tileMaterial = NewMaterial(tileShader);
            haloMaterial = NewMaterial(haloShader);
            // Hollow outlines need a narrow bevel: the frame's front face is its width less a bevel on each side.
            var outlineSettings = TileSettings;
            outlineSettings.Bevel = 0.03f;
            outlineSettings.FrameWidth = 0.09f;
            foreach (var pair in Shapes)
            {
                var solid = TileMeshBuilder.Build(pair.Value, TileSettings);
                var outline = TileMeshBuilder.Build(pair.Value, outlineSettings);
                meshes.Add(solid);
                meshes.Add(outline);
                solidMeshes[pair.Value] = solid;
                outlineMeshes[pair.Value] = outline;
            }
            var frameSettings = TileSettings;
            frameSettings.FrameWidth = 0.1f;
            frameSettings.Depth = 0.12f;
            var frameMesh = TileMeshBuilder.Build(TileShape.Square, frameSettings, "Tile_Indicator");
            meshes.Add(frameMesh);

            // Reading order from the top left: every colour Large, then Medium, then Small, then the indicator.
            int cell = 0;
            foreach (var (size, scale, depth, glow) in Sizes)
            {
                foreach (var colour in Colours)
                {
                    AddTile(cell++, solidMeshes[Shapes[colour]], colour, size, scale, depth, glow, false, $"{colour} {size}");
                }
            }
            AddTile(cell, frameMesh, BlockColor.All, BlockSize.Small, 0.62f, 1f, 1f, true, "Indicator");
        }

        void AddTile(int cell, Mesh mesh, BlockColor colour, BlockSize size, float scale, float depth, float glow, bool indicator, string label)
        {
            int x = cell % Columns, y = Rows - 1 - cell / Columns;
            var position = new Vector3(x * Pitch, y * Pitch, -0.01f);

            var tileObject = new GameObject(label);
            tileObject.transform.position = position;
            tileObject.transform.localScale = new Vector3(scale, scale, scale * depth);
            var filter = tileObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = tileObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = tileMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var halo = CreateQuad(label + " Halo", haloMaterial, 1f);
            halo.transform.position = new Vector3(position.x, position.y, -0.005f);
            halo.transform.localScale = Vector3.one * scale * 1.9f;

            tiles.Add(new Tile { Renderer = renderer, Filter = filter, Cell = cell, Scale = scale, Depth = depth, Halo = halo.GetComponent<MeshRenderer>(), Colour = colour, Size = size, Glow = glow, Indicator = indicator });
        }

        /// <summary>
        /// Tidy layout: every colour and size in order. Busy layout: the same tiles with colours and sizes drawn at
        /// random (fixed seed) and shuffled across the board, like a crowded game, to judge readability.
        /// </summary>
        void BuildIndicators()
        {
            indicatorMaterial = NewMaterial(indicatorShader);
            int columns = Colours.Length, rows = ShowcaseSizes.Length;

            var showcaseGrid = NewMaterial(gridShader);
            var grid = CreateQuad("Showcase Grid", showcaseGrid, 1f);
            var origin = new Vector2(ShowcaseOrigin.x - Pitch / 2f, ShowcaseOrigin.y - Pitch / 2f);
            var size = new Vector2(columns * Pitch, rows * Pitch);
            grid.transform.position = new Vector3(origin.x + size.x / 2f, origin.y + size.y / 2f, 0f);
            grid.transform.localScale = new Vector3(size.x + 3f, size.y + 3f, 1f);
            showcaseGrid.SetVector(CellsId, new Vector4(columns, rows, 0f, 0f));
            showcaseGrid.SetVector(OriginId, new Vector4(origin.x, origin.y, 0f, 0f));
            showcaseGrid.SetFloat(PitchId, Pitch);
            showcaseGridMaterial = showcaseGrid;
            showcaseObjects.Add(grid.GetComponent<MeshRenderer>());

            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    BlockColor colour = Colours[column];
                    var quad = CreateQuad($"Ping {ShowcaseSizes[row]} {colour}", indicatorMaterial, PingQuadCells);
                    quad.transform.position = ShowcaseOrigin + new Vector3(column * Pitch, (rows - 1 - row) * Pitch, -0.01f);
                    var renderer = quad.GetComponent<MeshRenderer>();
                    renderer.SetPropertyBlock(PingProperties(colour, ShowcaseSizes[row], PingQuadCells));
                    showcaseObjects.Add(renderer);
                }
            }
            foreach (var renderer in showcaseObjects)
                renderer.enabled = false;
        }

        /// <summary>The size-aware ping for an incoming tile of this colour and size, on a quad of quadCells cells.</summary>
        MaterialPropertyBlock PingProperties(BlockColor colour, BlockSize size, float quadCells)
        {
            Vector2[] outline = TileOutlines.For(Shapes[colour]);
            var verts = new Vector4[48];
            for (int i = 0; i < outline.Length && i < verts.Length; i++)
                verts[i] = outline[i];
            float scale = 0.52f;
            foreach (var entry in Sizes)
                if (entry.size == size) scale = entry.scale;
            var properties = new MaterialPropertyBlock();
            properties.SetFloat(StyleId, PingStyle);
            properties.SetVectorArray(VertsId, verts);
            properties.SetFloat(VertCountId, Mathf.Min(outline.Length, verts.Length));
            properties.SetColor(BaseColorId, ColourFor(colour, true));
            properties.SetFloat(CoreSizeId, scale);
            properties.SetFloat(CoreStyleId, size == BlockSize.Small ? 0f : size == BlockSize.Medium ? 1f : 2f);
            properties.SetFloat(QuadScaleId, quadCells);
            return properties;
        }

        /// <summary>Layouts the left third of the screen cycles through: tidy, busy, the indicator showcase.</summary>
        /// <summary>Layouts the left third of the screen cycles through: tidy, busy, showcase, then each indicator in context.</summary>
        void NextLayout()
        {
            if (contextStyle == ContextStyles[ContextStyles.Length - 1]) ApplyLayout(false);
            else if (contextStyle >= 0) ShowContext(ContextStyles[System.Array.IndexOf(ContextStyles, contextStyle) + 1]);
            else if (showingIndicators) ShowContext(ContextStyles[0]);
            else if (busyLayout) ShowIndicators();
            else ApplyLayout(true);
        }

        /// <summary>The busy board with one indicator of the given style, revealed in a new place every few seconds.</summary>
        void ShowContext(int style)
        {
            ApplyLayout(true);
            contextStyle = style;
            contextStep = 0;
            if (contextQuad == null)
                contextQuad = CreateQuad("Context indicator", indicatorMaterial, 1f).GetComponent<MeshRenderer>();
            foreach (var tile in tiles)
            {
                if (!tile.Indicator) continue;
                tile.Renderer.enabled = false;
                tile.Halo.enabled = false;
            }
            contextQuad.enabled = true;
            NextContextReveal();
        }

        void NextContextReveal()
        {
            var occupied = new HashSet<int>();
            foreach (var tile in tiles)
                if (!tile.Indicator) occupied.Add(tile.Cell);
            var free = new List<int>();
            for (int cell = 0; cell < Columns * Rows; cell++)
                if (!occupied.Contains(cell)) free.Add(cell);

            int target = free[contextStep % free.Count];
            BlockColor colour = Colours[(contextStep * 3 + 1) % Colours.Length];
            contextStep++;

            BlockSize size = ShowcaseSizes[(contextStep - 1) % ShowcaseSizes.Length];
            int x = target % Columns, y = Rows - 1 - target / Columns;
            contextQuad.transform.position = new Vector3(x * Pitch, y * Pitch, -0.01f);
            contextQuad.transform.localScale = Vector3.one * PingQuadCells;
            contextQuad.SetPropertyBlock(PingProperties(colour, size, PingQuadCells));
            revealStart = Time.time;
        }

        void ShowIndicators()
        {
            showingIndicators = true;
            foreach (var renderer in showcaseObjects)
                renderer.enabled = true;
            gridMaterial.SetFloat(IntensityId, 0f);
            // Frame the showcase grid, with room for the row and column labels.
            int columns = Colours.Length, rows = ShowcaseSizes.Length;
            // One extra column on the left for the row numbers.
            Frame(ShowcaseOrigin + new Vector3((columns - 2) * Pitch / 2f, (rows - 1) * Pitch / 2f - Pitch, 0f),
                (columns + 1) * Pitch + 0.4f, rows * Pitch + 6f);
            revealStart = Time.time;
        }

        void HideIndicators()
        {
            showingIndicators = false;
            contextStyle = -1;
            if (contextQuad != null)
                contextQuad.enabled = false;
            foreach (var tile in tiles)
            {
                tile.Renderer.enabled = true;
                tile.Halo.enabled = true;
            }
            foreach (var renderer in showcaseObjects)
                renderer.enabled = false;
            if (gridMaterial != null)
                gridMaterial.SetFloat(IntensityId, 1f);
            FrameBoard();
        }

        void ApplyLayout(bool busy)
        {
            HideIndicators();
            var random = new System.Random(18);
            var cells = new List<int>();
            for (int i = 0; i < Columns * Rows; i++) cells.Add(i);
            if (busy)
            {
                for (int i = cells.Count - 1; i > 0; i--)
                {
                    int j = random.Next(i + 1);
                    (cells[i], cells[j]) = (cells[j], cells[i]);
                }
            }

            for (int i = 0; i < tiles.Count; i++)
            {
                Tile tile = tiles[i];
                if (!tile.Indicator)
                {
                    int sizeIndex = busy ? random.Next(Sizes.Length) : i / Colours.Length;
                    tile.Colour = busy ? Colours[random.Next(Colours.Length)] : Colours[i % Colours.Length];
                    (tile.Size, tile.Scale, tile.Depth, tile.Glow) = Sizes[sizeIndex];
                }
                tile.Cell = busy ? cells[i] : i;
                tiles[i] = tile;

                int x = tile.Cell % Columns, y = Rows - 1 - tile.Cell / Columns;
                var position = new Vector3(x * Pitch, y * Pitch, -0.01f);
                tile.Renderer.transform.position = position;
                tile.Renderer.transform.localScale = new Vector3(tile.Scale, tile.Scale, tile.Scale * tile.Depth);
                tile.Halo.transform.position = new Vector3(position.x, position.y, -0.005f);
                tile.Halo.transform.localScale = Vector3.one * tile.Scale * 1.9f;
            }
            busyLayout = busy;
            ApplyLook();
        }

        GameObject CreateQuad(string name, Material material, float size)
        {
            var mesh = new Mesh { name = name + " Quad" };
            float h = size / 2f;
            mesh.SetVertices(new[] { new Vector3(-h, -h, 0f), new Vector3(h, -h, 0f), new Vector3(h, h, 0f), new Vector3(-h, h, 0f) });
            mesh.SetUVs(0, new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.RecalculateBounds();
            meshes.Add(mesh);

            var quad = new GameObject(name);
            quad.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = quad.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return quad;
        }

        Color ColourFor(BlockColor colour, bool neonPalette)
        {
            Color c = colorProfile != null ? colorProfile.GetColor(colour) : Color.white;
            if (!neonPalette)
                return c;
            // Pure blue (and to a lesser degree red and purple) looks far darker than orange or green; mixing in
            // a little white evens out how bright each colour glows.
            return colour switch
            {
                BlockColor.PrimaryC => new Color(0.15f, 0.35f, 1f),
                BlockColor.PrimaryA => new Color(1f, 0.15f, 0.2f),
                BlockColor.MixAC => new Color(1f, 0.2f, 0.95f),
                BlockColor.PrimaryB => new Color(0.2f, 1f, 0.35f),
                _ => c,
            };
        }

        void ApplyLook()
        {
            Look look = Looks[lookIndex];
            foreach (var tile in tiles)
            {
                Color colour = ColourFor(tile.Colour, look.NeonPalette);
                SizeStyle style = look.For(tile.Size);
                if (!tile.Indicator)
                    tile.Filter.sharedMesh = (style.Frame ? outlineMeshes : solidMeshes)[Shapes[tile.Colour]];

                block.Clear();
                block.SetColor(BaseColorId, colour);
                block.SetFloat(BodyTintId, tile.Indicator ? 0.1f : style.BodyTint);
                block.SetFloat(FaceGlowId, tile.Indicator ? Lit.FaceGlow : style.FaceGlow * tile.Glow);
                block.SetFloat(EdgeGlowId, tile.Indicator ? Lit.EdgeGlow : style.EdgeGlow * tile.Glow);
                block.SetFloat(SpecularId, look.Specular);
                block.SetFloat(BrightnessId, 1f);
                tile.Renderer.SetPropertyBlock(block);

                block.Clear();
                block.SetColor(BaseColorId, colour);
                block.SetFloat(StrengthId, tile.Indicator ? 0f : style.HaloStrength * tile.Glow);
                tile.Halo.SetPropertyBlock(block);
            }

            gridMaterial.SetColor(LineColorId, look.GridLine);
            gridMaterial.SetFloat(GlowStrengthId, look.GridGlow);
            gridMaterial.SetColor(CellFillId, look.CellFill);

            bloom.intensity.Override(look.BloomIntensity);
            bloom.threshold.Override(look.BloomThreshold);
            bloom.scatter.Override(look.BloomScatter);
        }

        void ApplyRenderToggles()
        {
            bloom.active = bloomOn;
            cameraData.renderPostProcessing = bloomOn;
            cameraData.requiresDepthOption = texturesOn ? CameraOverrideOption.On : CameraOverrideOption.Off;
            cameraData.requiresColorOption = texturesOn ? CameraOverrideOption.On : CameraOverrideOption.Off;
        }

        void Update()
        {
            // The indicator pulses at 0.9 Hz; every block breathes slowly, together (Ronan, 2026-12-01).
            float indicatorPulse = 0.75f + 0.35f * Mathf.Sin(Time.time * Mathf.PI * 2f * IndicatorPulseHz);
            float blockPulse = 1f + BlockPulseDepth * Mathf.Sin(Time.time * Mathf.PI * 2f * BlockPulseHz);
            foreach (var tile in tiles)
            {
                tile.Renderer.GetPropertyBlock(block);
                block.SetFloat(BrightnessId, tile.Indicator ? indicatorPulse : blockPulse);
                tile.Renderer.SetPropertyBlock(block);
            }

            if (showingIndicators || contextStyle >= 0)
            {
                // Each candidate replays its reveal every few seconds, as if a move had just placed it.
                if (Time.time - revealStart > IndicatorReplaySeconds)
                {
                    if (contextStyle >= 0) NextContextReveal();
                    else revealStart = Time.time;
                }
                indicatorMaterial.SetFloat(AnimTimeId, Time.time);
                indicatorMaterial.SetFloat(AppearId, Mathf.Clamp01((Time.time - revealStart) / IndicatorRevealSeconds));
            }

            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timings) > 0 && timings[0].gpuFrameTime > 0)
                smoothedGpu = Mathf.Lerp(smoothedGpu, (float)timings[0].gpuFrameTime, 0.05f);
            if (Time.unscaledDeltaTime > 0f)
                smoothedFps = Mathf.Lerp(smoothedFps, 1f / Time.unscaledDeltaTime, 0.05f);

            if (!benchmarkRunning)
                HandleTaps();
        }

        void HandleTaps()
        {
            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame)
                return;
            float y = pointer.position.ReadValue().y / Screen.height;
            if (y > 0.8f) bloomOn = !bloomOn;
            else if (y < 0.2f) texturesOn = !texturesOn;
            else if (pointer.position.ReadValue().x < Screen.width / 3f) NextLayout();
            else { lookIndex = (lookIndex + 1) % Looks.Length; ApplyLook(); }
            ApplyRenderToggles();
            Debug.Log($"{LogTag} switched look={lookIndex} bloom={(bloomOn ? 1 : 0)} textures={(texturesOn ? 1 : 0)}");
        }

        IEnumerator Benchmark()
        {
            benchmarkRunning = true;
            Debug.Log($"{LogTag} benchmark start device={SystemInfo.deviceModel} gpu={SystemInfo.graphicsDeviceName} api={SystemInfo.graphicsDeviceType} " +
                      $"screen={Screen.width}x{Screen.height} refresh={Screen.currentResolution.refreshRateRatio.value:F0} frameTiming={FrameTimingManager.IsFeatureEnabled()}");

            lookIndex = 1; // the heaviest settings; every look costs the same to draw
            ApplyLook();
            var configs = new[] { (false, true), (true, true), (true, false), (false, false) };
            var results = new StringBuilder();
            foreach (var (bloomSetting, texturesSetting) in configs)
            {
                bloomOn = bloomSetting;
                texturesOn = texturesSetting;
                ApplyRenderToggles();
                status = $"benchmark: bloom {(bloomOn ? "on" : "off")}, textures {(texturesOn ? "on" : "off")}";
                yield return new WaitForSecondsRealtime(warmUpSeconds);
                yield return Measure(bloomOn, texturesOn, results);
            }
            Debug.Log($"{LogTag} benchmark summary\n{results}");

            // A screenshot of each look with Bloom on and the copies off, and one without Bloom.
            hideOverlay = true;
            texturesOn = false;
            bloomOn = true;
            ApplyRenderToggles();
            foreach (bool busy in new[] { false, true })
            {
                ApplyLayout(busy);
                for (int i = 0; i < Looks.Length; i++)
                {
                    lookIndex = i;
                    ApplyLook();
                    yield return new WaitForSecondsRealtime(1f);
                    yield return Capture($"lookdev_{Looks[i].Name[0]}{(busy ? "_busy" : "")}");
                }
            }
            // The indicator candidates, held long enough for a screen recording of several reveals.
            lookIndex = 1;
            ShowIndicators();
            Debug.Log($"{LogTag} record indicators");
            yield return new WaitForSecondsRealtime(IndicatorShowSeconds);

            bloomOn = true;
            ApplyRenderToggles();
            hideOverlay = false;
            status = "";
            benchmarkRunning = false;
            Debug.Log($"{LogTag} done");
        }

        /// <summary>
        /// Logs that a look is on screen and holds it, so a script watching logcat can take the screenshot over
        /// adb (screencap). The project has no screen capture module, and adb captures what the phone shows.
        /// </summary>
        IEnumerator Capture(string name)
        {
            Debug.Log($"{LogTag} show {name}");
            yield return new WaitForSecondsRealtime(ShowSeconds);
        }

        IEnumerator Measure(bool bloomSetting, bool texturesSetting, StringBuilder results)
        {
            var frameTimes = new List<float>();
            var gpuTimes = new List<float>();
            var cpuTimes = new List<float>();
            float end = Time.realtimeSinceStartup + measureSeconds;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
                frameTimes.Add(Time.unscaledDeltaTime * 1000f);
                if (timings[0].gpuFrameTime > 0) gpuTimes.Add((float)timings[0].gpuFrameTime);
                if (timings[0].cpuFrameTime > 0) cpuTimes.Add((float)timings[0].cpuFrameTime);
            }

            string line = $"bloom={(bloomSetting ? 1 : 0)} textures={(texturesSetting ? 1 : 0)} frames={frameTimes.Count} " +
                          $"fps={1000f / Average(frameTimes):F1} frameMs avg={Average(frameTimes):F2} p95={Percentile(frameTimes, 0.95f):F2} max={Percentile(frameTimes, 1f):F2} " +
                          $"gpuMs avg={Average(gpuTimes):F2} p95={Percentile(gpuTimes, 0.95f):F2} cpuMs avg={Average(cpuTimes):F2}";
            Debug.Log($"{LogTag} result {line}");
            results.AppendLine(line);
        }

        static float Average(List<float> values)
        {
            if (values.Count == 0) return 0f;
            float sum = 0f;
            foreach (var v in values) sum += v;
            return sum / values.Count;
        }

        static float Percentile(List<float> values, float p)
        {
            if (values.Count == 0) return 0f;
            var sorted = new List<float>(values);
            sorted.Sort();
            return sorted[Mathf.Clamp(Mathf.CeilToInt(p * sorted.Count) - 1, 0, sorted.Count - 1)];
        }

        void OnGUI()
        {
            if (showingIndicators)
                DrawIndicatorLabels();
            if (hideOverlay)
                return;
            var style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * 0.018f) };
            style.normal.textColor = Color.white;
            string context = contextStyle < 0 ? "" : $" · indicator: {IndicatorNames[contextStyle]} (size changes each reveal)";
            string text = $"{Looks[lookIndex].Name}{context}{(busyLayout ? " · busy board" : "")} (tap left: layout)\nBloom {(bloomOn ? "on" : "off")} (tap top) · copies {(texturesOn ? "on" : "off")} (tap bottom)\n" +
                          $"{smoothedFps:F0} fps · GPU {smoothedGpu:F1} ms  {status}";
            GUI.Label(new Rect(20, 20, Screen.width - 40, Screen.height * 0.12f), text, style);
        }

        void DrawIndicatorLabels()
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * 0.015f), alignment = TextAnchor.LowerLeft };
            style.normal.textColor = Color.white;
            int columns = Colours.Length, rows = ShowcaseSizes.Length;
            var numberStyle = new GUIStyle(style) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(Screen.height * 0.022f) };
            for (int row = 0; row < rows; row++)
            {
                Vector3 screen = cam.WorldToScreenPoint(ShowcaseOrigin + new Vector3(-Pitch, (rows - 1 - row) * Pitch, 0f));
                float size = Screen.height * 0.04f;
                GUI.Label(new Rect(screen.x - size / 2f, Screen.height - screen.y - size / 2f, size, size), (row + 1).ToString(), numberStyle);
            }
            var legendStyle = new GUIStyle(style) { alignment = TextAnchor.UpperLeft, fontSize = Mathf.RoundToInt(Screen.height * 0.018f) };
            var legend = new StringBuilder();
            for (int row = 0; row < rows; row++)
                legend.Append(row + 1).Append("  ").Append("Ping, incoming ").AppendLine(ShowcaseSizes[row].ToString());
            Vector3 below = cam.WorldToScreenPoint(ShowcaseOrigin + new Vector3(0f, -Pitch * 1.1f, 0f));
            GUI.Label(new Rect(Screen.width * 0.08f, Screen.height - below.y, Screen.width * 0.9f, Screen.height * 0.2f), legend.ToString(), legendStyle);
            var columnStyle = new GUIStyle(style) { alignment = TextAnchor.UpperCenter, fontSize = Mathf.RoundToInt(Screen.height * 0.012f) };
            for (int column = 0; column < columns; column++)
            {
                Vector3 screen = cam.WorldToScreenPoint(ShowcaseOrigin + new Vector3(column * Pitch, -Pitch / 2f, 0f));
                float width = Screen.width / (float)columns;
                GUI.Label(new Rect(screen.x - width / 2f, Screen.height - screen.y + 4f, width, Screen.height * 0.03f), Colours[column].ToString(), columnStyle);
            }
        }
    }
}
#endif
