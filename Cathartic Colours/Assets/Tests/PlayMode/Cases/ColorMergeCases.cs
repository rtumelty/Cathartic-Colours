// CC-046.3: the Color Merge (CM) cases of docs/wiki/test-plan.md, TP-CM-01 to TP-CM-07, one test each.
// The steps follow the test plan. Merge cases start from a known 4x4 board with spawning off; the plan's one-row examples
// ("[Rs Ys . .]" pressing left) are the bottom row. TP-CM-01, TP-CM-06 and TP-CM-07 are about the indicator, so they spawn.
using System.Collections;
using NUnit.Framework;
using Simulation;
using TestSupport;
using UnityEngine.TestTools;

namespace PlayModeTests
{
    [Category("TP_CM")]
    public class ColorMergeCases : PlaythroughTest
    {
        const GameMode Mode = GameMode.ColorMerge;
        static string Row(string row) => BoardNotation.BottomRow(row);

        [UnityTest, Category("TP_CM_01")]
        public IEnumerator TP_CM_01_FourByFourBoardIndicatorAtTwoTwoAndFirstMove()
        {
            yield return CaseChecks.FirstMove(Driver, Mode, 4, 4, "TP-CM-01");
        }

        [UnityTest, Category("TP_CM_02")]
        public IEnumerator TP_CM_02_TwoDifferentPrimariesMakeASecondary()
        {
            yield return CaseChecks.Merge(Driver, Mode, Row("Rs Ys . ."), Direction.Left, Row("Os . . ."), 10, "TP-CM-02-orange");
            yield return CaseChecks.Merge(Driver, Mode, Row("Rs Bs . ."), Direction.Left, Row("Ps . . ."), 10, "TP-CM-02-purple");
            yield return CaseChecks.Merge(Driver, Mode, Row("Ys Bs . ."), Direction.Left, Row("Gs . . ."), 10, "TP-CM-02-green");
        }

        [UnityTest, Category("TP_CM_03")]
        public IEnumerator TP_CM_03_EqualColoursDoNotMerge()
        {
            yield return CaseChecks.Merge(Driver, Mode, Row("Rs Rs . ."), Direction.Left, Row("Rs Rs . ."), 0, "TP-CM-03");
        }

        [UnityTest, Category("TP_CM_04")]
        public IEnumerator TP_CM_04_SecondaryPlusItsMissingPrimaryClearsBoth()
        {
            yield return CaseChecks.Merge(Driver, Mode, Row("Os Bs . ."), Direction.Left, Row(". . . ."), 100, "TP-CM-04-orange-blue");
            yield return CaseChecks.Merge(Driver, Mode, Row("Ps Ys . ."), Direction.Left, Row(". . . ."), 100, "TP-CM-04-purple-yellow");
            yield return CaseChecks.Merge(Driver, Mode, Row("Gs Rs . ."), Direction.Left, Row(". . . ."), 100, "TP-CM-04-green-red");
        }

        [UnityTest, Category("TP_CM_05")]
        public IEnumerator TP_CM_05_PairsThatDoNotMergeStayAsTheyAre()
        {
            yield return CaseChecks.Merge(Driver, Mode, Row("Os Ps . ."), Direction.Left, Row("Os Ps . ."), 0, "TP-CM-05-two-secondaries");
            yield return CaseChecks.Merge(Driver, Mode, Row("Os Rs . ."), Direction.Left, Row("Os Rs . ."), 0, "TP-CM-05-secondary-and-contained-primary");
        }

        [UnityTest, Category("TP_CM_06")]
        public IEnumerator TP_CM_06_IndicatorNeverMerges()
        {
            // The Blue block above slides right, so the move is valid (CC-061); the Red block is stopped by the indicator.
            yield return Driver.ResumeWith(BoardNotation.Build(4, 4, (1, 0, "Rs"), (2, 0, "i"), (0, 1, "Bs")), Mode, spawnNextColour: true, moveCount: 3, score: 40);

            yield return Driver.Move(Direction.Right);

            string after = Driver.Board();
            Assert.AreEqual("Rs", BoardNotation.TokenAt(after, 1, 0), "The Red block does not move into or merge with the indicator. Board: " + after);
            Assert.IsTrue(BoardNotation.IsResolvedPrimary(BoardNotation.ParseCell(BoardNotation.TokenAt(after, 2, 0))),
                "The indicator became a coloured block in place. Board: " + after);
            Assert.AreEqual(1, BoardNotation.CountIndicators(after), "A new indicator appears. Board: " + after);
            Assert.AreEqual(4, Driver.Blocks(), "Three coloured blocks and the new indicator.");
            Assert.AreEqual(40, Driver.Score, "Score does not change.");
            Assert.AreEqual(4, Driver.MoveCount);
            yield return Driver.Screenshot("TP-CM-06");
        }

        [UnityTest, Category("TP_CM_07")]
        public IEnumerator TP_CM_07_RegressionExtendedPlayFollowsTheColorMergeRules()
        {
            yield return Driver.StartFromMenu(Mode, 4, 4, true);
            var report = new ExtendedPlayReport();

            yield return ExtendedPlay.Run(Driver, Mode, 150, report);

            TestContext.WriteLine("TP-CM-07 " + report.Summary());
            yield return Driver.Screenshot("TP-CM-07-end");
        }
    }
}
