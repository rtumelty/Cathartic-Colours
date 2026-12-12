// CC-061: a move is valid only if a block slides or merges (D2); a board of only indicators resolves on its own (D5).
// See docs/wiki/systems/merge-rules.md ("Valid moves" and "A board of only indicators").
using NUnit.Framework;
using Unity.Collections;
using Unity.Mathematics;
using Random = Unity.Mathematics.Random;

namespace Simulation.Tests
{
    public class StepValidMoveTests
    {
        static readonly int2[] Directions = { TestBoards.Right, TestBoards.Left, TestBoards.Up, TestBoards.Down };

        // ------------------------------------------------------------------ D2: invalid moves change nothing

        [TestCase(true, TestName = "InvalidMove_ChangesNothing_SpawnOn")]
        [TestCase(false, TestName = "InvalidMove_ChangesNothing_SpawnOff")]
        public void InvalidMove_ChangesNothing(bool spawn)
        {
            // Every block is against the top wall and no neighbours merge; the indicator never slides.
            const string start = "Rs Ys Bs|. iR .";
            var settings = spawn ? TestBoards.WithSpawn : TestBoards.NoSpawn;
            using (var run = StepRun.Execute(GameMode.Standard, start, TestBoards.Up, settings, 11u))
            {
                Assert.IsFalse(run.Result.Accepted, "not accepted");
                Assert.IsTrue(run.Result.InvalidMove, "reported as an invalid move");
                Assert.AreEqual(0, run.Result.ScoreDelta);
                Assert.IsFalse(run.Result.GameOver);
                Assert.IsFalse(run.Result.SpawnFailed);
                TestBoards.AssertBoard(start, run.Board, "board unchanged: the indicator does not resolve and nothing spawns");
                Assert.AreEqual(0, run.Events.Length, "no events");
                Assert.AreEqual(run.InitialState, run.Random.state, "no random number drawn");
            }
        }

        [Test]
        public void InvalidMove_OnlyAnIndicatorOnTheBoard()
        {
            using (var run = StepRun.Execute(GameMode.Standard, ". i .", TestBoards.Right, TestBoards.WithSpawn, 3u))
            {
                Assert.IsTrue(run.Result.InvalidMove);
                TestBoards.AssertBoard(". i .", run.Board);
                Assert.AreEqual(run.InitialState, run.Random.state);
            }
        }

        [TestCase(GameMode.Standard, "Rs Rs", TestName = "MergeWithoutSlide_IsValid_Standard")]
        [TestCase(GameMode.ColorMerge, "Rs Ys", TestName = "MergeWithoutSlide_IsValid_ColorMerge")]
        [TestCase(GameMode.ColorMerge, "Os Bs", TestName = "ClearWithoutSlide_IsValid_ColorMerge")]
        public void MergeWithoutSlide_IsValid(GameMode mode, string start)
        {
            using (var run = StepRun.Execute(mode, start, TestBoards.Right, TestBoards.NoSpawn, 1u))
            {
                Assert.IsTrue(run.Result.Accepted);
                Assert.IsFalse(run.Result.InvalidMove);
                Assert.AreEqual(1, run.Of(SimEventType.Merged).Count);
            }
        }

        [Test]
        public void SlideOnly_IsValid_AndResolvesTheIndicator()
        {
            using (var run = StepRun.Execute(GameMode.Standard, "Rs . iY", TestBoards.Right, TestBoards.NoSpawn, 1u))
            {
                Assert.IsTrue(run.Result.Accepted);
                Assert.IsFalse(run.Result.InvalidMove);
                TestBoards.AssertBoard(". Rs Ys", run.Board);
            }
        }

        [Test]
        public void OtherRejections_AreNotInvalidMoves()
        {
            using (var run = StepRun.Execute(GameMode.Standard, "Rs . .", new int2(1, 1), TestBoards.NoSpawn, 1u))
            {
                Assert.IsFalse(run.Result.Accepted, "diagonal rejected");
                Assert.IsFalse(run.Result.InvalidMove, "a non-unit direction is not an invalid move");
            }
            using (var run = StepRun.Execute(GameMode.Standard, "Rs Ys|Bs Rs", TestBoards.Right, TestBoards.NoSpawn, 1u))
            {
                Assert.IsFalse(run.Result.Accepted, "game over rejected");
                Assert.IsFalse(run.Result.InvalidMove, "a finished game's move is not an invalid move");
            }
        }

        // ------------------------------------------------------------------ D2: no stuck states

        /// <summary>
        /// D2's claim, checked over every board of these sizes with at most one indicator (a game never has more:
        /// every move resolves them all and places one): whenever a non-indicator block and an empty cell both exist,
        /// some direction slides a block. So the game-over rule (no empty cell and no merge) needs no change.
        /// </summary>
        [TestCase(2, 2)]
        [TestCase(3, 2)]
        [TestCase(2, 3)]
        [TestCase(4, 2)]
        [TestCase(3, 3)]
        public void EveryBoardWithABlockAndAnEmptyCell_HasASlide(int width, int height)
        {
            int cells = width * height;
            int checkedBoards = 0;
            var events = new NativeList<SimEvent>(32, Allocator.Temp);
            try
            {
                for (int indicatorAt = -1; indicatorAt < cells; indicatorAt++)
                for (int mask = 0; mask < (1 << cells); mask++)
                {
                    if (indicatorAt >= 0 && (mask & (1 << indicatorAt)) != 0)
                        continue; // that cell holds the indicator, not a block

                    int blocks = 0, empty = 0;
                    for (int i = 0; i < cells; i++)
                    {
                        if (i == indicatorAt) continue;
                        if ((mask & (1 << i)) != 0) blocks++; else empty++;
                    }
                    if (blocks == 0 || empty == 0)
                        continue;

                    checkedBoards++;
                    bool slid = false;
                    foreach (var dir in Directions)
                    {
                        // Every block a different colour from its row-neighbour chain is not needed: merges are
                        // ignored, only a Moved event counts.
                        var board = Build(width, height, mask, indicatorAt);
                        var random = new Random(1u);
                        events.Clear();
                        BoardSimulation.Step(ref board, dir, GameRules.For(GameMode.Standard, TestBoards.NoSpawn), ref random, events);
                        board.Dispose();
                        for (int e = 0; e < events.Length && !slid; e++)
                            slid = events[e].Type == SimEventType.Moved;
                        if (slid) break;
                    }
                    if (!slid)
                    {
                        var shown = Build(width, height, mask, indicatorAt);
                        string text = TestBoards.Format(shown);
                        shown.Dispose();
                        Assert.Fail($"No direction slides a block on {width}x{height}: {text}");
                    }
                }
            }
            finally
            {
                events.Dispose();
            }
            Assert.Greater(checkedBoards, 0);
        }

        static BoardState Build(int width, int height, int mask, int indicatorAt)
        {
            var board = new BoardState(width, height, Allocator.Temp);
            for (int i = 0; i < width * height; i++)
            {
                if (i == indicatorAt)
                    board.Cells[i] = Block.IndicatorOf(BlockColor.PrimaryA);
                else if ((mask & (1 << i)) != 0)
                    board.Cells[i] = Block.Of(BlockColor.PrimaryA, BlockSize.Small);
            }
            return board;
        }

        // ------------------------------------------------------------------ D5: a board of only indicators

        [Test]
        public void Settle_PreviewedIndicator_ResolvesThenSpawnsWithTheRuleDraws()
        {
            const uint seed = 2654435761u;
            var board = TestBoards.Parse(". . .|. iY .");
            var events = new NativeList<SimEvent>(8, Allocator.Persistent);
            var random = new Random(seed);
            try
            {
                var result = BoardSimulation.Settle(ref board, GameRules.For(GameMode.Standard, TestBoards.WithSpawn), ref random, events);

                // The decided indicator draws nothing; the spawn draws its cell among the 5 empty cells, then its colour.
                var expected = new Random(seed);
                int pick = expected.NextInt(0, 5);
                var colour = TestBoards.ColorFromRoll(expected.NextInt(0, 3));
                int2 cell = NthEmpty(board, pick, new int2(1, 0));

                Assert.IsTrue(result.Accepted);
                Assert.IsFalse(result.InvalidMove);
                Assert.AreEqual(BlockColor.PrimaryB, board[1, 0].Color);
                Assert.AreEqual(BlockSize.Small, board[1, 0].Size);
                Assert.IsFalse(board[1, 0].IsIndicator);
                Assert.IsTrue(board[cell].IsIndicator, "the next indicator is placed, so the next spawn is previewed");
                Assert.AreEqual(colour, board[cell].Color);
                Assert.AreEqual(1, TestBoards.CountIndicators(board));
                Assert.AreEqual(expected.state, random.state, "exactly the spawn rule's draws");

                Assert.AreEqual(2, events.Length);
                Assert.AreEqual(SimEventType.IndicatorResolved, events[0].Type);
                Assert.AreEqual(SimEventType.IndicatorSpawned, events[1].Type);
            }
            finally
            {
                events.Dispose();
                board.Dispose();
            }
        }

        [Test]
        public void Settle_WildcardIndicator_DrawsItsColourFirst()
        {
            const uint seed = 2654435761u;
            var board = TestBoards.Parse(". i .");
            var events = new NativeList<SimEvent>(8, Allocator.Persistent);
            var random = new Random(seed);
            try
            {
                var rules = GameRules.For(GameMode.Standard, TestBoards.WithSpawn);
                rules.Spawn = SpawnRuleKind.WildcardPrimary;
                var result = BoardSimulation.Settle(ref board, rules, ref random, events);

                var expected = new Random(seed);
                var colour = TestBoards.ColorFromRoll(expected.NextInt(0, 3));
                int pick = expected.NextInt(0, 2);

                Assert.IsTrue(result.Accepted);
                Assert.AreEqual(colour, board[1, 0].Color);
                Assert.IsFalse(board[1, 0].IsIndicator);
                Assert.IsTrue(board[pick == 0 ? 0 : 2, 0].IsWildcardIndicator);
                Assert.AreEqual(expected.state, random.state);
            }
            finally
            {
                events.Dispose();
                board.Dispose();
            }
        }

        [Test]
        public void Settle_SpawnOff_ResolvesAndPlacesNothing()
        {
            var board = TestBoards.Parse(". iB .");
            var events = new NativeList<SimEvent>(8, Allocator.Persistent);
            var random = new Random(5u);
            uint before = random.state;
            try
            {
                var result = BoardSimulation.Settle(ref board, GameRules.For(GameMode.Standard, TestBoards.NoSpawn), ref random, events);
                Assert.IsTrue(result.Accepted);
                TestBoards.AssertBoard(". Bs .", board);
                Assert.AreEqual(before, random.state, "a decided indicator and no spawn draw nothing");
                Assert.AreEqual(1, events.Length);
            }
            finally
            {
                events.Dispose();
                board.Dispose();
            }
        }

        [TestCase("Rs iY .", TestName = "Settle_DoesNothing_WhenABlockExists")]
        [TestCase(". . .", TestName = "Settle_DoesNothing_OnAnEmptyBoard")]
        [TestCase("Rs . .", TestName = "Settle_DoesNothing_WithoutAnIndicator")]
        public void Settle_DoesNothing(string start)
        {
            var board = TestBoards.Parse(start);
            var events = new NativeList<SimEvent>(8, Allocator.Persistent);
            var random = new Random(5u);
            uint before = random.state;
            try
            {
                var result = BoardSimulation.Settle(ref board, GameRules.For(GameMode.Standard, TestBoards.WithSpawn), ref random, events);
                Assert.IsFalse(result.Accepted);
                TestBoards.AssertBoard(start, board);
                Assert.AreEqual(before, random.state);
                Assert.AreEqual(0, events.Length);
            }
            finally
            {
                events.Dispose();
                board.Dispose();
            }
        }

        [Test]
        public void Step_ClearThatLeavesOnlyAnIndicator_ResolvesItOnItsOwn()
        {
            // Orange onto Blue clears both. The board is then empty, the spawn places an indicator, and since only
            // indicators are left it resolves at once and the next one is placed: no swipe is wasted.
            using (var run = StepRun.Execute(GameMode.ColorMerge, ". Os Bs|. . .", TestBoards.Right, TestBoards.WithSpawn, 2654435761u))
            {
                Assert.IsTrue(run.Result.Accepted);
                Assert.AreEqual(1, TestBoards.CountIndicators(run.Board), "the next indicator is waiting");
                Assert.AreEqual(2, TestBoards.CountOccupied(run.Board), "the resolved block and the next indicator");
                Assert.AreEqual(2, run.Of(SimEventType.IndicatorSpawned).Count);
                Assert.AreEqual(1, run.Of(SimEventType.IndicatorResolved).Count);

                // Order: clear, spawn, then resolve and spawn again.
                var types = new System.Collections.Generic.List<SimEventType>();
                for (int i = 0; i < run.Events.Length; i++)
                    types.Add(run.Events[i].Type);
                CollectionAssert.AreEqual(new[]
                {
                    SimEventType.Merged, SimEventType.IndicatorSpawned, SimEventType.IndicatorResolved, SimEventType.IndicatorSpawned
                }, types);
            }
        }

        [Test]
        public void HasOnlyIndicators()
        {
            Check(". iR .", true);
            Check("i . iY", true);
            Check(". . .", false);
            Check("Rs iR .", false);
            Check("Rs . .", false);

            void Check(string text, bool expected)
            {
                var board = TestBoards.Parse(text);
                try { Assert.AreEqual(expected, BoardSimulation.HasOnlyIndicators(board), text); }
                finally { board.Dispose(); }
            }
        }

        // The pick-th empty cell in index order, as the spawn rule counts them, treating skip as occupied.
        static int2 NthEmpty(in BoardState board, int pick, int2 skip)
        {
            for (int i = 0; i < board.Cells.Length; i++)
            {
                var at = new int2(i % board.Width, i / board.Width);
                bool empty = at.Equals(skip) ? false : (board.Cells[i].IsEmpty || board.Cells[i].IsIndicator);
                if (!empty) continue;
                if (pick-- == 0) return at;
            }
            return new int2(-1, -1);
        }
    }
}
