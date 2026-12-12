using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using CatharticColours.Build;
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
    /// <item>Builds with the Android Development build profile (CC-079), so the test app has the development build's
    /// settings (an APK, not an App Bundle) whatever the editor's own settings are. The Test Framework builds with a
    /// profile when the modifier names one in <see cref="ModifyOptions(BuildPlayerWithProfileOptions)"/>; otherwise it
    /// would use the editor's current settings, which a release build can leave set to App Bundle.</item>
    /// <item>Keeps the game's scenes in the test app (CC-075.3). When the profile uses the project's shared scene list,
    /// the Test Framework builds with its test scene plus the <i>profile's</i> own list, which is empty, so the menu and
    /// gameplay scenes were left out. The build gets an in-memory copy of the profile that lists the shared scenes
    /// itself (<see cref="WithSharedScenes"/>); the profile asset is not changed.</item>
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
            // The Test Framework calls both overloads and builds with this one when it names a build profile. It names
            // none, so the Development profile is given here (CC-079).
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                return playerOptions;
            if (playerOptions.buildProfile == null)
            {
                playerOptions.buildProfile = DevelopmentProfile();
                if (playerOptions.buildProfile == null)
                    Debug.LogError($"[CC-079] Build profile not found at {DevelopmentProfilePath}; the test app is built with the editor's current settings.");
            }
            if (playerOptions.buildProfile != null)
                playerOptions.buildProfile = WithSharedScenes(playerOptions.buildProfile, EditorBuildSettings.scenes);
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
            if (s_BuildOnlyApk == null || !Application.isBatchMode)
                return;
            int code = File.Exists(s_BuildOnlyApk) ? 0 : 1;
            Debug.Log($"[CC-047] Build-only test player: {(code == 0 ? "built" : "not built")} {s_BuildOnlyApk}; exiting with {code}.");
            s_BuildOnlyApk = null;
            // Exit once the Test Framework's own cleanup has put the project's app id back (its platform clean-up task
            // runs after this). Give up waiting after 60 seconds. The build itself saves ProjectSettings.asset while the
            // test values are set, so tools/device-tests.ps1 puts back every settings file it watched, byte for byte
            // (CC-065).
            double deadline = EditorApplication.timeSinceStartup + 60;
            EditorApplication.update += () =>
            {
                bool restored = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) != TestAppId;
                if (restored || EditorApplication.timeSinceStartup > deadline)
                {
                    if (!restored)
                        Debug.LogWarning("[CC-047] The project's Android app id was not restored within 60 s; exiting anyway.");
                    EditorApplication.Exit(code);
                }
            };
        }

        /// <summary>The build profile the test app is built with: Android Development (CC-079).</summary>
        public static string DevelopmentProfilePath => AndroidBuildArgs.ProfileAssetPath(AndroidBuildArgs.DefaultProfile);

        public static BuildProfile DevelopmentProfile() => AssetDatabase.LoadAssetAtPath<BuildProfile>(DevelopmentProfilePath);

        /// <summary>
        /// The profile to build the test app with, listing the game's scenes itself (CC-075.3). A profile that uses the
        /// project's shared scene list comes back as an in-memory copy that overrides the list with
        /// <paramref name="sharedScenes"/>, because the Test Framework adds its test scene to the profile's own list and
        /// would otherwise build with no game scenes. A profile with its own list comes back unchanged.
        /// </summary>
        public static BuildProfile WithSharedScenes(BuildProfile profile, EditorBuildSettingsScene[] sharedScenes)
        {
            if (profile == null || profile.overrideGlobalScenes)
                return profile;
            var copy = UnityEngine.Object.Instantiate(profile);
            copy.name = profile.name;
            copy.hideFlags = HideFlags.DontSave;
            copy.overrideGlobalScenes = true;
            copy.scenes = sharedScenes;
            return copy;
        }

        static void ApplyIdentity()
        {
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
