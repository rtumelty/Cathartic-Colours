// CC-035.2: how much the board needs each colour (SpawnNeed) and how much danger the player is in (BoardDanger).
// Board notation as in TestBoards: the first row listed is the top row.
using System.Diagnostics;
using NUnit.Framework;
using Unity.Burst;
using Unity.Collections;
using Unity.Mathematics;
using Random = Unity.Mathematics.Random;

namespace Simulation.Tests
{
    public class SpawnNeedAndDangerTests
    {
        static GameRules RulesFor(GameMode mode) => GameRules.For(mode, StepSettings.Default);

        static int3 Need(GameMode mode, string board, NeedSettings settings, int cellIndex = -1)
        {
            using (var b = TestBoards.Parse(board))
                return SpawnNeed.Compute(RulesFor(mode), b, cellIndex, settings);
        }

        static int3 Need(GameMode mode, string board) => Need(mode, board, NeedSettings.Default);

        // ------------------------------------------------------------------ need, worked examples per mode

        [Test]
        public void Advanced_AThirdOfTheBoardLargePurple_ScoresYellowHighest()
        {
            // Ronan's case: five Large Purple on 4x4. Each is cleared by a Medium Yellow, one merge away (2 each).
            // Red: the Small Red directly (4) and the Medium Blue through a Medium Red (2). Blue: nothing.
            var need = Need(GameMode.AdvancedColorMerge, "Pl Pl Pl .|Pl Pl Rs .|Bm . . .|. . . .");

            Assert.AreEqual(new int3(6, 12, 0), need);
        }

        [Test]
        public void Standard_FavoursTheColoursOnTheBoard_ByHowSoonTheyMerge()
        {
            // Two Small Red direct (4 + 4), a Medium Red one merge away (2); a Large Yellow two merges away (1).
            Assert.AreEqual(new int3(10, 1, 0), Need(GameMode.Standard, "Rs Rs .|Rm . .|. . Yl"));
        }

        [Test]
        public void ColorMerge_ALoneSecondary_ScoresItsMissingPrimary()
        {
            Assert.AreEqual(new int3(0, 0, 4), Need(GameMode.ColorMerge, "Os . .|. . .|. . ."));
        }

        [Test]
        public void ColorMerge_ALonePrimary_ScoresTheOtherTwoPrimaries()
        {
            Assert.AreEqual(new int3(0, 4, 4), Need(GameMode.ColorMerge, "Rs . .|. . .|. . ."));
        }

        [TestCase(GameMode.Standard)]
        [TestCase(GameMode.ColorMerge)]
        [TestCase(GameMode.AdvancedColorMerge)]
        public void EmptyBoard_NeedsNothing(GameMode mode)
        {
            Assert.AreEqual(int3.zero, Need(mode, ". . .|. . .|. . ."));
        }

        [Test]
        public void IndicatorsAndEmptyCells_CountForNothing()
        {
            Assert.AreEqual(new int3(4, 0, 0), Need(GameMode.Standard, "iR i Rs|. . .|. . iY"));
        }

        [TestCase(0, 0)]
        [TestCase(1, 0)]
        [TestCase(2, 1)]
        [TestCase(7, 1)] // clamped to the maximum depth
        public void Depth_LimitsHowFarTheChainLooks(int depth, int expectedRed)
        {
            var settings = new NeedSettings { Measure = NeedMeasure.MergePotential, Depth = depth };

            Assert.AreEqual(expectedRed, Need(GameMode.Standard, "Rl .", settings).x);
        }

        [Test]
        public void ABlockScoresOncePerColour_AtItsNearestDepth()
        {
            // Advanced: a Medium Blue merges with a Medium Red (one merge away, 2), never with a Small Red. Each
            // colour scores the block once, at its nearest depth, never the sum of its depths.
            Assert.AreEqual(new int3(2, 2, 0), Need(GameMode.AdvancedColorMerge, "Bm ."));
        }

        // ------------------------------------------------------------------ need, local (N3)

        [Test]
        public void Local_CountsOnlyTheSpawnCellsRowAndColumn()
        {
            // Spawn cell (2,1), the right of the middle row. Its row holds (1,1); its column holds (2,2) and (2,0).
            // The Small Red at (0,2) is in neither.
            const string board = "Rs . Rs|. Rs .|. . Rs";
            var local = new NeedSettings { Measure = NeedMeasure.Local, Depth = 2 };
            int cell = 2 + 1 * 3;

            Assert.AreEqual(new int3(12, 0, 0), Need(GameMode.Standard, board, local, cell));
            Assert.AreEqual(new int3(16, 0, 0), Need(GameMode.Standard, board, NeedSettings.Default, cell));
        }

        [TestCase(-1)]
        [TestCase(9)]
        public void Local_WithACellOutsideTheBoard_CountsNothing(int cell)
        {
            var local = new NeedSettings { Measure = NeedMeasure.Local, Depth = 2 };

            Assert.AreEqual(int3.zero, Need(GameMode.Standard, "Rs . Rs|. Rs .|. . Rs", local, cell));
        }

        // ------------------------------------------------------------------ available merges

        [TestCase(GameMode.Standard, "Rs . Rs", 1)]       // only empty cells between
        [TestCase(GameMode.Standard, "Rs Ys Rs", 0)]      // another block in the way
        [TestCase(GameMode.Standard, "Rs iR Rs", 0)]      // an indicator in the way, and it never merges
        [TestCase(GameMode.Standard, "Rs|.|Rs", 1)]       // a column
        [TestCase(GameMode.Standard, "Rs Rs|Rs Rs", 4)]   // two rows and two columns, each pair once
        [TestCase(GameMode.ColorMerge, "Os Bs", 1)]       // either way round counts
        [TestCase(GameMode.AdvancedColorMerge, "Rs Rm", 0)]
        public void CountAvailableMerges_CountsPairsASlideCouldMerge(GameMode mode, string board, int expected)
        {
            using (var b = TestBoards.Parse(board))
                Assert.AreEqual(expected, BoardDanger.CountAvailableMerges(RulesFor(mode), b));
        }

        // ------------------------------------------------------------------ danger

        static int Danger(GameMode mode, string board, DangerSettings settings)
        {
            using (var b = TestBoards.Parse(board))
                return BoardDanger.Percent(RulesFor(mode), b, settings);
        }

        static DangerSettings Weights(int fill, int merges, int cap = 4) =>
            new DangerSettings { FillWeight = fill, MergeWeight = merges, MergeCap = cap };

        [Test]
        public void Danger_IsZeroOnAnEmptyBoard()
        {
            Assert.AreEqual(0, Danger(GameMode.Standard, ". .|. .", DangerSettings.Default));
        }

        [TestCase(GameMode.Standard, "Rs Ys|Ys Rs")]
        [TestCase(GameMode.AdvancedColorMerge, "Rs Ys|Bm Pl")]
        public void Danger_IsFullOnAFullBoardWithNoMerges(GameMode mode, string board)
        {
            Assert.AreEqual(100, Danger(mode, board, DangerSettings.Default));
        }

        [Test]
        public void Danger_FullBoardWithPlentyOfMerges_IsTheFillTermOnly()
        {
            // Four merges, at the cap: the merge term is 0.
            Assert.AreEqual(50, Danger(GameMode.Standard, "Rs Rs|Rs Rs", DangerSettings.Default));
        }

        [Test]
        public void Danger_FillOnlyWeights_FollowFillAlone()
        {
            Assert.AreEqual(50, Danger(GameMode.Standard, "Rs Ys|. .", Weights(100, 0)));
            Assert.AreEqual(50, Danger(GameMode.Standard, "Rs Rs|. .", Weights(100, 0)));
        }

        [Test]
        public void Danger_MergeOnlyWeights_FollowHowFewMergesAreLeft()
        {
            Assert.AreEqual(100, Danger(GameMode.Standard, "Rs Ys|Ys Rs", Weights(0, 100)));
            // Two merges of a cap of 4 on a full board: half the merge term.
            Assert.AreEqual(50, Danger(GameMode.Standard, "Rs Rs|Rs Bs", Weights(0, 100)));
            // Half full with no merges: scaled by fill, so half.
            Assert.AreEqual(50, Danger(GameMode.Standard, "Rs Ys|. .", Weights(0, 100)));
        }

        [Test]
        public void Danger_IsClampedTo100()
        {
            Assert.AreEqual(100, Danger(GameMode.Standard, "Rs Ys|Ys Rs", Weights(100, 100)));
        }

        [Test]
        public void Danger_ACapBelowOne_CountsAsOne()
        {
            Assert.AreEqual(100, Danger(GameMode.Standard, "Rs Ys|Ys Rs", Weights(0, 100, cap: 0)));
            Assert.AreEqual(0, Danger(GameMode.Standard, "Rs Rs|Rs Bs", Weights(0, 100, cap: 0)));
        }

        // ------------------------------------------------------------------ Burst and timing budget

        [TestCase(GameMode.Standard)]
        [TestCase(GameMode.ColorMerge)]
        [TestCase(GameMode.AdvancedColorMerge)]
        public void NeedAndDanger_UnderBurst_MatchManaged(GameMode mode)
        {
            var burst = BurstCompiler.CompileFunctionPointer<NeedDangerProbe.RunDelegate>(NeedDangerProbe.Run);

            var burstResult = new NeedDangerProbe.Result();
            burst.Invoke((int)mode, 8, 77u, 1, ref burstResult);
            var managedResult = new NeedDangerProbe.Result();
            NeedDangerProbe.RunManaged((int)mode, 8, 77u, 1, ref managedResult);

            Assert.AreEqual(0, burstResult.RanManaged, "The function pointer ran as managed code, not Burst.");
            Assert.AreEqual(managedResult.Checksum, burstResult.Checksum);
            Assert.AreNotEqual(0, burstResult.Checksum, "The probe board should need something.");
        }

        // Per spawn the policy computes need once and danger once. The budget is for the Burst-compiled code the game
        // runs (BoardStepSystem is [BurstCompile]); managed timings are printed for reference only. The fastest of
        // five batches is used, so a GC pause or a busy machine doesn't fail the test.
        [TestCase(4, 20.0)]
        [TestCase(8, 50.0)]
        [TestCase(16, 200.0)]
        public void NeedAndDanger_StayWithinTheTimingBudgetPerSpawn(int size, double budgetMicroseconds)
        {
            const int iterations = 2000;
            var burst = BurstCompiler.CompileFunctionPointer<NeedDangerProbe.RunDelegate>(NeedDangerProbe.Run);
            var result = new NeedDangerProbe.Result();
            burst.Invoke((int)GameMode.AdvancedColorMerge, size, 5u, 10, ref result); // warm up

            foreach (GameMode mode in new[] { GameMode.Standard, GameMode.ColorMerge, GameMode.AdvancedColorMerge })
            {
                double best = double.MaxValue, bestManaged = double.MaxValue;
                for (int batch = 0; batch < 5; batch++)
                {
                    var watch = Stopwatch.StartNew();
                    burst.Invoke((int)mode, size, 5u, iterations, ref result);
                    watch.Stop();
                    best = System.Math.Min(best, watch.Elapsed.TotalMilliseconds * 1000.0 / iterations);

                    watch.Restart();
                    NeedDangerProbe.RunManaged((int)mode, size, 5u, iterations / 10, ref result);
                    watch.Stop();
                    bestManaged = System.Math.Min(bestManaged, watch.Elapsed.TotalMilliseconds * 1000.0 / (iterations / 10));
                }

                TestContext.WriteLine($"{size}x{size} {mode}: Burst {best:F2} us, managed {bestManaged:F2} us per spawn " +
                                      $"(budget {budgetMicroseconds} us)");
                UnityEngine.Debug.Log($"CC-035 timing {size}x{size} {mode}: Burst {best:F2} us, managed {bestManaged:F2} us per spawn (budget {budgetMicroseconds} us)");
                Assert.Less(best, budgetMicroseconds, $"{size}x{size} {mode}");
            }
        }
    }

    /// <summary>
    /// Fills a board of the given size with seeded blocks (about three in four cells, every colour and size), then
    /// computes need (whole board and local) and danger <c>iterations</c> times. Burst-compiled through a function
    /// pointer, or run managed.
    /// </summary>
    [BurstCompile]
    public static class NeedDangerProbe
    {
        public struct Result
        {
            public int RanManaged;
            public int Checksum;
        }

        public delegate void RunDelegate(int mode, int size, uint seed, int iterations, ref Result result);

        [BurstCompile(CompileSynchronously = true)]
        public static void Run(int mode, int size, uint seed, int iterations, ref Result result) =>
            RunCore(mode, size, seed, iterations, ref result);

        public static void RunManaged(int mode, int size, uint seed, int iterations, ref Result result) =>
            RunCore(mode, size, seed, iterations, ref result);

        private static void RunCore(int mode, int size, uint seed, int iterations, ref Result result)
        {
            MarkManaged(ref result.RanManaged);

            var rules = GameRules.For((GameMode)mode, StepSettings.Default);
            var board = new BoardState(size, size, Allocator.Temp);
            var random = new Random(seed);
            for (int i = 0; i < board.Cells.Length; i++)
            {
                if (random.NextInt(0, 4) == 0)
                    continue;
                board.Cells[i] = Block.Of((BlockColor)random.NextInt(1, 8), (BlockSize)random.NextInt(1, 4));
            }

            var whole = NeedSettings.Default;
            var local = new NeedSettings { Measure = NeedMeasure.Local, Depth = 2 };
            var danger = DangerSettings.Default;
            int checksum = 0;
            for (int n = 0; n < iterations; n++)
            {
                int cell = n % board.Cells.Length;
                var settings = (n & 1) == 0 ? whole : local;
                int3 need = SpawnNeed.Compute(rules, board, cell, settings);
                checksum = checksum * 31 + need.x * 7 + need.y * 5 + need.z * 3 + BoardDanger.Percent(rules, board, danger);
            }
            result.Checksum = checksum;
            board.Dispose();
        }

        [BurstDiscard]
        private static void MarkManaged(ref int ranManaged) => ranManaged = 1;
    }
}
