// Written from docs/wiki/systems/merge-rules.md ("Spawning") and the CC-006.2 API contract,
// without reading the simulation implementation.
//
// Spawn positions are predicted by replaying the spec's draw on a fresh Unity.Mathematics.Random(seed)
// (see TestBoards.ReplaySpawn), so the tests do not depend on what the implementation does internally.
using NUnit.Framework;
using Unity.Mathematics;
using Random = Unity.Mathematics.Random;

namespace Simulation.Tests
{
    public class StepResolveSpawnTests
    {
        // ------------------------------------------------------------------ resolve

        [Test]
        public void Resolve_IndicatorBecomesSmallPrimary_AndLosesIndicatorFlag()
        {
            for (uint seed = 1; seed <= 30; seed++)
            {
                using (var run = StepRun.Execute(GameMode.Standard, "Rs . . .|. . . .|. i . .", TestBoards.Right, TestBoards.NoSpawn, seed))
                {
                    var block = run.Board[1, 0];
                    Assert.IsFalse(block.IsIndicator, "seed " + seed + ": indicator flag must be cleared");
                    Assert.AreEqual(BlockSize.Small, block.Size, "seed " + seed);
                    CollectionAssert.Contains(new[] { BlockColor.PrimaryA, BlockColor.PrimaryB, BlockColor.PrimaryC }, block.Color, "seed " + seed);
                    Assert.AreEqual(0, TestBoards.CountIndicators(run.Board), "seed " + seed + ": no indicator remains (spawning off)");
                }
            }
        }

        [Test]
        public void Resolve_AllThreePrimariesAreReachable()
        {
            var seen = new System.Collections.Generic.HashSet<BlockColor>();
            // Spread the seeds: Unity.Mathematics.Random's first draw from a small seed is small, so seeds
            // 1..200 all roll index 0 (Red). The game seeds from DateTime ticks, which are large.
            for (uint i = 1; i <= 200; i++)
            {
                uint seed = i * 2654435761u;
                using (var run = StepRun.Execute(GameMode.Standard, "Rs . .|. i .", TestBoards.Right, TestBoards.NoSpawn, seed))
                    seen.Add(run.Board[1, 0].Color);
            }
            CollectionAssert.AreEquivalent(new[] { BlockColor.PrimaryA, BlockColor.PrimaryB, BlockColor.PrimaryC }, seen);
        }

        [Test]
        public void Resolve_RaisesIndicatorResolvedEvent_WithCellAndRolledColour()
        {
            using (var run = StepRun.Execute(GameMode.Standard, "Rs . . .|. . . .|. i . .", TestBoards.Right, TestBoards.NoSpawn, 5u))
            {
                var resolved = run.Of(SimEventType.IndicatorResolved);
                Assert.AreEqual(1, resolved.Count);
                Assert.AreEqual(new int2(1, 0), resolved[0].Position);
                Assert.AreEqual(run.Board[1, 0].Color, resolved[0].Color, "event colour is the colour the block became");
            }
        }

        [Test]
        public void Resolve_EveryIndicatorOnTheBoardIsResolved()
        {
            using (var run = StepRun.Execute(GameMode.Standard, "Rs . . .|i . i .", TestBoards.Right, TestBoards.NoSpawn, 3u))
            {
                TestBoards.AssertBoard(". Rs . .|? . ? .", run.Board);
                Assert.AreEqual(2, run.Of(SimEventType.IndicatorResolved).Count);
                Assert.AreEqual(0, TestBoards.CountIndicators(run.Board));
            }
        }

        [TestCase(1, 0, TestName = "Resolve_DoesNotMoveOnItsResolveMove_Right")]
        [TestCase(-1, 0, TestName = "Resolve_DoesNotMoveOnItsResolveMove_Left")]
        [TestCase(0, 1, TestName = "Resolve_DoesNotMoveOnItsResolveMove_Up")]
        [TestCase(0, -1, TestName = "Resolve_DoesNotMoveOnItsResolveMove_Down")]
        public void Resolve_NewlyResolvedBlockDoesNotMoveOnTheMoveThatResolvesIt(int dx, int dy)
        {
            // A red block in a corner that lets it slide this way, so the move is valid (CC-061).
            string board = dx > 0 || dy > 0 ? ". . .|. i .|Rs . ." : ". . Rs|. i .|. . .";
            using (var run = StepRun.Execute(GameMode.Standard, board, new int2(dx, dy), TestBoards.NoSpawn, 9u))
            {
                Assert.IsTrue(TestBoards.IsResolvedPrimary(run.Board[1, 1]), "resolved in the centre");
                var moved = run.Of(SimEventType.Moved);
                Assert.AreEqual(1, moved.Count, "only the red block moves");
                Assert.AreNotEqual(new int2(1, 1), moved[0].From);
            }
        }

        [Test]
        public void Resolve_NewlyResolvedBlockDoesNotMergeOnTheMoveThatResolvesIt()
        {
            // Standard: a resolved Small could match the Small at x3 if it were allowed to move this step.
            // It must stay put (and the indicator behind a mover is not a mover).
            for (uint seed = 1; seed <= 40; seed++)
            {
                using (var run = StepRun.Execute(GameMode.Standard, "Bs . . .|. . i Rs", TestBoards.Right, TestBoards.NoSpawn, seed))
                {
                    Assert.AreEqual(0, run.Of(SimEventType.Merged).Count, "seed " + seed);
                    Assert.AreEqual("Rs", TestBoards.FormatBlock(run.Board[3, 0]), "seed " + seed);
                    Assert.IsTrue(TestBoards.IsResolvedPrimary(run.Board[2, 0]), "seed " + seed);
                }
            }
        }

        [Test]
        public void Resolve_NoIndicator_NothingResolved()
        {
            using (var run = StepRun.Execute(GameMode.Standard, "Rs . . .", TestBoards.Right, TestBoards.NoSpawn))
                Assert.AreEqual(0, run.Of(SimEventType.IndicatorResolved).Count);
        }

        // ------------------------------------------------------------------ spawn disabled

        [Test]
        public void SpawnDisabled_NoIndicatorIsSpawned_AndSpawnFailedIsFalse()
        {
            using (var run = StepRun.Execute(GameMode.Standard, "i . Rs .", TestBoards.Right, TestBoards.NoSpawn, 11u))
            {
                Assert.AreEqual(0, run.Of(SimEventType.IndicatorSpawned).Count);
                Assert.AreEqual(0, TestBoards.CountIndicators(run.Board));
                Assert.AreEqual(2, TestBoards.CountOccupied(run.Board), "only the resolved block and the red block");
                Assert.IsFalse(run.Result.SpawnFailed, "spawning was not attempted, so it cannot have failed");
            }
        }

        [Test]
        public void SpawnDisabled_SingleIndicatorResolvesOnItsOwn_ThenNothingEverAppears()
        {
            var settings = TestBoards.NoSpawn;
            var board = TestBoards.Parse("i . . .");
            var events = new Unity.Collections.NativeList<SimEvent>(Unity.Collections.Allocator.Persistent);
            try
            {
                // A board of only indicators resolves without a move (CC-061 D5), as a new game's board does.
                var random = new Unity.Mathematics.Random(13u);
                var first = BoardSimulation.Settle(ref board, GameRules.For(GameMode.Standard, settings), ref random, events);
                Assert.IsTrue(first.Accepted);
                Assert.IsTrue(TestBoards.IsResolvedPrimary(board[0, 0]), "resolved on its own");

                for (int i = 0; i < 3; i++)
                {
                    events.Clear();
                    var next = BoardSimulation.Step(ref board, TestBoards.Right, GameRules.For(GameMode.Standard, settings), ref random, events);
                    Assert.IsTrue(next.Accepted);
                    Assert.AreEqual(1, TestBoards.CountOccupied(board), "still exactly one block after move " + (i + 1));
                    Assert.AreEqual(0, TestBoards.CountIndicators(board));
                }
                TestBoards.AssertBoard(". . . ?", board, "the lone block marches to the wall one cell per move");
            }
            finally
            {
                events.Dispose();
                board.Dispose();
            }
        }

        // ------------------------------------------------------------------ spawn enabled

        // Column x = 2 holds four blocks that can't merge (different colours). A Right move slides them all to the
        // wall at x = 3, so the move is valid (CC-061) and the free cells are exactly x < 3.
        const string WallColumnBoard = ". . Rs .|. . Ys .|. . Bs .|. . Rs .";

        [Test]
        public void Spawn_ExactlyOneIndicatorIsPlaced_OnAnEmptyCell()
        {
            for (uint seed = 1; seed <= 100; seed++)
            {
                var replay = TestBoards.ReplaySpawn(seed, 4, 4, c => c.x < 3, previewed: true);
                Assert.IsTrue(replay.Found, "test setup: 12 of 16 cells are free, so the spawn cannot fail for seed " + seed);

                using (var run = StepRun.Execute(GameMode.Standard, WallColumnBoard, TestBoards.Right, TestBoards.WithSpawn, seed))
                {
                    Assert.IsTrue(run.Result.Accepted, "seed " + seed);
                    Assert.IsFalse(run.Result.SpawnFailed, "seed " + seed);
                    var spawned = run.Of(SimEventType.IndicatorSpawned);
                    Assert.AreEqual(1, spawned.Count, "seed " + seed);
                    Assert.AreEqual(replay.Cell, spawned[0].Position, "seed " + seed + ": spawn cell from the spec's first draw");
                    Assert.AreEqual(replay.Color, spawned[0].Color, "seed " + seed + ": colour from the draw after the cell (CC-007)");
                    Assert.IsTrue(run.Board[spawned[0].Position] == Block.IndicatorOf(replay.Color), "seed " + seed + ": the new block is a decided indicator");
                    Assert.AreEqual(replay.FinalState, run.Random.state, "seed " + seed + ": exactly two draws, cell then colour");
                    Assert.AreEqual(1, TestBoards.CountIndicators(run.Board), "seed " + seed);
                    Assert.AreEqual(5, TestBoards.CountOccupied(run.Board), "seed " + seed + ": 4 originals + 1 indicator");
                    Assert.Less(spawned[0].Position.x, 3, "seed " + seed + ": never on an occupied cell");
                }
            }
        }

        [Test]
        public void Spawn_OnlyFreeCellLeftByTheMove_ReceivesTheIndicator()
        {
            // Left move: ". Rs Ys Bs" slides every block one cell left (no merges), so the only free cell is x3.
            for (uint seed = 1; seed <= 300; seed++)
            {
                var replay = TestBoards.ReplaySpawn(seed, 4, 1, c => c.x == 3, previewed: true);
                Assert.IsTrue(replay.Found, "test setup: one free cell");

                using (var run = StepRun.Execute(GameMode.Standard, ". Rs Ys Bs", TestBoards.Left, TestBoards.WithSpawn, seed))
                {
                    TestBoards.AssertBoard("Rs Ys Bs i" + TestBoards.ColorLetter(replay.Color), run.Board, "seed " + seed);
                    Assert.IsFalse(run.Result.SpawnFailed);
                }
            }
        }

        [Test]
        public void Spawn_NewIndicatorNeverLandsOnTheJustResolvedBlock()
        {
            for (uint seed = 1; seed <= 200; seed++)
            {
                using (var run = StepRun.Execute(GameMode.Standard, ". . .|. i .|Rs . .", TestBoards.Right, TestBoards.WithSpawn, seed))
                {
                    Assert.IsTrue(TestBoards.IsResolvedPrimary(run.Board[1, 1]), "seed " + seed + ": centre stays the resolved block");
                    Assert.LessOrEqual(TestBoards.CountIndicators(run.Board), 1, "seed " + seed);
                }
            }
        }

        [Test]
        public void Spawn_IndicatorSpawnedEventMatchesTheBoard()
        {
            using (var run = StepRun.Execute(GameMode.Standard, WallColumnBoard, TestBoards.Right, TestBoards.WithSpawn, 4u))
            {
                var spawned = run.Of(SimEventType.IndicatorSpawned);
                Assert.AreEqual(1, spawned.Count);
                var cell = spawned[0].Position;
                Assert.IsTrue(run.Board.InBounds(cell));
                Assert.IsTrue(run.Board[cell].IsIndicator);
            }
        }

        [Test]
        public void Spawn_EventOrder_MovedAndMergedBeforeResolvedBeforeSpawned()
        {
            using (var run = StepRun.Execute(GameMode.Standard, "Rs Rs . .|. . . .|. . . .|. . . i", TestBoards.Left, TestBoards.WithSpawn, 2u))
            {
                int lastSlide = -1, resolved = -1, spawned = -1;
                for (int i = 0; i < run.Events.Length; i++)
                {
                    var t = run.Events[i].Type;
                    if (t == SimEventType.Moved || t == SimEventType.Merged) lastSlide = i;
                    else if (t == SimEventType.IndicatorResolved) resolved = i;
                    else if (t == SimEventType.IndicatorSpawned) spawned = i;
                }
                Assert.GreaterOrEqual(lastSlide, 0, "a merge happened");
                Assert.Greater(resolved, lastSlide, "resolve comes after sliding");
                if (spawned >= 0) Assert.Greater(spawned, resolved, "spawn comes after resolve");
            }
        }

        // ------------------------------------------------------------------ decided indicators (CC-007)

        [Test]
        public void Resolve_DecidedIndicator_BecomesItsColour_WithNoDraw()
        {
            foreach (var token in new[] { "iR", "iY", "iB" })
            {
                using (var run = StepRun.Execute(GameMode.Standard, "Rs . . .|. . . .|. " + token + " . .", TestBoards.Right, TestBoards.NoSpawn, 5u))
                {
                    TestBoards.AssertBoard(". Rs . .|. . . .|. " + token[1] + "s . .", run.Board, token);
                    Assert.AreEqual(run.InitialState, run.Random.state, token + ": a decided indicator draws nothing");
                    var resolved = run.Of(SimEventType.IndicatorResolved);
                    Assert.AreEqual(1, resolved.Count);
                    Assert.AreEqual(run.Board[1, 0].Color, resolved[0].Color, token);
                }
            }
        }

        [Test]
        public void Resolve_WildcardIndicatorUnderTheDefaultRule_DrawsOneColour()
        {
            // A game saved before CC-007 resumes with a Rainbow wildcard: it draws its colour as before, then the
            // previewed spawn draws its cell and colour.
            for (uint seed = 1; seed <= 50; seed++)
            {
                // The red block slides from (0, 0) to (1, 0), so the move is valid (CC-061) and both cells are taken.
                var replay = TestBoards.ReplaySpawn(seed, 3, 3, c => !(c.x == 1 && (c.y == 1 || c.y == 0)), colourDraws: 1, previewed: true);
                var expectedResolved = TestBoards.ColorFromRoll(new Random(seed).NextInt(0, 3));
                using (var run = StepRun.Execute(GameMode.Standard, ". . .|. i .|Rs . .", TestBoards.Right, TestBoards.WithSpawn, seed))
                {
                    Assert.AreEqual(Block.Of(expectedResolved, BlockSize.Small), run.Board[1, 1], "seed " + seed);
                    Assert.AreEqual(Block.IndicatorOf(replay.Color), run.Board[replay.Cell], "seed " + seed);
                    Assert.AreEqual(replay.FinalState, run.Random.state, "seed " + seed + ": wildcard colour, then cell, then colour");
                }
            }
        }

        [Test]
        public void Resolve_BoardWithBothKinds_ResolvesEachInIndexOrder()
        {
            // Index order: (0,0) iY, (1,0) i, (2,0) iB. Only the wildcard draws. (The red block above slides, which
            // makes the move valid, CC-061.)
            using (var run = StepRun.Execute(GameMode.Standard, "Rs . . .|iY i iB .", TestBoards.Right, TestBoards.NoSpawn, 8u))
            {
                var expected = new Random(8u);
                var wildcard = TestBoards.ColorFromRoll(expected.NextInt(0, 3));
                TestBoards.AssertBoard(". Rs . .|Ys " + TestBoards.ColorLetter(wildcard) + "s Bs .", run.Board);
                Assert.AreEqual(expected.state, run.Random.state, "one draw, for the wildcard only");
                var resolved = run.Of(SimEventType.IndicatorResolved);
                Assert.AreEqual(3, resolved.Count);
                Assert.AreEqual(new[] { BlockColor.PrimaryB, wildcard, BlockColor.PrimaryC },
                    new[] { resolved[0].Color, resolved[1].Color, resolved[2].Color });
            }
        }

        [Test]
        public void Previewed_TheSpawnedIndicatorResolvesIntoItsOwnColour()
        {
            for (uint seed = 1; seed <= 40; seed++)
            {
                var board = TestBoards.Parse("Rs Ys . .|. . . .|. . . .|. . . .");
                var events = new Unity.Collections.NativeList<SimEvent>(Unity.Collections.Allocator.Persistent);
                try
                {
                    var random = new Random(seed * 2654435761u);
                    var rules = GameRules.For(GameMode.Standard, TestBoards.WithSpawn);
                    BoardSimulation.Step(ref board, TestBoards.Right, rules, ref random, events);
                    int2 cell = default;
                    BlockColor promised = BlockColor.None;
                    for (int i = 0; i < events.Length; i++)
                        if (events[i].Type == SimEventType.IndicatorSpawned) { cell = events[i].Position; promised = events[i].Color; }
                    Assert.AreEqual(Block.IndicatorOf(promised), board[cell], "seed " + seed);

                    events.Clear();
                    BoardSimulation.Step(ref board, TestBoards.Left, rules, ref random, events);
                    for (int i = 0; i < events.Length; i++)
                        if (events[i].Type == SimEventType.IndicatorResolved)
                            Assert.AreEqual(promised, events[i].Color, "seed " + seed + ": resolves into the colour it showed");
                }
                finally
                {
                    events.Dispose();
                    board.Dispose();
                }
            }
        }
    }
}
