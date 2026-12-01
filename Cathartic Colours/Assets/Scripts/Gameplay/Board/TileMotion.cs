using Simulation;
using UnityEngine;

namespace Gameplay.Board
{
    /// <summary>
    /// What one tile visual is doing over time (CC-018.4): a slide with a squash on landing, a scale change, a glow
    /// flash and a flip, each a <see cref="Tween"/> on the game clock, plus a look to switch to part-way through and
    /// whether the visual goes back to the pool at the end. Pure state: <see cref="Sample"/> gives the transform and
    /// flash for any time, and <see cref="End"/> says when everything is over. One instance lives with each visual,
    /// so animating allocates nothing.
    /// </summary>
    public sealed class TileMotion
    {
        public Vector3 From, To;
        public Tween Move = Tween.Done;

        /// <summary>The move's direction on screen (unit length); the landing squash shortens the tile along it.</summary>
        public Vector2 SquashAxis = Vector2.right;
        public float SquashAmount;
        public Tween Squash = Tween.Done;

        public float ScaleFrom = 1f, ScaleTo = 1f;
        public Tween Scale = Tween.Done;

        public float FlashPeak;
        public Tween Flash = Tween.Done;

        public float FlipFromDegrees;
        public Tween Flip = Tween.Done;

        /// <summary>A look (colour and size) to switch to at <see cref="PendingAt"/>; a merge target keeps its old look until the mover arrives.</summary>
        public bool HasPendingLook;
        public float PendingAt;
        public BlockColor PendingColour;
        public BlockSize PendingSize;
        public Color PendingRenderColour;

        /// <summary>Return the visual to the pool when the motion ends (it draws a block that no longer exists).</summary>
        public bool ReleaseAtEnd;

        /// <summary>Clears every track: the visual rests at <paramref name="position"/>, full size, upright, no flash.</summary>
        public void Reset(Vector3 position)
        {
            From = To = position;
            Move = Squash = Scale = Flash = Flip = Tween.Done;
            SquashAmount = 0f;
            ScaleFrom = ScaleTo = 1f;
            FlashPeak = 0f;
            FlipFromDegrees = 0f;
            HasPendingLook = false;
            ReleaseAtEnd = false;
        }

        /// <summary>When the last track ends (and the pending look is due).</summary>
        public float End
        {
            get
            {
                float end = Mathf.Max(Mathf.Max(Move.End, Squash.End), Mathf.Max(Scale.End, Mathf.Max(Flash.End, Flip.End)));
                return HasPendingLook ? Mathf.Max(end, PendingAt) : end;
            }
        }

        /// <summary>
        /// The visual's state at <paramref name="now"/>: world position, local scale (1 is rest), rotation and the white
        /// flash to add to its glow. Before a track starts it reads as its start; after it ends, as its end.
        /// </summary>
        public void Sample(float now, out Vector3 position, out Vector3 scale, out Quaternion rotation, out float flash)
        {
            position = Vector3.LerpUnclamped(From, To, Move.Eased(now));

            // A merge target keeps its old look, at rest size, until its new look is due; the pop starts from there.
            bool waitingForLook = HasPendingLook && now < PendingAt;
            float size = waitingForLook ? 1f : Mathf.LerpUnclamped(ScaleFrom, ScaleTo, Scale.Eased(now));
            scale = new Vector3(size, size, size);

            if (Squash.Running(now) && SquashAmount > 0f)
            {
                // Peaks half-way through the squash and is back to rest at its end.
                float s = SquashAmount * Mathf.Sin(Squash.Raw(now) * Mathf.PI);
                float alongX = Mathf.Abs(SquashAxis.x), alongY = Mathf.Abs(SquashAxis.y);
                scale.x *= 1f - s * alongX + s * alongY;
                scale.y *= 1f - s * alongY + s * alongX;
            }

            float angle = Mathf.LerpUnclamped(FlipFromDegrees, 0f, Flip.Eased(now));
            rotation = angle == 0f ? Quaternion.identity : Quaternion.Euler(0f, angle, 0f);

            flash = Flash.Running(now) ? FlashPeak * (1f - Flash.Raw(now)) : 0f;
        }
    }
}
