// CC-035.5: spawn bias profiles in the configuration. GameRulesComponent.From copies the mode's profile into the
// rules (new and resumed games alike), an empty slot or a Uniform profile leaves the even split, a resume uses the
// profile as it is now, nothing about the profile is saved, and copying a preset keeps a profile the preset lacks.
using System;
using System.IO;
using Data;
using ECS.Components;
using NUnit.Framework;
using SaveSystem;
using Simulation;
using Unity.Collections;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = Unity.Mathematics.Random;

namespace ECS.Tests
{
    public class SpawnBiasProfileTests
    {
        string folder;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "cc-bias-tests", Guid.NewGuid().ToString("N"));
            SaveGameManager.SaveFilePathOverride = Path.Combine(folder, "savegame.json");
        }

        [TearDown]
        public void TearDown()
        {
            SaveGameManager.SaveFilePathOverride = null;
            foreach (var o in Resources.FindObjectsOfTypeAll<GameConfiguration>())
                if (!UnityEditor.EditorUtility.IsPersistent(o)) Object.DestroyImmediate(o);
            foreach (var o in Resources.FindObjectsOfTypeAll<ColorProfile>())
                if (!UnityEditor.EditorUtility.IsPersistent(o)) Object.DestroyImmediate(o);
            foreach (var o in Resources.FindObjectsOfTypeAll<SpawnBiasProfile>())
                if (!UnityEditor.EditorUtility.IsPersistent(o)) Object.DestroyImmediate(o);
            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
        }

        static SpawnBiasProfile OddProfile() => Profile(p =>
        {
            p.needMeasure = NeedMeasure.Local;
            p.needDepth = 1;
            p.dangerFillWeight = 70;
            p.dangerMergeWeight = 20;
            p.dangerMergeCap = 6;
            p.helpThreshold = 15;
            p.helpExponent = 2.5f;
            p.helpCap = 80;
            p.comfortEnabled = true;
            p.comfortThreshold = 40;
            p.comfortExponent = 0.5f;
            p.comfortCap = 45;
        });

        static SpawnBiasProfile Profile(Action<SpawnBiasProfile> set = null)
        {
            var profile = ScriptableObject.CreateInstance<SpawnBiasProfile>();
            set?.Invoke(profile);
            return profile;
        }

        static GameConfiguration Config(GameMode mode)
        {
            var config = ScriptableObject.CreateInstance<GameConfiguration>();
            config.gameMode = mode;
            return config;
        }

        static void SetSlot(GameConfiguration config, GameMode mode, SpawnBiasProfile profile)
        {
            switch (mode)
            {
                case GameMode.Standard: config.standardSpawnBias = profile; break;
                case GameMode.ColorMerge: config.colorMergeSpawnBias = profile; break;
                default: config.advancedColorMergeSpawnBias = profile; break;
            }
        }

        // ------------------------------------------------------------------ defaults

        [Test]
        public void NewProfile_DefaultsEqualTheSimulationDefaults()
        {
            var settings = Profile().ToSettings();

            Assert.AreEqual(SpawnColorPolicyKind.NeedBiased, Profile().policy);
            Assert.AreEqual(NeedSettings.Default.Measure, settings.Need.Measure);
            Assert.AreEqual(NeedSettings.Default.Depth, settings.Need.Depth);
            Assert.AreEqual(DangerSettings.Default.FillWeight, settings.Danger.FillWeight);
            Assert.AreEqual(DangerSettings.Default.MergeWeight, settings.Danger.MergeWeight);
            Assert.AreEqual(DangerSettings.Default.MergeCap, settings.Danger.MergeCap);
            Assert.AreEqual(30, settings.HelpThreshold);
            Assert.AreEqual(1.5f, settings.HelpExponent);
            Assert.AreEqual(50, settings.HelpCap);
            Assert.IsFalse(settings.ComfortEnabled);
            Assert.AreEqual(25, settings.ComfortThreshold);
            Assert.AreEqual(1f, settings.ComfortExponent);
            Assert.AreEqual(30, settings.ComfortCap);
        }

        [Test]
        public void ProfileFor_ReturnsTheSlotOfEachMode()
        {
            var config = Config(GameMode.Standard);
            var standard = Profile();
            var colorMerge = Profile();
            var advanced = Profile();
            config.standardSpawnBias = standard;
            config.colorMergeSpawnBias = colorMerge;
            config.advancedColorMergeSpawnBias = advanced;

            Assert.AreSame(standard, config.ProfileFor(GameMode.Standard));
            Assert.AreSame(colorMerge, config.ProfileFor(GameMode.ColorMerge));
            Assert.AreSame(advanced, config.ProfileFor(GameMode.AdvancedColorMerge));
        }

        // ------------------------------------------------------------------ From

        [TestCase(GameMode.Standard)]
        [TestCase(GameMode.ColorMerge)]
        [TestCase(GameMode.AdvancedColorMerge)]
        public void From_CopiesEveryValueOfTheModesProfile(GameMode mode)
        {
            var profile = OddProfile();
            var config = Config(mode);
            SetSlot(config, mode, profile);

            var rules = GameRulesComponent.From(config).Rules;

            Assert.AreEqual(SpawnColorPolicyKind.NeedBiased, rules.SpawnColor);
            var s = rules.Bias.Settings;
            Assert.AreEqual(NeedMeasure.Local, s.Need.Measure, "needMeasure");
            Assert.AreEqual(1, s.Need.Depth, "needDepth");
            Assert.AreEqual(70, s.Danger.FillWeight, "dangerFillWeight");
            Assert.AreEqual(20, s.Danger.MergeWeight, "dangerMergeWeight");
            Assert.AreEqual(6, s.Danger.MergeCap, "dangerMergeCap");
            Assert.AreEqual(15, s.HelpThreshold, "helpThreshold");
            Assert.AreEqual(2.5f, s.HelpExponent, "helpExponent");
            Assert.AreEqual(80, s.HelpCap, "helpCap");
            Assert.IsTrue(s.ComfortEnabled, "comfortEnabled");
            Assert.AreEqual(40, s.ComfortThreshold, "comfortThreshold");
            Assert.AreEqual(0.5f, s.ComfortExponent, "comfortExponent");
            Assert.AreEqual(45, s.ComfortCap, "comfortCap");

            var expected = SpawnBias.Create(profile.ToSettings());
            Assert.IsTrue(rules.Bias.HasCurves);
            Assert.AreEqual(expected.Curves.Length, rules.Bias.Curves.Length);
            for (int i = 0; i < expected.Curves.Length; i++)
                Assert.AreEqual(expected.Curves[i], rules.Bias.Curves[i], "curve " + i);
        }

        [Test]
        public void From_UsesOnlyTheSlotOfTheConfigurationsMode()
        {
            var config = Config(GameMode.Standard);
            config.advancedColorMergeSpawnBias = Profile();
            config.colorMergeSpawnBias = Profile();

            Assert.AreEqual(SpawnColorPolicyKind.Uniform, GameRulesComponent.From(config).Rules.SpawnColor);
        }

        [TestCase(GameMode.Standard)]
        [TestCase(GameMode.ColorMerge)]
        [TestCase(GameMode.AdvancedColorMerge)]
        public void From_AnEmptySlot_GivesUniformWithNoCurves_AndTheSameDrawsAsGameRulesFor(GameMode mode)
        {
            var rules = GameRulesComponent.From(Config(mode)).Rules;

            AssertUniformLikeGameRulesFor(mode, rules);
        }

        [TestCase(GameMode.Standard)]
        [TestCase(GameMode.ColorMerge)]
        [TestCase(GameMode.AdvancedColorMerge)]
        public void From_AProfileWithPolicyUniform_GivesUniformWithNoCurves_AndTheSameDrawsAsGameRulesFor(GameMode mode)
        {
            var config = Config(mode);
            SetSlot(config, mode, Profile(p => p.policy = SpawnColorPolicyKind.Uniform));

            AssertUniformLikeGameRulesFor(mode, GameRulesComponent.From(config).Rules);
        }

        static void AssertUniformLikeGameRulesFor(GameMode mode, GameRules rules)
        {
            var reference = GameRules.For(mode, new StepSettings { Points = rules.Points, SpawnEnabled = rules.Spawn != SpawnRuleKind.None });
            Assert.AreEqual(SpawnColorPolicyKind.Uniform, rules.SpawnColor);
            Assert.IsFalse(rules.Bias.HasCurves, "No curves are built for Uniform.");

            using var board = new BoardState(4, 4, Allocator.Temp);
            var a = new Random(12345);
            var b = new Random(12345);
            for (int i = 0; i < 50; i++)
                Assert.AreEqual(SpawnColorPolicies.Decide(reference, board, 5, ref a), SpawnColorPolicies.Decide(rules, board, 5, ref b), "draw " + i);
            Assert.AreEqual(a.state, b.state, "Both made the same draws.");
        }

        // ------------------------------------------------------------------ resume

        [Test]
        public void Resume_UsesTheProfileInTheTemplatesSlotAsItIsNow()
        {
            var profile = Profile(p => { p.helpCap = 40; p.helpThreshold = 10; });
            var template = Config(GameMode.Standard);
            template.advancedColorMergeSpawnBias = profile;
            var saveData = new SaveGameData { gameMode = GameMode.AdvancedColorMerge, gridWidth = 4, gridHeight = 4 };
            GameManager.Initialize(Config(GameMode.Standard), NewNamedProfile("ProfileA"));

            SaveGameManager.InitializeFromSave(saveData, template, NewNamedProfile("ProfileA"));
            var first = GameRulesComponent.From(GameManager.ActiveConfiguration).Rules;

            profile.helpCap = 90;
            profile.helpThreshold = 20;
            SaveGameManager.InitializeFromSave(saveData, template, NewNamedProfile("ProfileA"));
            var second = GameRulesComponent.From(GameManager.ActiveConfiguration).Rules;

            Assert.AreEqual(SpawnColorPolicyKind.NeedBiased, first.SpawnColor);
            Assert.AreEqual(40, first.Bias.Settings.HelpCap);
            Assert.AreEqual(10, first.Bias.Settings.HelpThreshold);
            Assert.AreEqual(90, second.Bias.Settings.HelpCap);
            Assert.AreEqual(20, second.Bias.Settings.HelpThreshold);
        }

        [Test]
        public void SavedGame_HoldsNoProfileValues()
        {
            var config = Config(GameMode.AdvancedColorMerge);
            config.advancedColorMergeSpawnBias = OddProfile();
            GameManager.Initialize(config, NewNamedProfile("ProfileA"));

            SaveGameManager.WriteSave(new SaveGameData { gameMode = GameMode.AdvancedColorMerge, gridWidth = 4, gridHeight = 4 });
            string json = File.ReadAllText(SaveGameManager.SaveFilePath);

            foreach (string word in new[] { "Bias", "bias", "helpCap", "helpThreshold", "helpExponent", "comfort", "needDepth", "needMeasure", "danger", "policy" })
                StringAssert.DoesNotContain(word, json);
        }

        // ------------------------------------------------------------------ presets

        [Test]
        public void CopySpawnBiasSlotsFrom_AnEmptyPresetSlot_KeepsTheProfileAlreadyThere()
        {
            var kept = Profile();
            var target = Config(GameMode.Standard);
            target.advancedColorMergeSpawnBias = kept;
            var preset = Config(GameMode.AdvancedColorMerge); // all slots empty

            target.CopySpawnBiasSlotsFrom(preset);

            Assert.AreSame(kept, target.advancedColorMergeSpawnBias);
            Assert.IsNull(target.standardSpawnBias);
            Assert.IsNull(target.colorMergeSpawnBias);
        }

        [Test]
        public void CopySpawnBiasSlotsFrom_ANonEmptyPresetSlot_ReplacesOnlyThatSlot()
        {
            var old = Profile();
            var target = Config(GameMode.Standard);
            target.advancedColorMergeSpawnBias = old;
            target.colorMergeSpawnBias = old;
            var presetProfile = Profile();
            var preset = Config(GameMode.ColorMerge);
            preset.colorMergeSpawnBias = presetProfile;

            target.CopySpawnBiasSlotsFrom(preset);

            Assert.AreSame(presetProfile, target.colorMergeSpawnBias);
            Assert.AreSame(old, target.advancedColorMergeSpawnBias);
        }

        [Test]
        public void CopySpawnBiasSlotsFrom_ANullPreset_ChangesNothing()
        {
            var kept = Profile();
            var target = Config(GameMode.Standard);
            target.standardSpawnBias = kept;

            target.CopySpawnBiasSlotsFrom(null);

            Assert.AreSame(kept, target.standardSpawnBias);
        }

        [Test]
        public void InstantiatedConfiguration_KeepsTheSlots()
        {
            var profile = Profile();
            var config = Config(GameMode.Standard);
            config.advancedColorMergeSpawnBias = profile;

            var copy = Object.Instantiate(config);

            Assert.AreSame(profile, copy.advancedColorMergeSpawnBias);
        }

        static ColorProfile NewNamedProfile(string name)
        {
            var profile = ScriptableObject.CreateInstance<ColorProfile>();
            profile.name = name;
            return profile;
        }
    }
}
