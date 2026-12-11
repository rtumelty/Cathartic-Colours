// DevLaunchSettings (CC-059.4): camera settings an agent passes to a development build in the launch intent, so
// screenshots of different fields of view and tilts can be repeated on a phone.
//
// DEVELOPMENT BUILDS ONLY. Everything in this file is compiled only when DEVELOPMENT_BUILD or UNITY_EDITOR is defined,
// so a release build contains none of it (tools/check-probe.ps1 looks for the type name). In the editor nothing is
// read from an intent; tests set the values with SetForTests.
//
// How an agent uses it (tools/device.ps1 launch -Fov 35 -TiltArg 10,0):
//   adb shell am start -n <package>/<activity> --ef cc_fov 35 --es cc_tilt 10,0
//   cc_fov   the camera's vertical field of view in degrees (5 to 90); replaces the board style's value.
//   cc_tilt  "x,y" degrees, x about the board's horizontal axis and y about its vertical axis; fixes the camera's
//            tilt like GameRenderer.TiltOverride.
// The values are read once, from the activity's intent, and logged as one line: CC-LAUNCH fov=<v|none> tilt=<x,y|none>.

#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Globalization;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace Gameplay.Dev
{
    [NoAutoStaticsCleanup]
    public static class DevLaunchSettings
    {
        private const float MinFieldOfView = 5f;
        private const float MaxFieldOfView = 90f;

        private static bool read;
        private static float? fieldOfView;
        private static Vector2? tilt;

        /// <summary>The field of view from the launch intent, or null.</summary>
        public static float? FieldOfView
        {
            get { EnsureRead(); return fieldOfView; }
        }

        /// <summary>The fixed tilt (degrees) from the launch intent, or null.</summary>
        public static Vector2? Tilt
        {
            get { EnsureRead(); return tilt; }
        }

        /// <summary>Sets the values without an Android intent and marks them as read. Tests call <see cref="Reset"/> afterwards.</summary>
        public static void SetForTests(float? fov, Vector2? tiltDegrees)
        {
            fieldOfView = fov;
            tilt = tiltDegrees;
            read = true;
        }

        /// <summary>Forgets the values, so the next read looks at the intent again.</summary>
        public static void Reset()
        {
            fieldOfView = null;
            tilt = null;
            read = false;
        }

        /// <summary>Parses "x,y" (invariant culture) into degrees; false when it isn't two numbers.</summary>
        public static bool TryParseTilt(string text, out Vector2 degrees)
        {
            degrees = default;
            if (string.IsNullOrEmpty(text)) return false;
            string[] parts = text.Split(',');
            if (parts.Length != 2) return false;
            if (!float.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float x)) return false;
            if (!float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float y)) return false;
            degrees = new Vector2(x, y);
            return true;
        }

        private static void EnsureRead()
        {
            if (read) return;
            read = true;
#if !UNITY_EDITOR
            if (Application.platform != RuntimePlatform.Android) return;
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var intent = activity.Call<AndroidJavaObject>("getIntent"))
                {
                    if (intent == null) return;
                    if (intent.Call<bool>("hasExtra", "cc_fov"))
                    {
                        float fov = intent.Call<float>("getFloatExtra", "cc_fov", -1f);
                        if (fov >= MinFieldOfView && fov <= MaxFieldOfView) fieldOfView = fov;
                    }
                    if (intent.Call<bool>("hasExtra", "cc_tilt"))
                    {
                        string text = intent.Call<string>("getStringExtra", "cc_tilt");
                        if (TryParseTilt(text, out Vector2 degrees)) tilt = degrees;
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("CC-LAUNCH could not read the launch intent: " + e.Message);
                return;
            }
            if (fieldOfView.HasValue || tilt.HasValue)
            {
                string fovText = fieldOfView.HasValue ? fieldOfView.Value.ToString("0.##", CultureInfo.InvariantCulture) : "none";
                string tiltText = tilt.HasValue
                    ? tilt.Value.x.ToString("0.##", CultureInfo.InvariantCulture) + "," + tilt.Value.y.ToString("0.##", CultureInfo.InvariantCulture)
                    : "none";
                Debug.Log("CC-LAUNCH fov=" + fovText + " tilt=" + tiltText);
            }
#endif
        }
    }
}
#endif
