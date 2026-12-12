using System.Collections.Generic;
using Data;
using Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gameplay.Board
{
    /// <summary>
    /// Makes and recycles the visuals of the board's blocks (CC-018.3, ADR-008 D9). One mesh per shape is built on
    /// first use, one material per shader is shared, and each visual's own values (colour, glow) go in through
    /// reused <see cref="MaterialPropertyBlock"/>s, so drawing a move allocates nothing. Every tile pulses together
    /// from the global <c>_NeonTime</c>, which <see cref="SetTime"/> writes once a frame.
    ///
    /// A block draws as a tile (mesh plus halo quad) or, for the next-spawn indicator, as a ping quad. Tiles sit
    /// with their back at the root's z and their front towards the camera, which looks along +z.
    /// </summary>
    public sealed class TileVisualPool
    {
        /// <summary>Name of each visual's root GameObject. Pooled visuals are inactive.</summary>
        public const string TileObjectName = "Tile";

        // Halo and ping sit just behind the tile's back, so a tile hides the middle of its own glow.
        const float HaloOffset = 0.005f;

        static readonly int NeonTimeId = Shader.PropertyToID("_NeonTime");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int BodyTintId = Shader.PropertyToID("_BodyTint");
        static readonly int FaceGlowId = Shader.PropertyToID("_FaceGlow");
        static readonly int EdgeGlowId = Shader.PropertyToID("_EdgeGlow");
        static readonly int SpecularId = Shader.PropertyToID("_Specular");
        static readonly int PulseDepthId = Shader.PropertyToID("_PulseDepth");
        static readonly int PulseHzId = Shader.PropertyToID("_PulseHz");
        static readonly int StrengthId = Shader.PropertyToID("_Strength");
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        static readonly int RevealStartId = Shader.PropertyToID("_RevealStart");
        static readonly int RevealSecondsId = Shader.PropertyToID("_RevealSeconds");
        static readonly int RingSpeedId = Shader.PropertyToID("_RingSpeed");
        static readonly int ReachId = Shader.PropertyToID("_Reach");
        static readonly int VertsId = Shader.PropertyToID("_Verts");
        static readonly int VertCountId = Shader.PropertyToID("_VertCount");
        static readonly int CoreSizeId = Shader.PropertyToID("_CoreSize");
        static readonly int CoreStyleId = Shader.PropertyToID("_CoreStyle");
        static readonly int QuadScaleId = Shader.PropertyToID("_QuadScale");
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        static readonly int RingId = Shader.PropertyToID("_Ring");
        static readonly int BrightnessId = Shader.PropertyToID("_Brightness");
        static readonly int RainbowId = Shader.PropertyToID("_Rainbow");
        static readonly int RainbowBandsId = Shader.PropertyToID("_RainbowBands");
        static readonly int RainbowSpeedId = Shader.PropertyToID("_RainbowSpeed");
        static readonly int RainbowSaturationId = Shader.PropertyToID("_RainbowSaturation");
        const int PingVertexCapacity = 48; // the shader's _Verts array length

        readonly BoardStyle style;
        readonly Transform parent;
        readonly float cellSize;
        readonly Material tileMaterial;
        readonly Material haloMaterial;
        readonly Material pingMaterial;
        readonly Mesh quad;
        readonly Dictionary<TileShape, Mesh> meshes = new Dictionary<TileShape, Mesh>();
        readonly Stack<TileVisual> free = new Stack<TileVisual>();
        readonly List<TileVisual> all = new List<TileVisual>();
        readonly MaterialPropertyBlock tileBlock = new MaterialPropertyBlock();
        readonly MaterialPropertyBlock haloBlock = new MaterialPropertyBlock();
        readonly MaterialPropertyBlock pingBlock = new MaterialPropertyBlock();
        readonly MaterialPropertyBlock ringBlock = new MaterialPropertyBlock();
        readonly Stack<MeshRenderer> freeRings = new Stack<MeshRenderer>();
        readonly List<MeshRenderer> allRings = new List<MeshRenderer>();
        float now;
        float fade = 1f;
        bool hidden;

        public TileVisualPool(BoardStyle style, Transform parent, float cellSize)
        {
            this.style = style;
            this.parent = parent;
            this.cellSize = cellSize;

            tileMaterial = new Material(style.tileShader) { name = "Board Tiles" };
            tileMaterial.SetFloat(SpecularId, style.tileSpecular);
            tileMaterial.SetFloat(PulseDepthId, style.tilePulseDepth);
            tileMaterial.SetFloat(PulseHzId, style.tilePulseHz);

            haloMaterial = new Material(style.haloShader) { name = "Board Halos" };

            // The rainbow look (CC-075.2) is shared by every tile and halo, so it is set once, as globals.
            Shader.SetGlobalFloat(RainbowBandsId, style.rainbowBands);
            Shader.SetGlobalFloat(RainbowSpeedId, style.rainbowSpeed);
            Shader.SetGlobalFloat(RainbowSaturationId, style.rainbowSaturation);

            pingMaterial = new Material(style.pingShader) { name = "Board Ping" };
            pingMaterial.SetColor(BaseColorId, style.pingColor);
            pingMaterial.SetFloat(IntensityId, style.pingIntensity);
            pingMaterial.SetFloat(PulseHzId, style.pingPulseHz);
            pingMaterial.SetFloat(RingSpeedId, style.pingRingSpeed);
            pingMaterial.SetFloat(ReachId, style.pingReach);
            pingMaterial.SetFloat(RevealSecondsId, style.pingRevealSeconds);
            pingMaterial.SetFloat(QuadScaleId, style.pingQuadCells);
            // Defaults for a Small tile in the Small style (an outline: shader style 1; 0 is solid, 2 lit). Each ping
            // sets its own size, style, outline and colour in ApplyPingLook (CC-007).
            pingMaterial.SetFloat(CoreSizeId, style.smallTile.scale);
            pingMaterial.SetFloat(CoreStyleId, 1f);

            quad = CreateUnitQuad();
        }

        /// <summary>Visuals handed out and not yet released.</summary>
        public int ActiveCount
        {
            get
            {
                int count = 0;
                foreach (var visual in all)
                    if (visual.InUse) count++;
                return count;
            }
        }

        /// <summary>Visuals made so far, in use or waiting.</summary>
        public int TotalCount => all.Count;

        /// <summary>The mesh used for a shape, built on first use.</summary>
        public Mesh MeshFor(TileShape shape)
        {
            if (!meshes.TryGetValue(shape, out var mesh))
            {
                var settings = TileMeshBuilder.Settings.Default;
                settings.Depth = style.tileDepth;
                settings.Bevel = style.tileBevel;
                mesh = TileMeshBuilder.Build(shape, settings);
                meshes[shape] = mesh;
            }
            return mesh;
        }

        /// <summary>Writes the game time the shaders animate from; call once a frame, before applying blocks.</summary>
        public void SetTime(float time)
        {
            now = time;
            Shader.SetGlobalFloat(NeonTimeId, time);
        }

        /// <summary>A visual ready to apply, taken from the pool or made.</summary>
        public TileVisual Acquire()
        {
            TileVisual visual = free.Count > 0 ? free.Pop() : Create();
            visual.InUse = true;
            visual.Root.SetActive(true);
            return visual;
        }

        /// <summary>Hides a visual and returns it to the pool.</summary>
        public void Release(TileVisual visual)
        {
            if (visual == null || !visual.InUse) return;
            visual.InUse = false;
            visual.Applied = false;
            visual.Animating = false;
            visual.Motion.Reset(visual.Root.transform.position);
            visual.Root.transform.localScale = Vector3.one;
            visual.Root.transform.localRotation = Quaternion.identity;
            visual.Root.SetActive(false);
            free.Push(visual);
        }

        /// <summary>
        /// Draws a block with this visual: moves it to <paramref name="position"/> and, if anything about the block
        /// changed since the last call, sets its mesh, scale and shader values. An indicator that moves to a
        /// new cell starts its reveal again.
        /// </summary>
        public void Apply(TileVisual visual, BlockColor color, BlockSize size, bool indicator, Color renderColour, Vector3 position)
        {
            Transform root = visual.Root.transform;
            bool moved = !visual.Applied || root.position != position;
            if (moved) root.position = position;
            ApplyLook(visual, color, size, indicator, renderColour, moved);
        }

        /// <summary>
        /// Sets what a visual draws without moving it (CC-018.4: the animator moves it). An indicator restarts its
        /// reveal when it first shows as one, or when <paramref name="restartReveal"/> says it moved to a new cell.
        /// </summary>
        public void ApplyLook(TileVisual visual, BlockColor color, BlockSize size, bool indicator, Color renderColour, bool restartReveal)
        {
            if (indicator)
            {
                bool modeChanged = !visual.Applied || !visual.IsIndicator;
                if (modeChanged)
                    ShowAsPing(visual);
                if (modeChanged || visual.Colour != color || visual.Size != size || visual.AppliedColour != renderColour)
                    ApplyPingLook(visual, color, size, renderColour);
                if (modeChanged || restartReveal)
                    StartReveal(visual);
                visual.IsIndicator = true;
                visual.Colour = color;
                visual.Size = size;
                visual.AppliedColour = renderColour;
                visual.Applied = true;
                return;
            }

            bool changed = !visual.Applied || visual.IsIndicator || visual.Colour != color || visual.Size != size || visual.AppliedColour != renderColour;
            if (changed)
                ShowAsTile(visual, color, size, renderColour);
            visual.Applied = true;
        }

        void ShowAsTile(TileVisual visual, BlockColor color, BlockSize size, Color renderColour)
        {
            TileShape shape = style.ShapeFor(color);
            TileSizeStyle sizeStyle = style.StyleFor(size);

            visual.PingRenderer.enabled = false;
            visual.MeshRenderer.enabled = true;
            visual.HaloRenderer.enabled = true;

            visual.MeshFilter.sharedMesh = MeshFor(shape);
            float scale = sizeStyle.scale * cellSize;
            visual.MeshTransform.localScale = new Vector3(scale, scale, scale * sizeStyle.depthMultiplier);
            visual.HaloTransform.localScale = Vector3.one * (scale * style.haloSize);

            tileBlock.Clear();
            tileBlock.SetColor(BaseColorId, renderColour);
            tileBlock.SetFloat(BodyTintId, sizeStyle.bodyTint);
            tileBlock.SetFloat(FaceGlowId, sizeStyle.faceGlow * sizeStyle.glowMultiplier);
            tileBlock.SetFloat(EdgeGlowId, sizeStyle.edgeGlow * sizeStyle.glowMultiplier);
            float rainbow = RainbowHue.IsRainbow(color) ? 1f : 0f; // hue bands instead of the colour (CC-075.2)
            tileBlock.SetFloat(RainbowId, rainbow);
            visual.MeshRenderer.SetPropertyBlock(tileBlock);
            visual.AppliedFlash = 0f;
            visual.AppliedBrightness = 1f;
            visual.RequestedBrightness = 1f;

            haloBlock.Clear();
            haloBlock.SetColor(BaseColorId, renderColour);
            haloBlock.SetFloat(StrengthId, sizeStyle.haloStrength * sizeStyle.glowMultiplier);
            haloBlock.SetFloat(RainbowId, rainbow);
            visual.HaloRenderer.SetPropertyBlock(haloBlock);

            visual.IsIndicator = false;
            visual.Colour = color;
            visual.Size = size;
            visual.Shape = shape;
            visual.AppliedColour = renderColour;
        }

        void ShowAsPing(TileVisual visual)
        {
            visual.AppliedBrightness = 1f;
            visual.RequestedBrightness = 1f;
            visual.MeshRenderer.enabled = false;
            visual.HaloRenderer.enabled = false;
            visual.PingRenderer.enabled = true;
            visual.PingTransform.localScale = Vector3.one * (style.pingQuadCells * cellSize);
        }

        /// <summary>
        /// True when an indicator of this colour is a wildcard whose colour isn't known yet (Rainbow or None): it's drawn
        /// as the neutral ping. Any other colour was decided when the indicator was placed (CC-007).
        /// </summary>
        public static bool IsNeutralPing(BlockColor color) => color == BlockColor.Rainbow || color == BlockColor.None;

        /// <summary>
        /// The shader's core style for a tile size, matching how real tiles are drawn (ADR-008, as amended at the
        /// CC-018 review): Small an outline (1), Medium solid (0), Large lit with a bright edge (2).
        /// </summary>
        public static float PingCoreStyle(BlockSize size) => size switch
        {
            BlockSize.Medium => 0f,
            BlockSize.Large => 2f,
            _ => 1f,
        };

        /// <summary>
        /// The ping shows the incoming tile (CC-007, D6): its colour's shape and render colour, at its size and in its
        /// size's style. A wildcard keeps CC-018's neutral look: the pale ping colour and an outline no tile uses.
        /// </summary>
        void ApplyPingLook(TileVisual visual, BlockColor color, BlockSize size, Color renderColour)
        {
            bool neutral = IsNeutralPing(color);
            TileShape? shape = neutral ? (TileShape?)null : style.ShapeFor(color);
            Vector2[] outline = shape.HasValue ? TileOutlines.For(shape.Value) : TileOutlines.IndicatorOutline();
            var verts = new Vector4[PingVertexCapacity];
            for (int i = 0; i < outline.Length && i < verts.Length; i++)
                verts[i] = outline[i];

            visual.PingRenderer.GetPropertyBlock(pingBlock);
            pingBlock.SetVectorArray(VertsId, verts);
            pingBlock.SetFloat(VertCountId, Mathf.Min(outline.Length, verts.Length));
            pingBlock.SetColor(BaseColorId, neutral ? style.pingColor : renderColour);
            pingBlock.SetFloat(CoreSizeId, style.StyleFor(size).scale);
            pingBlock.SetFloat(CoreStyleId, PingCoreStyle(size));
            visual.PingRenderer.SetPropertyBlock(pingBlock);
            visual.Shape = shape;
            visual.PingColour = neutral ? style.pingColor : renderColour;
        }

        // Sets when the burst started, once per reveal; the shader works out the rest from the global time.
        public void StartReveal(TileVisual visual)
        {
            visual.PingRenderer.GetPropertyBlock(pingBlock); // keep this ping's own look (ApplyPingLook)
            pingBlock.SetFloat(RevealStartId, now);
            pingBlock.SetFloat(IntensityId, style.pingIntensity); // the shared block may still hold another ping's dimmed value
            visual.PingRenderer.SetPropertyBlock(pingBlock);
            visual.AppliedBrightness = 1f;
            visual.RequestedBrightness = 1f;
        }

        /// <summary>Adds white to a tile's glow (merge pops, appears and disappears, CC-018.4); 0 is none. Skips the indicator.</summary>
        public void SetFlash(TileVisual visual, float flash)
        {
            if (visual.IsIndicator || visual.AppliedFlash == flash) return;
            visual.MeshRenderer.GetPropertyBlock(tileBlock);
            tileBlock.SetFloat(FlashId, flash);
            visual.MeshRenderer.SetPropertyBlock(tileBlock);
            visual.AppliedFlash = flash;
        }

        /// <summary>
        /// Sets how bright a visual is drawn (CC-018.6, the game-over dim): 1 is full. Tiles scale their whole colour
        /// and their halo, the indicator its intensity. A new look (the visual is reused) goes back to full. What is
        /// drawn is this brightness times the pool's <see cref="Fade"/>.
        /// </summary>
        public void SetBrightness(TileVisual visual, float brightness)
        {
            visual.RequestedBrightness = brightness;
            WriteBrightness(visual);
        }

        /// <summary>The brightness every visual is scaled by (CC-059.1: the board fades in once the camera is fitted); 1 = none.</summary>
        public float Fade => fade;

        /// <summary>Scales every visual in use by <paramref name="value"/> (0..1), on top of each one's own brightness.</summary>
        public void SetFade(float value)
        {
            fade = Mathf.Clamp01(value);
            foreach (var visual in all)
                if (visual.InUse && visual.Applied) WriteBrightness(visual);
        }

        void WriteBrightness(TileVisual visual)
        {
            float brightness = visual.RequestedBrightness * fade;
            if (visual.AppliedBrightness == brightness) return;
            if (visual.IsIndicator)
            {
                visual.PingRenderer.GetPropertyBlock(pingBlock);
                pingBlock.SetFloat(IntensityId, style.pingIntensity * brightness);
                visual.PingRenderer.SetPropertyBlock(pingBlock);
            }
            else
            {
                visual.MeshRenderer.GetPropertyBlock(tileBlock);
                tileBlock.SetFloat(BrightnessId, brightness);
                visual.MeshRenderer.SetPropertyBlock(tileBlock);
                visual.HaloRenderer.GetPropertyBlock(haloBlock);
                haloBlock.SetFloat(BrightnessId, brightness);
                visual.HaloRenderer.SetPropertyBlock(haloBlock);
            }
            visual.AppliedBrightness = brightness;
        }

        /// <summary>True while the board is held back (CC-059.1): every tile, halo, ping and ring is switched off from rendering.</summary>
        public bool Hidden => hidden;

        /// <summary>
        /// Turns rendering of every visual and ring off or on (<c>Renderer.forceRenderingOff</c>, which leaves each
        /// renderer's own enabled flag alone). Visuals made or taken from the pool later follow it.
        /// </summary>
        public void SetHidden(bool value)
        {
            hidden = value;
            foreach (var visual in all)
            {
                visual.MeshRenderer.forceRenderingOff = value;
                visual.HaloRenderer.forceRenderingOff = value;
                visual.PingRenderer.forceRenderingOff = value;
            }
            foreach (var ring in allRings)
                if (ring != null) ring.forceRenderingOff = value;
        }

        /// <summary>A shockwave ring quad (a halo drawn as a thin ring) for a clear, from the pool; hidden again by <see cref="ReleaseRing"/>.</summary>
        public MeshRenderer AcquireRing()
        {
            MeshRenderer ring;
            if (freeRings.Count > 0)
            {
                ring = freeRings.Pop();
            }
            else
            {
                var ringObject = new GameObject("Shockwave");
                ringObject.transform.SetParent(parent, false);
                ringObject.AddComponent<MeshFilter>().sharedMesh = quad;
                ring = Configure(ringObject.AddComponent<MeshRenderer>(), haloMaterial);
                allRings.Add(ring);
            }
            ring.gameObject.SetActive(true);
            return ring;
        }

        /// <summary>Draws a ring at <paramref name="centre"/>, <paramref name="width"/> world units across, in a colour and strength.</summary>
        public void SetRing(MeshRenderer ring, Vector3 centre, float width, Color colour, float strength)
        {
            ring.transform.position = centre;
            ring.transform.localScale = new Vector3(width, width, 1f);
            ringBlock.Clear();
            ringBlock.SetColor(BaseColorId, colour);
            ringBlock.SetFloat(StrengthId, strength);
            ringBlock.SetFloat(RingId, 1f);
            ring.SetPropertyBlock(ringBlock);
        }

        public void ReleaseRing(MeshRenderer ring)
        {
            if (ring == null || !ring.gameObject.activeSelf) return;
            ring.gameObject.SetActive(false);
            freeRings.Push(ring);
        }

        TileVisual Create()
        {
            var root = new GameObject(TileObjectName);
            root.transform.SetParent(parent, false);

            var visual = new TileVisual { Root = root };

            var meshObject = new GameObject("Mesh");
            meshObject.transform.SetParent(root.transform, false);
            visual.MeshTransform = meshObject.transform;
            visual.MeshFilter = meshObject.AddComponent<MeshFilter>();
            visual.MeshRenderer = Configure(meshObject.AddComponent<MeshRenderer>(), tileMaterial);

            var haloObject = new GameObject("Halo");
            haloObject.transform.SetParent(root.transform, false);
            haloObject.transform.localPosition = new Vector3(0f, 0f, HaloOffset);
            visual.HaloTransform = haloObject.transform;
            haloObject.AddComponent<MeshFilter>().sharedMesh = quad;
            visual.HaloRenderer = Configure(haloObject.AddComponent<MeshRenderer>(), haloMaterial);

            var pingObject = new GameObject("Ping");
            pingObject.transform.SetParent(root.transform, false);
            visual.PingTransform = pingObject.transform;
            pingObject.AddComponent<MeshFilter>().sharedMesh = quad;
            visual.PingRenderer = Configure(pingObject.AddComponent<MeshRenderer>(), pingMaterial);
            visual.PingRenderer.enabled = false;

            all.Add(visual);
            return visual;
        }

        MeshRenderer Configure(MeshRenderer renderer, Material material)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.forceRenderingOff = hidden; // made while the board is held back (CC-059.1)
            return renderer;
        }

        // A 1 x 1 quad centred on the origin with UVs 0..1 (the halo and ping shaders draw on them).
        static Mesh CreateUnitQuad()
        {
            var mesh = new Mesh { name = "Tile Quad" };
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

        /// <summary>Destroys every visual, mesh and material the pool made.</summary>
        public void Dispose()
        {
            foreach (var visual in all)
                if (visual.Root != null) Object.Destroy(visual.Root);
            all.Clear();
            free.Clear();
            foreach (var ring in allRings)
                if (ring != null) Object.Destroy(ring.gameObject);
            allRings.Clear();
            freeRings.Clear();
            foreach (var mesh in meshes.Values)
                if (mesh != null) Object.Destroy(mesh);
            meshes.Clear();
            if (quad != null) Object.Destroy(quad);
            if (tileMaterial != null) Object.Destroy(tileMaterial);
            if (haloMaterial != null) Object.Destroy(haloMaterial);
            if (pingMaterial != null) Object.Destroy(pingMaterial);
        }
    }
}
