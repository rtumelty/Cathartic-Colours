using System.Collections.Generic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace Gameplay
{
    /// <summary>
    /// Short vibration pulses (CC-018.6). Android only: everywhere else, and in the editor, a pulse does nothing but
    /// get counted. On Android 8 (API 26) and later with a vibrator that has amplitude control it plays
    /// <c>VibrationEffect.createOneShot(ms, amplitude)</c> through <see cref="AndroidJavaObject"/>; otherwise it vibrates for
    /// the length alone, and if anything throws it falls back to <see cref="Handheld.Vibrate"/>. The call to
    /// <c>Handheld.Vibrate</c> is also what makes Unity add the VIBRATE permission to the Android manifest.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class Haptics
    {
        /// <summary>Pulses requested so far, on any platform (read by tests).</summary>
        public static int PulseCount { get; private set; }

        /// <summary>The length of the last pulse requested, in milliseconds.</summary>
        public static int LastMilliseconds { get; private set; }

        /// <summary>The amplitude (1..255) of the last pulse requested.</summary>
        public static int LastAmplitude { get; private set; }

        public static void Pulse(int milliseconds, int amplitude)
        {
            if (milliseconds <= 0) return;
            PulseCount++;
            LastMilliseconds = milliseconds;
            LastAmplitude = amplitude;
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidPulse(milliseconds, amplitude);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static bool androidReady;
        static bool androidFailed;
        static AndroidJavaObject vibrator;
        static AndroidJavaClass effectClass;
        static int sdkInt;
        static bool amplitudeControl;
        static readonly Dictionary<int, AndroidJavaObject> effects = new Dictionary<int, AndroidJavaObject>();

        static void AndroidPulse(int milliseconds, int amplitude)
        {
            if (androidFailed)
            {
                Handheld.Vibrate();
                return;
            }
            try
            {
                if (!androidReady)
                {
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                        vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                        sdkInt = version.GetStatic<int>("SDK_INT");
                    if (vibrator == null || !vibrator.Call<bool>("hasVibrator"))
                        throw new System.InvalidOperationException("No vibrator");
                    if (sdkInt >= 26)
                    {
                        effectClass = new AndroidJavaClass("android.os.VibrationEffect");
                        amplitudeControl = sdkInt >= 26 && vibrator.Call<bool>("hasAmplitudeControl");
                    }
                    androidReady = true;
                }

                if (sdkInt >= 26)
                {
                    int amp = amplitudeControl ? Mathf.Clamp(amplitude, 1, 255) : -1; // -1 = the default amplitude
                    int key = (milliseconds << 9) | (amp + 1);
                    if (!effects.TryGetValue(key, out AndroidJavaObject effect))
                    {
                        effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", (long)milliseconds, amp);
                        effects[key] = effect;
                    }
                    vibrator.Call("vibrate", effect);
                }
                else
                {
                    vibrator.Call("vibrate", (long)milliseconds);
                }
            }
            catch (System.Exception exception)
            {
                androidFailed = true;
                Debug.LogWarning("Haptics: falling back to Handheld.Vibrate (" + exception.Message + ")");
                Handheld.Vibrate();
            }
        }
#endif
    }
}
