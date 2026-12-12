// Regression tests for the two bugs fixed in CC-006.4 (they pinned the old behaviour in CC-006.2/CC-006.3).
//
//  CC-020: the colour roll now advances the stored random state, so the spawn that follows draws from the next
//          state: colour and spawn position come from successive draws and are no longer correlated.
//  CC-021: the spawn counts the empty cells and makes exactly one draw NextInt(0, emptyCount), placing the
//          indicator on that empty cell (cells counted in index order, x + y * Width). It fails only when the
//          board has no empty cell.
//
// Since CC-061 a move must slide or merge a block to count (D2), so each board here has a block that slides on the
// move made, and the spawn's failure on a full board is checked on the spawn rule itself: no valid move can reach it.
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Mathematics;

namespace Simulation.Tests
{
    public class FixedBugTests
    {
        // The red block in the bottom-left corner slides right to (1, 0), so the move is valid.
        const string CentreIndicator3x3 = ". . .|. i .|Rs . .";

        static int ColourIndex(Block b) =>
            b.Color == BlockColor.PrimaryA ? 0 : b.Color == BlockColor.PrimaryB ? 1 : 2;

        // ------------------------------------------------------------------ CC-020

        [Test]
        public void Fixes_CC020_SpawningDisabled_ColourRollAdvancesTheStoredRandomByExactlyOneDraw()
        {
            for (uint seed = 1; seed <= 25; seed++)
            {
                using (var run = StepRun.Execute(GameMode.Standard, "i . Rs .", TestBoards.Right, TestBoards.NoSpawn, seed))
                {
                    Assert.AreEqual(1, run.Of(SimEventType.IndicatorResolved).Count, "precondition: an indicator was resolved (seed " + seed + ")");
                    var replay = new Unity.Mathematics.Random(seed);
                    replay.NextInt(0, 3);
                    Assert.AreEqual(replay.state, run.Random.state, "seed " + seed + ": exactly one NextInt(0, 3) draw");
                    Assert.AreNotEqual(run.InitialState, run.Random.state, "seed " + seed);
                }
            }
        }

        [Test]
        public void Fixes_CC020_ResolvedColourIsTheFirstDrawAndSpawnCellIsTheSecondDraw()
        {
            for (uint seed = 1; seed <= 200; seed++)
            {
                var fresh = new Unity.Mathematics.Random(seed);
                var expectedColour = TestBoards.ColorFromRoll(fresh.NextInt(0, 3));
                // Since CC-007 the spawn also draws the new indicator's colour, after its cell.
                var replay = TestBoards.ReplaySpawn(seed, 3, 3, c => !(c.x == 1 && (c.y == 1 || c.y == 0)), colourDraws: 1, previewed: true);
                Assert.IsTrue(replay.Found);

                using (var run = StepRun.Execute(GameMode.Standard, CentreIndicator3x3, TestBoards.Right, TestBoards.WithSpawn, seed))
                {
                    Assert.AreEqual(expectedColour, run.Board[1, 1].Color, "seed " + seed);
                    Assert.AreEqual(BlockSize.Small, run.Board[1, 1].Size);
                    var resolved = run.Of(SimEventType.IndicatorResolved);
                    Assert.AreEqual(1, resolved.Count);
                    Assert.AreEqual(expectedColour, resolved[0].Color, "event colour, seed " + seed);
                    Assert.AreEqual(new int2(1, 1), resolved[0].Position);

                    Assert.IsFalse(run.Result.SpawnFailed, "seed " + seed);
                    var spawned = run.Of(SimEventType.IndicatorSpawned);
                    Assert.AreEqual(1, spawned.Count, "seed " + seed);
                    Assert.AreEqual(replay.Cell, spawned[0].Position, "seed " + seed + ": spawn cell from the second draw");
                    Assert.AreEqual(replay.Color, spawned[0].Color, "seed " + seed + ": the new indicator's colour from the third draw");
                    Assert.AreEqual(replay.FinalState, run.Random.state, "seed " + seed + ": three draws in total");
                }
            }
        }

        [Test]
        public void Fixes_CC020_RandomStateAfterAStepDiffersFromTheStateAfterTheColourRollAlone()
        {
            for (uint seed = 1; seed <= 100; seed++)
            {
                var afterColourRoll = new Unity.Mathematics.Random(seed);
                afterColourRoll.NextInt(0, 3);

                using (var run = StepRun.Execute(GameMode.Standard, CentreIndicator3x3, TestBoards.Right, TestBoards.WithSpawn, seed))
                    Assert.AreNotEqual(afterColourRoll.state, run.Random.state, "seed " + seed + ": the spawn drew as well");
            }
        }

        [Test]
        public void Fixes_CC020_ColourAndSpawnPositionAreNotCorrelated()
        {
            // Old behaviour: spawn x came from the same draw as the colour index, so colour index == spawn x always.
            int equal = 0;
            const int seeds = 200;
            for (uint i = 0; i < seeds; i++)
            {
                uint seed = (i + 1) * 2654435761u;
                using (var run = StepRun.Execute(GameMode.Standard, CentreIndicator3x3, TestBoards.Right, TestBoards.WithSpawn, seed))
                {
                    var spawned = run.Of(SimEventType.IndicatorSpawned)[0].Position;
                    if (ColourIndex(run.Board[1, 1]) == spawned.x) equal++;
                }
            }
            Assert.Less(equal, seeds, "colour index must not always equal the spawn column");
        }

        [Test]
        public void StepWithNoIndicatorAndSpawningDisabled_LeavesRandomUntouched()
        {
            using (var run = StepRun.Execute(GameMode.Standard, "Rs . . .", TestBoards.Right, TestBoards.NoSpawn, 77u))
                Assert.AreEqual(run.InitialState, run.Random.state);
        }

        // ------------------------------------------------------------------ CC-021

        // 6x6 board of alternating Rs/Gs (nothing can merge in any mode) with (0,0) cleared. A Left move slides the
        // rest of row 0 one cell left, so the gap ends at (5, 0); every other block is blocked by a neighbour it can't
        // merge with.
        static BoardState SixBySixWithOneGapAtOrigin()
        {
            var board = TestBoards.Checkerboard(6, 6);
            board[0, 0] = Block.Empty;
            return board;
        }

        [Test]
        public void Fixes_CC021_SixBySixBoardWithOneEmptyCell_AlwaysSpawnsIntoThatCell()
        {
            for (uint i = 0; i < 1000; i++)
            {
                uint seed = (i + 1) * 2654435761u;
                using (var run = StepRun.ExecuteOn(GameMode.Standard, SixBySixWithOneGapAtOrigin(), TestBoards.Left, TestBoards.WithSpawn, seed))
                {
                    Assert.IsTrue(run.Result.Accepted, "seed " + seed);
                    Assert.IsFalse(run.Result.SpawnFailed, "seed " + seed);
                    var spawned = run.Of(SimEventType.IndicatorSpawned);
                    Assert.AreEqual(1, spawned.Count, "seed " + seed);
                    Assert.AreEqual(new int2(5, 0), spawned[0].Position, "seed " + seed);
                    Assert.IsTrue(run.Board[5, 0].IsIndicator, "seed " + seed);
                    Assert.AreEqual(1, TestBoards.CountIndicators(run.Board));
                    Assert.AreEqual(36, TestBoards.CountOccupied(run.Board));
                }
            }
        }

        [Test]
        public void Fixes_CC021_SpawnOnAFullBoard_ReportsFailure_AndDrawsNothing()
        {
            // No valid move can fill the board before the spawn since CC-061 (a full board can't slide, and a merge
            // frees a cell), so the spawn rule is checked directly.
            var board = TestBoards.Parse("Rs Rs|Ys Bs");
            var events = new Unity.Collections.NativeList<SimEvent>(4, Unity.Collections.Allocator.Persistent);
            var random = new Unity.Mathematics.Random(5u);
            uint before = random.state;
            try
            {
                Assert.IsTrue(SpawnRules.Spawn(new GameRules { Spawn = SpawnRuleKind.PreviewedPrimary }, ref board, ref random, events));
                Assert.IsTrue(SpawnRules.Spawn(new GameRules { Spawn = SpawnRuleKind.WildcardPrimary }, ref board, ref random, events));
                Assert.AreEqual(0, events.Length, "nothing spawned");
                Assert.AreEqual(0, TestBoards.CountIndicators(board));
                Assert.AreEqual(before, random.state, "no draw is made when there is no empty cell");
            }
            finally
            {
                events.Dispose();
                board.Dispose();
            }
        }

        [Test]
        public void Fixes_CC021_FullBoardWithAMergeablePair_AMoveThatMergesNothingIsInvalid()
        {
            // Full board, the two reds in the top row can merge in Standard, so it is not game over. Moving up
            // changes nothing, so it is rejected (CC-061) rather than resolving and failing to spawn.
            using (var run = StepRun.Execute(GameMode.Standard, "Rs Rs|Ys Bs", TestBoards.Up, TestBoards.WithSpawn, 5u))
            {
                Assert.IsFalse(run.Result.Accepted);
                Assert.IsTrue(run.Result.InvalidMove);
                Assert.IsFalse(run.Result.GameOver, "a mergeable pair remains");
                Assert.AreEqual(run.InitialState, run.Random.state);
            }
        }

        [Test]
        public void Fixes_CC021_SpawnFailedIsFalseWhenSpawningIsDisabled_EvenOnAFullBoard()
        {
            var board = TestBoards.Parse("Rs Rs|Ys Bs");
            var events = new Unity.Collections.NativeList<SimEvent>(4, Unity.Collections.Allocator.Persistent);
            var random = new Unity.Mathematics.Random(5u);
            try
            {
                Assert.IsFalse(SpawnRules.Spawn(new GameRules { Spawn = SpawnRuleKind.None }, ref board, ref random, events));
            }
            finally
            {
                events.Dispose();
                board.Dispose();
            }
        }

        [Test]
        public void Fixes_CC021_EveryEmptyCellOfASmallBoardIsReachableOverManySeeds()
        {
            // A Right move on "Rs Ys . . ." slides both blocks one cell (Gs to x = 2, Rs to x = 1), so the free cells are x = 0, 3 and 4.
            var seen = new HashSet<int>();
            for (uint i = 0; i < 300; i++)
            {
                uint seed = (i + 1) * 2654435761u;
                using (var run = StepRun.Execute(GameMode.Standard, "Rs Ys . . .", TestBoards.Right, TestBoards.WithSpawn, seed))
                {
                    var spawned = run.Of(SimEventType.IndicatorSpawned);
                    Assert.AreEqual(1, spawned.Count);
                    Assert.AreEqual(0, spawned[0].Position.y);
                    CollectionAssert.Contains(new[] { 0, 3, 4 }, spawned[0].Position.x);
                    seen.Add(spawned[0].Position.x);
                }
            }
            CollectionAssert.AreEquivalent(new[] { 0, 3, 4 }, seen);
        }

        [Test]
        public void Fixes_CC021_SpawnMakesOneCellDraw_AndPicksTheEmptyCellInIndexOrder()
        {
            const string board = ". . . Rs|. . . Ys|. . . Bs|. . . Rs"; // a Left move slides the column at x = 3 to x = 2
            // Index order x + y * 4 over the free cells after the move, x = 0, 1 and 3.
            int[] freeIndices = { 0, 1, 3, 4, 5, 7, 8, 9, 11, 12, 13, 15 };
            for (uint i = 0; i < 200; i++)
            {
                uint seed = (i + 1) * 2654435761u;
                var replay = new Unity.Mathematics.Random(seed);
                int index = freeIndices[replay.NextInt(0, freeIndices.Length)];
                var expected = new int2(index % 4, index / 4);
                var colour = TestBoards.ColorFromRoll(replay.NextInt(0, 3)); // the colour draw after the cell (CC-007)

                using (var run = StepRun.Execute(GameMode.Standard, board, TestBoards.Left, TestBoards.WithSpawn, seed))
                {
                    var spawned = run.Of(SimEventType.IndicatorSpawned);
                    Assert.AreEqual(1, spawned.Count, "seed " + seed);
                    Assert.AreEqual(expected, spawned[0].Position, "seed " + seed);
                    Assert.AreEqual(colour, spawned[0].Color, "seed " + seed);
                    Assert.AreEqual(replay.state, run.Random.state, "seed " + seed + ": one cell draw, then one colour draw");
                }
            }
        }
    }
}
