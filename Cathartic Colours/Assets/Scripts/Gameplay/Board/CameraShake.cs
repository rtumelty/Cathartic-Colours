using UnityEngine;

namespace Gameplay.Board
{
    /// <summary>
    /// A short camera shake (CC-018.6) as pure timed state: an offset that starts at a time, wobbles with a
    /// decaying amplitude and ends at exactly zero. <see cref="GameRenderer"/> applies the offset to the camera on top
    /// of the camera's rest position and puts the camera back on that position when the shake ends. Starting a shake
    /// while another runs extends it and keeps the larger amplitude.
    /// </summary>
    public sealed class CameraShake
    {
        float start;
        float end;
        float amplitude;
        float frequencyHz;
        Vector2 axis; // zero = the 2D wobble

        /// <summary>True from <see cref="Start"/> until <see cref="Tick"/> sees the end (or <see cref="Cancel"/>).</summary>
        public bool Active { get; private set; }

        /// <summary>Shakes started so far (read by tests).</summary>
        public int StartedCount { get; private set; }

        /// <summary>The largest amplitude any shake has had, in world units (read by tests).</summary>
        public float LargestAmplitude { get; private set; }

        public void Start(float startTime, float seconds, float amplitudeWorld, float frequency)
            => Start(startTime, seconds, amplitudeWorld, frequency, Vector2.zero);

        /// <summary>
        /// Starts a shake. A non-zero <paramref name="shakeAxis"/> restricts the offset to that axis (the invalid-swipe
        /// shake, CC-064); zero gives the 2D wobble. A shake already running keeps its own axis.
        /// </summary>
        public void Start(float startTime, float seconds, float amplitudeWorld, float frequency, Vector2 shakeAxis)
        {
            if (Active)
            {
                end = Mathf.Max(end, startTime + seconds);
                amplitude = Mathf.Max(amplitude, amplitudeWorld);
            }
            else
            {
                start = startTime;
                end = startTime + seconds;
                amplitude = amplitudeWorld;
                frequencyHz = frequency;
                axis = shakeAxis.sqrMagnitude > 1e-8f ? shakeAxis.normalized : Vector2.zero;
                Active = true;
            }
            LargestAmplitude = Mathf.Max(LargestAmplitude, amplitudeWorld);
            StartedCount++;
        }

        /// <summary>The camera offset at this time: zero before the start and at or after the end.</summary>
        public Vector2 Offset(float now)
        {
            if (!Active || now <= start || now >= end || end <= start)
                return Vector2.zero;
            float t = (now - start) / (end - start);
            float decay = (1f - t) * (1f - t);
            float angle = (now - start) * frequencyHz * 2f * Mathf.PI;
            if (axis != Vector2.zero)
                return axis * (amplitude * decay * Mathf.Sin(angle));
            return amplitude * decay * new Vector2(Mathf.Sin(angle), Mathf.Sin(angle * 1.31f + 1.7f));
        }

        /// <summary>Ends the shake if its time is up. Returns whether it is still active.</summary>
        public bool Tick(float now)
        {
            if (Active && now >= end)
                Active = false;
            return Active;
        }

        /// <summary>Ends the shake at once.</summary>
        public void Cancel() => Active = false;
    }
}
