// Tests and entry point of the spawn tuning tool (CC-035.4). The long run is Explicit and gated by an environment
// variable; tools/run-spawn-tuning.ps1 sets it. The other tests are fast and run in the normal EditMode suite.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Simulation.Tests
{
    public class SpawnTuningTests
    {
        const string RunEnvironmentVariable = "CC_SPAWN_TUNING";

        static readonly GameMode[] AllModes = { GameMode.AdvancedColorMerge, GameMode.ColorMerge, GameMode.Standard };

        [Test, Explicit("The long tuning run; use tools/run-spawn-tuning.ps1"), Category("SpawnTuning")]
        public void RunTuning()
        {
            // A class-wide -testFilter also runs Explicit tests. Require a deliberate opt-in as well.
            if (Environment.GetEnvironmentVariable(RunEnvironmentVariable) != "1")
                Assert.Ignore($"Set {RunEnvironmentVariable}=1 to run the spawn tuning (tools/run-spawn-tuning.ps1 does).");

            var outFolder = Environment.GetEnvironmentVariable("CC_SPAWN_TUNING_OUT");
            Assert.IsFalse(string.IsNullOrWhiteSpace(outFolder), "CC_SPAWN_TUNING_OUT (the output folder) is required");

            var profilesPath = Environment.GetEnvironmentVariable("CC_SPAWN_TUNING_PROFILES");
            if (string.IsNullOrWhiteSpace(profilesPath))
                profilesPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "tools", "spawn-tuning", "profiles.txt"));

            int games = 200;
            var gamesText = Environment.GetEnvironmentVariable("CC_SPAWN_TUNING_GAMES");
            if (!string.IsNullOrWhiteSpace(gamesText))
                Assert.IsTrue(int.TryParse(gamesText, out games) && games > 0, $"CC_SPAWN_TUNING_GAMES must be a positive number, not '{gamesText}'");

            var modes = new List<GameMode>();
            var modesText = Environment.GetEnvironmentVariable("CC_SPAWN_TUNING_MODES");
            if (string.IsNullOrWhiteSpace(modesText))
                modes.AddRange(AllModes);
            else
                foreach (var name in modesText.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    Assert.IsTrue(Enum.TryParse(name.Trim(), true, out GameMode mode), $"Unknown mode '{name}' in CC_SPAWN_TUNING_MODES");
                    modes.Add(mode);
                }

            var profiles = SpawnTuningProfile.ParseFile(profilesPath);
            var run = SpawnTuningRunner.RunAll(modes, profiles, games, SpawnTuningRunner.DefaultMoveCap, profilesPath);
            var report = SpawnTuningReport.Write(outFolder, run);
            Assert.IsTrue(File.Exists(report));
            TestContext.Out.WriteLine("Spawn tuning report: " + report);
        }

        [TestCase(GameMode.AdvancedColorMerge)]
        [TestCase(GameMode.ColorMerge)]
        [TestCase(GameMode.Standard)]
        public void Bot_PlaysTheSameGameTwice(GameMode mode)
        {
            var profile = NeedBiasedProfile();
            var a = SpawnTuningRunner.PlayGame(SpawnTuningRunner.SpecFor(mode, profile, 11u, 300));
            var b = SpawnTuningRunner.PlayGame(SpawnTuningRunner.SpecFor(mode, profile, 11u, 300));
            Assert.Greater(a.Moves, 0);
            Assert.AreEqual(a.Moves, b.Moves);
            Assert.AreEqual(a.Score, b.Score);
            Assert.AreEqual(a.MoveHash, b.MoveHash);
            Assert.AreEqual(a.FinalBoard, b.FinalBoard);
            Assert.AreEqual(a.LongestDrought, b.LongestDrought);
        }

        [Test]
        public void Bot_DifferentSeedsPlayDifferentGames()
        {
            var uniform = SpawnTuningProfile.Baseline();
            var a = SpawnTuningRunner.PlayGame(SpawnTuningRunner.SpecFor(GameMode.AdvancedColorMerge, uniform, 1u, 300));
            var b = SpawnTuningRunner.PlayGame(SpawnTuningRunner.SpecFor(GameMode.AdvancedColorMerge, uniform, 2u, 300));
            Assert.AreNotEqual(a.FinalBoard, b.FinalBoard);
        }

        [Test]
        public void UniformProfile_IsTodaysGame()
        {
            foreach (var mode in AllModes)
            {
                var uniform = SpawnTuningProfile.Baseline();
                var built = uniform.BuildRules(mode);
                var plain = GameRules.For(mode, StepSettings.Default);
                Assert.AreEqual(plain.SpawnColor, built.SpawnColor);
                Assert.AreEqual(plain.Merge, built.Merge);
                Assert.AreEqual(plain.Spawn, built.Spawn);
                Assert.IsFalse(built.Bias.HasCurves);

                var spec = SpawnTuningRunner.SpecFor(mode, uniform, 5u, 300);
                var viaProfile = SpawnTuningRunner.PlayGame(spec);
                var viaPlainRules = SpawnTuningRunner.PlayGame(spec, plain);
                Assert.AreEqual(viaPlainRules.Moves, viaProfile.Moves, mode.ToString());
                Assert.AreEqual(viaPlainRules.Score, viaProfile.Score, mode.ToString());
                Assert.AreEqual(viaPlainRules.MoveHash, viaProfile.MoveHash, mode.ToString());
                Assert.AreEqual(viaPlainRules.FinalBoard, viaProfile.FinalBoard, mode.ToString());
                Assert.AreEqual(0, viaProfile.SpawnsWithHelp);
                Assert.AreEqual(0, viaProfile.SpawnsAtCap);
            }
        }

        [Test]
        public void Report_HasARowPerProfile_UniformFirst()
        {
            var parsed = SpawnTuningProfile.Parse(new[] { "mine help=20 helpcap=40" });
            var run = SpawnTuningRunner.RunAll(new[] { GameMode.AdvancedColorMerge }, parsed, 2, 200, "profiles.txt");
            var folder = Path.Combine(Path.GetTempPath(), "cc-spawn-tuning-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                var path = SpawnTuningReport.Write(folder, run);
                var lines = File.ReadAllLines(path);
                int uniform = Array.FindIndex(lines, l => l.StartsWith("| Uniform |"));
                int mine = Array.FindIndex(lines, l => l.StartsWith("| mine |"));
                Assert.GreaterOrEqual(uniform, 0, "a Uniform row");
                Assert.Greater(mine, uniform, "the profile row after Uniform");
                Assert.AreEqual(mine, uniform + 1, "one row per profile");
                StringAssert.Contains("How to read this", string.Join("\n", lines));
                Assert.AreEqual(1 + 4, File.ReadAllLines(Path.Combine(folder, "games.csv")).Length, "header and 2 profiles x 2 games");
            }
            finally
            {
                if (Directory.Exists(folder))
                    Directory.Delete(folder, true);
            }
        }

        [Test]
        public void Run_TenGamesOfOneBiasedProfile_FinishesInTime()
        {
            // A regression guard against the tool getting slow, not evidence of phone performance (judged from profiling on the phone).
            var stopwatch = Stopwatch.StartNew();
            var run = SpawnTuningRunner.RunAll(new[] { GameMode.AdvancedColorMerge }, new[] { NeedBiasedProfile() }, 10);
            stopwatch.Stop();
            Assert.AreEqual(20, run.Results.Count, "10 games of Uniform and of the profile");
            Assert.Less(stopwatch.Elapsed.TotalSeconds, 30.0);
        }

        [Test]
        public void Games_MeasureSpawnsAndHelp()
        {
            var profile = NeedBiasedProfile();
            int helped = 0, spawns = 0;
            for (uint seed = 1; seed <= 10; seed++)
            {
                var r = SpawnTuningRunner.PlayGame(SpawnTuningRunner.SpecFor(GameMode.AdvancedColorMerge, profile, seed, 300));
                Assert.GreaterOrEqual(r.Spawns, 1, "the first indicator counts as a spawn");
                Assert.LessOrEqual(r.SpawnsAtCap, r.SpawnsWithHelp);
                Assert.LessOrEqual(r.SpawnsWithHelp, r.Spawns);
                helped += r.SpawnsWithHelp;
                spawns += r.Spawns;
            }
            Assert.Greater(spawns, 10);
            Assert.Greater(helped, 0, "a help threshold of 20 is reached in some spawns");
        }

        [Test]
        public void ProfileParser_TakesDefaultsForMissingKeys()
        {
            var profiles = SpawnTuningProfile.Parse(new[] { "# comment", "", "plain   # trailing comment" });
            Assert.AreEqual(1, profiles.Count);
            var p = profiles[0];
            Assert.AreEqual("plain", p.Name);
            Assert.IsFalse(p.IsUniform);
            Assert.AreEqual(NeedMeasure.MergePotential, p.Settings.Need.Measure);
            Assert.AreEqual(NeedSettings.Default.Depth, p.Settings.Need.Depth);
            Assert.AreEqual(DangerSettings.Default.FillWeight, p.Settings.Danger.FillWeight);
            Assert.AreEqual(DangerSettings.Default.MergeWeight, p.Settings.Danger.MergeWeight);
            Assert.AreEqual(DangerSettings.Default.MergeCap, p.Settings.Danger.MergeCap);
            Assert.AreEqual(30, p.Settings.HelpThreshold);
            Assert.AreEqual(1.5f, p.Settings.HelpExponent);
            Assert.AreEqual(50, p.Settings.HelpCap);
            Assert.IsFalse(p.Settings.ComfortEnabled);
        }

        [Test]
        public void ProfileParser_ReadsEveryKey()
        {
            var profiles = SpawnTuningProfile.Parse(new[]
            {
                "full measure=Local depth=1 fill=60 merges=40 mergecap=3 help=25 helpexp=2.5 helpcap=70 comfort=on comfortat=15 comfortexp=0.5 comfortcap=20",
                "Uniform",
                "other policy=uniform"
            });
            Assert.AreEqual(3, profiles.Count);
            var s = profiles[0].Settings;
            Assert.AreEqual(NeedMeasure.Local, s.Need.Measure);
            Assert.AreEqual(1, s.Need.Depth);
            Assert.AreEqual(60, s.Danger.FillWeight);
            Assert.AreEqual(40, s.Danger.MergeWeight);
            Assert.AreEqual(3, s.Danger.MergeCap);
            Assert.AreEqual(25, s.HelpThreshold);
            Assert.AreEqual(2.5f, s.HelpExponent);
            Assert.AreEqual(70, s.HelpCap);
            Assert.IsTrue(s.ComfortEnabled);
            Assert.AreEqual(15, s.ComfortThreshold);
            Assert.AreEqual(0.5f, s.ComfortExponent);
            Assert.AreEqual(20, s.ComfortCap);
            Assert.IsTrue(profiles[1].IsUniform);
            Assert.AreEqual("Uniform", profiles[1].Name);
            Assert.IsTrue(profiles[2].IsUniform);

            var ordered = SpawnTuningProfile.WithBaselineFirst(profiles);
            Assert.AreEqual(2, ordered.Count, "one baseline, first, and the one real profile");
            Assert.IsTrue(ordered[0].IsUniform);
            Assert.AreEqual("full", ordered[1].Name);
        }

        [TestCase("ok help=20\nbad help=abc", 2)]
        [TestCase("# first\n\nbad nokey", 3)]
        [TestCase("a\nb\nc measure=Wide", 3)]
        [TestCase("a\nb\nb", 3)]
        [TestCase("a unknown=1", 1)]
        [TestCase("a comfort=maybe", 1)]
        public void ProfileParser_BadLine_FailsWithItsLineNumber(string text, int line)
        {
            var e = Assert.Throws<FormatException>(() => SpawnTuningProfile.Parse(text.Split('\n')));
            StringAssert.StartsWith($"line {line}:", e.Message);
        }

        [Test]
        public void ShippedProfilesFile_Parses()
        {
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "tools", "spawn-tuning", "profiles.txt"));
            var profiles = SpawnTuningProfile.ParseFile(path);
            Assert.GreaterOrEqual(profiles.Count, 4);
            Assert.IsTrue(profiles.Exists(p => p.IsUniform), "the Uniform baseline");
        }

        static SpawnTuningProfile NeedBiasedProfile()
        {
            var settings = SpawnTuningProfile.DefaultSettings;
            settings.HelpThreshold = 20;
            return new SpawnTuningProfile { Name = "test", IsUniform = false, Settings = settings };
        }
    }
}
