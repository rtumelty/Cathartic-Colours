using System.Collections.Generic;
using Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gameplay.Board
{
    /// <summary>
    /// The burst of particles a merge throws out (CC-018.6), each drawn as the merged tile's silhouette instead of a
    /// round blob. One particle system per <see cref="TileShape"/>, made in code the first time that shape bursts:
    /// the system renders its particles as a flat mesh of the shape's outline (<see cref="TileOutlines"/>) with the
    /// additive NeonParticle shader. A burst emits particles one at a time with their own position, velocity, colour
    /// and spin, so it allocates nothing once its system exists.
    /// </summary>
    public sealed class ShapedParticles
    {
        const int MaxParticles = 256;

        readonly BoardStyle style;
        readonly Transform parent;
        readonly float cellSize;
        readonly Material material;
        readonly Dictionary<TileShape, ParticleSystem> systems = new Dictionary<TileShape, ParticleSystem>();
        readonly List<Mesh> meshes = new List<Mesh>();
        uint seed = 2463534242u;
        bool hidden;

        public ShapedParticles(BoardStyle style, Transform parent, float cellSize)
        {
            this.style = style;
            this.parent = parent;
            this.cellSize = cellSize;
            material = new Material(style.particleShader) { name = "Board Particles" };
            material.SetFloat("_Intensity", style.particleIntensity);
        }

        /// <summary>Particles emitted so far (read by tests).</summary>
        public int EmittedCount { get; private set; }

        /// <summary>The shape of the last burst (read by tests).</summary>
        public TileShape? LastShape { get; private set; }

        /// <summary>The system that draws a shape's particles; null until that shape has burst once.</summary>
        public ParticleSystem SystemFor(TileShape shape) => systems.TryGetValue(shape, out var system) ? system : null;

        /// <summary>Particles alive now, over every shape.</summary>
        public int AliveCount
        {
            get
            {
                int count = 0;
                foreach (var system in systems.Values)
                    if (system != null) count += system.particleCount;
                return count;
            }
        }

        /// <summary>
        /// Throws <paramref name="count"/> particles in the shape's silhouette out from <paramref name="centre"/>. With
        /// <paramref name="rainbow"/> (CC-075.2) each particle gets its own hue, spread evenly round the hue circle from a
        /// random start, instead of <paramref name="colour"/>.
        /// </summary>
        public void Burst(TileShape shape, Color colour, Vector3 centre, int count, bool rainbow = false)
        {
            if (count <= 0) return;
            ParticleSystem system = SystemFor(shape) ?? CreateSystem(shape);

            var emit = new ParticleSystem.EmitParams
            {
                startColor = colour,
                startLifetime = style.particleSeconds,
                startSize = style.particleSizeCells * cellSize,
            };
            float startHue = rainbow ? Random01() : 0f;
            for (int i = 0; i < count; i++)
            {
                // Spread evenly round the circle, with a little random angle, speed, size and spin.
                float angle = (i + Random01() * 0.8f) / count * Mathf.PI * 2f;
                float speed = style.particleSpeedCells * cellSize * (0.6f + 0.8f * Random01());
                if (rainbow) emit.startColor = RainbowHue.HueAt(i, count, startHue);
                emit.position = centre;
                emit.velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * speed;
                emit.startSize = style.particleSizeCells * cellSize * (0.7f + 0.6f * Random01());
                emit.rotation3D = new Vector3(0f, 0f, Random01() * 360f);
                emit.angularVelocity3D = new Vector3(0f, 0f, (Random01() - 0.5f) * 540f);
                system.Emit(emit, 1);
            }
            EmittedCount += count;
            LastShape = shape;
        }

        /// <summary>Turns rendering of every burst system off or on (CC-059.1: the board is held back until the camera is fitted).</summary>
        public void SetHidden(bool value)
        {
            hidden = value;
            foreach (var system in systems.Values)
                if (system != null) system.GetComponent<ParticleSystemRenderer>().forceRenderingOff = value;
        }

        /// <summary>Clears every live particle (a new game).</summary>
        public void Clear()
        {
            foreach (var system in systems.Values)
                if (system != null) system.Clear(true);
        }

        public void Dispose()
        {
            foreach (var system in systems.Values)
                if (system != null) Object.Destroy(system.gameObject);
            systems.Clear();
            foreach (var mesh in meshes)
                if (mesh != null) Object.Destroy(mesh);
            meshes.Clear();
            if (material != null) Object.Destroy(material);
        }

        ParticleSystem CreateSystem(TileShape shape)
        {
            var go = new GameObject("Merge Burst " + shape);
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = MaxParticles;
            main.gravityModifier = 0f;
            main.startSpeed = 0f;
            main.startLifetime = style.particleSeconds;
            main.startSize = style.particleSizeCells * cellSize;

            var emission = system.emission;
            emission.enabled = false; // only ever emitted by hand
            var shapeModule = system.shape;
            shapeModule.enabled = false;

            // Fade out and shrink a little over the particle's life.
            var colourOverLife = system.colorOverLifetime;
            colourOverLife.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.35f), new GradientAlphaKey(0f, 1f) });
            colourOverLife.color = new ParticleSystem.MinMaxGradient(gradient);
            var sizeOverLife = system.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.25f)));

            var particleRenderer = go.GetComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Mesh;
            particleRenderer.mesh = BuildFlatMesh(shape);
            particleRenderer.sharedMaterial = material;
            particleRenderer.alignment = ParticleSystemRenderSpace.View;
            particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
            particleRenderer.receiveShadows = false;
            particleRenderer.forceRenderingOff = hidden;

            system.Play(); // keeps simulating, so a hand-emitted particle moves
            systems[shape] = system;
            return system;
        }

        // The shape's outline filled with a fan from the centre, in the XY plane, about one unit wide.
        Mesh BuildFlatMesh(TileShape shape)
        {
            Vector2[] outline = TileOutlines.For(shape);
            var vertices = new Vector3[outline.Length + 1];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[outline.Length * 3];
            for (int i = 0; i < outline.Length; i++)
            {
                vertices[i + 1] = new Vector3(outline[i].x, outline[i].y, 0f);
                uvs[i + 1] = outline[i] + new Vector2(0.5f, 0.5f);
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = (i + 1) % outline.Length + 1;
            }
            uvs[0] = new Vector2(0.5f, 0.5f);
            var mesh = new Mesh { name = "Burst " + shape };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            meshes.Add(mesh);
            return mesh;
        }

        // A small xorshift, so a burst never touches UnityEngine.Random's state.
        float Random01()
        {
            seed ^= seed << 13;
            seed ^= seed >> 17;
            seed ^= seed << 5;
            return (seed & 0xFFFFFF) / (float)0x1000000;
        }
    }
}
