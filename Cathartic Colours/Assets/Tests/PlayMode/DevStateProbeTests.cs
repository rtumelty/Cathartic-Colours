// PlayMode check of the development-build state probe (CC-047.3) against the GameDriver's readouts: the probe must
// report the same board, score, move count and HUD text as the driver for the same game, and the audio events it
// recorded. Runs in the editor and on the phone.
using System.Collections;
using System.Linq;
using Gameplay.Dev;
using NUnit.Framework;
using Simulation;
using TestSupport;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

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

            Assert.IsTrue(state.audio.Any(a => a.EndsWith(" event:/SFX/BlockMove")), "The move event was recorded: " + string.Join(", ", state.audio));
            Assert.IsTrue(state.audio.Any(a => a.EndsWith(" event:/SFX/BlockMergeSmall")), "The merge event was recorded: " + string.Join(", ", state.audio));
        }

        // CC-035.5: a resumed game takes the profile in the configuration's slot for its mode, and the probe shows the weights.
        [UnityTest]
        public IEnumerator Probe_ShowsTheSpawnWeightsOfAResumedGame_WithAProfileInTheAdvancedSlot()
        {
            var profile = ScriptableObject.CreateInstance<Data.SpawnBiasProfile>();
            profile.policy = SpawnColorPolicyKind.NeedBiased;
            profile.helpThreshold = 0;
            profile.helpExponent = 0f;
            profile.helpCap = 100;
            var menuConfiguration = (Data.GameConfiguration)null;
            Data.SpawnBiasProfile previous = null;
            try
            {
                Driver.WriteSave("Pl Pl Pl .|Pl Pl Rs .|Bm . . .|. . . .", GameMode.AdvancedColorMerge);
                yield return Driver.OpenMenu();
                yield return GameDriver.WaitUntil(() => Driver.IsShown("resume-game-button"), "the Resume button to show");
                menuConfiguration = GameManager.MenuConfiguration; // a runtime copy of Default.asset, so the asset is never touched
                previous = menuConfiguration.advancedColorMergeSpawnBias;
                menuConfiguration.advancedColorMergeSpawnBias = profile;
                yield return Driver.Click("resume-game-button");
                yield return Driver.WaitForGameplay();

                var game = DevStateProbe.Capture("spawn-test").game;

                Assert.IsTrue(game.present);
                Assert.AreEqual("NeedBiased", game.spawnPolicy);
                Assert.Greater(game.danger, 0, "Danger");
                Assert.Greater(game.spawnWeights.primaryB, game.spawnWeights.primaryA, "Yellow over Red: " + JsonUtility.ToJson(game.spawnWeights));
                Assert.Greater(game.spawnWeights.primaryB, game.spawnWeights.primaryC, "Yellow over Blue: " + JsonUtility.ToJson(game.spawnWeights));
            }
            finally
            {
                if (menuConfiguration != null)
                    menuConfiguration.advancedColorMergeSpawnBias = previous; // leave the configuration as it was
                Object.DestroyImmediate(profile);
            }
        }

        // CC-035.6: Standard's slot stays empty, so its games keep the even split.
        [UnityTest]
        public IEnumerator Probe_ShowsAnEvenSplit_WhenTheModesSlotIsEmpty()
        {
            yield return Driver.ResumeWith(BoardNotation.BottomRow(". . Rs Rs"), GameMode.Standard);

            var game = DevStateProbe.Capture("spawn-uniform").game;

            Assert.AreEqual("Uniform", game.spawnPolicy);
            Assert.AreEqual(1, game.spawnWeights.primaryA);
            Assert.AreEqual(1, game.spawnWeights.primaryB);
            Assert.AreEqual(1, game.spawnWeights.primaryC);
        }

        // CC-035.6: Advanced Color Merge ships with a need-biased profile on Default.asset, so a resumed game uses it.
        [UnityTest]
        public IEnumerator Probe_ShowsTheShippedProfile_ForAdvancedColorMerge()
        {
            yield return Driver.ResumeWith("Pl Pl Pl .|Pl Pl Rs .|Bm . . .|. . . .", GameMode.AdvancedColorMerge);

            var game = DevStateProbe.Capture("spawn-shipped").game;

            Assert.AreEqual("NeedBiased", game.spawnPolicy);
            Assert.Greater(game.danger, 0, "Danger");
        }
    }
}
