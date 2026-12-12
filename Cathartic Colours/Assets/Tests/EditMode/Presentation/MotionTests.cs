// CC-018.4: the easing curves and the per-tile motion timeline. A motion is pure timed state, so "finish at once on
// a new move" is sampling it at its end: the visual must then rest exactly at its target, full size, upright, no flash.
using Gameplay.Board;
using NUnit.Framework;
using Simulation;
using UnityEngine;

namespace Gameplay.Tests
{
    public class MotionTests
    {
        static readonly Ease[] AllEases = { Ease.Linear, Ease.OutCubic, Ease.InCubic, Ease.OutBack };

        [Test]
        public void EveryEase_StartsAtZeroAndEndsAtOne_AndClampsItsInput([ValueSource(nameof(AllEases))] Ease ease)
        {
            Assert.AreEqual(0f, Easing.Evaluate(ease, 0f), 1e-5f);
            Assert.AreEqual(1f, Easing.Evaluate(ease, 1f), 1e-5f);
            Assert.AreEqual(0f, Easing.Evaluate(ease, -3f), 1e-5f, "before the start reads as the start");
            Assert.AreEqual(1f, Easing.Evaluate(ease, 7f), 1e-5f, "after the end reads as the end");
        }

        [Test]
        public void OutCubicAndInCubic_RiseSteadily_FastAndSlowAtTheStart()
        {
            float previousOut = 0f, previousIn = 0f;
            for (int i = 1; i <= 20; i++)
            {
                float t = i / 20f;
                float o = Easing.Evaluate(Ease.OutCubic, t), n = Easing.Evaluate(Ease.InCubic, t);
                Assert.Greater(o, previousOut);
                Assert.Greater(n, previousIn);
                previousOut = o;
                previousIn = n;
            }
            Assert.Greater(Easing.Evaluate(Ease.OutCubic, 0.25f), 0.25f, "ease out is ahead of linear early on");
            Assert.Less(Easing.Evaluate(Ease.InCubic, 0.25f), 0.25f, "ease in is behind linear early on");
        }

        [Test]
        public void OutBack_OvershootsAboutTenPercent_ThenSettles()
        {
            float peak = 0f;
            for (int i = 0; i <= 100; i++)
                peak = Mathf.Max(peak, Easing.Evaluate(Ease.OutBack, i / 100f));
            Assert.That(peak, Is.InRange(1.08f, 1.12f));
        }

        [Test]
        public void Tween_ReadsAsItsStartBeforeAndItsEndAfter()
        {
            var tween = new Tween(10f, 0.5f, Ease.Linear);
            Assert.AreEqual(0f, tween.Raw(9f));
            Assert.AreEqual(0.5f, tween.Raw(10.25f), 1e-5f);
            Assert.AreEqual(1f, tween.Raw(11f));
            Assert.AreEqual(10.5f, tween.End, 1e-5f);
            Assert.IsTrue(tween.Running(10.1f));
            Assert.IsFalse(tween.Running(10.5f));
            Assert.AreEqual(1f, Tween.Done.Raw(-1000f), "a finished track reads as its end at any time");
        }

        static TileMotion SlideAndPop()
        {
            var m = new TileMotion();
            m.Reset(Vector3.zero);
            m.From = Vector3.zero;
            m.To = new Vector3(1.1f, 0f, -1f);
            m.Move = new Tween(0f, 0.12f, Ease.OutCubic);
            m.SquashAxis = Vector2.right;
            m.SquashAmount = 0.12f;
            m.Squash = new Tween(0.12f, 0.12f, Ease.Linear);
            m.HasPendingLook = true;
            m.PendingAt = 0.12f;
            m.PendingColour = BlockColor.PrimaryA;
            m.PendingSize = BlockSize.Medium;
            m.ScaleFrom = 0.52f / 0.70f;
            m.Scale = new Tween(0.12f, 0.2f, Ease.OutBack);
            m.FlashPeak = 1.5f;
            m.Flash = new Tween(0.12f, 0.2f, Ease.Linear);
            m.FlipFromDegrees = 90f;
            m.Flip = new Tween(0f, 0.25f, Ease.OutCubic);
            return m;
        }

        [Test]
        public void Motion_PartWay_IsBetweenItsStartAndEnd()
        {
            var m = SlideAndPop();
            m.Sample(0.06f, out Vector3 position, out Vector3 scale, out _, out float flash);
            Assert.That(position.x, Is.InRange(0.01f, 1.09f), "mid-slide");
            Assert.AreEqual(Vector3.one, scale, "a merge target keeps its old look at rest size until the mover arrives");
            Assert.AreEqual(0f, flash, "no flash before the pop");

            m.Sample(0.18f, out _, out scale, out _, out flash);
            Assert.Greater(flash, 0f, "the pop flashes");
            Assert.AreNotEqual(scale.x, scale.y, "the landing squash stretches the tile across the move");
        }

        [Test]
        public void Motion_AtItsEnd_RestsAtTheTargetFullSizeUprightWithoutFlash()
        {
            // Finishing at once on a new move samples the motion at its end (or any time after it).
            var m = SlideAndPop();
            Assert.AreEqual(0.32f, m.End, 1e-5f, "the last track (pop and flash) ends at 0.12 + 0.2");
            foreach (float t in new[] { m.End, m.End + 5f, float.PositiveInfinity })
            {
                m.Sample(t, out Vector3 position, out Vector3 scale, out Quaternion rotation, out float flash);
                Assert.AreEqual(m.To, position, $"position at {t}");
                Assert.AreEqual(1f, scale.x, 1e-5f, $"scale at {t}");
                Assert.AreEqual(1f, scale.y, 1e-5f, $"scale at {t}");
                Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, rotation), 1e-3f, $"upright at {t}");
                Assert.AreEqual(0f, flash, $"no flash at {t}");
            }
        }

        [Test]
        public void Appear_StartsInvisible_AndAShrinkEndsAtZero()
        {
            var m = new TileMotion();
            m.Reset(Vector3.zero);
            m.ScaleFrom = 0f;
            m.Scale = new Tween(1f, 0.25f, Ease.OutBack);
            m.Sample(0.5f, out _, out Vector3 scale, out _, out _);
            Assert.AreEqual(Vector3.zero, scale, "a delayed appear shows nothing before it starts");

            m.Reset(Vector3.zero);
            m.ScaleTo = 0f;
            m.Scale = new Tween(0f, 0.15f, Ease.InCubic);
            m.ReleaseAtEnd = true;
            m.Sample(m.End, out _, out scale, out _, out _);
            Assert.AreEqual(Vector3.zero, scale, "a shrink ends at nothing");
        }

        [Test]
        public void Reset_ClearsEveryTrack()
        {
            var m = SlideAndPop();
            m.ReleaseAtEnd = true;
            m.Reset(new Vector3(2f, 3f, -1f));
            Assert.IsFalse(m.HasPendingLook);
            Assert.IsFalse(m.ReleaseAtEnd);
            m.Sample(0f, out Vector3 position, out Vector3 scale, out Quaternion rotation, out float flash);
            Assert.AreEqual(new Vector3(2f, 3f, -1f), position);
            Assert.AreEqual(Vector3.one, scale);
            Assert.AreEqual(Quaternion.identity, rotation);
            Assert.AreEqual(0f, flash);
        }
    }
}
