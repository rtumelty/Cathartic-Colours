// PlayMode check of the development-build state probe (CC-047.3) against the GameDriver's readouts: the probe must
// report the same board, score, move count and HUD text as the driver for the same game, and the audio events it
// recorded. Runs in the editor and on the phone.
using System.Collections;
using System.Linq;
using Gameplay.Dev;
using NUnit.Framework;
using Simulation;
using TestSupport;
using UnityEngine.TestTools;

namespace PlayModeTests
{
    [Category("CC047")]
    public class DevStateProbeTests : PlaythroughTest
    {
        [UnityTest]
        public IEnumerator Probe_MatchesTheDriverForTheSameGame()
        {
            yield return Driver.ResumeWith(BoardNotation.BottomRow(". . Rs Rs"), GameMode.Standard, moveCount: 3, score: 40);
            DevAudioRecorderSystem.EnsureInDefaultWorld();
            DevAudioRecorderSystem.Clear();

            yield return Driver.Move(Direction.Right);

            var state = DevStateProbe.Capture("probe-test");
            Assert.AreEqual("probe-test", state.requestId);
            Assert.IsTrue(state.game.present);
            Assert.AreEqual(Driver.Board(), state.game.board, "Board");
            Assert.AreEqual(Driver.Score, state.game.score, "Score");
            Assert.AreEqual(Driver.MoveCount, state.game.moves, "Moves");
            Assert.AreEqual(Driver.Mode.ToString(), state.game.mode, "Mode");
            Assert.AreEqual(Driver.GridWidth, state.game.width);
            Assert.AreEqual(Driver.GridHeight, state.game.height);
            Assert.AreEqual(Driver.IsGameOver, state.game.gameOver);

            Assert.IsTrue(state.ui.Any(e => e.text == Driver.ScoreText), $"An element shows '{Driver.ScoreText}'.");
            Assert.IsTrue(state.ui.Any(e => e.text == Driver.MovesText), $"An element shows '{Driver.MovesText}'.");
            var visible = state.ui.Where(e => e.visible).ToArray();
            Assert.IsNotEmpty(visible, "Some elements are visible.");
            Assert.IsTrue(visible.All(e => e.width > 0 && e.height > 0), "Visible elements have a rectangle.");

            Assert.IsTrue(state.audio.Any(a => a.EndsWith(" event:/Block_Move")), "The move event was recorded: " + string.Join(", ", state.audio));
            Assert.IsTrue(state.audio.Any(a => a.EndsWith(" event:/Block_Merge_Small")), "The merge event was recorded: " + string.Join(", ", state.audio));
        }
    }
}
