// The game runner of the spawn tuning tool (CC-035.4): plays seeded games on the pure simulation with the greedy bot
// and measures what the spawn colour policy saw.
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using Unity.Mathematics;
using Random = Unity.Mathematics.Random;

namespace Simulation.Tests
{
    internal enum GameEnd
    {
        GameOver,
        NoValidMove,
        MoveCap,
        Rejected
    }

    /// <summary>What to play: a mode, a profile and a seed (non-zero), on a board of the mode's real size unless overridden.</summary>
    internal struct GameSpec
    {
        public GameMode Mode;
        public SpawnTuningProfile Profile;
        public uint Seed;
        public int Width;
        public int Height;
        public int MoveCap;
    }

    /// <summary>The measures of one game.</summary>
    internal sealed class GameResult
    {
        public GameMode Mode;
        public string Profile;
        public uint Seed;
        public int Moves;
        public int Score;
        public GameEnd End;
        /// <summary>The most spawns in a row that were not the colour the board needed most.</summary>
        public int LongestDrought;
        public int Spawns;
        /// <summary>Spawns made with help at least <see cref="SpawnTuningRunner.NearCapShare"/> percent of its maximum. The maximum itself needs 100% danger, a full board with no merges, so it is almost never reached.</summary>
        public int SpawnsAtCap;
        /// <summary>The sum of the danger the policy saw at each spawn, for the mean.</summary>
        public long DangerSum;
        public int SpawnsWithHelp;
        /// <summary>Game over with one block colour at least <see cref="SpawnTuningRunner.DominantShare"/> percent of the blocks.</summary>
        public bool HopelessDominant;
        /// <summary>A hash of the directions played, and the final board as text, for comparing two games.</summary>
        public ulong MoveHash;
        public string FinalBoard;
    }

    internal static class SpawnTuningRunner
    {
        public const int DefaultMoveCap = 1000;

        /// <summary>A game that ends by game over counts as hopeless-dominant when its commonest block colour is at least this percent of the blocks.</summary>
        public const int DominantShare = 50;

        /// <summary>A spawn counts as near the cap when its help strength is at least this percent of the curve's maximum.</summary>
        public const int NearCapShare = 75;

        /// <summary>The real board size of a mode (the grid sizes of the game configuration).</summary>
        public static int2 BoardSizeFor(GameMode mode) =>
            mode == GameMode.ColorMerge ? new int2(4, 4) : new int2(6, 6);

        public static GameSpec SpecFor(GameMode mode, SpawnTuningProfile profile, uint seed, int moveCap = DefaultMoveCap)
        {
            var size = BoardSizeFor(mode);
            return new GameSpec { Mode = mode, Profile = profile, Seed = seed, Width = size.x, Height = size.y, MoveCap = moveCap };
        }

        /// <summary>Plays one game with the rules the profile builds for the mode.</summary>
        public static GameResult PlayGame(in GameSpec spec) => PlayGame(spec, spec.Profile.BuildRules(spec.Mode));

        /// <summary>Plays one game with the given rules; the profile only supplies the measurement settings and the name.</summary>
        public static GameResult PlayGame(in GameSpec spec, in GameRules rules)
        {
            if (spec.Seed == 0)
                throw new ArgumentException("A seed must not be 0.", nameof(spec));

            var random = new Random(spec.Seed);
            uint botSeed = spec.Seed * 7919u + 1u;
            var botRandom = new Random(botSeed == 0 ? 1u : botSeed);

            var needSettings = spec.Profile.MeasureNeed;
            var dangerSettings = spec.Profile.MeasureDanger;
            int helpMax = rules.Bias.HelpStrength(100);

            var result = new GameResult { Mode = spec.Mode, Profile = spec.Profile.Name, Seed = spec.Seed };
            var board = new BoardState(spec.Width, spec.Height, Allocator.Persistent);
            var events = new NativeList<SimEvent>(64, Allocator.Persistent);
            var scratch = new NativeList<SimEvent>(64, Allocator.Persistent);
            try
            {
                // A new game: an empty board and the first indicator in the centre cell (NewGameSetup).
                int centre = spec.Width / 2 + spec.Height / 2 * spec.Width;
                var first = SpawnRules.FirstIndicator(rules, board, centre, ref random);
                board.Cells[centre] = first;

                var tracker = new Tracker();
                if (first.IsIndicator && !first.IsWildcardIndicator)
                    tracker.Record(rules, board, centre, first.Color, needSettings, dangerSettings, helpMax);

                ulong moveHash = 14695981039346656037UL;
                GameEnd end = GameEnd.MoveCap;
                bool gameOver = false;
                int moves = 0;

                // A board of only indicators settles by itself, as BoardStepSystem does: the first indicator becomes
                // a block and the next one is placed, without counting a move.
                if (BoardSimulation.HasOnlyIndicators(board))
                {
                    events.Clear();
                    var settle = BoardSimulation.Settle(ref board, rules, ref random, events);
                    tracker.RecordSpawns(events, rules, board, needSettings, dangerSettings, helpMax);
                    if (settle.GameOver)
                    {
                        end = GameEnd.GameOver;
                        gameOver = true;
                    }
                }

                while (!gameOver && moves < spec.MoveCap)
                {
                    if (!GreedyBot.TryChoose(rules, board, random, ref botRandom, scratch, out int2 dir))
                    {
                        end = GameEnd.NoValidMove;
                        break;
                    }

                    events.Clear();
                    var step = BoardSimulation.Step(ref board, dir, rules, ref random, events);
                    if (!step.Accepted)
                    {
                        end = GameEnd.Rejected;
                        break;
                    }
                    moves++;
                    result.Score += step.ScoreDelta;
                    moveHash = (moveHash ^ (uint)(dir.x + 2 + 4 * (dir.y + 2))) * 1099511628211UL;

                    tracker.RecordSpawns(events, rules, board, needSettings, dangerSettings, helpMax);

                    if (step.GameOver)
                    {
                        end = GameEnd.GameOver;
                        gameOver = true;
                        break;
                    }
                }

                result.Moves = moves;
                result.End = end;
                result.LongestDrought = tracker.LongestDrought;
                result.Spawns = tracker.Spawns;
                result.SpawnsAtCap = tracker.AtCap;
                result.SpawnsWithHelp = tracker.WithHelp;
                result.DangerSum = tracker.DangerSum;
                result.HopelessDominant = gameOver && IsDominant(board);
                result.MoveHash = moveHash;
                result.FinalBoard = BoardText(board);
                return result;
            }
            finally
            {
                scratch.Dispose();
                events.Dispose();
                board.Dispose();
            }
        }

        /// <summary>Plays seeds 1..games of every mode and profile (the baseline is added first when missing).</summary>
        public static SpawnTuningRun RunAll(IList<GameMode> modes, IEnumerable<SpawnTuningProfile> profiles, int games,
            int moveCap = DefaultMoveCap, string profilesFile = "")
        {
            var run = new SpawnTuningRun
            {
                Modes = new List<GameMode>(modes),
                Profiles = SpawnTuningProfile.WithBaselineFirst(profiles),
                Games = games,
                MoveCap = moveCap,
                ProfilesFile = profilesFile,
                Results = new List<GameResult>()
            };
            foreach (var mode in run.Modes)
            foreach (var profile in run.Profiles)
            for (uint seed = 1; seed <= (uint)games; seed++)
                run.Results.Add(PlayGame(SpecFor(mode, profile, seed, moveCap)));
            return run;
        }

        static bool IsDominant(in BoardState board)
        {
            var counts = new Dictionary<BlockColor, int>();
            int blocks = 0;
            int most = 0;
            for (int i = 0; i < board.Cells.Length; i++)
            {
                var b = board.Cells[i];
                if (b.IsEmpty || b.IsIndicator)
                    continue;
                blocks++;
                counts.TryGetValue(b.Color, out int n);
                counts[b.Color] = ++n;
                if (n > most)
                    most = n;
            }
            return blocks > 0 && most * 100 >= DominantShare * blocks;
        }

        static string BoardText(in BoardState board)
        {
            var sb = new StringBuilder();
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                    sb.Append(board.Cells[x + y * board.Width]).Append(' ');
                sb.Append('\n');
            }
            return sb.ToString();
        }

        /// <summary>Counts spawns and measures what the policy saw at each: need, danger, help strength.</summary>
        sealed class Tracker
        {
            public int Spawns, AtCap, WithHelp, LongestDrought;
            public long DangerSum;
            int drought;

            /// <summary>Records every decided-colour spawn among the events of one step.</summary>
            public void RecordSpawns(NativeList<SimEvent> events, in GameRules rules, in BoardState board,
                in NeedSettings needSettings, in DangerSettings dangerSettings, int helpMax)
            {
                for (int e = 0; e < events.Length; e++)
                {
                    var ev = events[e];
                    if (ev.Type != SimEventType.IndicatorSpawned || ev.Color == BlockColor.All || ev.Color == BlockColor.None)
                        continue;
                    Record(rules, board, board.IndexOf(ev.Position), ev.Color, needSettings, dangerSettings, helpMax);
                }
            }

            public void Record(in GameRules rules, in BoardState board, int cell, BlockColor colour,
                in NeedSettings needSettings, in DangerSettings dangerSettings, int helpMax)
            {
                // The policy decided on the board without this indicator. Need ignores indicators, and danger counts them
                // as occupied, so clearing the one cell reproduces that board.
                var seen = board.Clone(Allocator.Temp);
                seen.Cells[cell] = Block.Empty;
                int3 need = SpawnNeed.Compute(rules, seen, cell, needSettings);
                int danger = BoardDanger.Percent(rules, seen, dangerSettings);
                seen.Dispose();

                Spawns++;
                DangerSum += danger;
                int help = rules.Bias.HelpStrength(danger);
                if (help > 0)
                {
                    WithHelp++;
                    if (help * 100 >= helpMax * NearCapShare)
                        AtCap++;
                }

                int most = MostNeeded(need);
                if (most < 0)
                    return;
                bool matched = (most == 0 && colour == BlockColor.PrimaryA) || (most == 1 && colour == BlockColor.PrimaryB) ||
                               (most == 2 && colour == BlockColor.PrimaryC);
                drought = matched ? 0 : drought + 1;
                if (drought > LongestDrought)
                    LongestDrought = drought;
            }

            /// <summary>0, 1 or 2 for the unique most-needed colour (Red, Yellow, Blue), or -1 when there is none.</summary>
            static int MostNeeded(int3 need)
            {
                int max = math.max(need.x, math.max(need.y, need.z));
                if (max <= 0)
                    return -1;
                int at = -1, count = 0;
                if (need.x == max) { at = 0; count++; }
                if (need.y == max) { at = 1; count++; }
                if (need.z == max) { at = 2; count++; }
                return count == 1 ? at : -1;
            }
        }
    }

    /// <summary>The games of one tuning run, with its parameters.</summary>
    internal sealed class SpawnTuningRun
    {
        public List<GameMode> Modes;
        public List<SpawnTuningProfile> Profiles;
        public int Games;
        public int MoveCap;
        public string ProfilesFile;
        public List<GameResult> Results;

        public List<GameResult> ResultsFor(GameMode mode, SpawnTuningProfile profile) =>
            Results.FindAll(r => r.Mode == mode && r.Profile == profile.Name);
    }
}
