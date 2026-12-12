using Unity.Mathematics;

namespace Simulation
{
    /// <summary>
    /// Which spawn colour policy a game uses: the rule family that decides which colour a spawn gets, separate from
    /// the spawn rule that decides where and when (CC-035). Held in <see cref="GameRules"/>, never saved.
    /// </summary>
    public enum SpawnColorPolicyKind : byte
    {
        /// <summary>One <c>NextInt(0, 3)</c>: PrimaryA, PrimaryB or PrimaryC with equal odds. Every mode used it before CC-035.</summary>
        Uniform = 0,

        /// <summary>
        /// Leans towards the colours the board needs as danger rises, capped, with an optional lean away while the
        /// player is comfortable (CC-035.3, <see cref="NeedBiasedColorPolicy"/>).
        /// </summary>
        NeedBiased = 1
    }

    /// <summary>
    /// A spawn colour policy: picks the colour of one spawn (ADR-005). <paramref name="cellIndex"/> is the cell that
    /// gets the colour (x + y * Width). A policy makes a fixed number of random draws, documented per policy; changing
    /// it changes replays and resumed games, so it needs new recorded-game hashes and a deliberate decision.
    /// </summary>
    public interface ISpawnColorPolicy
    {
        BlockColor Decide(in BoardState board, int cellIndex, in GameRules rules, ref Random random);
    }

    /// <summary>
    /// The colour policy of every mode so far. Exactly one draw: <c>NextInt(0, 3)</c>, 0 PrimaryA, 1 PrimaryB, 2 PrimaryC. It
    /// ignores the board.
    /// </summary>
    public struct UniformColorPolicy : ISpawnColorPolicy
    {
        public BlockColor Decide(in BoardState board, int cellIndex, in GameRules rules, ref Random random) =>
            SpawnColorPolicies.PrimaryFromIndex(random.NextInt(0, 3));
    }

    /// <summary>
    /// Leans spawn colours towards what the board needs as the player gets into danger (CC-035 D3-D7). Need from
    /// <see cref="SpawnNeed"/>, danger from <see cref="BoardDanger"/>, both with <c>rules.Bias.Settings</c>; whole-number
    /// weights from <see cref="SpawnBias.Weights"/>. Exactly one draw, whatever the weights: <c>NextInt(0, total)</c>,
    /// read as PrimaryA below the PrimaryA weight, PrimaryB below PrimaryA + PrimaryB, else PrimaryC. With even weights (1, 1, 1) that is the
    /// uniform draw exactly.
    /// </summary>
    public struct NeedBiasedColorPolicy : ISpawnColorPolicy
    {
        public BlockColor Decide(in BoardState board, int cellIndex, in GameRules rules, ref Random random)
        {
            int3 weights = SpawnColorPolicies.Weights(rules, board, cellIndex);
            int roll = random.NextInt(0, weights.x + weights.y + weights.z);
            if (roll < weights.x) return BlockColor.PrimaryA;
            if (roll < weights.x + weights.y) return BlockColor.PrimaryB;
            return BlockColor.PrimaryC;
        }
    }

    /// <summary>Calls the colour policy a <see cref="SpawnColorPolicyKind"/> names. Unknown kinds use <see cref="UniformColorPolicy"/>.</summary>
    public static class SpawnColorPolicies
    {
        /// <summary>Decides the colour of a spawn at <paramref name="cellIndex"/> under <c>rules.SpawnColor</c>.</summary>
        public static BlockColor Decide(in GameRules rules, in BoardState board, int cellIndex, ref Random random)
        {
            switch (rules.SpawnColor)
            {
                case SpawnColorPolicyKind.NeedBiased:
                    return new NeedBiasedColorPolicy().Decide(board, cellIndex, rules, ref random);
                case SpawnColorPolicyKind.Uniform:
                default: return new UniformColorPolicy().Decide(board, cellIndex, rules, ref random);
            }
        }

        /// <summary>
        /// The (PrimaryA, PrimaryB, PrimaryC) weights a spawn at <paramref name="cellIndex"/> would be drawn with: (1, 1, 1) under
        /// <see cref="SpawnColorPolicyKind.Uniform"/>, the need-biased weights under
        /// <see cref="SpawnColorPolicyKind.NeedBiased"/>. Draws nothing. For the policy, the state probe and tuning.
        /// </summary>
        public static int3 Weights(in GameRules rules, in BoardState board, int cellIndex)
        {
            if (rules.SpawnColor != SpawnColorPolicyKind.NeedBiased)
                return new int3(1);
            var settings = rules.Bias.Settings;
            int3 need = SpawnNeed.Compute(rules, board, cellIndex, settings.Need);
            int danger = BoardDanger.Percent(rules, board, settings.Danger);
            return rules.Bias.Weights(need, danger);
        }

        /// <summary>0 PrimaryA, 1 PrimaryB, anything else PrimaryC.</summary>
        internal static BlockColor PrimaryFromIndex(int index)
        {
            switch (index)
            {
                case 0: return BlockColor.PrimaryA;
                case 1: return BlockColor.PrimaryB;
                default: return BlockColor.PrimaryC;
            }
        }
    }
}
