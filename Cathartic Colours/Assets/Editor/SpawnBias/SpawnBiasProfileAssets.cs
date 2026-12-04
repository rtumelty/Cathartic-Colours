// Creates the spawn bias profile assets (CC-035.5) from the command line, so no one has to click them together:
//   Unity.exe -batchmode -quit -projectPath "Cathartic Colours" -executeMethod CatharticColours.SpawnBias.SpawnBiasProfileAssets.CreateDefaultProfiles -logFile -
// Idempotent: an asset that exists is left exactly as it is. New assets hold the profile's default values.
using System.IO;
using Data;
using UnityEditor;
using UnityEngine;

namespace CatharticColours.SpawnBias
{
    public static class SpawnBiasProfileAssets
    {
        public const string Folder = "Assets/Data/Spawn Bias Profiles";
        public static readonly string[] DefaultProfileNames = { "AdvancedColorMerge", "ColorMerge" };

        [MenuItem("CatharticColors/Create Default Spawn Bias Profiles")]
        public static void CreateDefaultProfiles()
        {
            foreach (string name in DefaultProfileNames)
                EnsureProfile(Folder + "/" + name + ".asset");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        /// <summary>Creates a profile with the default values at <paramref name="assetPath"/> unless one is already there. Returns true if it created one.</summary>
        public static bool EnsureProfile(string assetPath)
        {
            if (File.Exists(assetPath))
            {
                Debug.Log($"Spawn bias profile exists, left alone: {assetPath}");
                return false;
            }

            string folder = Path.GetDirectoryName(assetPath).Replace((char)92, '/');
            EnsureFolder(folder);
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<SpawnBiasProfile>(), assetPath);
            Debug.Log($"Created spawn bias profile: {assetPath}");
            return true;
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                return;
            string parent = Path.GetDirectoryName(folder).Replace((char)92, '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
