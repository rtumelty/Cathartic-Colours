using System;
using Simulation;

namespace Data
{
    /// <summary>
    /// The colour-naming help texts of the game screen and the main menu (CC-075.5), built from the active palette's
    /// colour names so both schemes read right: paint says "Red+Yellow=Orange", light says "Red+Green=Yellow". Pure
    /// strings from a name lookup (<see cref="ColorProfile.GetName(BlockColor)"/>), so the tests need no scene.
    /// </summary>
    public static class ColorHelpText
    {
        /// <summary>The word the Color Merge texts compare mixing to: "paint" or "light".</summary>
        public static string SchemeWord(ColorScheme scheme) => scheme == ColorScheme.Light ? "light" : "paint";

        /// <summary>The footer's instruction text for a mode.</summary>
        public static string InGame(GameMode mode, ColorScheme scheme, Func<BlockColor, string> nameOf)
        {
            string a = nameOf(BlockColor.PrimaryA), b = nameOf(BlockColor.PrimaryB), c = nameOf(BlockColor.PrimaryC);
            string ab = nameOf(BlockColor.MixAB), ac = nameOf(BlockColor.MixAC), bc = nameOf(BlockColor.MixBC);
            string all = nameOf(BlockColor.All);

            switch (mode)
            {
                case GameMode.Standard:
                    return "Merge matching tiles\n" +
                           "Small → Medium → Large → Clear";

                case GameMode.ColorMerge:
                    return $"Mix colors like {SchemeWord(scheme)}\n" +
                           $"({a}+{b}={ab}, {a}+{c}={ac}, {b}+{c}={bc})\n" +
                           $"Mix + its missing color = {all} (clears)";

                case GameMode.AdvancedColorMerge:
                    return "Small same color → Medium\n" +
                           "Medium different colors → Large mix\n" +
                           $"Large mix + its missing Medium color → {all}\n" +
                           $"{all} + {all} → Clear";

                default:
                    return "Merge matching tiles";
            }
        }

        /// <summary>The main menu's description of a mode.</summary>
        public static string MenuDescription(GameMode mode, ColorScheme scheme, Func<BlockColor, string> nameOf)
        {
            string all = nameOf(BlockColor.All);

            switch (mode)
            {
                case GameMode.Standard:
                    return "Match color and size to merge.\nSmall → Medium → Large → Clear";

                case GameMode.ColorMerge:
                    return $"Mix colors like {SchemeWord(scheme)}.\n" +
                           $"Mix + its missing color = {all} (clears)";

                case GameMode.AdvancedColorMerge:
                    return "Merge by size and color.\n" +
                           $"Build up to {all} blocks, then clear";

                default:
                    return "Standard merge rules";
            }
        }
    }
}
