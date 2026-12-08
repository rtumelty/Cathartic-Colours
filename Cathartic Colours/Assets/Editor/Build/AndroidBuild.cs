using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("CatharticColours.Build.Editor.Tests")]

namespace CatharticColours.Build
{
    /// <summary>
    /// Command-line entry point for Android builds. Run it through tools/build-android.ps1, or with
    /// <c>-executeMethod CatharticColours.Build.AndroidBuild.CommandLine -versionCode &lt;n&gt; [-buildProfile &lt;name&gt;]</c>.
    /// Instead of <c>-versionCode &lt;n&gt;</c> it accepts <c>-versionBase &lt;n&gt; -versionAhead &lt;n&gt;</c>, which are
    /// combined as base * 100 + ahead (see <see cref="AndroidBuildArgs.TryComposeVersionCode"/>).
    /// The profile defaults to Development; "Release" selects the release profile, and any other name is the asset
    /// name of a build profile in Assets/Settings/Build Profiles. Whether the output is an APK or an AAB, and whether
    /// it is named "dev" or "release", comes from the profile's own settings.
    /// <see cref="Release"/> is the entry point for release builds: it always uses the Release profile.
    /// Every non-development build is signed with the upload key, read from the environment variables
    /// CC_ANDROID_KEYSTORE_PATH, CC_ANDROID_KEYSTORE_PASS, CC_ANDROID_KEY_ALIAS and CC_ANDROID_KEY_ALIAS_PASS
    /// (see <see cref="AndroidBuildArgs.TryReadReleaseSigning"/>). The values are applied to the player settings for
    /// the build only, never logged, and the previous settings are restored afterwards. Development builds ignore
    /// the variables. Non-development builds are also refused if the development-only state probe would be compiled in.
    /// Exit codes: 0 success, 1 build failed, 2 bad arguments, missing signing variables or a release build that
    /// would contain the state probe, 3 build profile missing.
    /// </summary>
    public static class AndroidBuild
    {
        /// <summary>Back-compat entry point. Does the same as <see cref="CommandLine"/>.</summary>
        public static void Development()
        {
            CommandLine();
        }

        public static void CommandLine()
        {
            Run(null);
        }

        /// <summary>
        /// Entry point for release builds: the profile is always "Release". Passing <c>-buildProfile Release</c>
        /// as well is fine; any other profile is an error.
        /// </summary>
        public static void Release()
        {
            Run(ReleaseProfileName);
        }

        const string ReleaseProfileName = "Release";

        static void Run(string forcedProfile)
        {
            try
            {
                string[] args = Environment.GetCommandLineArgs();
                if (!AndroidBuildArgs.TryParseVersionCode(args, out int versionCode, out string error)
                    || !AndroidBuildArgs.TryParseProfile(args, out string profileName, out error))
                {
                    Debug.LogError(error);
                    EditorApplication.Exit(2);
                    return;
                }

                if (forcedProfile != null)
                {
                    bool profileFlagGiven = Array.IndexOf(args, AndroidBuildArgs.BuildProfileFlag) >= 0;
                    if (profileFlagGiven && !string.Equals(profileName, forcedProfile, StringComparison.OrdinalIgnoreCase))
                    {
                        Debug.LogError($"AndroidBuild.Release always builds the {forcedProfile} profile, but {AndroidBuildArgs.BuildProfileFlag} asked for a different one. Use AndroidBuild.CommandLine for other profiles.");
                        EditorApplication.Exit(2);
                        return;
                    }

                    profileName = forcedProfile;
                }

                string profilePath = AndroidBuildArgs.ProfileAssetPath(profileName);
                var profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(profilePath);
                if (profile == null)
                {
                    Debug.LogError($"Build profile '{profileName}' not found at '{profilePath}'.");
                    EditorApplication.Exit(3);
                    return;
                }

                EditorApplication.Exit(Build(profile, profileName, versionCode));
            }
            catch (ArgumentException e)
            {
                Debug.LogError(e.Message);
                EditorApplication.Exit(2);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        static int Build(BuildProfile profile, string profileName, int versionCode)
        {
            ReadProfileSettings(profile, profileName, out bool development, out bool appBundle);

            // Any non-development build is a release build and must not contain the development-only state probe.
            if (!development && !AndroidBuildArgs.TryCheckReleaseHasNoProbe(development, profile.scriptingDefines, out string probeError))
            {
                Debug.LogError(probeError);
                return 2;
            }

            AndroidBuildArgs.ReleaseSigning signing = default;
            bool sign = AndroidBuildArgs.RequiresReleaseSigning(development);
            if (sign && !AndroidBuildArgs.TryReadReleaseSigning(Environment.GetEnvironmentVariable, File.Exists, out signing, out string signingError))
            {
                Debug.LogError(signingError);
                return 2;
            }

            // Setting the version code and the signing details rewrites ProjectSettings.asset, so the old values
            // are put back afterwards to leave the working tree clean (and the secrets out of it).
            int previousVersionCode = PlayerSettings.Android.bundleVersionCode;
            bool previousUseCustomKeystore = PlayerSettings.Android.useCustomKeystore;
            string previousKeystoreName = PlayerSettings.Android.keystoreName;
            string previousKeystorePass = PlayerSettings.Android.keystorePass;
            string previousKeyaliasName = PlayerSettings.Android.keyaliasName;
            string previousKeyaliasPass = PlayerSettings.Android.keyaliasPass;
            try
            {
                PlayerSettings.Android.bundleVersionCode = versionCode;

                if (sign)
                {
                    PlayerSettings.Android.useCustomKeystore = true;
                    PlayerSettings.Android.keystoreName = signing.KeystorePath;
                    PlayerSettings.Android.keystorePass = signing.KeystorePassword;
                    PlayerSettings.Android.keyaliasName = signing.KeyAlias;
                    PlayerSettings.Android.keyaliasPass = signing.KeyAliasPassword;
                    Debug.Log("Signing the release build with the upload key from the CC_ANDROID_* environment variables.");
                }

                string projectDir = Directory.GetParent(Application.dataPath).FullName;
                string outputDir = Path.Combine(projectDir, "Builds", "Android");
                Directory.CreateDirectory(outputDir);
                string outputPath = Path.Combine(outputDir, AndroidBuildArgs.OutputFileName(PlayerSettings.bundleVersion, versionCode, development, appBundle));

                var options = new BuildPlayerWithProfileOptions
                {
                    buildProfile = profile,
                    locationPathName = outputPath,
                    options = BuildOptions.None,
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;
                Debug.Log($"Android build {summary.result}: {summary.totalErrors} errors, {summary.totalWarnings} warnings, {summary.totalSize} bytes, {summary.totalTime}.");

                if (summary.result != BuildResult.Succeeded)
                {
                    foreach (var step in report.steps)
                    {
                        foreach (var message in step.messages)
                        {
                            if (message.type == LogType.Error || message.type == LogType.Exception)
                                Debug.LogError(message.content);
                        }
                    }
                    return 1;
                }

                Debug.Log($"{(appBundle ? "AAB" : "APK")}: {outputPath}");
                return 0;
            }
            finally
            {
                PlayerSettings.Android.bundleVersionCode = previousVersionCode;
                if (sign)
                {
                    PlayerSettings.Android.useCustomKeystore = previousUseCustomKeystore;
                    PlayerSettings.Android.keystoreName = previousKeystoreName;
                    PlayerSettings.Android.keystorePass = previousKeystorePass;
                    PlayerSettings.Android.keyaliasName = previousKeyaliasName;
                    PlayerSettings.Android.keyaliasPass = previousKeyaliasPass;
                }
                AssetDatabase.SaveAssets();
            }
        }

        /// <summary>
        /// Reads the development and app bundle flags from the profile asset without changing it. In the asset
        /// they are the nested integers m_Development and m_BuildAppBundle. If one is missing, development falls
        /// back to whether this is the default profile, and app bundle to false.
        /// </summary>
        internal static void ReadProfileSettings(BuildProfile profile, string profileName, out bool development, out bool appBundle)
        {
            bool? foundDevelopment = null;
            bool? foundAppBundle = null;

            using (var serialized = new SerializedObject(profile))
            {
                SerializedProperty property = serialized.GetIterator();
                while (property.Next(true))
                {
                    if (foundDevelopment == null && property.name == "m_Development" && IsBoolOrInt(property))
                        foundDevelopment = ReadFlag(property);
                    else if (foundAppBundle == null && property.name == "m_BuildAppBundle" && IsBoolOrInt(property))
                        foundAppBundle = ReadFlag(property);

                    if (foundDevelopment != null && foundAppBundle != null)
                        break;
                }
            }

            if (foundDevelopment == null)
                Debug.LogWarning($"m_Development was not found in build profile '{profileName}'; assuming it is {(IsDefaultProfile(profileName) ? "a" : "not a")} development build.");
            if (foundAppBundle == null)
                Debug.LogWarning($"m_BuildAppBundle was not found in build profile '{profileName}'; assuming an APK.");

            development = foundDevelopment ?? IsDefaultProfile(profileName);
            appBundle = foundAppBundle ?? false;
        }

        static bool IsDefaultProfile(string profileName)
        {
            return string.Equals(profileName, AndroidBuildArgs.DefaultProfile, StringComparison.OrdinalIgnoreCase);
        }

        static bool IsBoolOrInt(SerializedProperty property)
        {
            return property.propertyType == SerializedPropertyType.Boolean
                || property.propertyType == SerializedPropertyType.Integer;
        }

        static bool ReadFlag(SerializedProperty property)
        {
            return property.propertyType == SerializedPropertyType.Boolean
                ? property.boolValue
                : property.intValue != 0;
        }
    }
}
