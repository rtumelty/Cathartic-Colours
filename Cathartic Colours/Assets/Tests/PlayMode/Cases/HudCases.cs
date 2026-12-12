// CC-046.3: the Gameplay HUD cases of docs/wiki/test-plan.md, TP-HUD-01 to TP-HUD-07 (except two that stay manual).
// The steps follow the test plan; the HUD is read from the scene's own labels.
//  - TP-HUD-02 (board framing) stays manual: it depends on the real screen size, which a batchmode editor doesn't have
//    (CC-047 will run it on a device).
//  - TP-HUD-06 (wobble, particles) stays manual: it is about animation timing and looks.
using System.Collections;
using NUnit.Framework;
using Simulation;
using TestSupport;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace PlayModeTests
{
    [Category("TP_HUD")]
    public class HudCases : PlaythroughTest
    {
        [UnityTest, Category("TP_HUD_01")]
        public IEnumerator TP_HUD_01_HeaderAndFooterShowTheirContentAtStart()
        {
            yield return Driver.StartFromMenu(GameMode.Standard, 6, 6, true);
            yield return Driver.Screenshot("TP-HUD-01");

            Assert.AreEqual("Cathartic Colours", Driver.Text("title"));
            Assert.AreEqual("Moves: 0", Driver.MovesText);
            Assert.AreEqual("Score: 0", Driver.ScoreText);
            Assert.AreEqual("Your turn...", Driver.StatusText);

            var instruction = Driver.Find<VisualElement>("instruction-text").Q<Label>();
            StringAssert.StartsWith("Merge matching tiles", instruction.text, "The footer's instruction line describes the mode.");
            Assert.IsTrue(Driver.IsShown("instruction-text"));

            bool hint = false;
            Driver.Find<VisualElement>("footer").Query<Label>().ForEach(l => hint |= l.text == "Swipe / Arrow Keys / WASD to Move");
            Assert.IsTrue(hint, "The footer shows 'Swipe / Arrow Keys / WASD to Move'.");
            Assert.IsTrue(Driver.IsShown("footer-main-menu-button"));
            Assert.AreEqual("Main Menu", Driver.Text("footer-main-menu-button"));
        }

        // CC-075.5: the help text names the active palette's colours. Exact texts per mode and scheme (US spelling, as the UI).
        const string PaintColorMerge =
            "Mix colors like paint\n(Red+Yellow=Orange, Red+Blue=Purple, Yellow+Blue=Green)\nMix + its missing color = Rainbow (clears)";
        const string LightColorMerge =
            "Mix colors like light\n(Red+Green=Yellow, Red+Blue=Magenta, Green+Blue=Cyan)\nMix + its missing color = Rainbow (clears)";
        const string AdvancedColorMergeHelp =
            "Small same color → Medium\nMedium different colors → Large mix\nLarge mix + its missing Medium color → Rainbow\nRainbow + Rainbow → Clear";
        const string StandardHelp = "Merge matching tiles\nSmall → Medium → Large → Clear";

        static string ExpectedHelp(GameMode mode, Data.ColorScheme scheme) => mode switch
        {
            GameMode.ColorMerge => scheme == Data.ColorScheme.Light ? LightColorMerge : PaintColorMerge,
            GameMode.AdvancedColorMerge => AdvancedColorMergeHelp,
            _ => StandardHelp,
        };

        string InstructionText => Driver.Find<VisualElement>("instruction-text").Q<Label>().text;

        void AssertHelpText(GameMode mode, Data.ColorScheme scheme)
        {
            string text = InstructionText;
            Assert.AreEqual(ExpectedHelp(mode, scheme), text, $"{mode} help text in the {scheme} scheme");
            foreach (var banned in new[] { "White", "Secondary", "secondary" })
                StringAssert.DoesNotContain(banned, text);
            if (scheme == Data.ColorScheme.Paint)
                foreach (var banned in new[] { "Magenta", "Cyan" }) StringAssert.DoesNotContain(banned, text);
            else
                foreach (var banned in new[] { "Orange", "Purple" }) StringAssert.DoesNotContain(banned, text);
        }

        [UnityTest, Category("TP_HUD_15")]
        public IEnumerator TP_HUD_15_HelpTextNamesTheActiveSchemesColoursAndFollowsASchemeChange()
        {
            foreach (var mode in new[] { GameMode.Standard, GameMode.ColorMerge, GameMode.AdvancedColorMerge })
            {
                // Paint, the default; then the scheme switches in the middle of the game.
                yield return Driver.StartFromMenu(mode, 6, 6, true);
                AssertHelpText(mode, Data.ColorScheme.Paint);
                yield return Driver.Screenshot("TP-HUD-15-paint-" + mode);

                GameManager.SetColorScheme(Data.ColorScheme.Light);
                yield return GameDriver.Frames(3);
                AssertHelpText(mode, Data.ColorScheme.Light);
                yield return Driver.Screenshot("TP-HUD-15-light-" + mode);

                GameManager.SetColorScheme(Data.ColorScheme.Paint);
                yield return GameDriver.Frames(3);
                AssertHelpText(mode, Data.ColorScheme.Paint);

                // A game started in the light scheme shows light names from the first frame.
                yield return Driver.OpenMenu();
                GameManager.SetColorScheme(Data.ColorScheme.Light);
                yield return Driver.StartFromMenu(mode, 6, 6, true);
                AssertHelpText(mode, Data.ColorScheme.Light);
                GameManager.SetColorScheme(Data.ColorScheme.Paint);
            }
        }

        [UnityTest, Category("TP_HUD_03")]
        public IEnumerator TP_HUD_03_StatusLabelShowsYourTurnWhileWaitingAndGridFullAtGameOver()
        {
            yield return Driver.ResumeWith(CaseChecks.AlmostFullCheckerboard, GameMode.Standard, spawnNextColour: true);
            Assert.AreEqual("Your turn...", Driver.StatusText, "The game waits for input.");
            yield return Driver.Screenshot("TP-HUD-03-waiting");

            yield return Driver.Move(CaseChecks.GameOverMove);
            yield return GameDriver.Frames(2);

            Assert.IsTrue(Driver.IsGameOver);
            Assert.AreEqual("Grid Full!", Driver.StatusText);
            yield return Driver.Screenshot("TP-HUD-03-game-over");
        }

        [UnityTest, Category("TP_HUD_04")]
        public IEnumerator TP_HUD_04_MoveCounterRisesByOnePerMoveThatMovesABlock()
        {
            // Spawning off: the starting indicator resolves on its own at (2, 2) and is the only block (CC-061).
            yield return Driver.StartFromMenu(GameMode.Standard, 4, 4, false);
            yield return GameDriver.WaitUntil(() => BoardNotation.CountIndicators(Driver.Board()) == 0, "the starting indicator to resolve");
            Assert.AreEqual("Moves: 0", Driver.MovesText);

            // The block walks to the left wall, then keeps being pressed against it.
            yield return Driver.Move(Direction.Left);
            Driver.AssertBoard(BoardNotation.Build(4, 4, (1, 2, "?")));
            Assert.AreEqual("Moves: 1", Driver.MovesText);
            yield return Driver.Move(Direction.Left);
            Driver.AssertBoard(BoardNotation.Build(4, 4, (0, 2, "?")), "The block reached the wall");
            Assert.AreEqual("Moves: 2", Driver.MovesText);

            yield return Driver.Move(Direction.Left);
            Driver.AssertBoard(BoardNotation.Build(4, 4, (0, 2, "?")), "Nothing can move");
            Assert.AreEqual("Moves: 2", Driver.MovesText, "A press where nothing moves isn't counted (CC-061).");
            yield return Driver.Move(Direction.Left);
            Assert.AreEqual("Moves: 2", Driver.MovesText);
            Assert.AreEqual(2, Driver.MoveCount);
            yield return Driver.Screenshot("TP-HUD-04");
        }

        [UnityTest, Category("TP_HUD_05")]
        public IEnumerator TP_HUD_05_ScoreLabelShowsTheRunningTotal()
        {
            // Move 1 right: the Red pair merges. Move 2 up: the two Yellow blocks (moved to column 1 by move 1) merge.
            string start = BoardNotation.Build(4, 4, (2, 0, "Rs"), (3, 0, "Rs"), (0, 2, "Ys"), (0, 3, "Ys"));
            yield return Driver.ResumeWith(start, GameMode.Standard);
            Assert.AreEqual("Score: 0", Driver.ScoreText);

            yield return Driver.Move(Direction.Right);
            Assert.AreEqual("Score: 10", Driver.ScoreText, "The first Small-pair merge adds 10.");
            Driver.AssertBoard(BoardNotation.Build(4, 4, (3, 0, "Rm"), (1, 2, "Ys"), (1, 3, "Ys")));

            yield return Driver.Move(Direction.Up);
            Assert.AreEqual("Score: 20", Driver.ScoreText, "The second merge shows the running total, not the last gain.");
            Driver.AssertBoard(BoardNotation.Build(4, 4, (3, 1, "Rm"), (1, 3, "Ym")));

            yield return Driver.Move(Direction.Down);
            Assert.AreEqual("Score: 20", Driver.ScoreText, "A move with no merge leaves the score alone.");
            yield return Driver.Screenshot("TP-HUD-05");
        }

        [UnityTest, Category("TP_HUD_07")]
        public IEnumerator TP_HUD_07_GridUsesTheBoardStylesColours()
        {
            // CC-018.2: the grid is one quad drawn by the NeonGrid shader, coloured from the BoardStyle (it used to be a
            // cube per cell tinted by the colour profile's grid colour).
            yield return Driver.StartFromMenu(GameMode.Standard, 4, 4, true);
            yield return Driver.Screenshot("TP-HUD-07");

            var renderer = PresentationRegistry.ActiveGameRenderer;
            Assert.IsNotNull(renderer, "The gameplay scene has a GameRenderer.");
            var style = renderer.Style;
            Assert.IsNotNull(style, "The GameRenderer has a BoardStyle.");
            Assert.IsNotNull(renderer.GridRenderer, "The grid quad exists.");

            var material = renderer.GridRenderer.sharedMaterial;
            AssertColour(style.gridLineColor, material.GetColor("_LineColor"), "line colour");
            AssertColour(style.cellFill, material.GetColor("_CellFill"), "cell fill");
            Assert.AreEqual(style.gridLineWidth, material.GetFloat("_LineWidth"), 0.0001f, "line width");
            Assert.AreEqual(style.gridGlowIntensity, material.GetFloat("_GlowStrength"), 0.0001f, "glow strength");
            Assert.AreEqual(4f, material.GetVector("_Cells").x, "The grid is 4 cells wide.");
            Assert.AreEqual(4f, material.GetVector("_Cells").y, "The grid is 4 cells high.");
        }

        static void AssertColour(Color expected, Color actual, string what)
        {
            Assert.AreEqual(expected.r, actual.r, 0.005f, $"{what} red");
            Assert.AreEqual(expected.g, actual.g, 0.005f, $"{what} green");
            Assert.AreEqual(expected.b, actual.b, 0.005f, $"{what} blue");
        }
    }
}
