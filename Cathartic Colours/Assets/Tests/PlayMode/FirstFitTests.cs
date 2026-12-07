// CC-059.1: the board is never shown unfitted. The camera is fitted from the first layout; until then the board, tiles
// and grid are not drawn (only the background shows), and after the fit they fade in. If no layout arrives the camera is
// fitted with no header or footer after a short wait, so the board never stays hidden. A new game, a resumed game and a
// restart all end up fitted.
//
// Tests that need "no layout" set LayoutObserver.SuppressNotifications; tests that must see the held-back board set a
// long GameRenderer.LayoutFallbackSeconds, so the fallback can't fit it before the test looks. Both are put back after
// every test.
using System;
using System.Collections;
using System.Linq;
using Data;
using Gameplay;
using NUnit.Framework;
using Simulation;
using TestSupport;
using UnityEngine;
using UnityEngine.TestTools;

namespace PlayModeTests
{
    public class FirstFitTests : PlaythroughTest
    {
        static readonly string SmallBoard = BoardNotation.Build(4, 3, (0, 0, "Rs"), (1, 0, "Rs"), (3, 2, "Gl"), (2, 2, "i"));

        static GameRenderer Game => PresentationRegistry.ActiveGameRenderer;

        [TearDown]
        public void PutTheHooksBack()
        {
            LayoutObserver.SuppressNotifications = false;
            GameRenderer.LayoutFallbackSeconds = 0.5f;
        }

        static IEnumerator WaitFor(Func<bool> condition, string what, float seconds = 10f)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline)
                    Assert.Fail("Timed out waiting for " + what + ".");
                yield return null;
            }
        }

        // Every renderer the game draws the board with: the tiles, halos, pings, rings, particles and the grid.
        static Renderer[] BoardRenderers() => Game.GetComponentsInChildren<Renderer>(true);

        static void AssertBoardIsHeldBack()
        {
            Assert.IsFalse(Game.IsCameraFitted, "No fit yet.");
            Assert.IsTrue(Game.BoardHidden);
            Assert.IsTrue(Game.TilePool.Hidden);
            Assert.IsTrue(Game.GridRenderer.forceRenderingOff, "The grid isn't drawn.");
            var renderers = BoardRenderers();
            Assert.Greater(renderers.Length, 3, "The grid and the tiles exist, they are only switched off.");
            foreach (var renderer in renderers)
                Assert.IsTrue(renderer.forceRenderingOff, $"{renderer.name} must not be drawn before the first fit.");
            var background = Camera.main.GetComponentsInChildren<MeshRenderer>().FirstOrDefault();
            Assert.IsNotNull(background, "The background quad is a child of the camera.");
            Assert.IsFalse(background.forceRenderingOff, "The background still shows.");
        }

        static void AssertBoardIsDrawn()
        {
            Assert.IsTrue(Game.IsCameraFitted);
            Assert.IsFalse(Game.BoardHidden);
            Assert.IsFalse(Game.TilePool.Hidden);
            Assert.IsFalse(Game.GridRenderer.forceRenderingOff);
            foreach (var renderer in BoardRenderers())
                Assert.IsFalse(renderer.forceRenderingOff, $"{renderer.name} must be drawn once fitted.");
        }

        void AssertCameraFitIsWithoutHeaderAndFooter()
        {
            var camera = Camera.main;
            var margin = PresentationRegistry.ActiveGameUIManager.GridMarginInPixels;
            var expected = CameraFit.Orthographic(Driver.GridWidth, Driver.GridHeight, Game.cellSize, Game.cellSpacing,
                Screen.width, Screen.height, 0f, 0f, margin);
            Assert.AreEqual(expected.OrthographicSize, camera.orthographicSize, 1e-4f);
            Assert.AreEqual(expected.Position, camera.transform.position);
        }

        // ------------------------------------------------------------------ hidden until fitted

        [UnityTest]
        public IEnumerator WithNoLayout_TheBoardIsNotDrawn_UntilTheFallbackFitsIt_WithNoHeaderOrFooter()
        {
            LayoutObserver.SuppressNotifications = true;
            GameRenderer.LayoutFallbackSeconds = 1.5f;
            float before = Time.unscaledTime;

            yield return Driver.StartFromMenu(GameMode.Standard, 5, 5, spawnNextColour: true);

            AssertBoardIsHeldBack();

            yield return WaitFor(() => Game.IsCameraFitted, "the fallback fit");
            Assert.GreaterOrEqual(Time.unscaledTime - before, 1.5f, "The fallback waits its full time before fitting.");
            AssertCameraFitIsWithoutHeaderAndFooter();

            yield return WaitFor(() => Game.BoardFade >= 1f, "the fade-in");
            AssertBoardIsDrawn();
        }

        [UnityTest]
        public IEnumerator TheFallbackFit_DefaultsToHalfASecond()
        {
            Assert.AreEqual(0.5f, GameRenderer.LayoutFallbackSeconds);
            LayoutObserver.SuppressNotifications = true;

            yield return Driver.StartFromMenu(GameMode.Standard, 6, 6, spawnNextColour: true);
            yield return WaitFor(() => Game.IsCameraFitted, "the fallback fit");

            AssertCameraFitIsWithoutHeaderAndFooter();
        }

        [UnityTest]
        public IEnumerator ALayoutThatArrivesAfterTheFallback_RefitsTheCamera()
        {
            LayoutObserver.SuppressNotifications = true;
            yield return Driver.StartFromMenu(GameMode.Standard, 5, 5, spawnNextColour: true);
            yield return WaitFor(() => Game.IsCameraFitted, "the fallback fit");
            float sizeBefore = Camera.main.orthographicSize;

            // The layout comes after all (the callback GameUIManager forwards from LayoutObserver): the camera refits to it.
            var updateCamera = typeof(GameRenderer).GetMethod("UpdateCamera", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            updateCamera.Invoke(Game, new object[] { 150f, 400f });

            Assert.AreNotEqual(sizeBefore, Camera.main.orthographicSize);
            Assert.IsTrue(Game.IsCameraFitted);
            Assert.IsFalse(Game.BoardHidden, "A later layout never hides the board again.");
        }

        // ------------------------------------------------------------------ fitted from the first layout

        [UnityTest]
        public IEnumerator ANewGame_IsFittedByTheFirstLayout_WithinAFewFramesOfTheSceneLoading()
        {
            GameRenderer.LayoutFallbackSeconds = 60f; // so only a layout can fit it

            yield return Driver.StartFromMenu(GameMode.Standard, 5, 5, spawnNextColour: true);
            yield return WaitFor(() => Game.IsCameraFitted, "the first layout to fit the camera", 3f);

            Assert.IsTrue(Game.IsCameraFitted);
            Assert.Greater(Camera.main.orthographicSize, 0f);
            yield return WaitFor(() => Game.BoardFade >= 1f, "the fade-in");
            AssertBoardIsDrawn();
            yield return WaitFor(() => Game.VisualsIdle, "the visuals to settle");
        }

        [UnityTest]
        public IEnumerator AResumedGame_IsFittedByTheFirstLayout()
        {
            GameRenderer.LayoutFallbackSeconds = 60f;

            yield return Driver.ResumeWith(SmallBoard, GameMode.Standard);
            yield return WaitFor(() => Game.IsCameraFitted, "the first layout to fit the camera", 3f);

            yield return WaitFor(() => Game.BoardFade >= 1f, "the fade-in");
            AssertBoardIsDrawn();
            Assert.Greater(Game.TilePool.ActiveCount, 0, "The resumed board's tiles are drawn.");
        }

        // ------------------------------------------------------------------ restart

        [UnityTest]
        public IEnumerator ARestart_KeepsTheFit_AndItsNewTilesAreDrawn()
        {
            GameRenderer.LayoutFallbackSeconds = 60f;
            yield return Driver.StartFromMenu(GameMode.Standard, 5, 5, spawnNextColour: true);
            yield return WaitFor(() => Game.IsCameraFitted && Game.BoardFade >= 1f, "the first fit and fade-in");
            Vector3 position = Camera.main.transform.position;
            float size = Camera.main.orthographicSize;

            Game.RestartGame();
            yield return GameDriver.Frames(3);

            AssertBoardIsDrawn();
            Assert.AreEqual(1f, Game.BoardFade, "A restart doesn't fade the board in again.");
            Assert.AreEqual(position, Camera.main.transform.position);
            Assert.AreEqual(size, Camera.main.orthographicSize);
            Assert.Greater(Game.TilePool.ActiveCount, 0, "The restarted game has its first indicator.");
        }

        [UnityTest]
        public IEnumerator ARestartBeforeTheFirstFit_StillHoldsTheNewTilesBack()
        {
            LayoutObserver.SuppressNotifications = true;
            GameRenderer.LayoutFallbackSeconds = 60f;
            yield return Driver.StartFromMenu(GameMode.Standard, 5, 5, spawnNextColour: true);

            Game.RestartGame();
            yield return GameDriver.Frames(3);

            AssertBoardIsHeldBack();
            Assert.Greater(Game.TilePool.ActiveCount, 0, "The restarted game has tiles; they are only switched off.");
        }

        // ------------------------------------------------------------------ fade

        [UnityTest]
        public IEnumerator AfterTheFit_TheTilesAndGridFadeIn_ThenReachFullBrightness()
        {
            LayoutObserver.SuppressNotifications = true;
            GameRenderer.LayoutFallbackSeconds = 1f;
            yield return Driver.StartFromMenu(GameMode.Standard, 5, 5, spawnNextColour: true);
            AssertBoardIsHeldBack();

            BoardStyle style = Game.Style;
            Assert.AreEqual(0.15f, style.boardFadeInSeconds, "The style fades the board in over 0.15 s unless it says otherwise.");
            string saved = JsonUtility.ToJson(style);
            try
            {
                style.boardFadeInSeconds = 600f; // a fade too slow to finish, so it can be looked at part-way
                yield return WaitFor(() => Game.IsCameraFitted, "the fallback fit");
                yield return GameDriver.Frames(3);

                Assert.Greater(Game.BoardFade, 0f);
                Assert.Less(Game.BoardFade, 1f);
                var visual = Game.TileVisuals.Values.First();
                Assert.Less(visual.DrawnBrightness, 1f, "The tiles are dimmed by the fade.");
                Assert.AreEqual(Game.BoardFade, visual.DrawnBrightness, 0.01f);
                Assert.AreEqual(1f, visual.Brightness, "Their own brightness is untouched.");
                Assert.Less(Game.GridDrawnBrightness, 1f, "The grid is too.");
                Assert.IsFalse(Game.VisualsIdle, "The board isn't settled while it fades in.");

                style.boardFadeInSeconds = 0.01f;
                yield return WaitFor(() => Game.BoardFade >= 1f, "the fade to finish");
                yield return GameDriver.Frames(1);

                Assert.AreEqual(1f, Game.GridDrawnBrightness);
                foreach (var tile in Game.TileVisuals.Values)
                    Assert.AreEqual(1f, tile.DrawnBrightness);
            }
            finally
            {
                JsonUtility.FromJsonOverwrite(saved, style);
            }
        }
    }
}
