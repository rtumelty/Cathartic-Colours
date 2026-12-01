using UnityEngine;

namespace Gameplay.Board
{
    /// <summary>The easing curves the board's motion uses (CC-018.4). Each maps progress 0..1 to 0..1.</summary>
    public enum Ease
    {
        Linear,
        /// <summary>Fast start, gentle stop: slides.</summary>
        OutCubic,
        /// <summary>Gentle start, fast end: things shrinking away.</summary>
        InCubic,
        /// <summary>Overshoots past 1 and settles back: pops and appears.</summary>
        OutBack,
    }

    /// <summary>
    /// Easing functions (CC-018.4, ADR-008; in-house rather than a tween library, see the CC-018 decisions).
    /// Pure and allocation-free. Every curve gives 0 at 0 and 1 at 1, and clamps its input to 0..1.
    /// </summary>
    public static class Easing
    {
        /// <summary>How far <see cref="Ease.OutBack"/> overshoots: the standard 1.70158 peaks about 10% past 1.</summary>
        public const float BackOvershoot = 1.70158f;

        public static float Evaluate(Ease ease, float t)
        {
            t = Mathf.Clamp01(t);
            switch (ease)
            {
                case Ease.OutCubic:
                {
                    float u = 1f - t;
                    return 1f - u * u * u;
                }
                case Ease.InCubic:
                    return t * t * t;
                case Ease.OutBack:
                {
                    float c3 = BackOvershoot + 1f;
                    float u = t - 1f;
                    return 1f + c3 * u * u * u + BackOvershoot * u * u;
                }
                default:
                    return t;
            }
        }
    }

    /// <summary>
    /// One timed track of an animation: when it starts, how long it runs and its curve. Times are seconds on one
    /// clock (the game's <c>Time.time</c>), so a tween needs no per-frame state.
    /// </summary>
    public struct Tween
    {
        public float Start;
        public float Duration;
        public Ease Ease;

        public Tween(float start, float duration, Ease ease)
        {
            Start = start;
            Duration = duration;
            Ease = ease;
        }

        /// <summary>When the track ends.</summary>
        public float End => Start + Mathf.Max(Duration, 0f);

        /// <summary>Linear progress 0..1 at <paramref name="now"/> (0 before the start, 1 from the end on).</summary>
        public float Raw(float now)
        {
            if (Duration <= 0f) return now >= Start ? 1f : 0f;
            return Mathf.Clamp01((now - Start) / Duration);
        }

        /// <summary>Eased progress at <paramref name="now"/>.</summary>
        public float Eased(float now) => Easing.Evaluate(Ease, Raw(now));

        /// <summary>Whether <paramref name="now"/> lies inside the track (started, not yet ended).</summary>
        public bool Running(float now) => Duration > 0f && now >= Start && now < End;

        /// <summary>A track that has already finished: it reads as its end state at any time.</summary>
        public static Tween Done => new Tween(float.NegativeInfinity, 0f, Ease.Linear);
    }
}
