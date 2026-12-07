// CC-059.1: CameraFit.Orthographic is the camera maths GameRenderer.UpdateCamera and the test driver used to have as two
// copies. It must give exactly what that maths gave: the board centred in the free area between the header and the
// footer, the size set by the constrained axis.
using NUnit.Framework;
using UnityEngine;

namespace Gameplay.Tests
{
    public class CameraFitTests
    {
        // Not const: the game reads them from fields, and a compile-time constant would fold the arithmetic differently in the last bit.
        static readonly float CellSize = 1f, CellSpacing = 0.1f;
        static readonly Vector4 Margin = new Vector4(20f, 20f, 20f, 20f);

        static readonly Vector2Int[] Boards = { new Vector2Int(4, 4), new Vector2Int(6, 6), new Vector2Int(5, 7), new Vector2Int(8, 4) };
        // A phone and a tablet, each with a header and footer of realistic height (pixels).
        static readonly Vector4[] Screens =
        {
            new Vector4(1080f, 2340f, 210f, 330f),
            new Vector4(1600f, 2560f, 180f, 260f),
            new Vector4(1080f, 2340f, 0f, 0f), // the fallback fit: no header and no footer
        };

        // The maths as GameRenderer.UpdateCamera had it before CameraFit (copied, so a change shows up here).
        static (float size, Vector3 position) Legacy(int gridWidth, int gridHeight, float screenWidth, float screenHeight,
            float headerHeight, float footerHeight, Vector4 gridMarginInPixels)
        {
            float actualGridWidth = (gridWidth - 1) * (CellSize + CellSpacing) + CellSize;
            float actualGridHeight = (gridHeight - 1) * (CellSize + CellSpacing) + CellSize;

            float effectiveScreenWidth = screenWidth - gridMarginInPixels.x - gridMarginInPixels.z;
            float effectiveScreenHeight = screenHeight - headerHeight - footerHeight
                                          - gridMarginInPixels.y - gridMarginInPixels.w;

            float effectiveAspectRatio = effectiveScreenWidth / effectiveScreenHeight;
            float gridAspectRatio = actualGridWidth / actualGridHeight;
            bool verticallyConstrained = gridAspectRatio < effectiveAspectRatio;

            float size = verticallyConstrained
                ? (actualGridHeight * screenHeight) / (2 * effectiveScreenHeight)
                : (actualGridWidth * screenHeight) / (2 * effectiveScreenWidth);

            float worldUnitsPerPixel = (size * 2) / screenHeight;
            float spaceBelow = footerHeight + gridMarginInPixels.w;
            float spaceAbove = headerHeight + gridMarginInPixels.y;
            float verticalShiftInPixels = (spaceBelow - spaceAbove) / 2f;
            float verticalShiftInWorldUnits = verticalShiftInPixels * worldUnitsPerPixel;

            var gridCenter = new Vector3(
                (gridWidth - 1) * (CellSize + CellSpacing) / 2f,
                (gridHeight - 1) * (CellSize + CellSpacing) / 2f,
                -10);
            return (size, gridCenter + new Vector3(0, -verticalShiftInWorldUnits, 0));
        }

        [Test]
        public void Orthographic_MatchesTheFormulaUpdateCameraUsed([ValueSource(nameof(Boards))] Vector2Int board, [ValueSource(nameof(Screens))] Vector4 screen)
        {
            var fit = CameraFit.Orthographic(board.x, board.y, CellSize, CellSpacing, screen.x, screen.y, screen.z, screen.w, Margin);
            var expected = Legacy(board.x, board.y, screen.x, screen.y, screen.z, screen.w, Margin);

            Assert.AreEqual(expected.size, fit.OrthographicSize, $"{board} on {screen}: size");
            // The two can differ by a last-bit rounding (the helper is a separate method), so positions are compared to 1e-6.
            Assert.AreEqual(expected.position.x, fit.Position.x, 1e-6f, $"{board} on {screen}: x");
            Assert.AreEqual(expected.position.y, fit.Position.y, 1e-6f, $"{board} on {screen}: y");
            Assert.AreEqual(expected.position.z, fit.Position.z, $"{board} on {screen}: z");
        }

        [Test]
        public void Orthographic_AWideBoardOnAPhone_IsFittedByItsWidth_AndHandComputedValuesHold()
        {
            // 4x4 board: 3 * 1.1 + 1 = 4.3 units each way. Phone 1080 x 2340, header 200, footer 300, margin 20 each side:
            // free area 1040 x 1800, so the board (aspect 1) is wider than the area (aspect 0.578) and the width decides.
            var fit = CameraFit.Orthographic(4, 4, CellSize, CellSpacing, 1080f, 2340f, 200f, 300f, Margin);

            Assert.AreEqual(4.3f * 2340f / (2f * 1040f), fit.OrthographicSize, 1e-5f); // 4.8375
            Assert.AreEqual(4.8375f, fit.OrthographicSize, 1e-4f);
            // The camera sits half the board across, and lower than the board's centre because the footer is taller than
            // the header: (320 - 220) / 2 = 50 px, at 9.675 / 2340 world units per pixel.
            Assert.AreEqual(1.65f, fit.Position.x, 1e-5f);
            Assert.AreEqual(1.65f - 50f * 9.675f / 2340f, fit.Position.y, 1e-5f); // 1.44327
            Assert.AreEqual(-10f, fit.Position.z);
        }

        [Test]
        public void Orthographic_ATallBoard_IsFittedByItsHeight()
        {
            // 3 columns, 9 rows on a phone: the board is taller than the free area, so the height decides.
            var fit = CameraFit.Orthographic(3, 9, CellSize, CellSpacing, 1080f, 2340f, 200f, 300f, Margin);
            float boardHeight = 8 * 1.1f + 1f;

            Assert.AreEqual(boardHeight * 2340f / (2f * 1800f), fit.OrthographicSize, 1e-5f);
        }

        [Test]
        public void Orthographic_NoHeaderOrFooter_CentresTheBoardOnTheCameraAxis_AndTheMarginIsSymmetric()
        {
            var fit = CameraFit.Orthographic(6, 6, CellSize, CellSpacing, 1080f, 2340f, 0f, 0f, Margin);

            Assert.AreEqual(2.75f, fit.Position.x, 1e-5f);
            Assert.AreEqual(2.75f, fit.Position.y, 1e-5f, "Equal space above and below: no shift.");
        }

        [Test]
        public void Orthographic_AMarginDoesNotChangeTheCameraX_OnlyTheSize()
        {
            var tight = CameraFit.Orthographic(5, 7, CellSize, CellSpacing, 1080f, 2340f, 210f, 330f, Vector4.zero);
            var roomy = CameraFit.Orthographic(5, 7, CellSize, CellSpacing, 1080f, 2340f, 210f, 330f, Margin);

            Assert.AreEqual(tight.Position.x, roomy.Position.x);
            Assert.Greater(roomy.OrthographicSize, tight.OrthographicSize, "A margin leaves less room, so the camera shows more.");
        }
    }
}
