// Test helpers for the CC-006.2 characterisation tests.
// Written from docs/wiki/systems/merge-rules.md and the CC-006.2 API contract, without reading the
// simulation implementation.
//
// Board notation (shared with the PlayMode driver through TestSupport.BoardNotation; as in the wiki worked examples): cells separated by spaces, rows separated by '|',
// the FIRST row listed is the TOP row (highest y), so x grows to the right and y grows upwards.
//   "."  empty cell
//   "i"  a wildcard indicator (Block.Indicator, Rainbow); "iR", "iY", "iB" a decided one (Block.IndicatorOf, CC-007)
//   "Rs" colour letter (R Y B O P G A) + size letter (s m l)
//   "?"  (expected boards only) a freshly resolved indicator: Small Red/Yellow/Blue, not an indicator
using System.Collections.Generic;
using NUnit.Framework;
using TestSupport;
using Unity.Collections;
using Unity.Mathematics;

namespace Simulation.Tests
{
    internal struct SpawnReplay
    {
        public bool Found;
        public int2 Cell;
        /// <summary>The colour drawn after the cell, when replaying a previewed spawn (CC-007); None otherwise.</summary>
        public BlockColor Color;
        public uint FinalState;
    }

    internal static class TestBoards
    {
        public static readonly int2 Right = new int2(1, 0);
        public static readonly int2 Left = new int2(-1, 0);
        public static readonly int2 Up = new int2(0, 1);
        public static readonly int2 Down = new int2(0, -1);

        public static StepSettings NoSpawn
        {
            get
            {
                var s = StepSettings.Default;
                s.SpawnEnabled = false;
                return s;
            }
        }

        public static StepSettings WithSpawn
        {
            get
            {
                var s = StepSettings.Default;
                s.SpawnEnabled = true;
                return s;
            }
        }

        public static char ColorLetter(BlockColor color) => BoardNotation.ColorLetter(color);

        public static char SizeLetter(BlockSize size) => BoardNotation.SizeLetter(size);

        static NotationCell ToCell(Block b)
        {
            if (b.IsEmpty) return NotationCell.Empty;
            if (b.IsWildcardIndicator) return NotationCell.Indicator;
            if (b.IsIndicator) return NotationCell.IndicatorOf(b.Color);
            return NotationCell.Of(b.Color, b.Size);
        }

        public static string FormatBlock(Block b) => BoardNotation.FormatCell(ToCell(b));

        public static Block ParseBlock(string token)
        {
            var cell = BoardNotation.ParseCell(token);
            if (cell.IsEmpty) return Block.Empty;
            if (cell.IsWildcardIndicator) return Block.Indicator;
            if (cell.IsIndicator) return Block.IndicatorOf(cell.Color);
            return Block.Of(cell.Color, cell.Size);
        }

        public static string Describe(Block b)
        {
            return b.Color + "/" + b.Size + (b.IsIndicator ? "/indicator" : "");
        }

        /// <summary>Parses the notation above into a new board (caller disposes).</summary>
        public static BoardState Parse(string text, Allocator allocator = Allocator.Persistent)
        {
            var tokens = BoardNotation.Tokens(text);
            int width = tokens.GetLength(0), height = tokens.GetLength(1);
            var board = new BoardState(width, height, allocator);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    board[x, y] = ParseBlock(tokens[x, y]);
            return board;
        }

        /// <summary>Formats a board in the notation above (top row first).</summary>
        public static string Format(in BoardState board)
        {
            var copy = board; // an 'in' parameter can't be captured by the lambda
            return BoardNotation.Format(copy.Width, copy.Height, (x, y) => ToCell(copy[x, y]));
        }

        public static bool IsResolvedPrimary(Block b) => BoardNotation.IsResolvedPrimary(ToCell(b));

        /// <summary>Asserts the board equals the expected notation ("?" = any resolved primary Small block).</summary>
        public static void AssertBoard(string expected, in BoardState actual, string message = null)
        {
            var rows = expected.Split('|');
            int height = rows.Length;
            Assert.AreEqual(height, actual.Height, "board height. " + message);
            for (int r = 0; r < height; r++)
            {
                var tokens = rows[r].Trim().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                Assert.AreEqual(tokens.Length, actual.Width, "board width. " + message);
                int y = height - 1 - r;
                for (int x = 0; x < tokens.Length; x++)
                {
                    var cell = actual[x, y];
                    if (tokens[x] == "?")
                    {
                        Assert.IsTrue(IsResolvedPrimary(cell),
                            "cell (" + x + "," + y + ") should be a resolved Small primary but was " + Describe(cell)
                            + ". Board: " + Format(actual) + ". " + message);
                    }
                    else
                    {
                        Assert.AreEqual(tokens[x], FormatBlock(cell),
                            "cell (" + x + "," + y + ") of expected '" + expected + "' vs actual '" + Format(actual) + "'. " + message);
                    }
                }
            }
        }

        public static int CountIndicators(in BoardState board)
        {
            int n = 0;
            for (int i = 0; i < board.Cells.Length; i++)
                if (!board.Cells[i].IsEmpty && board.Cells[i].IsIndicator) n++;
            return n;
        }

        public static int CountOccupied(in BoardState board)
        {
            int n = 0;
            for (int i = 0; i < board.Cells.Length; i++)
                if (!board.Cells[i].IsEmpty) n++;
            return n;
        }

        /// <summary>A board of alternating Rs/Gs ((x+y) even = Red) in which no two neighbours can merge in any mode.</summary>
        public static BoardState Checkerboard(int width, int height, Allocator allocator = Allocator.Persistent)
        {
            var board = new BoardState(width, height, allocator);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    board[x, y] = ((x + y) % 2 == 0) ? Block.Of(BlockColor.PrimaryA, BlockSize.Small)
                                                     : Block.Of(BlockColor.PrimaryB, BlockSize.Small);
            return board;
        }

        public static BlockColor ColorFromRoll(int roll)
        {
            switch (roll)
            {
                case 0: return BlockColor.PrimaryA;
                case 1: return BlockColor.PrimaryB;
                case 2: return BlockColor.PrimaryC;
                default: throw new System.ArgumentOutOfRangeException(nameof(roll));
            }
        }

        /// <summary>
        /// Replays the spawn of the spec from a fresh <c>Random(seed)</c>: first <paramref name="colourDraws"/>
        /// colour rolls (NextInt(0, 3)), then one draw NextInt(0, emptyCount) picking among the free cells in
        /// index order (x + y * width), then, when <paramref name="previewed"/> (the default rule since CC-007), one
        /// NextInt(0, 3) for the new indicator's colour. Found is false when there is no free cell (and nothing is drawn).
        /// </summary>
        public static SpawnReplay ReplaySpawn(uint seed, int width, int height, System.Func<int2, bool> isFree, int colourDraws = 0,
            bool previewed = false)
        {
            var r = new Unity.Mathematics.Random(seed);
            for (int i = 0; i < colourDraws; i++)
                r.NextInt(0, 3);

            var free = new List<int2>();
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    if (isFree(new int2(x, y))) free.Add(new int2(x, y));

            var res = new SpawnReplay();
            if (free.Count > 0)
            {
                res.Found = true;
                res.Cell = free[r.NextInt(0, free.Count)];
                if (previewed)
                    res.Color = ColorFromRoll(r.NextInt(0, 3));
            }
            res.FinalState = r.state;
            return res;
        }

        public static string DescribeEvent(SimEvent e)
        {
            return e.Type + " from=" + e.From + " pos=" + e.Position + " col=" + e.Color + " size=" + e.Size
                   + " mover=" + e.MoverSize + " tier=" + e.Tier + " pts=" + e.Points + " both=" + e.DestroysBoth;
        }
    }

    /// <summary>One executed step: owns the board and the event list; dispose when done.</summary>
    internal sealed class StepRun : System.IDisposable
    {
        public BoardState Board;
        public NativeList<SimEvent> Events;
        public StepResult Result;
        public Unity.Mathematics.Random Random;
        public uint InitialState;

        StepRun() { }

        static StepRun Create(BoardState board, uint seed)
        {
            var run = new StepRun();
            run.Board = board;
            run.Events = new NativeList<SimEvent>(Allocator.Persistent);
            run.Random = new Unity.Mathematics.Random(seed);
            run.InitialState = run.Random.state;
            return run;
        }

        /// <summary>Parses the board and runs one step through BoardSimulation.Step with GameRules.For(mode, settings).</summary>
        public static StepRun Execute(GameMode mode, string board, int2 direction, StepSettings settings, uint seed = 1u)
        {
            return ExecuteOn(mode, TestBoards.Parse(board), direction, settings, seed);
        }

        /// <summary>Takes ownership of <paramref name="board"/> and runs one step through BoardSimulation.Step with GameRules.For(mode, settings).</summary>
        public static StepRun ExecuteOn(GameMode mode, BoardState board, int2 direction, StepSettings settings, uint seed = 1u)
        {
            var run = Create(board, seed);
            run.Result = BoardSimulation.Step(ref run.Board, direction, GameRules.For(mode, settings), ref run.Random, run.Events);
            return run;
        }

        /// <summary>Runs one step through the generic BoardSimulation.Step with the rule struct for the mode.</summary>
        public static StepRun ExecuteGeneric(GameMode mode, string board, int2 direction, StepSettings settings, uint seed = 1u)
        {
            var run = Create(TestBoards.Parse(board), seed);
            switch (mode)
            {
                case GameMode.ColorMerge:
                {
                    var rules = new ColorMergeRules();
                    run.Result = BoardSimulation.Step(ref run.Board, direction, in rules, GameRules.For(mode, settings), ref run.Random, run.Events);
                    break;
                }
                case GameMode.AdvancedColorMerge:
                {
                    var rules = new AdvancedColorMergeRules();
                    run.Result = BoardSimulation.Step(ref run.Board, direction, in rules, GameRules.For(mode, settings), ref run.Random, run.Events);
                    break;
                }
                default:
                {
                    var rules = new StandardMergeRules();
                    run.Result = BoardSimulation.Step(ref run.Board, direction, in rules, GameRules.For(mode, settings), ref run.Random, run.Events);
                    break;
                }
            }
            return run;
        }

        public string BoardText
        {
            get { return TestBoards.Format(Board); }
        }

        public List<SimEvent> Of(SimEventType type)
        {
            var list = new List<SimEvent>();
            for (int i = 0; i < Events.Length; i++)
                if (Events[i].Type == type) list.Add(Events[i]);
            return list;
        }

        public List<string> EventDescriptions()
        {
            var list = new List<string>();
            for (int i = 0; i < Events.Length; i++) list.Add(TestBoards.DescribeEvent(Events[i]));
            return list;
        }

        public void Dispose()
        {
            if (Board.IsCreated) Board.Dispose();
            if (Events.IsCreated) Events.Dispose();
        }
    }
}
