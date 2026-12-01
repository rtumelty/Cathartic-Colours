using Data;
using Simulation;
using UnityEngine;

namespace Gameplay.Board
{
    /// <summary>
    /// How big a merge's feedback is (CC-018.6): its tier turned into a 0..1 strength, and the numbers that scale with
    /// it (ripple reach and brightness, haptic length and amplitude). Pure arithmetic, no allocation.
    /// Tier mapping: Tier1 0.35, Tier2 0.55, Tier3 0.8, Tier4 1.0. A merge without a tier counts as Tier1. The
    /// "heavy" feedback (shockwave ring, extra particles, camera shake) starts at <see cref="BoardStyle.juiceHeavyFromTier"/>.
    /// </summary>
    public static class MergeJuice
    {
        /// <summary>0..1 strength of a merge of this tier; higher tiers are stronger.</summary>
        public static float Strength(ScoreTier tier) => tier switch
        {
            ScoreTier.Tier4 => 1f,
            ScoreTier.Tier3 => 0.8f,
            ScoreTier.Tier2 => 0.55f,
            _ => 0.35f,
        };

        /// <summary>Whether a merge of this tier gets the heavy feedback: the shockwave ring, extra particles and the shake.</summary>
        public static bool IsHeavy(ScoreTier tier, int heavyFromTier) => (int)tier >= heavyFromTier;

        /// <summary>How far, in cells, the grid ripple of this tier travels.</summary>
        public static float RippleReach(BoardStyle style, ScoreTier tier) => style.rippleReachCells * Strength(tier);

        /// <summary>How bright the grid ripple of this tier is, as a multiple of the line brightness.</summary>
        public static float RippleStrength(BoardStyle style, ScoreTier tier) => style.rippleStrength * Strength(tier);

        /// <summary>How many shaped particles a merge of this tier bursts into.</summary>
        public static int ParticleCount(BoardStyle style, ScoreTier tier) =>
            IsHeavy(tier, style.juiceHeavyFromTier) ? style.heavyParticleCount : style.particleCount;

        /// <summary>Length of the haptic pulse for this tier, in milliseconds (between the light and the strong value).</summary>
        public static int HapticMilliseconds(BoardStyle style, ScoreTier tier) =>
            Mathf.RoundToInt(Mathf.Lerp(style.hapticLightMilliseconds, style.hapticStrongMilliseconds, StrengthRamp(tier)));

        /// <summary>Amplitude (1..255) of the haptic pulse for this tier.</summary>
        public static int HapticAmplitude(BoardStyle style, ScoreTier tier) =>
            Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(style.hapticLightAmplitude, style.hapticStrongAmplitude, StrengthRamp(tier))), 1, 255);

        // Strength rescaled so the lowest tier is 0 and the highest 1.
        static float StrengthRamp(ScoreTier tier) => Mathf.InverseLerp(Strength(ScoreTier.Tier1), 1f, Strength(tier));
    }
}
