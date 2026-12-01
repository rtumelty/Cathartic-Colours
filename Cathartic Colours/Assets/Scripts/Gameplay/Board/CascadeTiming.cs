using System;

namespace Gameplay.Board
{
    /// <summary>
    /// When each tile of a cascade starts to appear (CC-018.5, feature D8). A cascade is many tiles appearing with no
    /// move: a resumed, restarted or preset board. The tiles sweep in diagonally from the bottom-left cell (0, 0), one
    /// diagonal after another, and the step is shortened on big boards so the last tile has finished appearing within
    /// the cap. Pure arithmetic, no allocation.
    /// </summary>
    public static class CascadeTiming
    {
        /// <summary>
        /// The time between one diagonal and the next: the wanted step, or less if the cascade would otherwise end after
        /// <paramref name="capSeconds"/>. Zero on a 1 x 1 board, or when the cap leaves no time beyond the appear itself.
        /// </summary>
        public static float Step(int width, int height, float stepSeconds, float capSeconds, float appearSeconds)
        {
            int diagonals = Math.Max(width, 1) + Math.Max(height, 1) - 2; // diagonals after the first
            if (diagonals <= 0)
                return 0f;
            float room = Math.Max(0f, capSeconds - appearSeconds);
            return Math.Max(0f, Math.Min(stepSeconds, room / diagonals));
        }

        /// <summary>Seconds after the cascade starts that the tile in cell (x, y) begins to appear.</summary>
        public static float Delay(int x, int y, int width, int height, float stepSeconds, float capSeconds, float appearSeconds)
            => (x + y) * Step(width, height, stepSeconds, capSeconds, appearSeconds);
    }
}
