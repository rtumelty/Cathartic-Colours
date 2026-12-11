using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Scripting.LifecycleManagement;

namespace Gameplay
{
    /// <summary>
    /// Reads how the phone is held (CC-059.3, D4 and D7, ADR-010). <see cref="GameRenderer"/> adds it at run time, so it
    /// exists only in the gameplay scene: it switches the Input System's attitude and gravity sensors on when it is
    /// enabled and off again when it is disabled or destroyed, so the sensors cost no battery in the menu. They are
    /// also off while the app is paused (in the background), so no readings queue up to arrive in one frame on resume.
    ///
    /// Source (plan D4): the attitude sensor when the phone has one, the gravity sensor only when it doesn't. Only one
    /// is turned on, sampled at <see cref="SamplingHz"/>: at the platform's default rate two sensors overflowed the
    /// Input System's per-update event budget on the phone, which can drop touches with them. With neither (the
    /// editor, a phone without sensors) <see cref="Source"/> is "none", there is no reading and the view stays
    /// straight on.
    ///
    /// The Input System compensates both sensors for the screen's orientation (project setting
    /// <c>compensateForScreenOrientation</c>, default on), so the angles are in the screen's own frame in portrait and
    /// landscape alike.
    /// </summary>
    [NoAutoStaticsCleanup]
    public sealed class TiltSensor : MonoBehaviour
    {
        public const string SourceAttitude = "attitude";
        public const string SourceGravity = "gravity";
        public const string SourceNone = "none";
        public const string SourceTest = "test";

        /// <summary>The sensor's sampling rate: one reading per frame at 60 fps is all the smoothing needs.</summary>
        public const float SamplingHz = 60f;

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

        // In the background the sensors are off; they come back, at the sampling rate, when the app resumes.
        void OnApplicationPause(bool paused)
        {
            if (!isActiveAndEnabled) return;
            if (paused) DisableSensors();
            else EnableSensors();
        }

        /// <summary>The sensor this reader has on now, or null (read by tests).</summary>
        public Sensor ActiveSensor => enabledAttitude != null ? enabledAttitude : (Sensor)enabledGravity;

        // A sensor that wasn't there at enable time (a device added later) is picked up on the next read. Gravity is
        // turned on only when there is no attitude sensor.
        void EnableSensors()
        {
            TryEnable(AttitudeSensor.current, ref enabledAttitude, ref attitudeWasOn);
            if (enabledAttitude == null) TryEnable(GravitySensor.current, ref enabledGravity, ref gravityWasOn);
        }

        static void TryEnable<T>(T sensor, ref T enabled, ref bool wasOn) where T : Sensor
        {
            if (sensor == null || ReferenceEquals(enabled, sensor)) return;
            enabled = sensor;
            wasOn = sensor.enabled;
            if (!wasOn) InputSystem.EnableDevice(sensor);
            sensor.samplingFrequency = SamplingHz; // a platform without rate control ignores it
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

            if (enabledAttitude == null) EnableSensors();

            Vector3? down = null;
            string source = SourceNone;
            if (enabledAttitude != null)
            {
                down = PhoneAngles.DownFromAttitude(enabledAttitude.attitude.ReadValue());
                source = SourceAttitude;
            }
            else if (enabledGravity != null)
            {
                Vector3 g = enabledGravity.gravity.ReadValue();
                if (g.sqrMagnitude > 1e-4f)
                {
                    down = g.normalized;
                    source = SourceGravity;
                }
            }

            Source = source;
            Down = down ?? Vector3.zero;
            Angles = down.HasValue ? PhoneAngles.FromDown(down.Value) : null;
            return Angles;
        }
    }
}
