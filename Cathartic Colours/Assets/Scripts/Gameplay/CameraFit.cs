using UnityEngine;

namespace Gameplay
{
    /// <summary>Where a fit puts the camera: its orthographic size and its position (z is always -10).</summary>
    public readonly struct CameraFitResult
    {
        public readonly float OrthographicSize;
        public readonly Vector3 Position;

        public CameraFitResult(float orthographicSize, Vector3 position)
        {
            OrthographicSize = orthographicSize;
            Position = position;
        }
    }

    /// <summary>
    /// Where the camera goes so the board fills the free screen area between the header and the footer (CC-059.1, D2).
    /// Pure arithmetic with no MonoBehaviour and no reads of <c>Screen</c> or <c>Camera</c>, so EditMode tests can check
    /// it and <see cref="GameRenderer"/> and the test driver share one copy. A perspective fit is added next to it later.
    /// </summary>
    public static class CameraFit
    {
        /// <summary>The camera's z: in front of the board, which sits at z = 0 and below.</summary>
        public const float CameraZ = -10f;

        /// <summary>
        /// The orthographic fit: the board's centre sits in the middle of the free area (the screen less the header,
        /// the footer and the margin), and the size is set by the axis that constrains the board.
        /// </summary>
        /// <param name="columns">Board width in cells.</param>
        /// <param name="rows">Board height in cells.</param>
        /// <param name="cellSize">A cell's width in world units.</param>
        /// <param name="cellSpacing">The gap between cells in world units.</param>
        /// <param name="screenWidth">Screen width in pixels.</param>
        /// <param name="screenHeight">Screen height in pixels.</param>
        /// <param name="headerHeight">Pixels the header takes from the top of the screen.</param>
        /// <param name="footerHeight">Pixels the footer takes from the bottom of the screen.</param>
        /// <param name="margin">Pixels kept clear round the board: x = left, y = top, z = right, w = bottom.</param>
        public static CameraFitResult Orthographic(int columns, int rows, float cellSize, float cellSpacing,
            float screenWidth, float screenHeight, float headerHeight, float footerHeight, Vector4 margin)
        {
            float boardWidth = (columns - 1) * (cellSize + cellSpacing) + cellSize;
            float boardHeight = (rows - 1) * (cellSize + cellSpacing) + cellSize;

            float freeWidth = screenWidth - margin.x - margin.z;
            float freeHeight = screenHeight - headerHeight - footerHeight - margin.y - margin.w;

            float freeAspect = freeWidth / freeHeight;
            float boardAspect = boardWidth / boardHeight;
            bool verticallyConstrained = boardAspect < freeAspect;

            float size = verticallyConstrained
                ? (boardHeight * screenHeight) / (2 * freeHeight)
                : (boardWidth * screenHeight) / (2 * freeWidth);

            float worldUnitsPerPixel = (size * 2) / screenHeight;
            float spaceBelow = footerHeight + margin.w;
            float spaceAbove = headerHeight + margin.y;
            float verticalShiftInWorldUnits = (spaceBelow - spaceAbove) / 2f * worldUnitsPerPixel;

            var position = new Vector3(
                (columns - 1) * (cellSize + cellSpacing) / 2f,
                (rows - 1) * (cellSize + cellSpacing) / 2f - verticalShiftInWorldUnits,
                CameraZ);
            return new CameraFitResult(size, position);
        }
    }
}
