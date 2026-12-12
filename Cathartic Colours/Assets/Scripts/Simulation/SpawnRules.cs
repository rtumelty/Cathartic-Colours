using Unity.Collections;
using Unity.Mathematics;

namespace Simulation
{
    /// <summary>Which spawn rule a game uses. Held in <see cref="GameRules"/>, never saved.</summary>
    public enum SpawnRuleKind : byte
    {
        /// <summary>
        /// Before CC-007 the only rule (then <c>UniformPrimary</c>). Indicators are wildcards that draw PrimaryA, PrimaryB or
        /// PrimaryC when they resolve; a new indicator appears after every move. No mode uses it since CC-007.
        /// </summary>
        WildcardPrimary = 0,

        /// <summary>The spawn toggle off: indicators already on the board still resolve, no new ones appear.</summary>
        None = 1,

        /// <summary>
        /// The default since CC-007: a new indicator's colour (PrimaryA, PrimaryB or PrimaryC) is decided when it's placed, so the
        /// player sees what's coming; it resolves into that colour with no draw.
        /// </summary>
        PreviewedPrimary = 2
    }

    /// <summary>
    /// A spawn rule: turns indicators into blocks after the slide, and places new indicators after the grid change
    /// (ADR-005). A rule owns every random draw it makes, in a documented order. Changing that order changes
    /// replays and resumed games, so it needs new recorded-game hashes (CC-008.1) and a deliberate decision.
    /// </summary>
    public interface ISpawnRule
    {
        /// <summary>Phase 2: turns every indicator on the board into a block.</summary>
        void ResolveIndicators(in GameRules rules, ref BoardState board, ref Random random, NativeList<SimEvent> events);

        /// <summary>Phase 4: places new indicators. Returns true when a spawn was due but the board had no room.</summary>
        bool Spawn(in GameRules rules, ref BoardState board, ref Random random, NativeList<SimEvent> events);
    }

    /// <summary>
    /// The default spawn rule of all three modes (CC-007). Draw order in <see cref="Spawn"/>: one
    /// <c>NextInt(0, emptyCount)</c> picking the new indicator's cell among the empty cells counted in index order
    /// (x + y * Width), then one <c>NextInt(0, 3)</c> for its colour (0 PrimaryA, 1 PrimaryB, 2 PrimaryC). Nothing is drawn when
    /// no cell is empty. <see cref="ResolveIndicators"/> draws nothing for a decided indicator; a wildcard on the
    /// board (a game saved before CC-007) still draws its colour as in <see cref="WildcardPrimarySpawn"/>.
    /// </summary>
    public struct PreviewedPrimarySpawn : ISpawnRule
    {
        public void ResolveIndicators(in GameRules rules, ref BoardState board, ref Random random, NativeList<SimEvent> events) =>
            SpawnRules.ResolveEach(rules, ref board, ref random, events);

        public bool Spawn(in GameRules rules, ref BoardState board, ref Random random, NativeList<SimEvent> events)
        {
            int index = SpawnRules.PickEmptyCell(ref board, ref random);
            if (index < 0)
                return true;

            var color = SpawnRules.DecideColor(rules, board, index, ref random);
            SpawnRules.Place(ref board, index, Block.IndicatorOf(color), events);
            return false;
        }
    }

    /// <summary>
    /// The spawn rule before CC-007, kept for future modes and levels (CC-007 D2). Draw order: one
    /// <c>NextInt(0, 3)</c> per wildcard indicator, in cell index order (0 PrimaryA, 1 PrimaryB, 2 PrimaryC); then one
    /// <c>NextInt(0, emptyCount)</c> picking the new indicator's cell among the empty cells counted in index order
    /// (x + y * Width). The new indicator is a All wildcard. Nothing is drawn for the spawn when no cell is empty
    /// (CC-006.4, CC-020, CC-021). Its recorded games were recorded anew with valid moves only in CC-061.
    /// </summary>
    public struct WildcardPrimarySpawn : ISpawnRule
    {
        public void ResolveIndicators(in GameRules rules, ref BoardState board, ref Random random, NativeList<SimEvent> events) =>
            SpawnRules.ResolveEach(rules, ref board, ref random, events);

        public bool Spawn(in GameRules rules, ref BoardState board, ref Random random, NativeList<SimEvent> events)
        {
            int index = SpawnRules.PickEmptyCell(ref board, ref random);
            if (index < 0)
                return true;

            SpawnRules.Place(ref board, index, Block.Indicator, events);
            return false;
        }
    }

    /// <summary>
    /// The spawn toggle off (<c>GameConfiguration.spawnNextColourSystem</c> false). Indicators already on the board
    /// still resolve, decided or wildcard, as in the other rules. Nothing new is placed and nothing more is drawn.
    /// </summary>
    public struct NoSpawn : ISpawnRule
    {
        public void ResolveIndicators(in GameRules rules, ref BoardState board, ref Random random, NativeList<SimEvent> events) =>
            SpawnRules.ResolveEach(rules, ref board, ref random, events);

        public bool Spawn(in GameRules rules, ref BoardState board, ref Random random, NativeList<SimEvent> events) => false;
    }

    /// <summary>
    /// Calls the spawn rule a <see cref="SpawnRuleKind"/> names, and holds the steps the rules share. Unknown kinds
    /// use <see cref="PreviewedPrimarySpawn"/>.
    /// </summary>
    public static class SpawnRules
    {
        public static void ResolveIndicators(in GameRules rules, ref BoardState board, ref Random random,
            NativeList<SimEvent> events)
        {
            switch (rules.Spawn)
            {
                case SpawnRuleKind.None:
                    new NoSpawn().ResolveIndicators(rules, ref board, ref random, events);
                    break;
                case SpawnRuleKind.WildcardPrimary:
                    new WildcardPrimarySpawn().ResolveIndicators(rules, ref board, ref random, events);
                    break;
                default:
                    new PreviewedPrimarySpawn().ResolveIndicators(rules, ref board, ref random, events);
                    break;
            }
        }

        public static bool Spawn(in GameRules rules, ref BoardState board, ref Random random, NativeList<SimEvent> events)
        {
            switch (rules.Spawn)
            {
                case SpawnRuleKind.None: return new NoSpawn().Spawn(rules, ref board, ref random, events);
                case SpawnRuleKind.WildcardPrimary: return new WildcardPrimarySpawn().Spawn(rules, ref board, ref random, events);
                default: return new PreviewedPrimarySpawn().Spawn(rules, ref board, ref random, events);
            }
        }

        /// <summary>
        /// The indicator a new game starts with (CC-007 D4) at <paramref name="cellIndex"/>: decided with one
        /// <see cref="DecideColor"/> draw (the game's colour policy), except under
        /// <see cref="SpawnRuleKind.WildcardPrimary"/>, which starts with a wildcard and draws nothing. With the
        /// spawn toggle off the first indicator is still decided, since the default rule is the previewed one.
        /// </summary>
        public static Block FirstIndicator(in GameRules rules, in BoardState board, int cellIndex, ref Random random)
        {
            if (rules.Spawn == SpawnRuleKind.WildcardPrimary)
                return Block.Indicator;
            return Block.IndicatorOf(DecideColor(rules, board, cellIndex, ref random));
        }

        /// <summary>
        /// The colour of a primary spawn at <paramref name="cellIndex"/>, from the game's colour policy
        /// (<see cref="SpawnColorPolicies"/>). Under the uniform policy: one <c>NextInt(0, 3)</c>, 0 PrimaryA, 1 PrimaryB, 2 PrimaryC.
        /// </summary>
        public static BlockColor DecideColor(in GameRules rules, in BoardState board, int cellIndex, ref Random random) =>
            SpawnColorPolicies.Decide(rules, board, cellIndex, ref random);

        /// <summary>
        /// Turns every indicator into a Small block, in cell index order: a decided one becomes its colour with no
        /// draw, a wildcard draws one <see cref="DecideColor"/> for its own cell.
        /// </summary>
        internal static void ResolveEach(in GameRules rules, ref BoardState board, ref Random random, NativeList<SimEvent> events)
        {
            for (int i = 0; i < board.Cells.Length; i++)
            {
                var cell = board.Cells[i];
                if (!cell.IsIndicator)
                    continue;

                var color = cell.IsWildcardIndicator ? DecideColor(rules, board, i, ref random) : cell.Color;
                board.Cells[i] = Block.Of(color, BlockSize.Small);
                events.Add(new SimEvent
                {
                    Type = SimEventType.IndicatorResolved,
                    Position = new int2(i % board.Width, i / board.Width),
                    Color = color,
                    Size = BlockSize.Small
                });
            }
        }

        /// <summary>One <c>NextInt(0, emptyCount)</c> over the empty cells in index order; -1, with no draw, when none is empty.</summary>
        internal static int PickEmptyCell(ref BoardState board, ref Random random)
        {
            int emptyCount = board.CountEmpty();
            if (emptyCount == 0)
                return -1;

            int pick = random.NextInt(0, emptyCount);
            for (int i = 0; i < board.Cells.Length; i++)
            {
                if (!board.Cells[i].IsEmpty)
                    continue;
                if (pick-- > 0)
                    continue;
                return i;
            }
            return -1;
        }

        internal static void Place(ref BoardState board, int index, Block indicator, NativeList<SimEvent> events)
        {
            board.Cells[index] = indicator;
            events.Add(new SimEvent
            {
                Type = SimEventType.IndicatorSpawned,
                Position = new int2(index % board.Width, index / board.Width),
                Color = indicator.Color,
                Size = BlockSize.Small
            });
        }
    }
}
