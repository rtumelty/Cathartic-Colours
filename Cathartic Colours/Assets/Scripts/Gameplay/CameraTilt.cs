using UnityEngine;

namespace Gameplay
{
    /// <summary>
    /// Turns a stream of phone-angle readings into the camera's tilt (CC-059.3, D4 and D5, ADR-010). Pure: no
    /// MonoBehaviour and no reads of <c>Time</c> or <c>Input</c>; time comes in as a delta.
    ///
    /// The phone's angles are <see cref="PhoneAngles"/>: x is how far the top of the phone leans away from the player
    /// (degrees), y is how far its right edge is lowered. The tilt follows how the phone has moved, not where it is:
    /// <list type="bullet">
    /// <item>the rest angle is the first reading, and then drifts towards the current reading with the time constant
    /// <see cref="DriftSeconds"/>, so a phone held at any angle soon looks straight on and only movement shows;</item>
    /// <item>the target tilt is the reading minus the rest angle, mapped to the camera's axes (below) and clamped to
    /// +-<see cref="MaxDegrees"/> on each axis;</item>
    /// <item>the tilt follows the target with exponential smoothing (<see cref="SmoothingSeconds"/>), so hand shake
    /// doesn't jitter the view. Both are frame-rate independent (<c>1 - exp(-dt / tau)</c>).</item>
    /// </list>
    /// With no reading, or when switched off, the tilt eases back to zero and the rest angle is forgotten. An
    /// <see cref="Override"/> takes priority over everything: while it is set the tilt is exactly the override, clamped.
    ///
    /// Sign convention: the view reads as a physical object in the phone, seen by an eye that stays where it is while
    /// the board turns with the phone. Tilting the top of the phone away from the player shows the board more from
    /// below, so camera tilt x = -(pitch change). Lowering the phone's right edge (it turns away on that side) shows
    /// the board from the left of it, so camera tilt y = +(roll change). The camera tilt is the one
    /// <see cref="CameraFit.TiltRotation"/> takes: x positive = camera above the board looking down, y positive =
    /// camera to the left looking right.
    /// </summary>
    public sealed class CameraTilt
    {
        /// <summary>Largest tilt on each axis, in degrees.</summary>
        public float MaxDegrees;
        /// <summary>Time constant of the smoothing, in seconds (0 = follow at once).</summary>
        public float SmoothingSeconds;
        /// <summary>Time constant of the rest angle's drift to the current reading, in seconds (0 = always straight on).</summary>
        public float DriftSeconds;

        /// <summary>When set, the tilt is exactly this (clamped), whatever the phone does.</summary>
        public Vector2? Override;

        public CameraTilt(float maxDegrees, float smoothingSeconds, float driftSeconds)
        {
            MaxDegrees = maxDegrees;
            SmoothingSeconds = smoothingSeconds;
            DriftSeconds = driftSeconds;
        }

        /// <summary>The camera's tilt now, in degrees.</summary>
        public Vector2 Tilt { get; private set; }

        /// <summary>True once a reading has set the rest angle.</summary>
        public bool HasRest { get; private set; }

        /// <summary>The phone angle the view treats as straight on (valid when <see cref="HasRest"/>).</summary>
        public Vector2 Rest { get; private set; }

        /// <summary>Forgets the rest angle and goes straight on at once.</summary>
        public void Reset()
        {
            HasRest = false;
            Rest = Vector2.zero;
            Tilt = Vector2.zero;
        }

        /// <summary>
        /// One step. <paramref name="phoneAngles"/> is the phone's angles in degrees, or null for "no reading".
        /// <paramref name="enabled"/> false means straight on (the override still applies: it is a test tool).
        /// </summary>
        public Vector2 Step(Vector2? phoneAngles, bool enabled, float deltaSeconds)
        {
            float dt = Mathf.Max(deltaSeconds, 0f);
            Vector2 target = Vector2.zero;

            if (!enabled || !phoneAngles.HasValue)
            {
                HasRest = false;
            }
            else
            {
                Vector2 reading = phoneAngles.Value;
                if (!HasRest)
                {
                    Rest = reading;
                    HasRest = true;
                }
                else
                {
                    float drift = Blend(dt, DriftSeconds);
                    Rest = new Vector2(
                        Mathf.Repeat(Rest.x + Mathf.DeltaAngle(Rest.x, reading.x) * drift + 180f, 360f) - 180f,
                        Mathf.Repeat(Rest.y + Mathf.DeltaAngle(Rest.y, reading.y) * drift + 180f, 360f) - 180f);
                }
                target = Clamp(new Vector2(
                    -Mathf.DeltaAngle(Rest.x, reading.x),
                    Mathf.DeltaAngle(Rest.y, reading.y)));
            }

            if (Override.HasValue)
            {
                // The override is the tilt; releasing it eases from there to wherever the phone says.
                Tilt = Clamp(Override.Value);
                return Tilt;
            }

            float follow = Blend(dt, SmoothingSeconds);
            Tilt = Clamp(Tilt + (target - Tilt) * follow);
            return Tilt;
        }

        Vector2 Clamp(Vector2 tilt)
        {
            float max = Mathf.Max(MaxDegrees, 0f);
            return new Vector2(Mathf.Clamp(tilt.x, -max, max), Mathf.Clamp(tilt.y, -max, max));
        }

        // How much of the way to the target a step of dt seconds goes, for a time constant: frame-rate independent.
        static float Blend(float dt, float timeConstant) =>
            timeConstant <= 0f ? 1f : 1f - Mathf.Exp(-dt / timeConstant);
    }

    /// <summary>
    /// Phone angles from a sensor reading (CC-059.3): pure functions, so EditMode tests check them. Angles are in
    /// degrees, in the screen's own frame (the Input System already compensates sensors for the screen's orientation).
    /// The device frame is x right, y up the screen, z out of the screen toward the player.
    /// </summary>
    public static class PhoneAngles
    {
        /// <summary>
        /// The phone's angles from the direction of gravity in the device frame (any length, pointing down):
        /// x = how far the top leans away from the player (0 upright, 90 flat on its back), y = how far the right
        /// edge is lowered. Roll uses the length of the other two components, so it stays well defined near flat.
        /// Null when the vector is too short to mean anything.
        /// </summary>
        public static Vector2? FromDown(Vector3 down)
        {
            if (down.sqrMagnitude < 1e-6f) return null;
            Vector3 d = down.normalized;
            float pitch = Mathf.Atan2(-d.z, -d.y) * Mathf.Rad2Deg;
            float roll = Mathf.Atan2(d.x, Mathf.Sqrt(d.y * d.y + d.z * d.z)) * Mathf.Rad2Deg;
            return new Vector2(pitch, roll);
        }

        /// <summary>
        /// The direction of gravity in the device frame from an attitude quaternion that turns device vectors into the
        /// world's (the Android and iOS convention: world z points up). Null for a zero quaternion (no reading yet).
        /// </summary>
        public static Vector3? DownFromAttitude(Quaternion attitude)
        {
            float norm = Mathf.Sqrt(attitude.x * attitude.x + attitude.y * attitude.y + attitude.z * attitude.z + attitude.w * attitude.w);
            if (norm < 0.5f) return null;
            var unit = new Quaternion(attitude.x / norm, attitude.y / norm, attitude.z / norm, attitude.w / norm);
            return Quaternion.Inverse(unit) * new Vector3(0f, 0f, -1f);
        }
    }
}
