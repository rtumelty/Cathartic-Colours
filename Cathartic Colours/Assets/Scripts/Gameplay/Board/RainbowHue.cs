using Simulation;
using UnityEngine;

namespace Gameplay.Board
{
    /// <summary>
    /// The pure side of the rainbow look (CC-075.2, ADR-008 amendment): which colour draws as a rainbow, and the hues
    /// a rainbow burst gives its particles. The renderer, the particles and the tests all ask here, so they agree.
    /// </summary>
    public static class RainbowHue
    {
        /// <summary>
        /// True for the one colour drawn as a rainbow: value 7, all three primaries (a White Large, or the effect of a
        /// clear). Never <see cref="BlockColor.None"/>: a clear's merge colour is None, and the renderer maps it to Rainbow
        /// before asking. A wildcard indicator is not a rainbow either; it stays the neutral ping.
        /// </summary>
        public static bool IsRainbow(BlockColor colour) => colour == BlockColor.Rainbow;

        /// <summary>
        /// The colour of particle <paramref name="index"/> of <paramref name="count"/>: fully saturated, bright, with
        /// hues evenly spaced round the hue circle from <paramref name="startHue"/> (a fraction of a turn).
        /// </summary>
        public static Color HueAt(int index, int count, float startHue)
        {
            float hue = startHue + (count > 0 ? (float)index / count : 0f);
            return Color.HSVToRGB(hue - Mathf.Floor(hue), 1f, 1f);
        }

        /// <summary>Fills <paramref name="into"/> (first <paramref name="count"/> entries) with evenly spread hues from <paramref name="startHue"/>.</summary>
        public static void SpreadHues(int count, float startHue, Color[] into)
        {
            for (int i = 0; i < count && i < into.Length; i++)
                into[i] = HueAt(i, count, startHue);
        }
    }
}
