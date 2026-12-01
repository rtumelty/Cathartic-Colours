using System;
using Data;
using UnityEngine;

namespace Gameplay.Board
{
    /// <summary>
    /// The 2D outline of each <see cref="TileShape"/> (CC-018). Points run counter-clockwise, fit inside the unit
    /// square centred on the origin (-0.5 to 0.5 on both axes), and are centred on their bounding box. Every shape
    /// is star-shaped around the origin, so <see cref="TileMeshBuilder"/> can fill it with a fan from the centre.
    /// </summary>
    public static class TileOutlines
    {
        public const int CircleSegments = 48;

        /// <summary>The number of corners each shape's outline has.</summary>
        public static int CornerCount(TileShape shape) => shape switch
        {
            TileShape.Circle => CircleSegments,
            TileShape.Triangle => 3,
            TileShape.Square => 4,
            TileShape.Star => 10,
            TileShape.Plus => 12,
            TileShape.Diamond => 4,
            TileShape.Hexagon => 6,
            _ => throw new ArgumentOutOfRangeException(nameof(shape), shape, null),
        };

        public static Vector2[] For(TileShape shape)
        {
            Vector2[] points = shape switch
            {
                TileShape.Circle => Regular(CircleSegments, 0.47f, 90f),
                TileShape.Triangle => Regular(3, 0.55f, 90f),
                TileShape.Square => Regular(4, 0.42f * Mathf.Sqrt(2f), 45f),
                TileShape.Star => Star(5, 0.52f, 0.23f),
                TileShape.Plus => Plus(0.47f, 0.165f),
                TileShape.Diamond => Regular(4, 0.5f, 90f),
                TileShape.Hexagon => Regular(6, 0.49f, 90f),
                _ => throw new ArgumentOutOfRangeException(nameof(shape), shape, null),
            };
            CentreOnBounds(points);
            return points;
        }

        /// <summary>Points on each rounded corner of <see cref="IndicatorOutline"/>, the arc's two ends included.</summary>
        public const int IndicatorCornerPoints = 6;

        /// <summary>
        /// The outline of the next-spawn indicator while its colour is unknown (CC-018.3): a square with rounded
        /// corners. It is deliberately not a <see cref="TileShape"/>, so no tile can be mistaken for it. Same
        /// rules as the tile outlines: counter-clockwise, star-shaped round the origin, inside the unit square.
        /// </summary>
        public static Vector2[] IndicatorOutline()
        {
            const float half = 0.42f, radius = 0.14f;
            var points = new Vector2[4 * IndicatorCornerPoints];
            // Corner centres, counter-clockwise from the upper right; each arc sweeps 90 degrees from its start angle.
            var centres = new[]
            {
                new Vector2(half - radius, half - radius), new Vector2(-half + radius, half - radius),
                new Vector2(-half + radius, -half + radius), new Vector2(half - radius, -half + radius),
            };
            for (int corner = 0; corner < 4; corner++)
            {
                for (int i = 0; i < IndicatorCornerPoints; i++)
                {
                    float angle = (90f * corner + 90f * i / (IndicatorCornerPoints - 1)) * Mathf.Deg2Rad;
                    points[corner * IndicatorCornerPoints + i] = centres[corner] + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                }
            }
            return points;
        }

        /// <summary>A regular polygon with <paramref name="corners"/> corners on a circle of the given radius.</summary>
        static Vector2[] Regular(int corners, float radius, float firstAngleDegrees)
        {
            var points = new Vector2[corners];
            for (int i = 0; i < corners; i++)
            {
                float angle = (firstAngleDegrees + 360f * i / corners) * Mathf.Deg2Rad;
                points[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }
            return points;
        }

        static Vector2[] Star(int tips, float outerRadius, float innerRadius)
        {
            var points = new Vector2[tips * 2];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = (90f + 180f * i / tips) * Mathf.Deg2Rad;
                float radius = i % 2 == 0 ? outerRadius : innerRadius;
                points[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }
            return points;
        }

        /// <summary>A plus sign: arms reach <paramref name="extent"/> from the centre and are 2 * halfWidth wide.</summary>
        static Vector2[] Plus(float extent, float halfWidth)
        {
            float e = extent, w = halfWidth;
            return new[]
            {
                new Vector2(e, -w), new Vector2(e, w), new Vector2(w, w),
                new Vector2(w, e), new Vector2(-w, e), new Vector2(-w, w),
                new Vector2(-e, w), new Vector2(-e, -w), new Vector2(-w, -w),
                new Vector2(-w, -e), new Vector2(w, -e), new Vector2(w, -w),
            };
        }

        static void CentreOnBounds(Vector2[] points)
        {
            Vector2 min = points[0], max = points[0];
            foreach (var p in points)
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            Vector2 centre = (min + max) * 0.5f;
            for (int i = 0; i < points.Length; i++)
                points[i] -= centre;
        }
    }
}
