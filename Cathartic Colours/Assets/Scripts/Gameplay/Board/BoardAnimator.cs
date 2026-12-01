using System.Collections.Generic;
using Data;
using Simulation;
using UnityEngine;

namespace Gameplay.Board
{
    /// <summary>
    /// Runs the board's motion (CC-018.4, feature D7): slides with a squash on landing, the merge (mover slides into
    /// the target and shrinks away, the target pops to its new size), clears with a shockwave ring, appears and
    /// disappears. Each visual's <see cref="TileMotion"/> is pure timed state on the game clock; <see cref="Update"/>
    /// samples it and writes the transform and flash. <see cref="FinishAll"/> jumps every animation to its end, which
    /// the renderer calls when a new move arrives, so input is never blocked or delayed.
    /// Visuals of blocks that no longer exist go back to the pool when their motion ends. Allocates nothing once warm.
    /// </summary>
    public sealed class BoardAnimator
    {
        struct Ring
        {
            public MeshRenderer Renderer;
            public Vector3 Centre;
            public Color Colour;
            public float Start;
        }

        readonly TileVisualPool pool;
        readonly BoardStyle style;
        readonly float cellSize;
        readonly List<TileVisual> active = new List<TileVisual>();
        readonly List<Ring> rings = new List<Ring>();

        public BoardAnimator(TileVisualPool pool, BoardStyle style, float cellSize)
        {
            this.pool = pool;
            this.style = style;
            this.cellSize = cellSize;
        }

        /// <summary>True when nothing is animating: every visual rests at its cell, full size, and no ring shows.</summary>
        public bool IsIdle => active.Count == 0 && rings.Count == 0;

        /// <summary>Shockwave rings spreading or waiting to start (read by tests, CC-018.6).</summary>
        public int RingCount => rings.Count;

        /// <summary>Visuals with a motion still running (including ones shrinking away).</summary>
        public int AnimatingCount => active.Count;

        // ------------------------------------------------------------------ starting animations

        /// <summary>Slides a visual from where it rests to <paramref name="to"/>, then squashes it a little on landing.</summary>
        public void Slide(TileVisual visual, Vector3 to, float now)
        {
            TileMotion m = Prepare(visual);
            m.From = visual.Root.transform.position;
            m.To = to;
            m.Move = new Tween(now, style.slideSeconds, Ease.OutCubic);
            Vector2 axis = new Vector2(to.x - m.From.x, to.y - m.From.y);
            m.SquashAxis = axis.sqrMagnitude > 0f ? axis.normalized : Vector2.right;
            m.SquashAmount = style.squashAmount;
            m.Squash = new Tween(m.Move.End, style.squashSeconds, Ease.Linear);
        }

        /// <summary>
        /// A merge target: keeps its look until the mover arrives (<paramref name="at"/>), then switches to the new
        /// colour and size and pops to it from its old width, with an overshoot and a flash.
        /// </summary>
        public void Pop(TileVisual visual, float at, BlockColor colour, BlockSize size, Color renderColour)
        {
            TileMotion m = Prepare(visual);
            float oldWidth = style.StyleFor(visual.Size).scale;
            float newWidth = style.StyleFor(size).scale;
            m.HasPendingLook = true;
            m.PendingAt = at;
            m.PendingColour = colour;
            m.PendingSize = size;
            m.PendingRenderColour = renderColour;
            m.ScaleFrom = newWidth > 0f ? oldWidth / newWidth : 1f;
            m.ScaleTo = 1f;
            m.Scale = new Tween(at, style.mergePopSeconds, Ease.OutBack);
            m.FlashPeak = style.flashStrength;
            m.Flash = new Tween(at, style.mergePopSeconds, Ease.Linear);
        }

        /// <summary>A new tile: grows from nothing with an overshoot, flips in and flashes, starting at <paramref name="at"/>.</summary>
        public void Appear(TileVisual visual, float at)
        {
            TileMotion m = Prepare(visual);
            m.ScaleFrom = 0f;
            m.ScaleTo = 1f;
            m.Scale = new Tween(at, style.appearSeconds, Ease.OutBack);
            m.FlipFromDegrees = style.appearFlipDegrees;
            m.Flip = new Tween(at, style.appearSeconds, Ease.OutCubic);
            m.FlashPeak = style.flashStrength;
            m.Flash = new Tween(at, style.appearSeconds, Ease.Linear);
            Apply(visual, at - 1f); // shows its start state now, so it doesn't flash up at full size for a frame
        }

        /// <summary>The mover of a merge: slides into the target's cell and shrinks away there, then goes back to the pool.</summary>
        public void MergeInto(TileVisual visual, Vector3 target, float now)
        {
            TileMotion m = Prepare(visual);
            m.From = visual.Root.transform.position;
            m.To = target;
            m.Move = new Tween(now, style.slideSeconds, Ease.OutCubic);
            m.ScaleFrom = 1f;
            m.ScaleTo = 0f;
            m.Scale = new Tween(now, style.slideSeconds, Ease.InCubic);
            m.ReleaseAtEnd = true;
        }

        /// <summary>A removed tile: shrinks away with its glow flaring, starting at <paramref name="at"/>, then goes back to the pool.</summary>
        public void Disappear(TileVisual visual, float at)
        {
            TileMotion m = Prepare(visual);
            m.ScaleFrom = 1f;
            m.ScaleTo = 0f;
            m.Scale = new Tween(at, style.disappearSeconds, Ease.InCubic);
            m.FlashPeak = style.flashStrength;
            m.Flash = new Tween(at, style.disappearSeconds, Ease.Linear);
            m.ReleaseAtEnd = true;
        }

        /// <summary>A clear's shockwave: a thin glowing ring spreading out from <paramref name="centre"/> and fading.</summary>
        public void Shockwave(Vector3 centre, Color colour, float at)
        {
            MeshRenderer renderer = pool.AcquireRing();
            var ring = new Ring { Renderer = renderer, Centre = centre, Colour = colour, Start = at };
            rings.Add(ring);
            DrawRing(ring, at);
        }

        // ------------------------------------------------------------------ running

        /// <summary>Moves every animating visual to its state at <paramref name="now"/>; ends finished ones.</summary>
        public void Update(float now)
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                TileVisual visual = active[i];
                if (now >= visual.Motion.End)
                {
                    Finish(visual);
                    active.RemoveAt(i);
                }
                else
                {
                    Apply(visual, now);
                }
            }

            for (int i = rings.Count - 1; i >= 0; i--)
            {
                if (now >= rings[i].Start + style.shockwaveSeconds)
                {
                    pool.ReleaseRing(rings[i].Renderer);
                    rings.RemoveAt(i);
                }
                else
                {
                    DrawRing(rings[i], now);
                }
            }
        }

        /// <summary>Jumps every animation to its end: visuals rest at their cells, pending looks apply, removed ones go back to the pool.</summary>
        public void FinishAll()
        {
            for (int i = 0; i < active.Count; i++)
                Finish(active[i]);
            active.Clear();
            for (int i = 0; i < rings.Count; i++)
                pool.ReleaseRing(rings[i].Renderer);
            rings.Clear();
        }

        // ------------------------------------------------------------------ helpers

        // The motion to add tracks to. A resting visual starts a fresh one. A visual already animating keeps its
        // tracks, so one move can give it several (a slide and a pop); the renderer finishes everything before it
        // plans a new move, so an older motion is never still running here.
        TileMotion Prepare(TileVisual visual)
        {
            if (!visual.Animating)
            {
                visual.Animating = true;
                active.Add(visual);
                visual.Motion.Reset(visual.Root.transform.position);
            }
            return visual.Motion;
        }

        void Apply(TileVisual visual, float now)
        {
            TileMotion m = visual.Motion;
            if (m.HasPendingLook && now >= m.PendingAt)
                ApplyPendingLook(visual);

            m.Sample(now, out Vector3 position, out Vector3 scale, out Quaternion rotation, out float flash);
            Transform root = visual.Root.transform;
            root.position = position;
            root.localScale = scale;
            root.localRotation = rotation;
            pool.SetFlash(visual, flash);
        }

        void Finish(TileVisual visual)
        {
            FinishLook(visual);
            TileMotion m = visual.Motion;
            visual.Animating = false;
            if (m.ReleaseAtEnd)
            {
                pool.Release(visual); // resets the transform and the motion
                return;
            }

            Transform root = visual.Root.transform;
            root.position = m.To;
            root.localScale = Vector3.one;
            root.localRotation = Quaternion.identity;
            pool.SetFlash(visual, 0f);
            m.Reset(m.To);
        }

        // Applies a look still waiting on a visual (a merge target whose mover hasn't arrived yet).
        void FinishLook(TileVisual visual)
        {
            if (visual.Motion.HasPendingLook)
                ApplyPendingLook(visual);
        }

        void ApplyPendingLook(TileVisual visual)
        {
            TileMotion m = visual.Motion;
            m.HasPendingLook = false;
            pool.ApplyLook(visual, m.PendingColour, m.PendingSize, false, m.PendingRenderColour, false);
        }

        void DrawRing(Ring ring, float now)
        {
            float t = style.shockwaveSeconds > 0f ? Mathf.Clamp01((now - ring.Start) / style.shockwaveSeconds) : 1f;
            float width = Mathf.Lerp(0.6f, style.shockwaveCells, Easing.Evaluate(Ease.OutCubic, t)) * cellSize;
            float strength = now < ring.Start ? 0f : style.shockwaveStrength * (1f - t);
            pool.SetRing(ring.Renderer, ring.Centre, width, ring.Colour, strength);
        }
    }
}
