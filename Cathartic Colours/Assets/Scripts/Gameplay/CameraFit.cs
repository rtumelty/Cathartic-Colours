using UnityEngine;

namespace Gameplay
{
    /// <summary>
    /// Where a fit puts the camera (CC-059.1, CC-059.2). An orthographic fit is a size and a position. A perspective fit
    /// is a field of view and a pose that turns round <see cref="Pivot"/>: the camera sits at <see cref="Offset"/> from
    /// the pivot in its own frame, so a tilt turns the camera round the board's centre at a fixed distance and the board
    /// keeps its place in the free area.
    /// </summary>
    public readonly struct CameraFitResult
    {
        public readonly bool IsOrthographic;
        public readonly float OrthographicSize;
        /// <summary>Vertical field of view in degrees (perspective only).</summary>
        public readonly float FieldOfView;
        /// <summary>The point the camera turns round: the centre of the board's box (perspective), else the position.</summary>
        public readonly Vector3 Pivot;
        /// <summary>The camera's position relative to the pivot, in the camera's own frame (x right, y up, z forward).</summary>
        public readonly Vector3 Offset;

        CameraFitResult(bool orthographic, float orthographicSize, float fieldOfView, Vector3 pivot, Vector3 offset)
        {
            IsOrthographic = orthographic;
            OrthographicSize = orthographicSize;
            FieldOfView = fieldOfView;
            Pivot = pivot;
            Offset = offset;
        }

        public static CameraFitResult Orthographic(float size, Vector3 position) =>
            new CameraFitResult(true, size, 0f, position, Vector3.zero);

        public static CameraFitResult Perspective(float fieldOfView, Vector3 pivot, Vector3 offset) =>
            new CameraFitResult(false, 0f, fieldOfView, pivot, offset);

        /// <summary>How far the camera is from the board's centre, along its view (perspective only).</summary>
        public float Distance => -Offset.z;

        /// <summary>Where the camera sits looking straight on.</summary>
        public Vector3 Position => Pivot + Offset;

        /// <summary>The camera's rotation at a tilt (degrees: x turns it about the board's horizontal axis, y about its vertical axis).</summary>
        public Quaternion RotationAt(Vector2 tiltDegrees) =>
            IsOrthographic ? Quaternion.identity : CameraFit.TiltRotation(tiltDegrees);

        /// <summary>Where the camera sits at a tilt: turned round the pivot at the fitted distance.</summary>
        public Vector3 PositionAt(Vector2 tiltDegrees) =>
            IsOrthographic ? Position : Pivot + CameraFit.TiltRotation(tiltDegrees) * Offset;

        /// <summary>Sets the camera's projection and puts it at its pose for <paramref name="tiltDegrees"/>.</summary>
        public void ApplyTo(Camera camera, Vector2 tiltDegrees)
        {
            camera.orthographic = IsOrthographic;
            if (IsOrthographic) camera.orthographicSize = OrthographicSize;
            else camera.fieldOfView = FieldOfView;
            camera.transform.SetPositionAndRotation(PositionAt(tiltDegrees), RotationAt(tiltDegrees));
        }
    }

    /// <summary>
    /// Where the camera goes so the board fills the free screen area between the header and the footer (CC-059.1, D2;
    /// CC-059.2, D3). Pure arithmetic with no MonoBehaviour and no reads of <c>Screen</c> or <c>Camera</c>, so EditMode
    /// tests can check it and <see cref="GameRenderer"/> and the test driver share one copy. See ADR-010.
    /// </summary>
    public static class CameraFit
    {
        /// <summary>The orthographic camera's z: in front of the board, which sits at z = 0 and below.</summary>
        public const float CameraZ = -10f;

        /// <summary>Tilts sampled per axis across the clamp when fitting: the worst case can fall between the extremes.</summary>
        public const int TiltSamples = 9;

        /// <summary>The smallest free area, in pixels, a fit works with, so a header and footer taller than the screen can't make it fail.</summary>
        public const float MinFreePixels = 1f;

        /// <summary>The camera's rotation for a tilt in degrees (x: about the horizontal axis, y: about the vertical axis).</summary>
        public static Quaternion TiltRotation(Vector2 tiltDegrees) => Quaternion.Euler(tiltDegrees.x, tiltDegrees.y, 0f);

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
            return CameraFitResult.Orthographic(size, position);
        }

        /// <summary>
        /// The perspective fit over the whole tilt range (D3). The board is a box: its cells in x and y, and from
        /// <paramref name="boardFrontZ"/> (the front of the thickest tile) to <paramref name="boardBackZ"/> (the grid) in
        /// z. The fit finds the one camera distance, and the sideways offset in the camera's frame, that keeps every
        /// corner of that box inside the free area at every tilt within ±<paramref name="maxTiltDegrees"/> on each axis
        /// (sampled <see cref="TiltSamples"/> times per axis). The distance is the smallest that does, so the board
        /// touches the free area's edges on its tightest axis at its tightest tilt; on the other axis it is centred.
        /// </summary>
        /// <remarks>
        /// A corner v (in the camera's turned frame, relative to the pivot) is seen at a horizontal tangent
        /// (v.x - s.x) / (v.z + d), which must lie between the free area's tangents uMin and uMax. Both bounds are linear
        /// in s.x and d, so the smallest d is (max(v.x - uMax v.z) - min(v.x - uMin v.z)) / (uMax - uMin) over every
        /// corner and tilt, and likewise vertically; the larger of the two is used.
        /// </remarks>
        public static CameraFitResult Perspective(int columns, int rows, float cellSize, float cellSpacing,
            float boardFrontZ, float boardBackZ, float screenWidth, float screenHeight, float headerHeight,
            float footerHeight, Vector4 margin, float fieldOfViewDegrees, float maxTiltDegrees)
        {
            float step = cellSize + cellSpacing;
            float boardWidth = (columns - 1) * step + cellSize;
            float boardHeight = (rows - 1) * step + cellSize;
            var pivot = new Vector3((columns - 1) * step / 2f, (rows - 1) * step / 2f, (boardFrontZ + boardBackZ) / 2f);
            float halfDepth = Mathf.Abs(boardBackZ - boardFrontZ) / 2f;

            // The free area as tangents of the view: x right, y up, from the centre of the screen.
            float left = margin.x, right = screenWidth - margin.z;
            float bottom = footerHeight + margin.w, top = screenHeight - headerHeight - margin.y;
            if (right - left < MinFreePixels) { float mid = (left + right) / 2f; left = mid - MinFreePixels / 2f; right = mid + MinFreePixels / 2f; }
            if (top - bottom < MinFreePixels) { float mid = (top + bottom) / 2f; bottom = mid - MinFreePixels / 2f; top = mid + MinFreePixels / 2f; }
            float tanY = Mathf.Tan(fieldOfViewDegrees * Mathf.Deg2Rad / 2f);
            float tanX = tanY * screenWidth / screenHeight;
            float uMin = tanX * (2f * left / screenWidth - 1f), uMax = tanX * (2f * right / screenWidth - 1f);
            float wMin = tanY * (2f * bottom / screenHeight - 1f), wMax = tanY * (2f * top / screenHeight - 1f);

            float ax = float.NegativeInfinity, bx = float.PositiveInfinity;
            float ay = float.NegativeInfinity, by = float.PositiveInfinity;
            float tilt = Mathf.Abs(maxTiltDegrees);
            int samples = tilt > 0f ? TiltSamples : 1;
            for (int i = 0; i < samples; i++)
            for (int j = 0; j < samples; j++)
            {
                var tiltDegrees = samples == 1 ? Vector2.zero
                    : new Vector2(Mathf.Lerp(-tilt, tilt, i / (samples - 1f)), Mathf.Lerp(-tilt, tilt, j / (samples - 1f)));
                Quaternion toCamera = Quaternion.Inverse(TiltRotation(tiltDegrees));
                for (int corner = 0; corner < 8; corner++)
                {
                    var local = new Vector3(
                        (corner & 1) == 0 ? -boardWidth / 2f : boardWidth / 2f,
                        (corner & 2) == 0 ? -boardHeight / 2f : boardHeight / 2f,
                        (corner & 4) == 0 ? -halfDepth : halfDepth);
                    Vector3 v = toCamera * local;
                    ax = Mathf.Max(ax, v.x - uMax * v.z);
                    bx = Mathf.Min(bx, v.x - uMin * v.z);
                    ay = Mathf.Max(ay, v.y - wMax * v.z);
                    by = Mathf.Min(by, v.y - wMin * v.z);
                }
            }

            float distance = Mathf.Max((ax - bx) / (uMax - uMin), (ay - by) / (wMax - wMin));
            // Any offset between the two bounds keeps the board inside; the middle centres it on the looser axis.
            float offsetX = ((ax - uMax * distance) + (bx - uMin * distance)) / 2f;
            float offsetY = ((ay - wMax * distance) + (by - wMin * distance)) / 2f;
            return CameraFitResult.Perspective(fieldOfViewDegrees, pivot, new Vector3(offsetX, offsetY, -distance));
        }
    }
}
