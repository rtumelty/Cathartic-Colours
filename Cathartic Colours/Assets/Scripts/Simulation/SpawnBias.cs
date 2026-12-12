using Unity.Collections;
using Unity.Mathematics;

namespace Simulation
{
    /// <summary>
    /// The values a mode's spawn bias profile sets (CC-035 D5, D7, D8), before the curves are built. Percentages are
    /// whole numbers 0 to 100; exponents are the <c>y</c> of the <c>x^y</c> curves.
    /// </summary>
    public struct SpawnBiasSettings
    {
        public NeedSettings Need;
        public DangerSettings Danger;

        /// <summary>The lean towards need starts above this danger.</summary>
        public int HelpThreshold;
        public float HelpExponent;
        /// <summary>The largest share of a draw that goes by need, in percent. The rest is an even split.</summary>
        public int HelpCap;

        /// <summary>The two-way side (D7): below <see cref="ComfortThreshold"/> danger, lean away from need.</summary>
        public bool ComfortEnabled;
        public int ComfortThreshold;
        public float ComfortExponent;
        public int ComfortCap;
    }

    /// <summary>
    /// The colour policy's settings as the game uses them: the profile's values plus two strength curves, built once
    /// with <see cref="Create"/> when a game starts or resumes, so a move does no floating-point maths (D6). Unmanaged
    /// and Burst-compatible. Never saved. A default value has no curves and gives an even split.
    /// </summary>
    public struct SpawnBias
    {
        /// <summary>Danger runs 0 to 100, so each curve has 101 steps.</summary>
        public const int CurveSteps = 101;

        /// <summary>Strengths are in per-mille: 1000 means every draw goes by need.</summary>
        public const int Full = 1000;

        public SpawnBiasSettings Settings;

        /// <summary>
        /// Both curves in one fixed list (512 bytes, 202 of its 254 slots): help strength per danger at 0..100, then
        /// comfort strength per danger at 101..201, in per-mille. Read through <see cref="HelpStrength"/> and
        /// <see cref="ComfortStrength"/>.
        /// </summary>
        public FixedList512Bytes<ushort> Curves;

        /// <summary>True once <see cref="Create"/> has built the curves. A default value has none.</summary>
        public bool HasCurves => Curves.Length == 2 * CurveSteps;

        /// <summary>Help strength at <paramref name="danger"/>, per-mille: 0 at or below the threshold, then <c>cap × x^y</c>.</summary>
        public int HelpStrength(int danger) => HasCurves ? Curves[math.clamp(danger, 0, 100)] : 0;

        /// <summary>Comfort strength at <paramref name="danger"/>, per-mille: <c>cap × x^y</c> below the comfort threshold, else 0.</summary>
        public int ComfortStrength(int danger) => HasCurves ? Curves[CurveSteps + math.clamp(danger, 0, 100)] : 0;

        /// <summary>
        /// Builds the curves. Help at danger <c>d</c> above threshold <c>T</c>: <c>cap × ((d − T) / (100 − T))^y</c>.
        /// Comfort at <c>d</c> below threshold <c>C</c>: <c>cap × ((C − d) / C)^y</c>. Rounded to the nearest
        /// per-mille. Percentages are clamped to 0..100 and exponents below 0 count as 0.
        /// </summary>
        public static SpawnBias Create(in SpawnBiasSettings settings)
        {
            var bias = new SpawnBias { Settings = settings };
            int helpThreshold = math.clamp(settings.HelpThreshold, 0, 100);
            int helpCap = math.clamp(settings.HelpCap, 0, 100);
            int comfortThreshold = math.clamp(settings.ComfortThreshold, 0, 100);
            int comfortCap = settings.ComfortEnabled ? math.clamp(settings.ComfortCap, 0, 100) : 0;

            for (int d = 0; d < CurveSteps; d++)
            {
                int help = 0;
                if (d > helpThreshold)
                    help = Strength(helpCap, (d - helpThreshold) / (double)(100 - helpThreshold), settings.HelpExponent);
                bias.Curves.Add((ushort)help);
            }
            for (int d = 0; d < CurveSteps; d++)
            {
                int comfort = 0;
                if (d < comfortThreshold)
                    comfort = Strength(comfortCap, (comfortThreshold - d) / (double)comfortThreshold, settings.ComfortExponent);
                bias.Curves.Add((ushort)comfort);
            }
            return bias;
        }

        private static int Strength(int capPercent, double x, float exponent)
        {
            double y = math.max(0.0, exponent);
            double value = capPercent * 10.0 * math.pow(x, y);
            return math.clamp((int)math.floor(value + 0.5), 0, Full);
        }

        /// <summary>
        /// Whole-number weights for (PrimaryA, PrimaryB, PrimaryC) at <paramref name="danger"/> (0..100) and
        /// <paramref name="need"/> (from <see cref="SpawnNeed"/>). With help strength <c>s</c> (per-mille), each
        /// colour's probability is <c>(1 − s)/3 + s × need share</c>. Below the comfort threshold, with comfort
        /// strength <c>c</c>, it is <c>(1 − c)/3 + c × (total − need) / (2 × total)</c>, which leans away from need.
        /// Help wins where both apply. With no need, no strength, or no curves, the weights are (1, 1, 1): exactly
        /// the uniform draw.
        /// </summary>
        public int3 Weights(int3 need, int danger)
        {
            need = math.max(need, int3.zero);
            int total = need.x + need.y + need.z;
            if (total <= 0 || !HasCurves)
                return new int3(1);

            int s = HelpStrength(danger);
            if (s > 0)
                return new int3(Full - s) * total + 3 * s * need;

            int c = ComfortStrength(danger);
            if (c > 0)
                return new int3(2 * (Full - c) * total) + 3 * c * (new int3(total) - need);

            return new int3(1);
        }
    }
}
