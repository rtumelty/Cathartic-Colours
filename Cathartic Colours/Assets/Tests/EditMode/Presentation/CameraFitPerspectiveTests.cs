// CC-059.2: CameraFit.Perspective fits the board over the whole tilt range (D3, ADR-010). Every corner of the board's
// box must stay inside the free area at every tilt within the clamp, and the fit must not be needlessly small. The
// checks project through a real Unity camera, so they don't share the fit's own maths.
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Gameplay.Tests
{
    public class CameraFitPerspectiveTests
    {
        static readonly float CellSize = 1f, CellSpacing = 0.1f;
        static readonly Vector4 Margin = new Vector4(20f, 20f, 20f, 20f);
        // The board box: the grid at z = 0, the front of the thickest tile in front of it (the default style's lift plus thickness).
        const float FrontZ = -0.4f, BackZ = 0f;
        const float MaxTilt = 10f;

        // The FOVs Ronan chooses from (D8).
        static readonly float[] FieldsOfView = { 15f, 25f, 35f, 45f, 60f };
        static readonly Vector2Int[] Boards = { new Vector2Int(4, 4), new Vector2Int(6, 6), new Vector2Int(5, 7) };
        // A phone and a tablet with a header and a footer (pixels: width, height, header, footer).
        static readonly Vector4[] Screens = { new Vector4(1080f, 2340f, 210f, 330f), new Vector4(1600f, 2560f, 180f, 260f) };

        static CameraFitResult Fit(Vector2Int board, Vector4 screen, float fov, float maxTilt = MaxTilt) =>
            CameraFit.Perspective(board.x, board.y, CellSize, CellSpacing, FrontZ, BackZ,
                screen.x, screen.y, screen.z, screen.w, Margin, fov, maxTilt);

        static IEnumerable<Vector3> Corners(Vector2Int board)
        {
            float step = CellSize + CellSpacing;
            float x0 = -CellSize / 2f, x1 = (board.x - 1) * step + CellSize / 2f;
            float y0 = -CellSize / 2f, y1 = (board.y - 1) * step + CellSize / 2f;
            foreach (float x in new[] { x0, x1 })
            foreach (float y in new[] { y0, y1 })
            foreach (float z in new[] { FrontZ, BackZ })
                yield return new Vector3(x, y, z);
        }

        // Projects the board's corners through a real camera at each tilt; returns the extremes in pixels (bottom-left origin).
        static Rect Projected(Vector2Int board, Vector4 screen, CameraFitResult fit, IEnumerable<Vector2> tilts)
        {
            var go = new GameObject("FitTestCamera");
            var texture = new RenderTexture((int)screen.x, (int)screen.y, 0);
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.targetTexture = texture;
                camera.nearClipPlane = 0.3f;
                camera.farClipPlane = 1000f;
                float xMin = float.PositiveInfinity, xMax = float.NegativeInfinity, yMin = float.PositiveInfinity, yMax = float.NegativeInfinity;
                foreach (var tilt in tilts)
                {
                    fit.ApplyTo(camera, tilt);
                    foreach (var corner in Corners(board))
                    {
                        Vector3 p = camera.WorldToScreenPoint(corner);
                        Assert.Greater(p.z, camera.nearClipPlane, "Every corner is in front of the camera.");
                        xMin = Mathf.Min(xMin, p.x); xMax = Mathf.Max(xMax, p.x);
                        yMin = Mathf.Min(yMin, p.y); yMax = Mathf.Max(yMax, p.y);
                    }
                }
                return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(texture);
            }
        }

        static IEnumerable<Vector2> Grid(float maxTilt, int perAxis)
        {
            for (int i = 0; i < perAxis; i++)
            for (int j = 0; j < perAxis; j++)
                yield return new Vector2(Mathf.Lerp(-maxTilt, maxTilt, i / (perAxis - 1f)), Mathf.Lerp(-maxTilt, maxTilt, j / (perAxis - 1f)));
        }

        // The free area in pixels with a bottom-left origin, as WorldToScreenPoint gives them.
        static Rect Free(Vector4 screen) =>
            Rect.MinMaxRect(Margin.x, screen.w + Margin.w, screen.x - Margin.z, screen.y - screen.z - Margin.y);

        [Test]
        public void EveryCorner_StaysInsideTheFreeArea_AtEveryTiltWithinTheClamp(
            [ValueSource(nameof(FieldsOfView))] float fov, [ValueSource(nameof(Boards))] Vector2Int board, [ValueSource(nameof(Screens))] Vector4 screen)
        {
            var fit = Fit(board, screen, fov);
            // The four extreme tilts, straight on, and a finer grid than the fit samples, since the worst case can fall between.
            var tilts = new List<Vector2> { Vector2.zero, new Vector2(MaxTilt, MaxTilt), new Vector2(-MaxTilt, MaxTilt),
                new Vector2(MaxTilt, -MaxTilt), new Vector2(-MaxTilt, -MaxTilt) };
            tilts.AddRange(Grid(MaxTilt, 21));

            Rect seen = Projected(board, screen, fit, tilts);
            Rect free = Free(screen);
            const float tolerance = 1f; // pixels
            Assert.GreaterOrEqual(seen.xMin, free.xMin - tolerance, "left");
            Assert.LessOrEqual(seen.xMax, free.xMax + tolerance, "right");
            Assert.GreaterOrEqual(seen.yMin, free.yMin - tolerance, "bottom (above the footer)");
            Assert.LessOrEqual(seen.yMax, free.yMax + tolerance, "top (below the header)");
        }

        [Test]
        public void TheFit_FillsTheFreeArea_AlongItsTightestAxis(
            [ValueSource(nameof(FieldsOfView))] float fov, [ValueSource(nameof(Boards))] Vector2Int board, [ValueSource(nameof(Screens))] Vector4 screen)
        {
            var fit = Fit(board, screen, fov);
            Rect seen = Projected(board, screen, fit, Grid(MaxTilt, CameraFit.TiltSamples));
            Rect free = Free(screen);
            const float tolerance = 1f;
            bool fillsWidth = seen.xMin <= free.xMin + tolerance && seen.xMax >= free.xMax - tolerance;
            bool fillsHeight = seen.yMin <= free.yMin + tolerance && seen.yMax >= free.yMax - tolerance;
            Assert.IsTrue(fillsWidth || fillsHeight, $"Over the tilt range the board reaches both edges on one axis: seen {seen}, free {free}.");
        }

        [Test]
        public void StraightOn_TheBoardIsCentredOnItsLooserAxis()
        {
            // A square board on a tall phone is fitted by its width, so vertically it sits in the middle of the free area.
            var board = new Vector2Int(6, 6);
            var screen = Screens[0];
            var fit = Fit(board, screen, 30f);
            Rect seen = Projected(board, screen, fit, new[] { Vector2.zero });
            Rect free = Free(screen);
            Assert.AreEqual(free.center.x, seen.center.x, 1f);
            // The box's front is nearer the camera than its back, so its outline is centred only up to the perspective.
            Assert.AreEqual(free.center.y, seen.center.y, 0.02f * free.height);
        }

        [Test]
        public void ATilt_TurnsTheCameraRoundTheBoardsCentre_AtTheFittedDistance()
        {
            var fit = Fit(new Vector2Int(6, 6), Screens[0], 35f);
            float straight = Vector3.Distance(fit.Pivot, fit.Position);
            foreach (var tilt in Grid(MaxTilt, 5))
            {
                Assert.AreEqual(straight, Vector3.Distance(fit.Pivot, fit.PositionAt(tilt)), 1e-3f, $"tilt {tilt}");
                // The camera keeps pointing the same way relative to the board: its offset turns with it.
                Vector3 local = Quaternion.Inverse(fit.RotationAt(tilt)) * (fit.PositionAt(tilt) - fit.Pivot);
                Assert.That(Vector3.Distance(fit.Offset, local), Is.LessThan(1e-3f), $"tilt {tilt}");
            }
            Assert.Greater(fit.Distance, 0f);
        }

        [Test]
        public void AWiderClamp_StandsTheCameraFurtherBack()
        {
            var board = new Vector2Int(6, 6);
            float none = Fit(board, Screens[0], 35f, 0f).Distance;
            float ten = Fit(board, Screens[0], 35f, 10f).Distance;
            float twenty = Fit(board, Screens[0], 35f, 20f).Distance;
            Assert.Less(none, ten);
            Assert.Less(ten, twenty);
        }

        [Test]
        public void AFlatBoard_WithANarrowFieldOfViewAndNoTilt_MatchesTheOrthographicFit()
        {
            // As the field of view narrows a perspective camera tends to an orthographic one: a flat board fitted with
            // no tilt fills the same pixels the orthographic fit gives.
            var board = new Vector2Int(5, 7);
            var screen = Screens[0];
            var flat = CameraFit.Perspective(board.x, board.y, CellSize, CellSpacing, 0f, 0f,
                screen.x, screen.y, screen.z, screen.w, Margin, 1f, 0f);
            var orthographic = CameraFit.Orthographic(board.x, board.y, CellSize, CellSpacing, screen.x, screen.y, screen.z, screen.w, Margin);
            float viewHeight = 2f * flat.Distance * Mathf.Tan(0.5f * Mathf.Deg2Rad);
            Assert.AreEqual(orthographic.OrthographicSize * 2f, viewHeight, 1e-3f * viewHeight, "Same world height on screen.");
            Assert.AreEqual(orthographic.Position.x, flat.Position.x, 1e-3f);
            Assert.AreEqual(orthographic.Position.y, flat.Position.y, 1e-3f);
        }

        [Test]
        public void ReportsHowMuchNarrowerTheBoardIsThanTheOrthographicFit()
        {
            // Not a pass/fail rule: the feature's stop rule is "more than about 10% narrower on the phone at the chosen FOV".
            // The numbers are written to the test output for the FOV comparison (CC-059.4).
            var screen = Screens[0];
            foreach (var board in Boards)
            foreach (float fov in FieldsOfView)
            {
                var fit = Fit(board, screen, fov);
                Rect seen = Projected(board, screen, fit, new[] { Vector2.zero });
                var orthographic = CameraFit.Orthographic(board.x, board.y, CellSize, CellSpacing, screen.x, screen.y, screen.z, screen.w, Margin);
                float boardWidth = (board.x - 1) * (CellSize + CellSpacing) + CellSize;
                float orthographicPixels = boardWidth / (orthographic.OrthographicSize * 2f) * screen.y;
                TestContext.WriteLine($"board {board.x}x{board.y} fov {fov}: width {seen.width / orthographicPixels:P1} of the orthographic fit, distance {fit.Distance:F1}");
                Assert.Greater(seen.width, 0f);
            }
        }
    }
}
