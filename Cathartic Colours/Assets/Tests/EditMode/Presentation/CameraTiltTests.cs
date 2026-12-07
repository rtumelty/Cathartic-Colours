// CC-059.3: CameraTilt turns phone angles into the camera's tilt (rest angle, drift, smoothing, clamp, override), and
// PhoneAngles turns a gravity direction or an attitude quaternion into those angles. Both are pure, so no scene is needed.
using NUnit.Framework;
using UnityEngine;

namespace Gameplay.Tests
{
    public class CameraTiltTests
    {
        const float Max = 10f, Smoothing = 0.12f, Drift = 3f;

        static CameraTilt Make(float max = Max, float smoothing = Smoothing, float drift = Drift) =>
            new CameraTilt(max, smoothing, drift);

        // Holds one reading for a number of seconds in steps of dt.
        static void Hold(CameraTilt tilt, Vector2? reading, float seconds, float dt = 1f / 60f, bool enabled = true)
        {
            int steps = Mathf.RoundToInt(seconds / dt);
            for (int i = 0; i < steps; i++)
                tilt.Step(reading, enabled, dt);
        }

        static void AssertVector(Vector2 expected, Vector2 actual, float tolerance, string message = "")
        {
            Assert.AreEqual(expected.x, actual.x, tolerance, message + " x");
            Assert.AreEqual(expected.y, actual.y, tolerance, message + " y");
        }

        [Test]
        public void TheFirstReading_IsTheRestAngle_SoTheViewStartsStraightOn()
        {
            var tilt = Make();
            Vector2 result = tilt.Step(new Vector2(47f, -12f), true, 0.016f);
            Assert.AreEqual(Vector2.zero, result);
            Assert.IsTrue(tilt.HasRest);
            Assert.AreEqual(new Vector2(47f, -12f), tilt.Rest);
        }

        [Test]
        public void ATiltBeyondTheClamp_IsClamped_OnEachAxis([Values(10f, 4f)] float max)
        {
            var tilt = Make(max, smoothing: 0f, drift: 1000f);
            tilt.Step(Vector2.zero, true, 0.016f);
            tilt.Step(new Vector2(-60f, 60f), true, 0.016f);
            // Drift is so slow here that the rest has barely moved: a 60 degree move is far past the clamp.
            AssertVector(new Vector2(max, max), tilt.Tilt, 1e-4f, "pitch -60 and roll +60 give camera x +max and y +max");
            tilt.Step(new Vector2(60f, -60f), true, 0.016f);
            AssertVector(new Vector2(-max, -max), tilt.Tilt, 1e-4f);
        }

        [Test]
        public void TheTilt_StepsPartWayToTheTarget_ThenConverges()
        {
            var tilt = Make(drift: 1000f);
            tilt.Step(Vector2.zero, true, 0.016f);
            var reading = new Vector2(0f, 6f);
            tilt.Step(reading, true, Smoothing);
            // One time constant covers 1 - 1/e of the way.
            Assert.AreEqual(6f * (1f - Mathf.Exp(-1f)), tilt.Tilt.y, 0.05f);
            Assert.Less(tilt.Tilt.y, 6f);
            Hold(tilt, reading, 2f);
            Assert.AreEqual(6f, tilt.Tilt.y, 0.05f, "Converges on the target");
        }

        [Test]
        public void HoldingTheAngle_DriftsBackToStraightOn_AfterSeveralDriftTimes()
        {
            var tilt = Make();
            tilt.Step(Vector2.zero, true, 0.016f);
            var reading = new Vector2(0f, 8f);
            Hold(tilt, reading, 0.5f);
            Assert.Greater(tilt.Tilt.y, 5f, "Shortly after the move the view is tilted");
            Hold(tilt, reading, 6f * Drift);
            AssertVector(Vector2.zero, tilt.Tilt, 0.05f, "Held still for several drift times, the view is straight on");
            AssertVector(reading, tilt.Rest, 0.05f, "and the rest angle has followed the phone");
        }

        [Test]
        public void MovingBack_ShowsTheOppositeTilt_RelativeToTheNewRest()
        {
            var tilt = Make();
            tilt.Step(new Vector2(40f, 0f), true, 0.016f);
            Hold(tilt, new Vector2(40f, 0f), 5f * Drift);
            Hold(tilt, new Vector2(35f, 0f), 0.5f);
            // The top of the phone came 5 degrees towards the player: seen from above (camera x positive).
            Assert.Greater(tilt.Tilt.x, 1f);
        }

        [Test]
        public void NoReading_EasesBackToStraightOn_AndForgetsTheRest()
        {
            var tilt = Make(drift: 1000f);
            tilt.Step(Vector2.zero, true, 0.016f);
            Hold(tilt, new Vector2(7f, 7f), 1f);
            Assert.Greater(tilt.Tilt.magnitude, 5f);
            Hold(tilt, null, 2f);
            AssertVector(Vector2.zero, tilt.Tilt, 0.05f);
            Assert.IsFalse(tilt.HasRest);
            // The next reading starts a new rest.
            tilt.Step(new Vector2(30f, 5f), true, 0.016f);
            Assert.AreEqual(new Vector2(30f, 5f), tilt.Rest);
            AssertVector(Vector2.zero, tilt.Tilt, 0.05f);
        }

        [Test]
        public void WhenDisabled_TheViewGoesStraightOn_WhateverThePhoneDoes()
        {
            var tilt = Make(drift: 1000f);
            Hold(tilt, new Vector2(0f, 0f), 0.1f);
            Hold(tilt, new Vector2(9f, 9f), 1f);
            Assert.Greater(tilt.Tilt.magnitude, 5f);
            Hold(tilt, new Vector2(9f, 9f), 2f, enabled: false);
            AssertVector(Vector2.zero, tilt.Tilt, 0.05f);
        }

        [Test]
        public void TheOverride_TakesPriority_IsClamped_AndReleases()
        {
            var tilt = Make(drift: 1000f);
            tilt.Step(Vector2.zero, true, 0.016f);
            tilt.Override = new Vector2(4f, -6f);
            tilt.Step(new Vector2(0f, 9f), true, 0.016f);
            Assert.AreEqual(new Vector2(4f, -6f), tilt.Tilt, "Exactly the override at once, whatever the phone says");

            tilt.Override = new Vector2(30f, -30f);
            tilt.Step(null, false, 0.016f);
            Assert.AreEqual(new Vector2(Max, -Max), tilt.Tilt, "Clamped to the style's limit, even with the tilt off");

            tilt.Override = null;
            tilt.Step(new Vector2(0f, 9f), true, 0.016f);
            Assert.Less(tilt.Tilt.x, Max, "Released: eases from the override instead of jumping");
            Hold(tilt, new Vector2(0f, 9f), 2f);
            AssertVector(Vector2.zero, tilt.Tilt, 0.1f); // the first reading after the tilt was off is the new rest
            Hold(tilt, new Vector2(0f, 12f), 2f);
            AssertVector(new Vector2(0f, 3f), tilt.Tilt, 0.1f); // back on the phone's own movement
        }

        [Test]
        public void TheResult_DoesNotDependOnTheFrameRate()
        {
            var big = Make(drift: 1000f);
            var small = Make(drift: 1000f);
            big.Step(Vector2.zero, true, 0.016f);
            small.Step(Vector2.zero, true, 0.016f);
            var reading = new Vector2(3f, -5f);
            big.Step(reading, true, 0.5f);
            Hold(small, reading, 0.5f, dt: 1f / 240f);
            AssertVector(big.Tilt, small.Tilt, 0.02f);

            // The drift is frame-rate independent too.
            var a = Make();
            var b = Make();
            a.Step(Vector2.zero, true, 0.016f);
            b.Step(Vector2.zero, true, 0.016f);
            a.Step(reading, true, 0.001f);
            b.Step(reading, true, 0.001f);
            a.Step(reading, true, 4f);
            Hold(b, reading, 4f, dt: 1f / 120f);
            AssertVector(a.Rest, b.Rest, 0.05f);
        }

        [Test]
        public void TheSign_ReadsAsAnObjectInThePhone()
        {
            var tilt = Make(smoothing: 0f, drift: 1000f);
            tilt.Step(new Vector2(45f, 0f), true, 0.016f);
            // The top of the phone leans away from the player (pitch up): the board is seen more from below (camera x negative).
            tilt.Step(new Vector2(50f, 0f), true, 0.016f);
            Assert.Less(tilt.Tilt.x, -4f);
            Assert.AreEqual(0f, tilt.Tilt.y, 1e-3f);

            // The right edge is lowered (it turns away): the board is seen from its left (camera y positive).
            tilt.Reset();
            tilt.Step(new Vector2(45f, 0f), true, 0.016f);
            tilt.Step(new Vector2(45f, 5f), true, 0.016f);
            Assert.Greater(tilt.Tilt.y, 4f);
            Assert.AreEqual(0f, tilt.Tilt.x, 1e-3f);
        }

        [Test]
        public void TheRestAngle_WrapsRoundTheHalfTurn()
        {
            var tilt = Make(smoothing: 0f, drift: 1000f);
            tilt.Step(new Vector2(179f, 0f), true, 0.016f);
            tilt.Step(new Vector2(-179f, 0f), true, 0.016f);
            // A 2 degree move, not a 358 degree one.
            Assert.AreEqual(2f, Mathf.Abs(tilt.Tilt.x), 0.01f);
        }

        // ------------------------------------------------------------------ PhoneAngles

        static void AssertAngles(Vector2? expected, Vector2? actual, float tolerance = 0.01f)
        {
            Assert.AreEqual(expected.HasValue, actual.HasValue);
            if (expected.HasValue) AssertVector(expected.Value, actual.Value, tolerance);
        }

        [Test]
        public void GravityDown_GivesTheAngles_UprightFlatTiltedAndRolled()
        {
            AssertAngles(new Vector2(0f, 0f), PhoneAngles.FromDown(new Vector3(0f, -9.8f, 0f)), 0.01f); // upright
            AssertAngles(new Vector2(90f, 0f), PhoneAngles.FromDown(new Vector3(0f, 0f, -1f)), 0.01f);  // flat, face up
            AssertAngles(new Vector2(45f, 0f), PhoneAngles.FromDown(new Vector3(0f, -1f, -1f)), 0.01f); // top leaning away 45 degrees
            AssertAngles(new Vector2(-30f, 0f), PhoneAngles.FromDown(new Vector3(0f, -Mathf.Cos(30f * Mathf.Deg2Rad), Mathf.Sin(30f * Mathf.Deg2Rad))), 0.01f); // top towards the player
            AssertAngles(new Vector2(0f, 20f), PhoneAngles.FromDown(new Vector3(Mathf.Sin(20f * Mathf.Deg2Rad), -Mathf.Cos(20f * Mathf.Deg2Rad), 0f)), 0.01f); // right edge lowered
            AssertAngles(new Vector2(0f, -20f), PhoneAngles.FromDown(new Vector3(-Mathf.Sin(20f * Mathf.Deg2Rad), -Mathf.Cos(20f * Mathf.Deg2Rad), 0f)), 0.01f);
        }

        [Test]
        public void NearFlat_TheRollStaysWellDefined()
        {
            // Flat with a small slope to the right: the roll is the slope, the pitch is about 90.
            Vector2? angles = PhoneAngles.FromDown(new Vector3(0.1f, 0.0001f, -1f));
            Assert.IsTrue(angles.HasValue);
            Assert.AreEqual(5.7f, angles.Value.y, 0.1f);
            Assert.AreEqual(90f, angles.Value.x, 0.1f);
            // A reading that is exactly flat gives a finite answer.
            angles = PhoneAngles.FromDown(new Vector3(0f, 0f, -1f));
            Assert.IsFalse(float.IsNaN(angles.Value.x) || float.IsNaN(angles.Value.y));
        }

        [Test]
        public void ANoReading_GivesNoAngles()
        {
            Assert.IsNull(PhoneAngles.FromDown(Vector3.zero));
            Assert.IsNull(PhoneAngles.DownFromAttitude(new Quaternion(0f, 0f, 0f, 0f)));
        }

        [Test]
        public void AttitudeToDown_MatchesTheGravityDirection()
        {
            // Lying flat face up: the device frame is the world frame, so down is the device's -z.
            var down = PhoneAngles.DownFromAttitude(Quaternion.identity);
            Assert.AreEqual(0f, (down.Value - new Vector3(0f, 0f, -1f)).magnitude, 1e-4f);
            AssertAngles(new Vector2(90f, 0f), PhoneAngles.FromDown(down.Value));

            // Upright facing the player: turned 90 degrees about the device's x axis.
            down = PhoneAngles.DownFromAttitude(Quaternion.AngleAxis(90f, Vector3.right));
            Assert.AreEqual(0f, (down.Value - new Vector3(0f, -1f, 0f)).magnitude, 1e-4f);
            AssertAngles(new Vector2(0f, 0f), PhoneAngles.FromDown(down.Value));

            // The top leaning away by 30 degrees from upright: 90 - 30 about x.
            down = PhoneAngles.DownFromAttitude(Quaternion.AngleAxis(60f, Vector3.right));
            AssertAngles(new Vector2(30f, 0f), PhoneAngles.FromDown(down.Value));

            // Upright and rolled 15 degrees about the screen's normal (right edge lowered): gravity swings towards +x.
            Quaternion upright = Quaternion.AngleAxis(90f, Vector3.right);
            Quaternion rolled = upright * Quaternion.AngleAxis(-15f, Vector3.forward);
            down = PhoneAngles.DownFromAttitude(rolled);
            AssertAngles(new Vector2(0f, 15f), PhoneAngles.FromDown(down.Value), 0.05f);
        }
    }
}
