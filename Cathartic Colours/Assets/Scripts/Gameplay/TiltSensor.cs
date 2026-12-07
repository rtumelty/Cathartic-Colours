using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gameplay
{
    /// <summary>
    /// Reads how the phone is held (CC-059.3, D4 and D7, ADR-010). <see cref="GameRenderer"/> adds it at run time, so it
    /// exists only in the gameplay scene: it switches the Input System's attitude and gravity sensors on when it is
    /// enabled and off again when it is disabled or destroyed, so the sensors cost no battery in the menu.
    ///
    /// Source: the attitude sensor when the phone has one, the gravity sensor otherwise. Both are turned on, and when
    /// both give a reading the attitude one is used only if it agrees with gravity about which way is down (within
    /// about 60 degrees), so a sensor whose convention differs from what <see cref="PhoneAngles.DownFromAttitude"/>
    /// assumes can't turn the view the wrong way. With neither (the editor, a phone without sensors) <see cref="Source"/>
    /// is "none", there is no reading and the view stays straight on.
    ///
    /// The Input System compensates both sensors for the screen's orientation (project setting
    /// <c>compensateForScreenOrientation</c>, default on), so the angles are in the screen's own frame in portrait and
    /// landscape alike.
    /// </summary>
    public sealed class TiltSensor : MonoBehaviour
    {
        public const string SourceAttitude = "attitude";
        public const string SourceGravity = "gravity";
        public const string SourceNone = "none";
        public const string SourceTest = "test";

        /// <summary>
        /// A test hook: when set it supplies the phone's angles instead of the sensors (so a PlayMode test can give the
        /// game a reading). Tests put it back to null in TearDown; the game never sets it.
        /// </summary>
        public static Func<Vector2?> TestReading;

        AttitudeSensor enabledAttitude;
        GravitySensor enabledGravity;
        bool attitudeWasOn, gravityWasOn;

        /// <summary>"attitude", "gravity", "none" (or "test" while <see cref="TestReading"/> is set).</summary>
        public string Source { get; private set; } = SourceNone;

        /// <summary>The phone's angles now, or null with no reading.</summary>
        public Vector2? Angles { get; private set; }

        /// <summary>The direction of gravity in the device frame the angles came from (zero with no reading).</summary>
        public Vector3 Down { get; private set; }

        void OnEnable() => EnableSensors();

        void OnDisable() => DisableSensors();

        void OnDestroy() => DisableSensors();

        // A sensor that wasn't there at enable time (a device added later) is picked up on the next read.
        void EnableSensors()
        {
            TryEnable(AttitudeSensor.current, ref enabledAttitude, ref attitudeWasOn);
            TryEnable(GravitySensor.current, ref enabledGravity, ref gravityWasOn);
        }

        static void TryEnable<T>(T sensor, ref T enabled, ref bool wasOn) where T : Sensor
        {
            if (sensor == null || ReferenceEquals(enabled, sensor)) return;
            enabled = sensor;
            wasOn = sensor.enabled;
            if (!wasOn) InputSystem.EnableDevice(sensor);
        }

        void DisableSensors()
        {
            if (enabledAttitude != null && !attitudeWasOn) InputSystem.DisableDevice(enabledAttitude);
            if (enabledGravity != null && !gravityWasOn) InputSystem.DisableDevice(enabledGravity);
            enabledAttitude = null;
            enabledGravity = null;
            Source = SourceNone;
            Angles = null;
            Down = Vector3.zero;
        }

        /// <summary>Reads the sensors now and updates <see cref="Source"/>, <see cref="Angles"/> and <see cref="Down"/>.</summary>
        public Vector2? Sample()
        {
            if (TestReading != null)
            {
                Source = SourceTest;
                Down = Vector3.zero;
                Angles = TestReading();
                return Angles;
            }

            if (enabledAttitude == null || enabledGravity == null) EnableSensors();

            Vector3? gravityDown = null;
            if (enabledGravity != null)
            {
                Vector3 g = enabledGravity.gravity.ReadValue();
                if (g.sqrMagnitude > 1e-4f) gravityDown = g.normalized;
            }
            Vector3? attitudeDown = null;
            if (enabledAttitude != null)
                attitudeDown = PhoneAngles.DownFromAttitude(enabledAttitude.attitude.ReadValue());

            Vector3? down = null;
            string source = SourceNone;
            if (attitudeDown.HasValue && (!gravityDown.HasValue || Vector3.Dot(attitudeDown.Value, gravityDown.Value) > 0.5f))
            {
                down = attitudeDown;
                source = SourceAttitude;
            }
            else if (gravityDown.HasValue)
            {
                down = gravityDown;
                source = SourceGravity;
            }

            Source = source;
            Down = down ?? Vector3.zero;
            Angles = down.HasValue ? PhoneAngles.FromDown(down.Value) : null;
            return Angles;
        }
    }
}
