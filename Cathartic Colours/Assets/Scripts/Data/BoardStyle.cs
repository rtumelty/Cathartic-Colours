using UnityEngine;

namespace Data
{
    /// <summary>
    /// How the board is drawn (CC-018, ADR-008): the neon grid, the background and the Bloom glow. The renderer
    /// reads it once at the start of a game. The defaults are the look chosen in the CC-018.1 look-dev spike.
    /// Tile values are added in CC-018.3.
    /// </summary>
    [CreateAssetMenu(fileName = "BoardStyle", menuName = "CatharticColors/Board Style")]
    public class BoardStyle : ScriptableObject
    {
        [Header("Shaders (referenced here so builds include them)")]
        public Shader gridShader;
        public Shader backgroundShader;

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
    }
}
