// CC-059.2: the game camera is perspective and fitted over the whole tilt range (D3, ADR-010). After a fit the probe's
// on-screen cell positions, and every corner of the board's box, fall inside the free area between the header and the
// footer, straight on and at the extreme tilts.
using System.Collections;
using System.Reflection;
using Gameplay;
using Gameplay.Dev;
using NUnit.Framework;
using Simulation;
using TestSupport;
using UnityEngine;
using UnityEngine.TestTools;

namespace PlayModeTests
{
    public class PerspectiveFitTests : PlaythroughTest
    {
        static GameRenderer Game => PresentationRegistry.ActiveGameRenderer;

        // A header and a footer that fit Screen in batchmode (640x480) with room to spare.
        const float Header = 40f, Footer = 60f;

        IEnumerator StartAndFit(int width, int height)
        {
            yield return Driver.StartFromMenu(GameMode.Standard, width, height, spawnNextColour: true);
            float deadline = Time.realtimeSinceStartup + 10f;
            while (!Game.IsCameraFitted && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsTrue(Game.IsCameraFitted, "The camera is fitted.");
            // The layout callback GameUIManager forwards from LayoutObserver, with a known header and footer.
            typeof(GameRenderer).GetMethod("UpdateCamera", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(Game, new object[] { Header, Footer });
        }

        // The free area in pixels with a top-left origin, as the probe reports cells.
        static Rect FreeTopLeft(Camera camera)
        {
            var margin = PresentationRegistry.ActiveGameUIManager.GridMarginInPixels;
            return Rect.MinMaxRect(margin.x, Header + margin.y, camera.pixelWidth - margin.z, camera.pixelHeight - Footer - margin.w);
        }

        [UnityTest]
        public IEnumerator TheGameCamera_IsPerspective_WithTheStylesFieldOfView()
        {
            yield return StartAndFit(5, 5);
            var camera = Camera.main;
            Assert.IsFalse(camera.orthographic);
            Assert.IsFalse(Game.CurrentFit.IsOrthographic);
            Assert.AreEqual(Game.CurrentFit.FieldOfView, camera.fieldOfView, 1e-4f);
            Assert.AreEqual(Game.CurrentFit.Position, camera.transform.position);
            Assert.AreEqual(Quaternion.identity, camera.transform.rotation, "Straight on until the tilt arrives (CC-059.3).");
        }

        [UnityTest]
        public IEnumerator AfterAFit_TheProbesCellPositions_FallInsideTheFreeArea([Values(4, 6)] int size)
        {
            yield return StartAndFit(size, size);
            var camera = Camera.main;
            Rect free = FreeTopLeft(camera);

            var cells = DevStateProbe.ProjectCells(camera, size, size, Game.CellCentre, new string[size, size]);
            Assert.AreEqual(size * size, cells.Length);
            foreach (var cell in cells)
                Assert.IsTrue(free.Contains(new Vector2(cell.sx, cell.sy)), $"cell ({cell.x},{cell.y}) at ({cell.sx},{cell.sy}) is inside {free}");
            Assert.Greater(DevStateProbe.CellPixels(camera, Game.CellCentre(0, 0), Game.cellSize), 0);
        }

        // CC-059.4: the launch intent's field of view (set here without Android) replaces the style's, until reset.
        [UnityTest]
        public IEnumerator TheLaunchFieldOfView_ReplacesTheStylesInTheFit_UntilReset()
        {
            yield return StartAndFit(5, 5);
            var margin = PresentationRegistry.ActiveGameUIManager.GridMarginInPixels;
            float styleFov = Game.Style.cameraFieldOfView;
            float launchFov = Mathf.Approximately(styleFov, 35f) ? 40f : 35f;
            try
            {
                DevLaunchSettings.SetForTests(launchFov, new Vector2(10f, 0f));
                Assert.AreEqual(launchFov, Game.FitFor(640f, 480f, Header, Footer, margin).FieldOfView, 1e-4f);
                DevLaunchSettings.Reset();
                Assert.AreEqual(styleFov, Game.FitFor(640f, 480f, Header, Footer, margin).FieldOfView, 1e-4f);
            }
            finally
            {
                DevLaunchSettings.Reset();
            }
        }

        [UnityTest]
        public IEnumerator TheBoardsCorners_StayInsideTheFreeArea_AtTheExtremeTilts()
        {
            yield return StartAndFit(6, 6);
            var camera = Camera.main;
            var fit = Game.CurrentFit;
            Rect free = FreeTopLeft(camera);
            float step = Game.cellSize + Game.cellSpacing;
            float half = Game.cellSize / 2f;
            // The board box the fit uses: the cells, from the grid (z = 0) to the front of the thickest tile.
            float front = Game.BoardFrontZ;
            var corners = new[]
            {
                new Vector3(-half, -half, 0f), new Vector3(5 * step + half, -half, 0f),
                new Vector3(-half, 5 * step + half, 0f), new Vector3(5 * step + half, 5 * step + half, 0f),
                new Vector3(-half, -half, front), new Vector3(5 * step + half, -half, front),
                new Vector3(-half, 5 * step + half, front), new Vector3(5 * step + half, 5 * step + half, front),
            };
            float maxTilt = Game.Style.tiltMaxDegrees;
            Vector3 savedPosition = camera.transform.position;
            Quaternion savedRotation = camera.transform.rotation;
            try
            {
                foreach (var tilt in new[] { Vector2.zero, new Vector2(maxTilt, maxTilt), new Vector2(-maxTilt, maxTilt),
                             new Vector2(maxTilt, -maxTilt), new Vector2(-maxTilt, -maxTilt), new Vector2(maxTilt, 0f), new Vector2(0f, maxTilt) })
                {
                    fit.ApplyTo(camera, tilt);
                    foreach (var corner in corners)
                    {
                        Vector3 p = camera.WorldToScreenPoint(corner);
                        var topLeft = new Vector2(p.x, camera.pixelHeight - p.y);
                        const float slack = 1f; // pixels: the fit samples the tilt range, the worst case can fall between samples
                        Assert.IsTrue(topLeft.x >= free.xMin - slack && topLeft.x <= free.xMax + slack
                                      && topLeft.y >= free.yMin - slack && topLeft.y <= free.yMax + slack,
                            $"tilt {tilt}: corner {corner} at {topLeft} is inside {free}");
                    }
                }
            }
            finally
            {
                camera.transform.SetPositionAndRotation(savedPosition, savedRotation);
            }
        }
    }
}
