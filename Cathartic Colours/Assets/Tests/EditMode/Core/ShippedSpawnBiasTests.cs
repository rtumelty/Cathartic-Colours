// CC-035.6: the spawn bias profiles the game ships with, as Ronan chose them from the tuning report (MANUAL 1).
// The menu and the resume path both copy Default.asset, so its slots decide every new and resumed game.
using Data;
using NUnit.Framework;
using Simulation;
using UnityEditor;

namespace ECS.Tests
{
    public class ShippedSpawnBiasTests
    {
        const string DefaultConfigPath = "Assets/Data/Game Configs/Default.asset";

        static GameConfiguration LoadDefault()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfiguration>(DefaultConfigPath);
            Assert.IsNotNull(config, $"{DefaultConfigPath} not found");
            return config;
        }

        static void AssertHelp(SpawnBiasProfile profile, NeedMeasure measure, int threshold, float exponent, int cap)
        {
            Assert.IsNotNull(profile);
            Assert.AreEqual(SpawnColorPolicyKind.NeedBiased, profile.policy);
            Assert.AreEqual(measure, profile.needMeasure);
            Assert.AreEqual(threshold, profile.helpThreshold, "help threshold");
            Assert.AreEqual(exponent, profile.helpExponent, 1e-6f, "help exponent");
            Assert.AreEqual(cap, profile.helpCap, "help cap");
            Assert.IsFalse(profile.comfortEnabled, "comfort (two-way) is off");
            Assert.AreEqual(50, profile.dangerFillWeight);
            Assert.AreEqual(50, profile.dangerMergeWeight);
            Assert.AreEqual(4, profile.dangerMergeCap);
        }

        [Test]
        public void AdvancedColorMerge_UsesTheLocalProfile()
        {
            // Candidate B: Local need, help from danger 0, linear, cap 60%.
            AssertHelp(LoadDefault().ProfileFor(GameMode.AdvancedColorMerge), NeedMeasure.Local, 0, 1f, 60);
        }

        [Test]
        public void ColorMerge_UsesTheGentleProfile()
        {
            // Candidate A: whole-board need, help from danger 20, linear, cap 60%.
            AssertHelp(LoadDefault().ProfileFor(GameMode.ColorMerge), NeedMeasure.MergePotential, 20, 1f, 60);
        }

        [Test]
        public void Standard_StaysUniform()
        {
            Assert.IsNull(LoadDefault().ProfileFor(GameMode.Standard), "Standard keeps the even split (D10).");
        }
    }
}
