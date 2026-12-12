using System;
using Simulation;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// How one size of tile is drawn (ADR-008, size style D). The values are amounts fed to the tile and halo
    /// shaders; the glow multiplier scales the face glow, edge glow and halo together.
    /// </summary>
    [Serializable]
    public struct TileSizeStyle
    {
        [Tooltip("Width of the tile as a fraction of a cell.")]
        [Min(0f)] public float scale;
        [Tooltip("How thick the tile is, relative to the Tile Depth setting. Larger tiles are thicker.")]
        [Min(0f)] public float depthMultiplier;
        [Tooltip("Share of the colour that is lit by the key light (0 = dark glass, 1 = fully lit body).")]
        [Range(0f, 1f)] public float bodyTint;
        [Tooltip("Glow of the flat front face, as a multiple of the tile colour. Above 1 glows through Bloom.")]
        [Min(0f)] public float faceGlow;
        [Tooltip("Glow of the bevel and the sides, as a multiple of the tile colour.")]
        [Min(0f)] public float edgeGlow;
        [Tooltip("Strength of the soft glow on the board behind the tile.")]
        [Min(0f)] public float haloStrength;
        [Tooltip("Scales the face glow, edge glow and halo together, so the size reads without comparing tiles.")]
        [Min(0f)] public float glowMultiplier;

        public TileSizeStyle(float scale, float depthMultiplier, float bodyTint, float faceGlow, float edgeGlow, float haloStrength, float glowMultiplier)
        {
            this.scale = scale;
            this.depthMultiplier = depthMultiplier;
            this.bodyTint = bodyTint;
            this.faceGlow = faceGlow;
            this.edgeGlow = edgeGlow;
            this.haloStrength = haloStrength;
            this.glowMultiplier = glowMultiplier;
        }
    }

    /// <summary>
    /// How the board is drawn (CC-018, ADR-008): the neon grid, the background, the Bloom glow, the tiles (a shape
    /// per colour, a style per size, the shared pulse), the next-spawn indicator and the key light. The renderer
    /// reads it once at the start of a game. The defaults are the look chosen in the CC-018.1 look-dev spike.
    /// </summary>
    [CreateAssetMenu(fileName = "BoardStyle", menuName = "CatharticColors/Board Style")]
    public class BoardStyle : ScriptableObject
    {
        [Header("Shaders (referenced here so builds include them)")]
        public Shader gridShader;
        public Shader backgroundShader;
        public Shader tileShader;
        public Shader haloShader;
        public Shader pingShader;
        public Shader particleShader;

        [Header("Grid")]
        [Tooltip("Colour of the grid lines. HDR: values above 1 make the lines glow through Bloom.")]
        [ColorUsage(false, true)] public Color gridLineColor = new Color(0.25f, 0.55f, 1.6f);
        [Tooltip("Width of a grid line, in world units (a cell is 1 unit by default).")]
        [Min(0f)] public float gridLineWidth = 0.03f;
        [Tooltip("How far the glow around each line spreads before it fades, in world units.")]
        [Min(0.0001f)] public float gridGlowWidth = 0.07f;
        [Tooltip("Brightness of the glow around each line, as a fraction of the line colour.")]
        [Min(0f)] public float gridGlowIntensity = 0.25f;
        [Tooltip("Colour inside each cell, between the lines.")]
        public Color cellFill = new Color(0.012f, 0.016f, 0.035f);

        [Header("Background")]
        [Tooltip("Gradient colour at the top of the screen.")]
        public Color backgroundTopColor = new Color(0.03f, 0.02f, 0.08f);
        [Tooltip("Gradient colour at the bottom of the screen.")]
        public Color backgroundBottomColor = new Color(0f, 0.01f, 0.03f);
        [Tooltip("How much the corners are darkened (0 = none, 1 = strongest).")]
        [Range(0f, 1f)] public float backgroundVignette = 0.5f;

        [Header("Bloom")]
        [Tooltip("Strength of the glow.")]
        [Min(0f)] public float bloomIntensity = 0.8f;
        [Tooltip("Brightness above which colours start to glow. Lines and tiles use HDR colours above 1.")]
        [Min(0f)] public float bloomThreshold = 1f;
        [Tooltip("How far the glow spreads (0 = tight, 1 = wide).")]
        [Range(0f, 1f)] public float bloomScatter = 0.65f;

        [Header("Tile shapes (one per colour, so colours can be told apart without seeing colour)")]
        [Tooltip("Shape of PrimaryA tiles (value 1: red in paint and light).")]
        public TileShape primaryAShape = TileShape.Circle;
        [Tooltip("Shape of PrimaryB tiles (value 2: yellow in paint, green in light).")]
        public TileShape primaryBShape = TileShape.Triangle;
        [Tooltip("Shape of PrimaryC tiles (value 4: blue in paint and light).")]
        public TileShape primaryCShape = TileShape.Square;
        [Tooltip("Shape of MixAB tiles (value 3: orange in paint, yellow in light).")]
        public TileShape mixABShape = TileShape.Star;
        [Tooltip("Shape of MixAC tiles (value 5: purple in paint, magenta in light).")]
        public TileShape mixACShape = TileShape.Plus;
        [Tooltip("Shape of MixBC tiles (value 6: green in paint, cyan in light).")]
        public TileShape mixBCShape = TileShape.Diamond;
        [Tooltip("Shape of All tiles (value 7: the rainbow tile in both).")]
        public TileShape allShape = TileShape.Hexagon;

        [Header("Tile mesh (built once per shape)")]
        [Tooltip("Thickness of a tile before the size's depth multiplier, relative to its width.")]
        [Min(0.01f)] public float tileDepth = 0.2f;
        [Tooltip("Width of the slanted edge round the front of a tile, relative to its width. It catches the key light.")]
        [Min(0f)] public float tileBevel = 0.075f;
        [Tooltip("Strength of the shiny highlight on the bevel.")]
        [Min(0f)] public float tileSpecular = 0.9f;
        [Tooltip("Width of the glow quad behind a tile, as a multiple of the tile's width.")]
        [Min(0f)] public float haloSize = 1.9f;

        [Header("Tile sizes (ADR-008 size style D, Small and Medium swapped by Ronan: Small dark glass with a bright outline, Medium solid, Large lit with a glowing edge)")]
        [Tooltip("Small tiles: dark glass with a bright outline.")]
        public TileSizeStyle smallTile = new TileSizeStyle(0.52f, 0.7f, 0.1f, 0.12f, 4.5f, 0.1f, 0.8f);
        [Tooltip("Medium tiles: solid, flat glow.")]
        public TileSizeStyle mediumTile = new TileSizeStyle(0.70f, 1.0f, 0.15f, 1.2f, 1.5f, 0.2f, 1.0f);
        [Tooltip("Large tiles: lit body with a glowing edge.")]
        public TileSizeStyle largeTile = new TileSizeStyle(0.88f, 1.35f, 0.6f, 0.3f, 2.2f, 0.12f, 1.3f);

        [Header("Tile pulse (every tile breathes together)")]
        [Tooltip("Pulses per second.")]
        [Min(0f)] public float tilePulseHz = 0.2f;
        [Tooltip("How far brightness swings either side of normal (0.12 = plus or minus 12%).")]
        [Range(0f, 1f)] public float tilePulseDepth = 0.12f;

        [Header("Rainbow tile (CC-075.2)")]
        [Tooltip("Full hue cycles round the tile's face (2 = every hue appears twice). Whole numbers join up without a seam.")]
        [Min(0f)] public float rainbowBands = 2f;
        [Tooltip("How fast the bands drift, in hue turns per second (0.08 = a full turn every 12 seconds). 0 keeps them still.")]
        public float rainbowSpeed = 0.08f;
        [Tooltip("Colour strength of the bands: 1 is fully saturated, 0 is white.")]
        [Range(0f, 1f)] public float rainbowSaturation = 0.85f;
        [Tooltip("Colour of the shockwave ring a Rainbow clear sends out: bright and near-white, so it reads as light. Above 1 glows through Bloom.")]
        [ColorUsage(false, true)] public Color rainbowRingColor = new Color(1.6f, 1.6f, 1.6f);

        [Header("Next-spawn indicator (the size-aware ping)")]
        [Tooltip("Colour of the ping while the game can't tell what will spawn (until CC-007).")]
        public Color pingColor = new Color(0.7f, 0.75f, 0.8f);
        [Tooltip("Brightness of the ping. Above 1 glows through Bloom.")]
        [Min(0f)] public float pingIntensity = 2.5f;
        [Tooltip("Breathing rate of the ping's core, in pulses per second.")]
        [Min(0f)] public float pingPulseHz = 0.9f;
        [Tooltip("How fast the rings spread, in cycles per second.")]
        [Min(0f)] public float pingRingSpeed = 0.55f;
        [Tooltip("How far the rings spread before they fade, in cells.")]
        [Min(0f)] public float pingReach = 1.45f;
        [Tooltip("Width of the ping's quad in cells; wide enough for the rings to cross onto the neighbouring cells.")]
        [Min(1f)] public float pingQuadCells = 1.6f;
        [Tooltip("Length of the bright burst when the indicator moves to a new cell, in seconds.")]
        [Min(0.01f)] public float pingRevealSeconds = 0.35f;

        [Header("Key light (the one directional light the tiles are lit by)")]
        [Tooltip("Rotation of the light. The default lights the board from the upper left, in front of it.")]
        public Vector3 keyLightEuler = new Vector3(48f, 38f, 0f);
        [Tooltip("Colour of the key light.")]
        public Color keyLightColor = new Color(1f, 0.97f, 0.93f);
        [Tooltip("Brightness of the key light.")]
        [Min(0f)] public float keyLightIntensity = 1.3f;

        [Header("Motion (CC-018.4): every move animates, and a new move finishes running animations at once")]
        [Tooltip("Seconds a tile takes to slide one cell (ease out).")]
        [Min(0f)] public float slideSeconds = 0.12f;
        [Tooltip("Seconds of the squash when a sliding tile lands.")]
        [Min(0f)] public float squashSeconds = 0.12f;
        [Tooltip("How much a landing tile squashes along the move (0.12 = 12% shorter, 12% wider at the peak).")]
        [Range(0f, 0.5f)] public float squashAmount = 0.12f;
        [Tooltip("Seconds the merge target takes to pop to its new size (ease out with overshoot), after the mover arrives.")]
        [Min(0f)] public float mergePopSeconds = 0.2f;
        [Tooltip("White glow added to a tile at the start of a merge pop or an appear; fades over the animation.")]
        [Min(0f)] public float flashStrength = 1.5f;
        [Tooltip("Seconds a new tile takes to grow from nothing (ease out with overshoot) and flip in.")]
        [Min(0f)] public float appearSeconds = 0.25f;
        [Tooltip("Degrees a new tile starts turned about the vertical axis, so it flips in and its thickness shows.")]
        [Range(0f, 180f)] public float appearFlipDegrees = 90f;
        [Tooltip("Seconds a removed tile takes to shrink away (ease in) while its glow flares.")]
        [Min(0f)] public float disappearSeconds = 0.15f;
        [Tooltip("Seconds the shockwave ring of a clear (both tiles removed) takes to spread and fade.")]
        [Min(0f)] public float shockwaveSeconds = 0.35f;
        [Tooltip("Width, in cells, the shockwave ring reaches.")]
        [Min(0f)] public float shockwaveCells = 2.6f;
        [Tooltip("Glow strength of the shockwave ring at its start.")]
        [Min(0f)] public float shockwaveStrength = 1.6f;

        [Header("Cascades (CC-018.5): many tiles appearing at once, with no move, sweep in from the bottom-left")]
        [Tooltip("Seconds between one diagonal of cells and the next in a cascade. Shortened on big boards to keep to the cap.")]
        [Min(0f)] public float cascadeStepSeconds = 0.025f;
        [Tooltip("The longest a whole cascade takes, from the first tile starting to the last one finishing its appear.")]
        [Min(0f)] public float cascadeCapSeconds = 0.6f;

        [Header("Juice (CC-018.6)")]
        [Tooltip("Grid ripple: a merge sends a pulse of light along the grid lines out from the merged cell.")]
        public bool rippleEnabled = true;
        [Tooltip("How far, in cells, the ripple of the highest tier travels. Lower tiers go a fraction of this (Tier1 35%, Tier2 55%, Tier3 80%, Tier4 100%).")]
        [Min(0f)] public float rippleReachCells = 8f;
        [Tooltip("Seconds a ripple takes to travel its whole reach and fade out.")]
        [Min(0.01f)] public float rippleSeconds = 0.8f;
        [Tooltip("Width of the ripple's bright front, in cells.")]
        [Min(0.01f)] public float rippleWidthCells = 0.8f;
        [Tooltip("Brightness the highest tier's ripple adds to the lines, as a multiple of their normal brightness.")]
        [Min(0f)] public float rippleStrength = 3f;

        [Tooltip("Tier-scaled feedback: from the heavy tier up, a merge also gets the shockwave ring and more particles. Off = every merge is treated as Tier1: a small ripple and a light buzz, no ring, no extra particles, no shake.")]
        public bool tierFeedbackEnabled = true;
        [Tooltip("The first merge tier that gets the heavy feedback (ring, more particles, camera shake). 3 = Tier3 and Tier4. In Standard mode Tier3 is Large + Large, which clears both tiles.")]
        [Range(1, 4)] public int juiceHeavyFromTier = 3;

        [Tooltip("Camera shake on a heavy merge. Off = no shake.")]
        public bool shakeEnabled = true;
        [Tooltip("How far the camera moves at the start of a Tier4 shake, in cells. Lower heavy tiers shake a fraction of this.")]
        [Min(0f)] public float shakeAmplitudeCells = 0.07f;
        [Tooltip("Seconds the shake lasts, from when the merging tile lands.")]
        [Min(0.01f)] public float shakeSeconds = 0.22f;
        [Tooltip("Wobbles per second.")]
        [Min(0.1f)] public float shakeFrequencyHz = 22f;

        [Tooltip("Merge particles are drawn in the merged tile's shape. Off = no merge particles (the points digits are unaffected).")]
        public bool shapedParticlesEnabled = true;
        [Tooltip("Particles a merge bursts into, below the heavy tier.")]
        [Min(0)] public int particleCount = 5;
        [Tooltip("Particles a merge bursts into at the heavy tier or above.")]
        [Min(0)] public int heavyParticleCount = 14;
        [Tooltip("Width of a particle, in cells.")]
        [Min(0.01f)] public float particleSizeCells = 0.24f;
        [Tooltip("How fast particles fly out, in cells per second.")]
        [Min(0f)] public float particleSpeedCells = 2.6f;
        [Tooltip("Seconds a particle lives (it fades and shrinks as it goes).")]
        [Min(0.05f)] public float particleSeconds = 0.55f;
        [Tooltip("Brightness of the particles. Above 1 glows through Bloom.")]
        [Min(0f)] public float particleIntensity = 2.5f;

        [Tooltip("Haptics (Android only): a short vibration on a merge, stronger for higher tiers; at most one per move.")]
        public bool hapticsEnabled = true;
        [Tooltip("Vibration length for a Tier1 merge, in milliseconds.")]
        [Min(1)] public int hapticLightMilliseconds = 12;
        [Tooltip("Vibration length for a Tier4 merge, in milliseconds.")]
        [Min(1)] public int hapticStrongMilliseconds = 40;
        [Tooltip("Vibration strength for a Tier1 merge (1 to 255; phones without amplitude control ignore it).")]
        [Range(1, 255)] public int hapticLightAmplitude = 60;
        [Tooltip("Vibration strength for a Tier4 merge (1 to 255).")]
        [Range(1, 255)] public int hapticStrongAmplitude = 255;

        [Tooltip("Game over: the tiles dim one by one and the grid flickers out, then the game-over panel shows. Off = nothing dims and the panel shows at once.")]
        public bool gameOverSequenceEnabled = true;
        [Tooltip("Seconds over which the tiles start dimming, one diagonal after another from the bottom-left.")]
        [Min(0f)] public float gameOverDimSpreadSeconds = 0.35f;
        [Tooltip("Seconds one tile takes to dim.")]
        [Min(0f)] public float gameOverDimSeconds = 0.25f;
        [Tooltip("How bright a dimmed tile stays (0 = black, 1 = no dimming).")]
        [Range(0f, 1f)] public float gameOverTileLevel = 0.2f;
        [Tooltip("Seconds after the sequence starts that the grid begins to flicker.")]
        [Min(0f)] public float gameOverFlickerStartSeconds = 0.25f;
        [Tooltip("Seconds the grid takes to flicker out.")]
        [Min(0f)] public float gameOverFlickerSeconds = 0.4f;
        [Tooltip("How bright the grid stays once it has flickered out (0 = off, 1 = unchanged).")]
        [Range(0f, 1f)] public float gameOverGridLevel = 0.15f;
        [Tooltip("Seconds after the sequence starts that the game-over panel shows. Keep the whole sequence well under 1.2 s.")]
        [Min(0f)] public float gameOverPanelDelaySeconds = 0.8f;

        [Header("Invalid swipe (CC-064)")]
        [Tooltip("Camera shake when a swipe can't slide or merge anything. The camera moves along the swipe's axis only: left and right swipes shake it sideways, up and down swipes shake it vertically. Off = no shake.")]
        public bool invalidMoveShakeEnabled = true;
        [Tooltip("How far the camera moves at the start of the shake, in cells.")]
        [Min(0f)] public float invalidMoveShakeAmplitudeCells = 0.05f;
        [Tooltip("Seconds the shake lasts, from the swipe.")]
        [Min(0.01f)] public float invalidMoveShakeSeconds = 0.18f;
        [Tooltip("Wobbles per second.")]
        [Min(0.1f)] public float invalidMoveShakeFrequencyHz = 18f;

        [Header("First fit (CC-059.1)")]
        [Tooltip("The board isn't drawn until the camera has been fitted to the screen. Seconds it then takes to fade in (0 = at once).")]
        [Min(0f)] public float boardFadeInSeconds = 0.15f;

        [Header("Camera (CC-059.2, CC-059.3, ADR-010)")]
        [Tooltip("Vertical field of view of the perspective camera, in degrees. Smaller is flatter: the camera stands further back.")]
        [Range(5f, 90f)] public float cameraFieldOfView = 35f;
        [Tooltip("Largest tilt of the view on each axis, in degrees. The camera is fitted so the board stays inside the free area at every tilt up to this.")]
        [Range(0f, 30f)] public float tiltMaxDegrees = 10f;
        [Tooltip("The view tilts as the phone moves. Off keeps the camera straight on (the phone's sensors are still read, but not used).")]
        public bool tiltEnabled = true;
        [Tooltip("How quickly the view follows the phone, in seconds (the time constant of the smoothing). Larger hides hand shake but lags more; 0 follows at once.")]
        [Min(0f)] public float tiltSmoothingSeconds = 0.12f;
        [Tooltip("How long the view takes to treat the way the phone is held as straight on, in seconds (the time constant of the drift). Smaller forgets sooner; 0 never shows any tilt.")]
        [Min(0f)] public float tiltDriftSeconds = 3f;
        [Tooltip("How far in front of the grid the back of the tiles sits, in cells. Small keeps the tiles on their cells under perspective; too small lets a tile flipping in dip behind the grid.")]
        [Min(0f)] public float tileLift = 0.15f;

        /// <summary>The thickest tile's thickness, in cells (the tile depth times the largest size's scale and depth multiplier).</summary>
        public float MaxTileThickness =>
            tileDepth * Mathf.Max(smallTile.scale * smallTile.depthMultiplier,
                Mathf.Max(mediumTile.scale * mediumTile.depthMultiplier, largeTile.scale * largeTile.depthMultiplier));

        /// <summary>The shape a block of this colour is drawn with.</summary>
        public TileShape ShapeFor(BlockColor color) => color switch
        {
            BlockColor.PrimaryA => primaryAShape,
            BlockColor.PrimaryB => primaryBShape,
            BlockColor.PrimaryC => primaryCShape,
            BlockColor.MixAB => mixABShape,
            BlockColor.MixAC => mixACShape,
            BlockColor.MixBC => mixBCShape,
            _ => allShape,
        };

        /// <summary>How a tile of this size is drawn. <see cref="BlockSize.None"/> counts as Small.</summary>
        public TileSizeStyle StyleFor(BlockSize size) => size switch
        {
            BlockSize.Large => largeTile,
            BlockSize.Medium => mediumTile,
            _ => smallTile,
        };
    }
}
