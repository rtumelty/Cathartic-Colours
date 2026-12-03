using Unity.Mathematics;

namespace Simulation
{
    /// <summary>
    /// Which spawn colour policy a game uses: the rule family that decides which colour a spawn gets, separate from
    /// the spawn rule that decides where and when (CC-035). Held in <see cref="GameRules"/>, never saved.
    /// </summary>
    public enum SpawnColorPolicyKind : byte
    {
        /// <summary>One <c>NextInt(0, 3)</c>: Red, Green or Blue with equal odds. Every mode used it before CC-035.</summary>
        Uniform = 0

        // NeedBiased comes in CC-035.3.
    }

    /// <summary>
    /// The settings of the spawn colour policies. Empty for now: filled in by CC-035.3; copied from the mode's
    /// profile, never saved.
    /// </summary>
    public struct SpawnBias
    {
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
    /// The colour policy of every mode so far. Exactly one draw: <c>NextInt(0, 3)</c>, 0 Red, 1 Green, 2 Blue. It
    /// ignores the board.
    /// </summary>
    public struct UniformColorPolicy : ISpawnColorPolicy
    {
        public BlockColor Decide(in BoardState board, int cellIndex, in GameRules rules, ref Random random) =>
            SpawnColorPolicies.PrimaryFromIndex(random.NextInt(0, 3));
    }

    /// <summary>Calls the colour policy a <see cref="SpawnColorPolicyKind"/> names. Unknown kinds use <see cref="UniformColorPolicy"/>.</summary>
    public static class SpawnColorPolicies
    {
        /// <summary>Decides the colour of a spawn at <paramref name="cellIndex"/> under <c>rules.SpawnColor</c>.</summary>
        public static BlockColor Decide(in GameRules rules, in BoardState board, int cellIndex, ref Random random)
        {
            switch (rules.SpawnColor)
            {
                case SpawnColorPolicyKind.Uniform:
                default: return new UniformColorPolicy().Decide(board, cellIndex, rules, ref random);
            }
        }

        /// <summary>0 Red, 1 Green, anything else Blue.</summary>
        internal static BlockColor PrimaryFromIndex(int index)
        {
            switch (index)
            {
                case 0: return BlockColor.Red;
                case 1: return BlockColor.Green;
                default: return BlockColor.Blue;
            }
        }
    }
}
