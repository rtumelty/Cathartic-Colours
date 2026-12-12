// CC-035.3: the need-biased colour policy: strength curves (threshold, curve, cap), whole-number weights, one draw.
using NUnit.Framework;
using Unity.Burst;
using Unity.Collections;
using Unity.Mathematics;
using Random = Unity.Mathematics.Random;

namespace Simulation.Tests
{
    public class NeedBiasedPolicyTests
    {
        static SpawnBiasSettings Help(int threshold, float exponent, int cap) => new SpawnBiasSettings
        {
            Need = NeedSettings.Default,
            Danger = DangerSettings.Default,
            HelpThreshold = threshold,
            HelpExponent = exponent,
            HelpCap = cap
        };

        static SpawnBiasSettings WithComfort(SpawnBiasSettings s, int threshold, float exponent, int cap)
        {
            s.ComfortEnabled = true;
            s.ComfortThreshold = threshold;
            s.ComfortExponent = exponent;
            s.ComfortCap = cap;
            return s;
        }

        static GameRules Biased(GameMode mode, SpawnBiasSettings settings)
        {
            var rules = GameRules.For(mode, StepSettings.Default);
            rules.SpawnColor = SpawnColorPolicyKind.NeedBiased;
            rules.Bias = SpawnBias.Create(settings);
            return rules;
        }

        static double3 Probabilities(int3 w) => (double3)w / (w.x + w.y + w.z);

        // ------------------------------------------------------------------ curves

        [TestCase(1f, 0, 0)]
        [TestCase(1f, 50, 0)]
        [TestCase(1f, 75, 300)]
        [TestCase(1f, 100, 600)]
        [TestCase(2f, 75, 150)]
        [TestCase(0.5f, 75, 424)] // 600 × 0.5^0.5 = 424.26
        public void HelpCurve_IsZeroToTheThreshold_ThenCapTimesXToTheY(float exponent, int danger, int strength)
        {
            var bias = SpawnBias.Create(Help(50, exponent, 60));

            Assert.IsTrue(bias.HasCurves);
            Assert.AreEqual(strength, bias.HelpStrength(danger));
        }

        [TestCase(0, 300)]
        [TestCase(10, 150)]
        [TestCase(20, 0)]
        [TestCase(100, 0)]
        public void ComfortCurve_IsCapTimesXToTheY_BelowItsThreshold(int danger, int strength)
        {
            var bias = SpawnBias.Create(WithComfort(Help(50, 1f, 60), 20, 1f, 30));

            Assert.AreEqual(strength, bias.ComfortStrength(danger));
        }

        [Test]
        public void ComfortCurve_IsAllZero_WhenTwoWayIsOff()
        {
            var settings = WithComfort(Help(50, 1f, 60), 20, 1f, 30);
            settings.ComfortEnabled = false;
            var bias = SpawnBias.Create(settings);

            for (int d = 0; d < SpawnBias.CurveSteps; d++)
                Assert.AreEqual(0, bias.ComfortStrength(d), "danger " + d);
        }

        [Test]
        public void Curves_ClampOutOfRangeSettings()
        {
            var bias = SpawnBias.Create(WithComfort(Help(-20, -1f, 250), 0, 1f, 30));

            Assert.AreEqual(SpawnBias.Full, bias.HelpStrength(1), "cap clamped to 100, exponent below 0 counts as 0");
            Assert.AreEqual(0, bias.HelpStrength(0), "threshold clamped to 0: nothing at or below it");
            Assert.AreEqual(0, bias.ComfortStrength(0), "a comfort threshold of 0 never applies");
        }

        // ------------------------------------------------------------------ weights

        [Test]
        public void Weights_BelowTheThreshold_WithTwoWayOff_AreExactlyEven()
        {
            var bias = SpawnBias.Create(Help(50, 1f, 60));

            for (int d = 0; d <= 50; d++)
                Assert.AreEqual(new int3(1, 1, 1), bias.Weights(new int3(3, 9, 0), d), "danger " + d);
        }

        [Test]
        public void Weights_WithNoNeed_AreExactlyEven_AtAnyDanger()
        {
            var bias = SpawnBias.Create(WithComfort(Help(10, 1f, 100), 50, 1f, 100));

            for (int d = 0; d <= 100; d++)
                Assert.AreEqual(new int3(1, 1, 1), bias.Weights(int3.zero, d), "danger " + d);
        }

        [Test]
        public void Weights_ADefaultBiasWithNoCurves_AreEven()
        {
            Assert.AreEqual(new int3(1, 1, 1), default(SpawnBias).Weights(new int3(5, 0, 0), 100));
        }

        [Test]
        public void Weights_AboveTheThreshold_LeanTowardsNeed()
        {
            // Strength 600 at danger 100: (1 − 0.6)/3 each, plus 0.6 × need share.
            var w = SpawnBias.Create(Help(50, 1f, 60)).Weights(new int3(0, 10, 0), 100);

            Assert.AreEqual(new int3(4000, 22000, 4000), w);
        }

        [Test]
        public void Weights_AtTheCap_NoColourExceedsCapPlusAThirdOfTheRest_NorFallsBelowAThirdOfTheRest()
        {
            var random = new Random(9u);
            for (int cap = 0; cap <= 100; cap += 10)
            {
                var bias = SpawnBias.Create(Help(30, 1.5f, cap));
                double capShare = cap / 100.0;
                for (int i = 0; i < 200; i++)
                {
                    var need = new int3(random.NextInt(0, 40), random.NextInt(0, 40), random.NextInt(0, 40));
                    var p = Probabilities(bias.Weights(need, 100));

                    Assert.LessOrEqual(math.cmax(p), capShare + (1 - capShare) / 3 + 1e-9, $"cap {cap}, need {need}");
                    Assert.GreaterOrEqual(math.cmin(p), (1 - capShare) / 3 - 1e-9, $"cap {cap}, need {need}");
                }
            }
        }

        [Test]
        public void Weights_BelowTheComfortThreshold_LeanAwayFromNeed()
        {
            // Comfort strength 300 at danger 0: (1 − 0.3)/3 each, plus 0.3 × (total − need) / (2 × total).
            var w = SpawnBias.Create(WithComfort(Help(50, 1f, 60), 20, 1f, 30)).Weights(new int3(0, 10, 0), 0);

            Assert.AreEqual(new int3(23000, 14000, 23000), w);
            var p = Probabilities(w);
            Assert.Less(p.y, 1.0 / 3, "the needed colour comes less often while the player is comfortable");
        }

        [Test]
        public void Weights_WhereHelpAndComfortOverlap_HelpWins()
        {
            var both = SpawnBias.Create(WithComfort(Help(10, 1f, 60), 50, 1f, 30));
            var helpOnly = SpawnBias.Create(Help(10, 1f, 60));

            Assert.AreEqual(helpOnly.Weights(new int3(1, 5, 2), 30), both.Weights(new int3(1, 5, 2), 30));
        }

        // ------------------------------------------------------------------ the policy's draw

        // A Purple-heavy Advanced board (Ronan's case) at high danger, and an empty board.
        const string PurpleBoard = "Pl Pl Pl Rs|Pl Pl Bm Gs|Os Pl Rm Bs|Rl Yl Pl .";
        const string EmptyBoard = ". . . .|. . . .|. . . .|. . . .";

        static SpawnBiasSettings Strong => WithComfort(Help(20, 1f, 80), 10, 1f, 30);

        [Test]
        public void Policy_OnThePurpleBoard_LeansToYellow()
        {
            using (var board = TestBoards.Parse(PurpleBoard))
            {
                var w = SpawnColorPolicies.Weights(Biased(GameMode.AdvancedColorMerge, Strong), board, 15);

                Assert.Greater(w.y, w.x);
                Assert.Greater(w.y, w.z);
            }
        }

        [Test]
        public void Policy_Over10000SeededDraws_MatchesItsWeights()
        {
            using (var board = TestBoards.Parse(PurpleBoard))
            {
                var rules = Biased(GameMode.AdvancedColorMerge, Strong);
                var expected = Probabilities(SpawnColorPolicies.Weights(rules, board, 15));
                var counts = int3.zero;
                var random = new Random(2024u);
                const int draws = 10000;
                for (int i = 0; i < draws; i++)
                {
                    switch (SpawnColorPolicies.Decide(rules, board, 15, ref random))
                    {
                        case BlockColor.PrimaryA: counts.x++; break;
                        case BlockColor.PrimaryB: counts.y++; break;
                        case BlockColor.PrimaryC: counts.z++; break;
                        default: Assert.Fail("not a primary"); break;
                    }
                }

                // Four standard errors of a proportion over 10,000 draws is at most 0.02.
                var actual = (double3)counts / draws;
                for (int c = 0; c < 3; c++)
                    Assert.AreEqual(expected[c], actual[c], 0.02, "colour " + c);
            }
        }

        static System.Collections.Generic.IEnumerable<TestCaseData> Branches()
        {
            yield return new TestCaseData(EmptyBoard, Strong).SetName("OneDraw_NoNeed");
            yield return new TestCaseData(PurpleBoard, Help(100, 1f, 80)).SetName("OneDraw_BelowTheThreshold");
            yield return new TestCaseData(PurpleBoard, Strong).SetName("OneDraw_Help");
            yield return new TestCaseData("Pl . . .|. . . .|. . . .|. . . .", Strong).SetName("OneDraw_Comfort");
        }

        [TestCaseSource(nameof(Branches))]
        public void Policy_MakesExactlyOneDraw_InEveryBranch(string boardText, SpawnBiasSettings settings)
        {
            using (var board = TestBoards.Parse(boardText))
            {
                var rules = Biased(GameMode.AdvancedColorMerge, settings);
                for (uint seed = 1; seed <= 20; seed++)
                {
                    var random = new Random(seed);
                    var expected = new Random(seed);
                    expected.NextUInt();

                    SpawnColorPolicies.Decide(rules, board, 15, ref random);

                    Assert.AreEqual(expected.state, random.state, "seed " + seed);
                }
            }
        }

        [Test]
        public void Policy_BranchesAreTheOnesNamed()
        {
            // Guards Policy_MakesExactlyOneDraw_InEveryBranch: each board and setting reaches the branch it names.
            var strong = SpawnBias.Create(Strong);
            using (var purple = TestBoards.Parse(PurpleBoard))
            using (var single = TestBoards.Parse("Pl . . .|. . . .|. . . .|. . . ."))
            {
                var rules = Biased(GameMode.AdvancedColorMerge, Strong);
                int highDanger = BoardDanger.Percent(rules, purple, DangerSettings.Default);
                int lowDanger = BoardDanger.Percent(rules, single, DangerSettings.Default);

                Assert.Greater(strong.HelpStrength(highDanger), 0, "help on the Purple board");
                Assert.AreEqual(0, strong.HelpStrength(lowDanger), "no help on the single block");
                Assert.Greater(strong.ComfortStrength(lowDanger), 0, "comfort on the single block");
                Assert.AreNotEqual(int3.zero, SpawnNeed.Compute(rules, single, 15, NeedSettings.Default));
            }
        }

        [Test]
        public void Policy_TheSameBoardAndSeed_AlwaysGiveTheSameColour()
        {
            using (var board = TestBoards.Parse(PurpleBoard))
            {
                var rules = Biased(GameMode.AdvancedColorMerge, Strong);
                for (uint seed = 1; seed <= 50; seed++)
                {
                    var a = new Random(seed);
                    var b = new Random(seed);
                    Assert.AreEqual(SpawnColorPolicies.Decide(rules, board, 15, ref a),
                        SpawnColorPolicies.Decide(rules, board, 15, ref b), "seed " + seed);
                }
            }
        }

        [Test]
        public void Policy_WithEvenWeights_DrawsExactlyLikeUniform()
        {
            using (var board = TestBoards.Parse(EmptyBoard))
            {
                var biased = Biased(GameMode.AdvancedColorMerge, Strong);
                var uniform = GameRules.For(GameMode.AdvancedColorMerge, StepSettings.Default);
                for (uint seed = 1; seed <= 20; seed++)
                {
                    var a = new Random(seed);
                    var b = new Random(seed);
                    Assert.AreEqual(SpawnColorPolicies.Decide(uniform, board, 5, ref b),
                        SpawnColorPolicies.Decide(biased, board, 5, ref a), "seed " + seed);
                    Assert.AreEqual(b.state, a.state);
                }
            }
        }

        [Test]
        public void Weights_UnderUniform_AreEven()
        {
            using (var board = TestBoards.Parse(PurpleBoard))
                Assert.AreEqual(new int3(1, 1, 1),
                    SpawnColorPolicies.Weights(GameRules.For(GameMode.AdvancedColorMerge, StepSettings.Default), board, 15));
        }

        [Test]
        public void Policy_UsesTheLocalNeedMeasure_WhenTheSettingsSayLocal()
        {
            // The only Yellow-needing blocks (Large Purple) are far from the spawn cell (3,0); its row and column
            // hold a Small Red and a Medium Blue, so locally Yellow is not favoured over Red.
            using (var board = TestBoards.Parse("Pl Pl . .|Pl Pl . .|. . . Rs|. . Bm ."))
            {
                var settings = Help(0, 1f, 100);
                settings.Danger = new DangerSettings { FillWeight = 100, MergeWeight = 0, MergeCap = 4 };
                var whole = SpawnColorPolicies.Weights(Biased(GameMode.AdvancedColorMerge, settings), board, 3);
                settings.Need.Measure = NeedMeasure.Local;
                var local = SpawnColorPolicies.Weights(Biased(GameMode.AdvancedColorMerge, settings), board, 3);

                Assert.Greater(whole.y, whole.x, "whole board: Yellow leads");
                Assert.Greater(local.x, local.y, "local: Red leads");
            }
        }

        // ------------------------------------------------------------------ Burst

        [Test]
        public void Policy_UnderBurst_MatchesManaged()
        {
            var burst = BurstCompiler.CompileFunctionPointer<BiasedDrawProbe.RunDelegate>(BiasedDrawProbe.Run);
            var burstResult = new BiasedDrawProbe.Result();
            burst.Invoke(31u, ref burstResult);
            var managedResult = new BiasedDrawProbe.Result();
            BiasedDrawProbe.RunManaged(31u, ref managedResult);

            Assert.AreEqual(0, burstResult.RanManaged, "The function pointer ran as managed code, not Burst.");
            Assert.AreEqual(managedResult.Checksum, burstResult.Checksum);
            Assert.AreEqual(managedResult.State, burstResult.State);
        }
    }

    /// <summary>Plays need-biased draws on boards that fill up, so every branch is used, and summarises the colours.</summary>
    [BurstCompile]
    public static class BiasedDrawProbe
    {
        public struct Result
        {
            public int RanManaged;
            public int Checksum;
            public uint State;
        }

        public delegate void RunDelegate(uint seed, ref Result result);

        [BurstCompile(CompileSynchronously = true)]
        public static void Run(uint seed, ref Result result) => RunCore(seed, ref result);

        public static void RunManaged(uint seed, ref Result result) => RunCore(seed, ref result);

        private static void RunCore(uint seed, ref Result result)
        {
            MarkManaged(ref result.RanManaged);

            var rules = GameRules.For(GameMode.AdvancedColorMerge, StepSettings.Default);
            rules.SpawnColor = SpawnColorPolicyKind.NeedBiased;
            rules.Bias = SpawnBias.Create(new SpawnBiasSettings
            {
                Need = NeedSettings.Default,
                Danger = DangerSettings.Default,
                HelpThreshold = 20, HelpExponent = 1.5f, HelpCap = 70,
                ComfortEnabled = true, ComfortThreshold = 15, ComfortExponent = 1f, ComfortCap = 30
            });

            var board = new BoardState(6, 6, Allocator.Temp);
            var random = new Random(seed);
            var setup = new Random(seed + 1u);
            int checksum = 0;
            for (int i = 0; i < board.Cells.Length; i++)
            {
                var color = SpawnColorPolicies.Decide(rules, board, i, ref random);
                checksum = checksum * 31 + (int)color;
                board.Cells[i] = Block.Of(setup.NextInt(0, 3) == 0 ? BlockColor.MixAC : color,
                    (BlockSize)setup.NextInt(1, 4));
            }
            result.Checksum = checksum;
            result.State = random.state;
            board.Dispose();
        }

        [BurstDiscard]
        private static void MarkManaged(ref int ranManaged) => ranManaged = 1;
    }
}
