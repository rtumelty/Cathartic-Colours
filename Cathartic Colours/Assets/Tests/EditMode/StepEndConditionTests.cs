// Written from docs/wiki/systems/merge-rules.md ("End conditions") and the CC-006.2 API contract,
// without reading the simulation implementation.
//
// Game over = no empty cell AND no block with a 4-neighbour for which the current mode's CanMerge(block, neighbour)
// is true. The indicator counts as an occupied cell. Diagonal neighbours do not count.
using NUnit.Framework;
using Unity.Mathematics;

namespace Simulation.Tests
{
    public class StepEndConditionTests
    {
        static bool HasPair(GameMode mode, in BoardState board)
        {
            switch (mode)
            {
                case GameMode.ColorMerge:
                {
                    var r = new ColorMergeRules();
                    return BoardSimulation.HasMergeablePair(in board, in r);
                }
                case GameMode.AdvancedColorMerge:
                {
                    var r = new AdvancedColorMergeRules();
                    return BoardSimulation.HasMergeablePair(in board, in r);
                }
                default:
                {
                    var r = new StandardMergeRules();
                    return BoardSimulation.HasMergeablePair(in board, in r);
                }
            }
        }

        static bool IsOverGeneric(GameMode mode, in BoardState board)
        {
            switch (mode)
            {
                case GameMode.ColorMerge:
                {
                    var r = new ColorMergeRules();
                    return BoardSimulation.IsGameOver(in board, in r);
                }
                case GameMode.AdvancedColorMerge:
                {
                    var r = new AdvancedColorMergeRules();
                    return BoardSimulation.IsGameOver(in board, in r);
                }
                default:
                {
                    var r = new StandardMergeRules();
                    return BoardSimulation.IsGameOver(in board, in r);
                }
            }
        }

        // mode, board, hasEmptyCell, hasMergeablePair, isGameOver
        [TestCase(GameMode.Standard, "Rs Ys|Ys Rs", false, false, true, TestName = "Standard_FullBoard_OnlyDiagonalMatches_GameOver")]
        [TestCase(GameMode.Standard, "Rs Rs|Ys Bs", false, true, false, TestName = "Standard_FullBoard_HorizontalPair_NotGameOver")]
        [TestCase(GameMode.Standard, "Rs Ys|Rs Bs", false, true, false, TestName = "Standard_FullBoard_VerticalPair_NotGameOver")]
        [TestCase(GameMode.Standard, "Rl Rl|Ys Bs", false, true, false, TestName = "Standard_FullBoard_LargePair_NotGameOver")]
        [TestCase(GameMode.Standard, "Rs Rm|Rm Rs", false, false, true, TestName = "Standard_FullBoard_SameColourDifferentSize_GameOver")]
        [TestCase(GameMode.Standard, "Rs i|Ys Bs", false, false, true, TestName = "Standard_FullBoard_IndicatorCountsAsOccupied_GameOver")]
        [TestCase(GameMode.Standard, "As i|Ys Bs", false, false, true, TestName = "Standard_FullBoard_RainbowNextToIndicatorDoesNotMerge_GameOver")]
        [TestCase(GameMode.Standard, ". Ys|Ys Rs", true, false, false, TestName = "Standard_EmptyCell_NotGameOver")]
        [TestCase(GameMode.Standard, "i .", true, false, false, TestName = "Standard_IndicatorAndEmptyCell_NotGameOver")]
        [TestCase(GameMode.Standard, ". . .", true, false, false, TestName = "Standard_EmptyBoard_NotGameOver")]
        [TestCase(GameMode.Standard, "Rs", false, false, true, TestName = "Standard_FullOneByOne_GameOver")]
        [TestCase(GameMode.Standard, ".", true, false, false, TestName = "Standard_EmptyOneByOne_NotGameOver")]
        [TestCase(GameMode.Standard, "Rm Bm|Bm Rm", false, false, true, TestName = "Standard_MediumPrimaries_DoNotMerge_GameOver")]
        [TestCase(GameMode.ColorMerge, "Rs Rs|Rs Rs", false, false, true, TestName = "ColorMerge_FullBoardEqualColours_GameOver")]
        [TestCase(GameMode.ColorMerge, "Rs Ys|Ys Rs", false, true, false, TestName = "ColorMerge_FullBoardRedYellow_NotGameOver")]
        [TestCase(GameMode.ColorMerge, "Os Ps|Ps Os", false, false, true, TestName = "ColorMerge_FullBoardSecondaries_GameOver")]
        [TestCase(GameMode.ColorMerge, "Os Bs|Bs Os", false, true, false, TestName = "ColorMerge_FullBoardOrangeBlue_NotGameOver")]
        [TestCase(GameMode.ColorMerge, "As Rs|Rs As", false, false, true, TestName = "ColorMerge_FullBoardRainbow_GameOver")]
        [TestCase(GameMode.ColorMerge, "Rs i|Rs Rs", false, false, true, TestName = "ColorMerge_FullBoardIndicatorAndEqualColours_GameOver")]
        [TestCase(GameMode.ColorMerge, "Rl Ys|Bs Bs", false, true, false, TestName = "ColorMerge_FullBoardSizeIgnored_NotGameOver")]
        [TestCase(GameMode.ColorMerge, "Rs .|Rs Rs", true, false, false, TestName = "ColorMerge_EmptyCell_NotGameOver")]
        [TestCase(GameMode.AdvancedColorMerge, "Rs Ys|Ys Rs", false, false, true, TestName = "Advanced_FullBoardSmallDifferentColours_GameOver")]
        [TestCase(GameMode.AdvancedColorMerge, "Rs Rs|Ys Bs", false, true, false, TestName = "Advanced_FullBoardSmallSamePair_NotGameOver")]
        [TestCase(GameMode.AdvancedColorMerge, "Rm Bm|Bm Rm", false, true, false, TestName = "Advanced_FullBoardMediumDifferentPrimaries_NotGameOver")]
        [TestCase(GameMode.AdvancedColorMerge, "Rm Rm|Rm Rm", false, false, true, TestName = "Advanced_FullBoardMediumSameColour_GameOver")]
        [TestCase(GameMode.AdvancedColorMerge, "Rs Rm|Rm Rs", false, false, true, TestName = "Advanced_FullBoardSmallAndMedium_GameOver")]
        [TestCase(GameMode.AdvancedColorMerge, "Pl Ym|Yl Yl", false, true, false, TestName = "Advanced_FullBoardLargeSecondaryNextToMediumPrimary_NotGameOver")]
        [TestCase(GameMode.AdvancedColorMerge, "Al Al|Ys Bs", false, true, false, TestName = "Advanced_FullBoardRainbowLargePair_NotGameOver")]
        [TestCase(GameMode.AdvancedColorMerge, "Al Am|Am Al", false, false, true, TestName = "Advanced_FullBoardRainbowMixedSizes_GameOver")]
        [TestCase(GameMode.AdvancedColorMerge, "Rs i|Ys Bm", false, false, true, TestName = "Advanced_FullBoardIndicator_GameOver")]
        public void EndCondition_Direct(GameMode mode, string board, bool hasEmpty, bool hasPair, bool isOver)
        {
            using (var b = TestBoards.Parse(board))
            {
                Assert.AreEqual(hasEmpty, BoardSimulation.HasEmptyCell(in b), "HasEmptyCell");
                Assert.AreEqual(hasPair, HasPair(mode, in b), "HasMergeablePair (generic)");
                Assert.AreEqual(isOver, IsOverGeneric(mode, in b), "IsGameOver (generic)");
                Assert.AreEqual(isOver, BoardSimulation.IsGameOver(in b, GameRules.For(mode, StepSettings.Default)), "IsGameOver (GameRules)");
            }
        }

        [Test]
        public void HasEmptyCell_IndicatorCountsAsOccupied()
        {
            using (var b = TestBoards.Parse("Rs Ys|Ys i"))
                Assert.IsFalse(BoardSimulation.HasEmptyCell(in b), "an indicator is an occupied cell");
            using (var b = TestBoards.Parse("Rs Ys|Ys ."))
                Assert.IsTrue(BoardSimulation.HasEmptyCell(in b));
        }

        [Test]
        public void HasMergeablePair_IgnoresEmptyCells()
        {
            using (var b = TestBoards.Parse(". . .|. . ."))
            {
                var rules = new StandardMergeRules();
                Assert.IsFalse(BoardSimulation.HasMergeablePair(in b, in rules));
            }
        }

        [Test]
        public void HasMergeablePair_OnlyCountsFourNeighbours_NotAcrossAGap()
        {
            using (var b = TestBoards.Parse("Rs . Rs"))
            {
                var rules = new StandardMergeRules();
                Assert.IsFalse(BoardSimulation.HasMergeablePair(in b, in rules), "an empty cell between them is not adjacency");
            }
        }

        // ------------------------------------------------------------------ through Step

        [TestCase(GameMode.Standard)]
        [TestCase(GameMode.ColorMerge)]
        [TestCase(GameMode.AdvancedColorMerge)]
        public void Step_FillingTheLastCellWithTheIndicator_WhenNothingCanMerge_IsGameOver(GameMode mode)
        {
            // Row "Rs Ys ." in the mode where Rs and Gs cannot merge (Standard, Advanced) ... for Color Merge use equal colours.
            string board = mode == GameMode.ColorMerge ? ". Rs Rs" : ". Rs Ys";
            // Both blocks slide left one cell and can't merge, so the one free cell is x2, where the indicator goes.
            const uint seed = 1u;

            using (var run = StepRun.Execute(mode, board, TestBoards.Left, TestBoards.WithSpawn, seed))
            {
                Assert.IsTrue(run.Result.Accepted);
                Assert.IsFalse(run.Result.SpawnFailed);
                Assert.IsTrue(run.Result.GameOver, "full board and the indicator never merges");
                var gameOver = run.Of(SimEventType.GameOver);
                Assert.AreEqual(1, gameOver.Count, "one GameOver event");
                Assert.AreEqual(SimEventType.GameOver, run.Events[run.Events.Length - 1].Type, "GameOver is the last event");
            }
        }

        [Test]
        public void Step_BoardWithAnEmptyCellAfterTheMove_IsNotGameOver_AndEmitsNoGameOverEvent()
        {
            using (var run = StepRun.Execute(GameMode.Standard, "Rs Ys . .", TestBoards.Right, TestBoards.NoSpawn))
            {
                Assert.IsFalse(run.Result.GameOver);
                Assert.AreEqual(0, run.Of(SimEventType.GameOver).Count);
            }
        }

        [Test]
        public void Step_MergingOnAFullBoard_FreesACell_NotGameOver()
        {
            using (var run = StepRun.Execute(GameMode.Standard, "Rs Rs|Ys Bs", TestBoards.Right, TestBoards.NoSpawn))
            {
                TestBoards.AssertBoard(". Rm|Ys Bs", run.Board);
                Assert.IsFalse(run.Result.GameOver);
            }
        }

        [Test]
        public void Step_GameOverFlagMatchesIsGameOverOnTheResultingBoard()
        {
            foreach (GameMode mode in new[] { GameMode.Standard, GameMode.ColorMerge, GameMode.AdvancedColorMerge })
            {
                for (uint seed = 1; seed <= 25; seed++)
                {
                    using (var run = StepRun.Execute(mode, "Rs Ys . .|Bs Rs Ys .|. Bs Rs .", TestBoards.Right, TestBoards.WithSpawn, seed))
                    {
                        Assert.AreEqual(BoardSimulation.IsGameOver(run.Board, GameRules.For(mode, StepSettings.Default)), run.Result.GameOver, mode + " seed " + seed);
                    }
                }
            }
        }
    }
}
