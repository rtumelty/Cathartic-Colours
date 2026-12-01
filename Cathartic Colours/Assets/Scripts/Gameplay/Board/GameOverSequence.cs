using System;
using UnityEngine;

namespace Gameplay.Board
{
    /// <summary>
    /// Timing of the game-over sequence (CC-018.6): the tiles dim one after another along the diagonals from the
    /// bottom-left, the grid flickers and settles dim, then the game-over panel shows. Pure functions of time, no
    /// allocation. "Age" is seconds since the sequence started.
    /// </summary>
    public static class GameOverSequence
    {
        /// <summary>Seconds after the start that the tile in cell (x, y) starts to dim.</summary>
        public static float TileDelay(int x, int y, int width, int height, float spreadSeconds)
        {
            int diagonals = Math.Max(width, 1) + Math.Max(height, 1) - 2;
            return diagonals <= 0 ? 0f : spreadSeconds * (x + y) / diagonals;
        }

        /// <summary>Brightness of a tile (1 = full, <paramref name="level"/> = fully dimmed) given its start delay.</summary>
        public static float TileBrightness(float age, float delay, float dimSeconds, float level)
        {
            float t = dimSeconds <= 0f ? (age >= delay ? 1f : 0f) : Mathf.Clamp01((age - delay) / dimSeconds);
            t = t * t * (3f - 2f * t);
            return Mathf.Lerp(1f, level, t);
        }

        /// <summary>
        /// Brightness of the grid: full before the flicker, then it fades toward <paramref name="level"/> while
        /// blinking on and off, and is exactly <paramref name="level"/> once the flicker is over.
        /// </summary>
        public static float GridBrightness(float age, float startSeconds, float flickerSeconds, float level)
        {
            if (age < startSeconds) return 1f;
            if (flickerSeconds <= 0f || age >= startSeconds + flickerSeconds) return level;
            float t = (age - startSeconds) / flickerSeconds;
            float fade = Mathf.Lerp(1f, level, t * t);
            bool dark = ((int)(t * 9f)) % 2 == 1; // 4 blinks, decided by the time alone so it is the same every game
            return dark ? fade * 0.3f : fade;
        }

        /// <summary>
        /// How long the whole sequence runs: the panel delay, or longer if the dimming or the flicker would
        /// still be going then.
        /// </summary>
        public static float Duration(float dimSpreadSeconds, float dimSeconds, float flickerStartSeconds, float flickerSeconds, float panelDelaySeconds) =>
            Mathf.Max(panelDelaySeconds, Mathf.Max(dimSpreadSeconds + dimSeconds, flickerStartSeconds + flickerSeconds));
    }
}
