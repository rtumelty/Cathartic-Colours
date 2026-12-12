// Recorded games (CC-008.1): plays seeded random games through the simulation and reduces each to a
// move count and a 64-bit hash of everything observable (boards, results, events, random state).
// The committed results in RecordedGames/recorded-games.txt pin today's behaviour exactly, so a refactor
// of the step code can prove it changed nothing. See docs/wiki/systems/merge-rules.md.
using Unity.Collections;
using Unity.Mathematics;
using Random = Unity.Mathematics.Random;

namespace Simulation.Tests
{
    /// <summary>
    /// Which spawn rule a recorded game uses (CC-007). The wildcard games use the spawn rule from before CC-007; the
    /// previewed games use today's default spawn rule. Both were recorded anew with valid moves only in CC-061.
    /// </summary>
    public enum RecordedSpawn
    {
        /// <summary><see cref="SpawnRuleKind.WildcardPrimary"/>, starting with a wildcard (recorded as "spawnOn" before CC-007).</summary>
        WildcardOn,
        /// <summary>The spawn toggle off, starting with a wildcard (recorded as "spawnOff" before CC-007).</summary>
        WildcardOff,
        /// <summary><see cref="SpawnRuleKind.PreviewedPrimary"/>, starting with a decided indicator.</summary>
        PreviewedOn,
        /// <summary>The spawn toggle off, starting with a decided indicator.</summary>
        PreviewedOff,
        /// <summary>
        /// <see cref="SpawnRuleKind.PreviewedPrimary"/> with the need-biased colour policy and the test profile
        /// <see cref="RecordedGames.TestBias"/> (CC-035.3), starting with a decided indicator.
        /// </summary>
        BiasedOn
    }

    internal struct RecordedGame
    {
        public int Moves;
        public ulong Hash;
    }

    internal static class RecordedGames
    {
        public const int BoardSize = 6;
        public const int MaxMoves = 300;
        public const int SeedCount = 50;
        public const int StartingBlocks = 12;
        public const string RelativePath = "Tests/EditMode/RecordedGames/recorded-games.txt";

        static readonly int2[] Directions = { new int2(1, 0), new int2(-1, 0), new int2(0, 1), new int2(0, -1) };

        static readonly BlockColor[] StartColors =
        {
            BlockColor.PrimaryA, BlockColor.PrimaryB, BlockColor.PrimaryC,
            BlockColor.MixAB, BlockColor.MixAC, BlockColor.MixBC
        };

        static readonly BlockSize[] StartSizes = { BlockSize.Small, BlockSize.Medium, BlockSize.Large };

        /// <summary>
        /// THE SEAM: the only place the recorded games call the step code. When the step API changes
        /// (CC-008.2), retarget this one method; the recorded hashes must stay the same.
        /// </summary>
        public static StepResult StepOnce(GameMode mode, ref BoardState board, int2 dir, RecordedSpawn spawn,
            ref Random random, NativeList<SimEvent> events)
        {
            return BoardSimulation.Step(ref board, dir, RulesFor(mode, spawn), ref random, events);
        }

        /// <summary>The game's rules: the mode's own, with the wildcard spawn rule swapped in for the wildcard games.</summary>
        public static GameRules RulesFor(GameMode mode, RecordedSpawn spawn)
        {
            var settings = StepSettings.Default;
            settings.SpawnEnabled = spawn == RecordedSpawn.WildcardOn || spawn == RecordedSpawn.PreviewedOn ||
                                    spawn == RecordedSpawn.BiasedOn;
            var rules = GameRules.For(mode, settings);
            if (spawn == RecordedSpawn.WildcardOn)
                rules.Spawn = SpawnRuleKind.WildcardPrimary;
            if (spawn == RecordedSpawn.BiasedOn)
            {
                rules.SpawnColor = SpawnColorPolicyKind.NeedBiased;
                rules.Bias = SpawnBias.Create(TestBias);
            }
            return rules;
        }

        /// <summary>
        /// The need-biased test profile of the biased recorded games (CC-035.3). Not a tuned profile: chosen so a
        /// 6x6 game passes through the comfort side, the even band and the help side. Changing it changes their hashes.
        /// </summary>
        public static SpawnBiasSettings TestBias => new SpawnBiasSettings
        {
            Need = NeedSettings.Default,
            Danger = DangerSettings.Default,
            HelpThreshold = 30,
            HelpExponent = 1.5f,
            HelpCap = 60,
            ComfortEnabled = true,
            ComfortThreshold = 25,
            ComfortExponent = 1f,
            ComfortCap = 30
        };

        public static RecordedGame PlayGame(GameMode mode, RecordedSpawn spawn, uint seed)
        {
            // Game randomness (spawn rolls) and setup randomness (start board, move choice) are separate
            // streams, so choosing moves never consumes game draws.
            var random = new Random(seed);
            var setup = new Random(seed * 7919u + 1u);

            var board = new BoardState(BoardSize, BoardSize, Allocator.Temp);
            var events = new NativeList<SimEvent>(64, Allocator.Temp);
            try
            {
                FillStartingBoard(ref board, ref setup);
                if (spawn == RecordedSpawn.PreviewedOn || spawn == RecordedSpawn.PreviewedOff || spawn == RecordedSpawn.BiasedOn)
                    DecideStartingIndicator(ref board, RulesFor(mode, spawn), ref random);

                ulong hash = Fnv.Offset;
                hash = Fnv.Add(hash, seed);
                HashBoard(ref hash, board);

                int moves = 0;
                var valid = new NativeList<int2>(4, Allocator.Temp);
                for (int i = 0; i < MaxMoves; i++)
                {
                    // Only moves that change the board (CC-061 D3): no recorded game relies on a swipe that slides
                    // and merges nothing. One setup draw picks among them.
                    ValidDirections(mode, board, spawn, random, valid);
                    if (valid.Length == 0)
                        break;
                    var dir = valid[setup.NextInt(0, valid.Length)];
                    events.Clear();
                    var result = StepOnce(mode, ref board, dir, spawn, ref random, events);
                    if (!result.Accepted)
                        break;
                    moves++;

                    hash = Fnv.Add(hash, i);
                    hash = Fnv.Add(hash, dir.x);
                    hash = Fnv.Add(hash, dir.y);
                    hash = Fnv.Add(hash, result.Accepted ? 1 : 0);
                    hash = Fnv.Add(hash, result.ScoreDelta);
                    hash = Fnv.Add(hash, result.GameOver ? 1 : 0);
                    hash = Fnv.Add(hash, result.SpawnFailed ? 1 : 0);
                    HashBoard(ref hash, board);
                    hash = Fnv.Add(hash, random.state);
                    hash = Fnv.Add(hash, events.Length);
                    for (int e = 0; e < events.Length; e++)
                        HashEvent(ref hash, events[e]);

                    if (result.GameOver)
                        break;
                }
                valid.Dispose();

                return new RecordedGame { Moves = moves, Hash = hash };
            }
            finally
            {
                events.Dispose();
                board.Dispose();
            }
        }

        /// <summary>
        /// The directions, in <see cref="Directions"/> order, in which at least one block slides or merges. Found by
        /// stepping a copy of the board with a copy of the random state and looking for a Moved or Merged event, so it
        /// doesn't depend on how the step treats a move that changes nothing.
        /// </summary>
        static void ValidDirections(GameMode mode, in BoardState board, RecordedSpawn spawn, Random random,
            NativeList<int2> valid)
        {
            valid.Clear();
            var trialEvents = new NativeList<SimEvent>(32, Allocator.Temp);
            foreach (var dir in Directions)
            {
                var trial = board.Clone(Allocator.Temp);
                var trialRandom = random;
                trialEvents.Clear();
                StepOnce(mode, ref trial, dir, spawn, ref trialRandom, trialEvents);
                for (int e = 0; e < trialEvents.Length; e++)
                {
                    var type = trialEvents[e].Type;
                    if (type == SimEventType.Moved || type == SimEventType.Merged)
                    {
                        valid.Add(dir);
                        break;
                    }
                }
                trial.Dispose();
            }
            trialEvents.Dispose();
        }

        static void FillStartingBoard(ref BoardState board, ref Random setup)
        {
            int cellCount = board.Cells.Length;
            for (int placed = 0; placed < StartingBlocks;)
            {
                int index = setup.NextInt(0, cellCount);
                if (!board.Cells[index].IsEmpty)
                    continue;
                board.Cells[index] = Block.Of(StartColors[setup.NextInt(0, StartColors.Length)],
                    StartSizes[setup.NextInt(0, StartSizes.Length)]);
                placed++;
            }

            while (true)
            {
                int index = setup.NextInt(0, cellCount);
                if (!board.Cells[index].IsEmpty)
                    continue;
                board.Cells[index] = Block.Indicator;
                break;
            }
        }

        /// <summary>The previewed games start like a new game since CC-007: the indicator's colour is drawn from the game's random state.</summary>
        static void DecideStartingIndicator(ref BoardState board, in GameRules rules, ref Random random)
        {
            for (int i = 0; i < board.Cells.Length; i++)
                if (board.Cells[i].IsIndicator)
                    board.Cells[i] = SpawnRules.FirstIndicator(rules, board, i, ref random);
        }

        static void HashBoard(ref ulong hash, BoardState board)
        {
            for (int i = 0; i < board.Cells.Length; i++)
            {
                var b = board.Cells[i];
                hash = Fnv.Add(hash, (int)b.Color);
                hash = Fnv.Add(hash, (int)b.Size);
                hash = Fnv.Add(hash, b.IsIndicator ? 1 : 0);
            }
        }

        static void HashEvent(ref ulong hash, SimEvent e)
        {
            hash = Fnv.Add(hash, (int)e.Type);
            hash = Fnv.Add(hash, e.From.x);
            hash = Fnv.Add(hash, e.From.y);
            hash = Fnv.Add(hash, e.Position.x);
            hash = Fnv.Add(hash, e.Position.y);
            hash = Fnv.Add(hash, (int)e.Color);
            hash = Fnv.Add(hash, (int)e.Size);
            hash = Fnv.Add(hash, (int)e.MoverSize);
            hash = Fnv.Add(hash, (int)e.Tier);
            hash = Fnv.Add(hash, e.Points);
            hash = Fnv.Add(hash, e.DestroysBoth ? 1 : 0);
        }

        /// <summary>FNV-1a, 64-bit, fed four bytes at a time (little endian) from explicit field values.</summary>
        static class Fnv
        {
            public const ulong Offset = 14695981039346656037UL;
            const ulong Prime = 1099511628211UL;

            public static ulong Add(ulong hash, int value) => Add(hash, unchecked((uint)value));

            public static ulong Add(ulong hash, uint value)
            {
                for (int i = 0; i < 4; i++)
                {
                    hash ^= (value >> (i * 8)) & 0xFFu;
                    hash *= Prime;
                }
                return hash;
            }
        }
    }
}
