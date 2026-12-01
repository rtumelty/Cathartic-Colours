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
        [Tooltip("Shape of red tiles.")]
        public TileShape redShape = TileShape.Circle;
        [Tooltip("Shape of green tiles.")]
        public TileShape greenShape = TileShape.Triangle;
        [Tooltip("Shape of blue tiles.")]
        public TileShape blueShape = TileShape.Square;
        [Tooltip("Shape of yellow tiles.")]
        public TileShape yellowShape = TileShape.Star;
        [Tooltip("Shape of magenta tiles.")]
        public TileShape magentaShape = TileShape.Plus;
        [Tooltip("Shape of cyan tiles.")]
        public TileShape cyanShape = TileShape.Diamond;
        [Tooltip("Shape of white tiles.")]
        public TileShape whiteShape = TileShape.Hexagon;

        [Header("Tile mesh (built once per shape)")]
        [Tooltip("Thickness of a tile before the size's depth multiplier, relative to its width.")]
        [Min(0.01f)] public float tileDepth = 0.2f;
        [Tooltip("Width of the slanted edge round the front of a tile, relative to its width. It catches the key light.")]
        [Min(0f)] public float tileBevel = 0.075f;
        [Tooltip("Strength of the shiny highlight on the bevel.")]
        [Min(0f)] public float tileSpecular = 0.9f;
        [Tooltip("Width of the glow quad behind a tile, as a multiple of the tile's width.")]
        [Min(0f)] public float haloSize = 1.9f;

        [Header("Tile sizes (ADR-008 size style D: Small solid, Medium dark glass with a bright outline, Large lit with a glowing edge)")]
        [Tooltip("Small tiles: solid, flat glow.")]
        public TileSizeStyle smallTile = new TileSizeStyle(0.52f, 0.7f, 0.15f, 1.2f, 1.5f, 0.2f, 0.8f);
        [Tooltip("Medium tiles: dark glass with a bright outline.")]
        public TileSizeStyle mediumTile = new TileSizeStyle(0.70f, 1.0f, 0.1f, 0.12f, 4.5f, 0.1f, 1.0f);
        [Tooltip("Large tiles: lit body with a glowing edge.")]
        public TileSizeStyle largeTile = new TileSizeStyle(0.88f, 1.35f, 0.6f, 0.3f, 2.2f, 0.12f, 1.3f);

        [Header("Tile pulse (every tile breathes together)")]
        [Tooltip("Pulses per second.")]
        [Min(0f)] public float tilePulseHz = 0.2f;
        [Tooltip("How far brightness swings either side of normal (0.12 = plus or minus 12%).")]
        [Range(0f, 1f)] public float tilePulseDepth = 0.12f;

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

        /// <summary>The shape a block of this colour is drawn with.</summary>
        public TileShape ShapeFor(BlockColor color) => color switch
        {
            BlockColor.Red => redShape,
            BlockColor.Green => greenShape,
            BlockColor.Blue => blueShape,
            BlockColor.Yellow => yellowShape,
            BlockColor.Magenta => magentaShape,
            BlockColor.Cyan => cyanShape,
            _ => whiteShape,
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
