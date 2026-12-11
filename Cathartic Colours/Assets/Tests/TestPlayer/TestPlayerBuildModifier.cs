using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.TestTools;
using CatharticColours.TestPlayer;
using Unity.Scripting.LifecycleManagement;

[assembly: TestPlayerBuildModifier(typeof(TestPlayerBuildModifier))]
[assembly: PostBuildCleanup(typeof(TestPlayerBuildModifier))]

namespace CatharticColours.TestPlayer
{
    /// <summary>
    /// Adjusts the Test Framework's player build for Android test runs (CC-047, ADR-007). Editor only, test builds only.
    /// <list type="bullet">
    /// <item>Gives the test app its own id and name, so it installs beside the game and never replaces it or reads its
    /// save. The Test Framework sets the id to com.UnityTestRunner.UnityTestRunner during a player run and restores the
    /// project's id and product name afterwards (AndroidPlatformSetup.CleanUp, PlayerLauncherContextSettings), so the
    /// values set here never reach ProjectSettings.asset.</item>
    /// <item>When the <see cref="ApkPathVariable"/> environment variable names an APK path (tools/device-tests.ps1 sets
    /// it), builds only: no install, no launch and no editor connection, which needs the editor to find the phone on
    /// the network and hangs batch mode when it can't. The editor then exits (0 if the APK exists, 1 if not), the
    /// pattern in the Test Framework's TestPlayerBuildModifier documentation. The script installs and runs the APK
    /// over adb and pulls the results the player writes (TestSupport.DeviceTestResults).</item>
    /// <item>Always builds an APK (CC-079): the Test Framework builds with the editor's current settings, and a release
    /// profile build leaves "Build App Bundle" on. The setting is turned off for the test build and put back in
    /// <see cref="Cleanup"/>.</item>
    /// </list>
    /// </summary>
    [NoAutoStaticsCleanup]
    public class TestPlayerBuildModifier : ITestPlayerBuildModifier, IPostBuildCleanup
    {
        public const string TestAppId = "com.eggspree.colors.tests";
        public const string TestProductName = "Cathartic Colours Tests";
        public const string ApkPathVariable = "CC_TEST_PLAYER_APK";

        // Static: the Test Framework constructs a new instance for the cleanup.
        static string s_BuildOnlyApk;
        static bool? s_PreviousAppBundle;

        public BuildPlayerOptions ModifyOptions(BuildPlayerOptions playerOptions)
        {
            if (playerOptions.target != BuildTarget.Android)
                return playerOptions;
            ApplyIdentity();
            string apk = BuildOnlyApkPath();
            if (apk != null)
            {
                // No install or launch, and no editor connection: the app would spend 10 s trying to reach an editor.
                playerOptions.options &= ~(BuildOptions.AutoRunPlayer | BuildOptions.ConnectToHost | BuildOptions.WaitForPlayerConnection);
                playerOptions.locationPathName = apk;
                s_BuildOnlyApk = apk;
            }
            return playerOptions;
        }

        public BuildPlayerWithProfileOptions ModifyOptions(BuildPlayerWithProfileOptions playerOptions)
        {
            // Used instead of the overload above only when a build profile is given; the Test Framework gives none.
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                return playerOptions;
            ApplyIdentity();
            string apk = BuildOnlyApkPath();
            if (apk != null)
            {
                // No install or launch, and no editor connection: the app would spend 10 s trying to reach an editor.
                playerOptions.options &= ~(BuildOptions.AutoRunPlayer | BuildOptions.ConnectToHost | BuildOptions.WaitForPlayerConnection);
                playerOptions.locationPathName = apk;
                s_BuildOnlyApk = apk;
            }
            return playerOptions;
        }

        public void Cleanup()
        {
            RestoreAppBundle();
            if (s_BuildOnlyApk == null || !Application.isBatchMode)
                return;
            int code = File.Exists(s_BuildOnlyApk) ? 0 : 1;
            Debug.Log($"[CC-047] Build-only test player: {(code == 0 ? "built" : "not built")} {s_BuildOnlyApk}; exiting with {code}.");
            s_BuildOnlyApk = null;
            // Exit once the Test Framework's own cleanup has put the project's settings back (its clean-up tasks run
            // after this), so the test values are never saved: the app id (platform clean-up) and, since CC-065, the
            // managed code variant, which it sets to Checked for test players and restores last. Give up waiting after
            // 60 seconds. tools/device-tests.ps1 also puts back every settings file it watched, byte for byte.
            double deadline = EditorApplication.timeSinceStartup + 60;
            EditorApplication.update += () =>
            {
                bool restored = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) != TestAppId
                    && PlayerSettings.GetManagedCodeVariant(NamedBuildTarget.Android) != ManagedCodeVariant.Checked;
                if (restored || EditorApplication.timeSinceStartup > deadline)
                {
                    if (!restored)
                        Debug.LogWarning("[CC-047] The project's Android app id or managed code variant was not restored within 60 s; exiting anyway.");
                    EditorApplication.Exit(code);
                }
            };
        }

        /// <summary>Turns "Build App Bundle" off for the test build, remembering the editor's value (CC-079).</summary>
        public static void ForceApk() => ForceApk(() => EditorUserBuildSettings.buildAppBundle, value => EditorUserBuildSettings.buildAppBundle = value);

        /// <summary>Puts back the "Build App Bundle" value <see cref="ForceApk()"/> changed. Does nothing if it changed nothing.</summary>
        public static void RestoreAppBundle() => RestoreAppBundle(value => EditorUserBuildSettings.buildAppBundle = value);

        // The setting is written to the active build profile asset, so it is only written when it is on: an ordinary
        // test build (bundle already off) leaves the profile untouched. Testable with a fake setting.
        public static void ForceApk(Func<bool> get, Action<bool> set)
        {
            if (s_PreviousAppBundle != null || !get())
                return;
            s_PreviousAppBundle = true;
            set(false);
        }

        public static void RestoreAppBundle(Action<bool> set)
        {
            if (s_PreviousAppBundle == null)
                return;
            bool previous = s_PreviousAppBundle.Value;
            s_PreviousAppBundle = null;
            set(previous);
        }

        static void ApplyIdentity()
        {
            ForceApk();
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, TestAppId);
            PlayerSettings.productName = TestProductName;
        }

        static string BuildOnlyApkPath()
        {
            string path = Environment.GetEnvironmentVariable(ApkPathVariable);
            if (string.IsNullOrWhiteSpace(path))
                return null;
            string full = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            return full;
        }
    }
}
