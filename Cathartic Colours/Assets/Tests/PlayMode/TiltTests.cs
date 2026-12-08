// CC-059.3: the phone's tilt turns the camera (D4 to D7, ADR-010). The game steps a CameraTilt every frame and puts the
// camera at the fitted pose for the tilt; the shake adds on top of that rest pose; a test override (also the probe's
// "tilt x y" request) holds the tilt so checks are repeatable. There is no sensor in the editor or in batchmode, so the
// source is "none" and the view is straight on; a test reading (TiltSensor.TestReading) stands in for the phone.
//
// Decisions the tests pin down: the override applies even when tiltEnabled is off (it is a test and device tool, not the
// player's tilt); tiltEnabled off ignores the phone completely.
using System;
using System.Collections;
using System.Reflection;
using Data;
using Gameplay;
using Gameplay.Dev;
using NUnit.Framework;
using Simulation;
using TestSupport;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace PlayModeTests
{
    public class TiltTests : PlaythroughTest
    {
        static GameRenderer Game => PresentationRegistry.ActiveGameRenderer;

        // A header and a footer that fit Screen in batchmode (640x480) with room to spare.
        const float Header = 40f, Footer = 60f;

        [TearDown]
        public void PutTheHooksBack()
        {
            TiltSensor.TestReading = null;
            if (Game != null) Game.TiltOverride = null;
        }

        IEnumerator StartAndFit(int width, int height)
        {
            yield return Driver.StartFromMenu(GameMode.Standard, width, height, spawnNextColour: true);
            float deadline = Time.realtimeSinceStartup + 10f;
            while (!Game.IsCameraFitted && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsTrue(Game.IsCameraFitted, "The camera is fitted.");
            typeof(GameRenderer).GetMethod("UpdateCamera", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(Game, new object[] { Header, Footer });
        }

        static Rect FreeTopLeft(Camera camera)
        {
            var margin = PresentationRegistry.ActiveGameUIManager.GridMarginInPixels;
            return Rect.MinMaxRect(margin.x, Header + margin.y, camera.pixelWidth - margin.z, camera.pixelHeight - Footer - margin.w);
        }

        // Runs a body with some BoardStyle values changed and puts the shared asset back afterwards.
        static IEnumerator WithStyle(Action<BoardStyle> change, Func<IEnumerator> body)
        {
            BoardStyle style = Game.Style;
            string saved = JsonUtility.ToJson(style);
            change(style);
            try
            {
                yield return body();
            }
            finally
            {
                JsonUtility.FromJsonOverwrite(saved, style);
            }
        }

        static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
                yield return null;
        }

        static IEnumerator Seconds(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
                yield return null;
        }

        [UnityTest]
        public IEnumerator InTheEditor_ThereIsNoSensor_SoTheSourceIsNone_AndTheCameraIsStraightOn()
        {
            yield return StartAndFit(5, 5);
            yield return Seconds(0.3f);
            Assert.IsNotNull(Game.TiltSensor, "The renderer adds the sensor reader.");
            Assert.AreEqual(TiltSensor.SourceNone, Game.TiltSensor.Source);
            Assert.IsFalse(Game.TiltSensor.Angles.HasValue);
            Assert.IsFalse(Game.TiltOverride.HasValue);
            Assert.AreEqual(Vector2.zero, Game.CameraTilt);
            Assert.AreEqual(Quaternion.identity, Camera.main.transform.rotation);
            Assert.AreEqual(Game.CurrentFit.Position, Camera.main.transform.position);
        }

        [UnityTest]
        public IEnumerator AnOverrideTilt_TurnsTheCameraRoundTheBoardsCentre_AtTheFittedDistance()
        {
            yield return StartAndFit(5, 5);
            var camera = Camera.main;
            var fit = Game.CurrentFit;
            var tilt = new Vector2(7f, -4f);
            Game.TiltOverride = tilt;
            yield return Frames(2);

            Assert.AreEqual(tilt, Game.CameraTilt);
            Assert.AreEqual(fit.Offset.magnitude, Vector3.Distance(camera.transform.position, fit.Pivot), 1e-4f,
                "Still the fitted distance from the board's centre.");
            Assert.AreEqual(0f, Quaternion.Angle(CameraFit.TiltRotation(tilt), camera.transform.rotation), 1e-3f);
            Assert.AreEqual(0f, Vector3.Distance(fit.PositionAt(tilt), camera.transform.position), 1e-5f);
            // The board's centre stays where it was on the screen: the camera turns round it.
            Vector3 centre = camera.WorldToScreenPoint(fit.Pivot);
            Game.TiltOverride = Vector2.zero;
            yield return Frames(2);
            Vector3 centreStraight = camera.WorldToScreenPoint(fit.Pivot);
            Assert.AreEqual(centreStraight.x, centre.x, 0.5f);
            Assert.AreEqual(centreStraight.y, centre.y, 0.5f);
        }

        [UnityTest]
        public IEnumerator AnOverrideBeyondTheClamp_IsClampedToTheStyle()
        {
            yield return StartAndFit(5, 5);
            float max = Game.Style.tiltMaxDegrees;
            Game.TiltOverride = new Vector2(40f, -40f);
            yield return Frames(2);
            Assert.AreEqual(new Vector2(max, -max), Game.CameraTilt);
        }

        [UnityTest]
        public IEnumerator TheBoardsCorners_StayInsideTheFreeArea_AtTheExtremeTilts_OfTheGamesOwnTiltPath()
        {
            yield return StartAndFit(6, 6);
            var camera = Camera.main;
            Rect free = FreeTopLeft(camera);
            float step = Game.cellSize + Game.cellSpacing;
            float half = Game.cellSize / 2f;
            float front = Game.BoardFrontZ;
            var corners = new[]
            {
                new Vector3(-half, -half, 0f), new Vector3(5 * step + half, -half, 0f),
                new Vector3(-half, 5 * step + half, 0f), new Vector3(5 * step + half, 5 * step + half, 0f),
                new Vector3(-half, -half, front), new Vector3(5 * step + half, -half, front),
                new Vector3(-half, 5 * step + half, front), new Vector3(5 * step + half, 5 * step + half, front),
            };
            float max = Game.Style.tiltMaxDegrees;
            foreach (var tilt in new[] { Vector2.zero, new Vector2(max, max), new Vector2(-max, max), new Vector2(max, -max),
                         new Vector2(-max, -max), new Vector2(max, 0f), new Vector2(-max, 0f), new Vector2(0f, max), new Vector2(0f, -max),
                         new Vector2(25f, -25f) /* past the clamp: still the clamp */ })
            {
                Game.TiltOverride = tilt;
                yield return Frames(2);
                foreach (var corner in corners)
                {
                    Vector3 p = camera.WorldToScreenPoint(corner);
                    var topLeft = new Vector2(p.x, camera.pixelHeight - p.y);
                    const float slack = 1f; // the fit samples the tilt range; the worst case can fall between samples
                    Assert.IsTrue(topLeft.x >= free.xMin - slack && topLeft.x <= free.xMax + slack
                                  && topLeft.y >= free.yMin - slack && topLeft.y <= free.yMax + slack,
                        $"tilt {tilt}: corner {corner} at {topLeft} is inside {free}");
                }
            }
        }

        [UnityTest]
        public IEnumerator APhoneReading_TurnsTheView_WhenTiltIsOn_AndNeverWhenItIsOff()
        {
            yield return StartAndFit(5, 5);
            Vector2 phone = new Vector2(45f, 0f);
            TiltSensor.TestReading = () => phone;
            yield return Seconds(0.3f);
            Assert.AreEqual(TiltSensor.SourceTest, Game.TiltSensor.Source);
            Assert.AreEqual(0f, Game.CameraTilt.magnitude, 0.5f, "The first reading is the rest: straight on.");

            phone = new Vector2(52f, 0f); // the top of the phone leans away 7 degrees
            yield return Seconds(0.6f);
            Assert.Less(Game.CameraTilt.x, -3f, "The board is seen more from below.");
            Assert.GreaterOrEqual(Game.CameraTilt.x, -Game.Style.tiltMaxDegrees - 1e-4f);

            yield return WithStyle(style => style.tiltEnabled = false, () => TiltOffBody());
        }

        IEnumerator TiltOffBody()
        {
            // Tilt off: the view eases back to straight on and stays there, even though the phone keeps moving.
            TiltSensor.TestReading = () => new Vector2(60f + Mathf.Sin(Time.realtimeSinceStartup * 5f) * 20f, 15f);
            yield return Seconds(1.2f);
            Assert.AreEqual(0f, Game.CameraTilt.magnitude, 0.05f);
            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, Camera.main.transform.rotation), 0.1f);
            Assert.AreEqual(0f, Vector3.Distance(Game.CurrentFit.Position, Camera.main.transform.position), 0.01f);

            // The test override is not the player's tilt: it still applies, and releasing it goes straight back.
            Game.TiltOverride = new Vector2(5f, 5f);
            yield return Frames(2);
            Assert.AreEqual(new Vector2(5f, 5f), Game.CameraTilt);
            Game.TiltOverride = null;
            yield return Seconds(0.8f);
            Assert.AreEqual(0f, Game.CameraTilt.magnitude, 0.05f);
        }

        [UnityTest]
        public IEnumerator AShakeDuringATilt_AddsToTheTiltedRestPose_AndEndsExactlyOnIt()
        {
            yield return StartAndFit(5, 5);
            yield return WithStyle(style => style.invalidMoveShakeEnabled = true, () => ShakeBody());
        }

        IEnumerator ShakeBody()
        {
            var camera = Camera.main;
            var fit = Game.CurrentFit;
            var tilt = new Vector2(6f, 3f);
            Game.TiltOverride = tilt;
            yield return Frames(2);
            Assert.AreEqual(fit.PositionAt(tilt), camera.transform.position);

            Game.PlayInvalidMoveFeedback(new int2(1, 0));
            yield return Frames(1);
            Assert.IsTrue(Game.Shake.Active, "The invalid-move shake started.");
            float biggest = 0f;
            bool changed = false;
            float deadline = Time.realtimeSinceStartup + 5f;
            while (!Game.VisualsIdle)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "The shake ends.");
                Assert.AreEqual(0f, Vector3.Distance(fit.PositionAt(Game.CameraTilt), Game.CameraRestPosition), 1e-5f,
                    "The rest pose is the tilted pose while shaking.");
                Assert.AreEqual(0f, Quaternion.Angle(fit.RotationAt(tilt), camera.transform.rotation), 1e-3f);
                biggest = Mathf.Max(biggest, Vector3.Distance(camera.transform.position, Game.CameraRestPosition));
                if (!changed && biggest > 0f)
                {
                    // Change the tilt mid-shake: the rest follows it and the shake stays on top.
                    tilt = new Vector2(-5f, 2f);
                    Game.TiltOverride = tilt;
                    changed = true;
                }
                yield return null;
            }
            Assert.Greater(biggest, 0f, "The camera moved with the shake.");
            Assert.IsTrue(changed);
            Assert.AreEqual(fit.PositionAt(tilt), camera.transform.position, "Exactly on the tilted rest pose.");
            Assert.AreEqual(camera.transform.position, Game.CameraRestPosition);
        }

        [UnityTest]
        public IEnumerator TheProbe_ReportsTheTilt_AndTakesTiltRequests()
        {
            yield return StartAndFit(5, 5);
            Assert.IsFalse(DevStateProbe.TryApplyTiltRequest("12", Game), "A plain request id is not a tilt request.");
            Assert.IsFalse(Game.TiltOverride.HasValue);

            Assert.IsTrue(DevStateProbe.TryApplyTiltRequest("tilt 4.5 -3", Game));
            Assert.AreEqual(new Vector2(4.5f, -3f), Game.TiltOverride);
            yield return Frames(2);
            var state = DevStateProbe.CaptureTilt(Game);
            Assert.IsTrue(state.present);
            Assert.IsTrue(state.overrideActive);
            Assert.AreEqual(4.5f, state.x, 1e-4f);
            Assert.AreEqual(-3f, state.y, 1e-4f);
            Assert.IsTrue(state.enabled);
            Assert.AreEqual(TiltSensor.SourceNone, state.source);
            Assert.IsFalse(state.hasReading);
            StringAssert.Contains("\"tilt\"", DevStateProbe.CaptureJson("7"));

            Assert.IsTrue(DevStateProbe.TryApplyTiltRequest("tilt garbage", Game), "Still a tilt request: it changes nothing.");
            Assert.AreEqual(new Vector2(4.5f, -3f), Game.TiltOverride);

            Assert.IsTrue(DevStateProbe.TryApplyTiltRequest("tilt off", Game));
            Assert.IsFalse(Game.TiltOverride.HasValue);
            Assert.IsFalse(DevStateProbe.CaptureTilt(Game).overrideActive);

            Assert.AreEqual("41", DevStateProbe.Capture("41").requestId, "The request id is still echoed.");
        }

        // The sensor flood fix: with both sensors present only the attitude one is used, and the reader lets go of it
        // while the app is paused and takes it back when it resumes. Virtual sensors stand in for the phone's and are
        // removed afterwards. They stay enabled: enabling a virtual sensor that a test disabled crashes the editor in
        // batchmode (inside InputManager.ResetDevice), so the reader, which leaves a sensor that was already on alone,
        // never toggles them here; whether it switches a phone's sensor on and off is checked on the phone.
        [UnityTest]
        public IEnumerator OnlyTheAttitudeSensorIsOn_AndItIsOffWhileTheAppIsPaused()
        {
            var attitude = InputSystem.AddDevice<AttitudeSensor>();
            var gravity = InputSystem.AddDevice<GravitySensor>();
            try
            {
                attitude.MakeCurrent();
                gravity.MakeCurrent();
                yield return StartAndFit(5, 5);
                yield return Frames(2);
                Assert.AreEqual(TiltSensor.SourceAttitude, Game.TiltSensor.Source);
                Assert.AreSame(attitude, Game.TiltSensor.ActiveSensor, "Only the attitude sensor is used.");

                Game.TiltSensor.SendMessage("OnApplicationPause", true);
                Assert.IsNull(Game.TiltSensor.ActiveSensor, "Paused: the reader lets go of the sensor.");
                Assert.AreEqual(TiltSensor.SourceNone, Game.TiltSensor.Source);

                Game.TiltSensor.SendMessage("OnApplicationPause", false);
                Assert.AreSame(attitude, Game.TiltSensor.ActiveSensor, "Resumed: the attitude sensor is back.");
            }
            finally
            {
                InputSystem.RemoveDevice(attitude);
                InputSystem.RemoveDevice(gravity);
            }
        }

        // Without an attitude sensor the gravity sensor is the fallback.
        [UnityTest]
        public IEnumerator WithoutAnAttitudeSensor_TheGravitySensorIsTurnedOn()
        {
            var gravity = InputSystem.AddDevice<GravitySensor>();
            try
            {
                gravity.MakeCurrent();
                yield return StartAndFit(5, 5);
                yield return Frames(2);
                Assert.IsNull(AttitudeSensor.current);
                Assert.AreSame(gravity, Game.TiltSensor.ActiveSensor, "The gravity sensor is used.");
            }
            finally
            {
                InputSystem.RemoveDevice(gravity);
            }
        }
    }
}
