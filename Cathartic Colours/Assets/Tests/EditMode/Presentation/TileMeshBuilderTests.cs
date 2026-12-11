using System;
using Data;
using System.Collections.Generic;
using Gameplay.Board;
using NUnit.Framework;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace Gameplay.Tests
{
    /// <summary>
    /// CC-018.1: the procedural tile meshes. Each shape must give a closed, outward-facing slab of the expected
    /// size, with the right number of corners, solid or as a frame (the indicator).
    /// </summary>
    [NoAutoStaticsCleanup]
    public class TileMeshBuilderTests
    {
        static IEnumerable<TileShape> AllShapes => (TileShape[])Enum.GetValues(typeof(TileShape));

        static readonly Dictionary<TileShape, int> ExpectedCorners = new Dictionary<TileShape, int>
        {
            { TileShape.Circle, TileOutlines.CircleSegments },
            { TileShape.Triangle, 3 },
            { TileShape.Square, 4 },
            { TileShape.Star, 10 },
            { TileShape.Plus, 12 },
            { TileShape.Diamond, 4 },
            { TileShape.Hexagon, 6 },
        };

        [TestCaseSource(nameof(AllShapes))]
        public void Outline_HasTheShapesCornerCount(TileShape shape)
        {
            Assert.AreEqual(ExpectedCorners[shape], TileOutlines.For(shape).Length);
            Assert.AreEqual(ExpectedCorners[shape], TileOutlines.CornerCount(shape));
        }

        [TestCaseSource(nameof(AllShapes))]
        public void Outline_IsCounterClockwiseAndFitsTheCell(TileShape shape)
        {
            var points = TileOutlines.For(shape);
            float area = 0f;
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 a = points[i], b = points[(i + 1) % points.Length];
                area += a.x * b.y - b.x * a.y;
                Assert.LessOrEqual(Mathf.Abs(a.x), 0.5f + 1e-5f, $"{shape} point {i} is outside the cell");
                Assert.LessOrEqual(Mathf.Abs(a.y), 0.5f + 1e-5f, $"{shape} point {i} is outside the cell");
            }
            Assert.Greater(area, 0f, $"{shape} outline is not counter-clockwise");
        }

        [TestCaseSource(nameof(AllShapes))]
        public void Outline_IsStarShapedAroundTheCentre(TileShape shape)
        {
            // The front face is a fan from the origin, which is only valid if every fan triangle turns the same way.
            var points = TileOutlines.For(shape);
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 a = points[i], b = points[(i + 1) % points.Length];
                Assert.Greater(a.x * b.y - b.x * a.y, 0f, $"{shape}: the fan triangle at point {i} is folded");
            }
        }

        [TestCaseSource(nameof(AllShapes))]
        public void SolidTile_IsClosedAndFacesOutward(TileShape shape)
        {
            var mesh = TileMeshBuilder.Build(shape, TileMeshBuilder.Settings.Default);
            AssertClosed(mesh, shape.ToString());
            AssertNormalsMatchWinding(mesh, shape.ToString());
            UnityEngine.Object.DestroyImmediate(mesh);
        }

        [TestCaseSource(nameof(AllShapes))]
        public void SolidTile_HasTheExpectedBounds(TileShape shape)
        {
            var settings = TileMeshBuilder.Settings.Default;
            var mesh = TileMeshBuilder.Build(shape, settings);
            Bounds bounds = mesh.bounds;

            Assert.AreEqual(-settings.Depth, bounds.min.z, 1e-5f, "front face");
            Assert.AreEqual(0f, bounds.max.z, 1e-5f, "back face");
            Assert.LessOrEqual(bounds.max.x, 0.5f + 1e-5f);
            Assert.GreaterOrEqual(bounds.min.x, -0.5f - 1e-5f);
            Assert.LessOrEqual(bounds.max.y, 0.5f + 1e-5f);
            Assert.GreaterOrEqual(bounds.min.y, -0.5f - 1e-5f);
            // Every shape fills a good part of its cell, so no colour reads as a smaller tile.
            Assert.Greater(bounds.size.x, 0.8f, "width");
            Assert.Greater(bounds.size.y, 0.8f, "height");
            Assert.AreEqual(0f, bounds.center.x, 1e-4f, "centred horizontally");
            Assert.AreEqual(0f, bounds.center.y, 1e-4f, "centred vertically");
            UnityEngine.Object.DestroyImmediate(mesh);
        }

        [TestCaseSource(nameof(AllShapes))]
        public void FrameTile_IsClosedAndHasAHole(TileShape shape)
        {
            // The outline style (a hollow tile) and the indicator use frames: a narrow bevel either side of the frame.
            var settings = TileMeshBuilder.Settings.Default;
            settings.Bevel = 0.03f;
            settings.FrameWidth = 0.09f;
            var mesh = TileMeshBuilder.Build(shape, settings);
            string label = $"{shape} frame";

            AssertClosed(mesh, label);
            AssertNormalsMatchWinding(mesh, label);
            // Nothing covers the centre: no front-face triangle contains the origin.
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            for (int t = 0; t < triangles.Length; t += 3)
            {
                Vector3 a = vertices[triangles[t]], b = vertices[triangles[t + 1]], c = vertices[triangles[t + 2]];
                if (Mathf.Abs(a.z - b.z) > 1e-5f || Mathf.Abs(a.z - c.z) > 1e-5f)
                    continue;
                Assert.IsFalse(Contains(a, b, c, Vector2.zero), $"{label} covers its centre");
            }
            UnityEngine.Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Tile_MarksBevelAndSidesForTheEdgeGlow()
        {
            var mesh = TileMeshBuilder.Build(TileShape.Square, TileMeshBuilder.Settings.Default);
            var colors = mesh.colors;
            var normals = mesh.normals;
            bool sawFace = false, sawBevel = false, sawSide = false;
            for (int i = 0; i < colors.Length; i++)
            {
                if (Mathf.Approximately(colors[i].r, 0f)) sawFace = true;
                else if (Mathf.Approximately(colors[i].r, 1f)) { sawBevel = true; Assert.Less(normals[i].z, -0.1f, "bevel faces the camera"); }
                else if (Mathf.Approximately(colors[i].r, TileMeshBuilder.SideMark)) { sawSide = true; Assert.AreEqual(0f, normals[i].z, 1e-4f, "sides are upright"); }
                else Assert.Fail($"unexpected mark {colors[i].r}");
            }
            Assert.IsTrue(sawFace && sawBevel && sawSide);
            UnityEngine.Object.DestroyImmediate(mesh);
        }

        /// <summary>
        /// Welds vertices by position and checks that every edge is shared by exactly two triangles, once in
        /// each direction: a closed, consistently wound surface.
        /// </summary>
        static void AssertClosed(Mesh mesh, string label)
        {
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            var ids = new Dictionary<Vector3Int, int>();
            int Weld(Vector3 v)
            {
                var key = new Vector3Int(Mathf.RoundToInt(v.x * 1e4f), Mathf.RoundToInt(v.y * 1e4f), Mathf.RoundToInt(v.z * 1e4f));
                if (!ids.TryGetValue(key, out int id))
                    ids[key] = id = ids.Count;
                return id;
            }

            var directed = new Dictionary<(int, int), int>();
            for (int t = 0; t < triangles.Length; t += 3)
            {
                int a = Weld(vertices[triangles[t]]), b = Weld(vertices[triangles[t + 1]]), c = Weld(vertices[triangles[t + 2]]);
                Assert.IsTrue(a != b && b != c && a != c, $"{label}: degenerate triangle {t / 3}");
                foreach (var edge in new[] { (a, b), (b, c), (c, a) })
                {
                    directed.TryGetValue(edge, out int count);
                    directed[edge] = count + 1;
                }
            }

            foreach (var pair in directed)
            {
                Assert.AreEqual(1, pair.Value, $"{label}: edge {pair.Key} is used {pair.Value} times in one direction");
                Assert.IsTrue(directed.ContainsKey((pair.Key.Item2, pair.Key.Item1)), $"{label}: edge {pair.Key} has no partner (hole in the mesh)");
            }
        }

        static void AssertNormalsMatchWinding(Mesh mesh, string label)
        {
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var triangles = mesh.triangles;
            for (int t = 0; t < triangles.Length; t += 3)
            {
                int ia = triangles[t], ib = triangles[t + 1], ic = triangles[t + 2];
                Vector3 geometric = Vector3.Cross(vertices[ib] - vertices[ia], vertices[ic] - vertices[ia]);
                if (geometric.sqrMagnitude < 1e-12f)
                    continue;
                foreach (int i in new[] { ia, ib, ic })
                {
                    Assert.AreEqual(1f, normals[i].magnitude, 1e-3f, $"{label}: normal {i} is not unit length");
                    Assert.Greater(Vector3.Dot(normals[i], geometric.normalized), 0f, $"{label}: triangle {t / 3} faces against its normals");
                }
            }
        }

        static bool Contains(Vector2 a, Vector2 b, Vector2 c, Vector2 p)
        {
            float Side(Vector2 p1, Vector2 p2, Vector2 p3) => (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
            float d1 = Side(p, a, b), d2 = Side(p, b, c), d3 = Side(p, c, a);
            bool hasNeg = d1 < 0 || d2 < 0 || d3 < 0, hasPos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(hasNeg && hasPos);
        }
    }
}
