using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatharticColours.Build
{
    /// <summary>
    /// CC-018.1: the look-dev spike's scene and its Android build. The look-dev app installs beside the game
    /// under its own app id, so it never replaces the game or touches its save.
    ///
    ///   Unity.exe -batchmode -quit -projectPath "Cathartic Colours" -buildTarget Android
    ///     -executeMethod CatharticColours.Build.LookDevBuild.CommandLine -logFile &lt;log&gt;
    ///
    /// The scene (<see cref="ScenePath"/>) is regenerated on every build; it holds one object with the
    /// <c>Gameplay.Dev.LookDevBoard</c> component, which builds everything else at run time. The build turns
    /// on frame timing stats (for the GPU times) for the look-dev app only and puts the project's settings back
    /// afterwards. Exit codes: 0 success, 1 failure.
    /// </summary>
    public static class LookDevBuild
    {
        public const string ScenePath = "Assets/Scenes/Dev/LookDev.unity";
        public const string AppId = "com.catharticcolours.game.lookdev";
        public const string ProductName = "CC Look-dev";
        const string ComponentType = "Gameplay.Dev.LookDevBoard, CatharticColours.Presentation";

        [MenuItem("CatharticColors/Dev/Create look-dev scene")]
        public static void CreateSceneMenu() => CreateScene(overwrite: true);

        public static void CommandLine()
        {
            int code = 1;
            try
            {
                CreateScene(overwrite: true); // generated: rebuilt every time so new fields are always wired
                code = Build();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            EditorApplication.Exit(code);
        }

        public static void CreateScene(bool overwrite)
        {
            if (!overwrite && File.Exists(ScenePath))
                return;

            Type type = Type.GetType(ComponentType);
            if (type == null)
                throw new InvalidOperationException($"{ComponentType} not found; is this an editor or development build?");

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("LookDev");
            var component = root.AddComponent(type);

            using (var serialized = new SerializedObject(component))
            {
                Assign(serialized, "tileShader", Shader.Find("CatharticColours/NeonTile"));
                Assign(serialized, "gridShader", Shader.Find("CatharticColours/NeonGrid"));
                Assign(serialized, "haloShader", Shader.Find("CatharticColours/NeonHalo"));
                Assign(serialized, "backgroundShader", Shader.Find("CatharticColours/NeonBackground"));
                Assign(serialized, "indicatorShader", Shader.Find("CatharticColours/NeonIndicator"));
                Assign(serialized, "colorProfile", AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Color Profiles/DefaultColorProfile.asset"));
                // Ronan reviews with the app in hand, so it opens on the indicator showcase; the benchmark is
                // switched back on for measurements.
                serialized.FindProperty("runBenchmarkOnStart").boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException($"Could not save {ScenePath}");
            AssetDatabase.Refresh();
            Debug.Log($"Look-dev scene written to {ScenePath}");
        }

        static void Assign(SerializedObject serialized, string field, UnityEngine.Object value)
        {
            if (value == null)
                throw new InvalidOperationException($"Nothing to assign to {field}");
            var property = serialized.FindProperty(field) ?? throw new InvalidOperationException($"Field {field} not found");
            property.objectReferenceValue = value;
        }

        static int Build()
        {
            var target = NamedBuildTarget.Android;
            string previousId = PlayerSettings.GetApplicationIdentifier(target);
            string previousName = PlayerSettings.productName;
            bool previousFrameTiming = PlayerSettings.enableFrameTimingStats;
            bool previousAppBundle = EditorUserBuildSettings.buildAppBundle;
            try
            {
                PlayerSettings.SetApplicationIdentifier(target, AppId);
                PlayerSettings.productName = ProductName;
                PlayerSettings.enableFrameTimingStats = true;
                EditorUserBuildSettings.buildAppBundle = false;

                string projectDir = Directory.GetParent(Application.dataPath).FullName;
                string output = Path.Combine(projectDir, "Builds", "Android", "CatharticColours-lookdev.apk");
                Directory.CreateDirectory(Path.GetDirectoryName(output));

                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = output,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.Development,
                });
                Debug.Log($"Look-dev build {report.summary.result}: {report.summary.totalErrors} errors, {report.summary.totalTime}.");
                if (report.summary.result != BuildResult.Succeeded)
                    return 1;
                Debug.Log($"APK: {output}");
                return 0;
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(target, previousId);
                PlayerSettings.productName = previousName;
                PlayerSettings.enableFrameTimingStats = previousFrameTiming;
                EditorUserBuildSettings.buildAppBundle = previousAppBundle;
                AssetDatabase.SaveAssets();
            }
        }
    }
}
