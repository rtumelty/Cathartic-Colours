using System.Collections.Generic;
using Data;
using UnityEngine;

namespace Gameplay.Board
{
    /// <summary>
    /// Builds a tile mesh from a 2D outline (CC-018, ADR-008): the outline extruded into a slab with a 45° bevel
    /// round the front edge. Optionally hollow (a frame), for the next-colour indicator.
    ///
    /// Layout: the front face is at z = -depth (towards the camera, which looks along +z) and the back face at
    /// z = 0. The front face is the outline inset by the bevel; the bevel slopes out to the full outline at
    /// z = -depth + bevel, and the sides run straight back from there.
    ///
    /// Vertex colour red marks the part of the tile, for the shader's edge glow: 0 front and back faces,
    /// 1 bevel, <see cref="SideMark"/> sides. Corners sharper than the smoothing angle get hard edges; gentler
    /// ones (the circle's) share a normal, so the bevel shades smoothly.
    /// </summary>
    public static class TileMeshBuilder
    {
        public const float SideMark = 0.6f;
        const float MaxMiter = 4f;

        public struct Settings
        {
            public float Depth;
            public float Bevel;
            /// <summary>0 for a solid tile; otherwise the width of the frame, measured in from the outline.</summary>
            public float FrameWidth;
            public float SmoothAngleDegrees;

            public static Settings Default => new Settings { Depth = 0.2f, Bevel = 0.045f, FrameWidth = 0f, SmoothAngleDegrees = 30f };
        }

        public static Mesh Build(TileShape shape, Settings settings, string name = null)
        {
            return Build(TileOutlines.For(shape), settings, name ?? $"Tile_{shape}{(settings.FrameWidth > 0f ? "_Frame" : "")}");
        }

        public static Mesh Build(IReadOnlyList<Vector2> outline, Settings settings, string name = "Tile")
        {
            var outlineInfo = new OutlineInfo(outline, settings.SmoothAngleDegrees);
            var data = new MeshData();
            float d = settings.Depth, b = settings.Bevel;

            // Outer wall: inset by the bevel at the front, full outline from the bevel back. Offsets are outward.
            var outer = new[] { new ProfilePoint(-b, -d, 1f), new ProfilePoint(0f, -d + b, SideMark), new ProfilePoint(0f, 0f, 0f) };
            AddWall(data, outlineInfo, outer, inward: false);

            if (settings.FrameWidth <= 0f)
            {
                AddFan(data, outlineInfo, -b, -d, front: true);
                AddFan(data, outlineInfo, 0f, 0f, front: false);
            }
            else
            {
                float t = settings.FrameWidth;
                // Inner wall faces the hole: its offsets run from the hole's edge (-t) back towards the outline.
                var inner = new[] { new ProfilePoint(-t + b, -d, 1f), new ProfilePoint(-t, -d + b, SideMark), new ProfilePoint(-t, 0f, 0f) };
                AddWall(data, outlineInfo, inner, inward: true);
                AddRing(data, outlineInfo, -t + b, -b, -d, front: true);
                AddRing(data, outlineInfo, -t, 0f, 0f, front: false);
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(data.Positions);
            mesh.SetNormals(data.Normals);
            mesh.SetColors(data.Colors);
            mesh.SetTriangles(data.Triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        readonly struct ProfilePoint
        {
            public readonly float Offset; // along the outline's outward direction
            public readonly float Z;
            public readonly float Mark;   // vertex colour red for the strip that starts here

            public ProfilePoint(float offset, float z, float mark)
            {
                Offset = offset;
                Z = z;
                Mark = mark;
            }
        }

        sealed class OutlineInfo
        {
            public readonly Vector2[] Points;
            public readonly Vector2[] EdgeNormals;   // edge i runs from point i to point i + 1
            public readonly Vector2[] Miters;        // offset of a point per unit of outward offset
            public readonly bool[] Smooth;
            public int Count => Points.Length;

            public OutlineInfo(IReadOnlyList<Vector2> outline, float smoothAngleDegrees)
            {
                int n = outline.Count;
                Points = new Vector2[n];
                for (int i = 0; i < n; i++)
                    Points[i] = outline[i];

                EdgeNormals = new Vector2[n];
                for (int i = 0; i < n; i++)
                {
                    Vector2 e = (Points[(i + 1) % n] - Points[i]).normalized;
                    EdgeNormals[i] = new Vector2(e.y, -e.x); // outward for a counter-clockwise outline
                }

                Miters = new Vector2[n];
                Smooth = new bool[n];
                float cosSmooth = Mathf.Cos(smoothAngleDegrees * Mathf.Deg2Rad);
                for (int i = 0; i < n; i++)
                {
                    Vector2 prev = EdgeNormals[(i + n - 1) % n], next = EdgeNormals[i];
                    float dot = Vector2.Dot(prev, next);
                    Vector2 miter = (prev + next) / Mathf.Max(1f + dot, 1e-4f);
                    if (miter.magnitude > MaxMiter)
                        miter = miter.normalized * MaxMiter;
                    Miters[i] = miter;
                    Smooth[i] = dot >= cosSmooth;
                }
            }

            public Vector2 At(int i, float offset) => Points[i] + Miters[i] * offset;

            /// <summary>The outward direction used for point i's normal on edge e (e is i or i - 1).</summary>
            public Vector2 NormalDirection(int i, int edge) => Smooth[i] ? Miters[i].normalized : EdgeNormals[edge];
        }

        sealed class MeshData
        {
            public readonly List<Vector3> Positions = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Color> Colors = new List<Color>();
            public readonly List<int> Triangles = new List<int>();

            public int Add(Vector3 position, Vector3 normal, float mark)
            {
                Positions.Add(position);
                Normals.Add(normal);
                Colors.Add(new Color(mark, 0f, 0f, 1f));
                return Positions.Count - 1;
            }

            /// <summary>Adds a triangle wound so that it faces <paramref name="facing"/> (Unity: clockwise when seen from the front).</summary>
            public void AddTriangle(int a, int b, int c, Vector3 facing)
            {
                Vector3 geometric = Vector3.Cross(Positions[b] - Positions[a], Positions[c] - Positions[a]);
                if (Vector3.Dot(geometric, facing) < 0f)
                    (b, c) = (c, b);
                Triangles.Add(a);
                Triangles.Add(b);
                Triangles.Add(c);
            }
        }

        /// <summary>
        /// Adds strips between consecutive profile points round the whole outline. For an inner wall the
        /// surface faces the hole, so its outward direction is flipped.
        /// </summary>
        static void AddWall(MeshData data, OutlineInfo outline, ProfilePoint[] profile, bool inward)
        {
            float side = inward ? -1f : 1f;
            int n = outline.Count;
            for (int s = 0; s + 1 < profile.Length; s++)
            {
                ProfilePoint p0 = profile[s], p1 = profile[s + 1];
                // Normal in the (outward, z) plane, perpendicular to the strip, pointing away from the solid.
                float dr = (p1.Offset - p0.Offset) * side, dz = p1.Z - p0.Z;
                var profileNormal = new Vector2(dz, -dr).normalized;
                float mark = p0.Mark;

                for (int e = 0; e < n; e++)
                {
                    int i0 = e, i1 = (e + 1) % n;
                    Vector3 n0 = WallNormal(outline.NormalDirection(i0, e) * side, profileNormal);
                    Vector3 n1 = WallNormal(outline.NormalDirection(i1, e) * side, profileNormal);

                    int a = data.Add(Point(outline.At(i0, p0.Offset), p0.Z), n0, mark);
                    int b = data.Add(Point(outline.At(i1, p0.Offset), p0.Z), n1, mark);
                    int c = data.Add(Point(outline.At(i1, p1.Offset), p1.Z), n1, mark);
                    int d = data.Add(Point(outline.At(i0, p1.Offset), p1.Z), n0, mark);
                    Vector3 facing = WallNormal(outline.EdgeNormals[e] * side, profileNormal);
                    data.AddTriangle(a, b, c, facing);
                    data.AddTriangle(a, c, d, facing);
                }
            }
        }

        static Vector3 WallNormal(Vector2 outward, Vector2 profileNormal)
        {
            return new Vector3(outward.x * profileNormal.x, outward.y * profileNormal.x, profileNormal.y).normalized;
        }

        static void AddFan(MeshData data, OutlineInfo outline, float offset, float z, bool front)
        {
            Vector3 normal = front ? Vector3.back : Vector3.forward;
            int centre = data.Add(new Vector3(0f, 0f, z), normal, 0f);
            int first = data.Positions.Count;
            for (int i = 0; i < outline.Count; i++)
                data.Add(Point(outline.At(i, offset), z), normal, 0f);
            for (int i = 0; i < outline.Count; i++)
                data.AddTriangle(centre, first + i, first + (i + 1) % outline.Count, normal);
        }

        static void AddRing(MeshData data, OutlineInfo outline, float innerOffset, float outerOffset, float z, bool front)
        {
            Vector3 normal = front ? Vector3.back : Vector3.forward;
            int n = outline.Count;
            int inner = data.Positions.Count;
            for (int i = 0; i < n; i++)
                data.Add(Point(outline.At(i, innerOffset), z), normal, 0f);
            int outer = data.Positions.Count;
            for (int i = 0; i < n; i++)
                data.Add(Point(outline.At(i, outerOffset), z), normal, 0f);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                data.AddTriangle(inner + i, outer + i, outer + j, normal);
                data.AddTriangle(inner + i, outer + j, inner + j, normal);
            }
        }

        static Vector3 Point(Vector2 p, float z) => new Vector3(p.x, p.y, z);
    }
}
