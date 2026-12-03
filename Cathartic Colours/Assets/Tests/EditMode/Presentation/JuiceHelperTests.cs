using Data;
using Gameplay.Board;
using NUnit.Framework;
using Simulation;
using UnityEngine;

namespace Gameplay.Tests
{
    /// <summary>CC-018.6: the pure parts of the extra juice: tier strength, ripple slots, the camera shake and the game-over timing.</summary>
    public class JuiceHelperTests
    {
        BoardStyle style;

        [SetUp]
        public void SetUp() => style = ScriptableObject.CreateInstance<BoardStyle>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(style);

        // ------------------------------------------------------------------ tiers

        [Test]
        public void Strength_RisesWithTheTier_AndTopsOutAtOne()
        {
            Assert.Less(MergeJuice.Strength(ScoreTier.Tier1), MergeJuice.Strength(ScoreTier.Tier2));
            Assert.Less(MergeJuice.Strength(ScoreTier.Tier2), MergeJuice.Strength(ScoreTier.Tier3));
            Assert.Less(MergeJuice.Strength(ScoreTier.Tier3), MergeJuice.Strength(ScoreTier.Tier4));
            Assert.AreEqual(1f, MergeJuice.Strength(ScoreTier.Tier4));
            Assert.AreEqual(MergeJuice.Strength(ScoreTier.Tier1), MergeJuice.Strength(ScoreTier.None), "A merge without a tier counts as Tier1.");
        }

        [TestCase(ScoreTier.Tier1, false)]
        [TestCase(ScoreTier.Tier2, false)]
        [TestCase(ScoreTier.Tier3, true)]
        [TestCase(ScoreTier.Tier4, true)]
        public void Heavy_StartsAtTier3ByDefault(ScoreTier tier, bool heavy)
        {
            Assert.AreEqual(3, style.juiceHeavyFromTier);
            Assert.AreEqual(heavy, MergeJuice.IsHeavy(tier, style.juiceHeavyFromTier));
        }

        [Test]
        public void RippleAndParticlesAndHaptics_ScaleWithTheTier()
        {
            Assert.Less(MergeJuice.RippleReach(style, ScoreTier.Tier1), MergeJuice.RippleReach(style, ScoreTier.Tier4));
            Assert.AreEqual(style.rippleReachCells, MergeJuice.RippleReach(style, ScoreTier.Tier4), 1e-4f);
            Assert.Less(MergeJuice.RippleStrength(style, ScoreTier.Tier2), MergeJuice.RippleStrength(style, ScoreTier.Tier3));
            Assert.AreEqual(style.particleCount, MergeJuice.ParticleCount(style, ScoreTier.Tier2));
            Assert.AreEqual(style.heavyParticleCount, MergeJuice.ParticleCount(style, ScoreTier.Tier3));
            Assert.AreEqual(style.hapticLightMilliseconds, MergeJuice.HapticMilliseconds(style, ScoreTier.Tier1));
            Assert.AreEqual(style.hapticStrongMilliseconds, MergeJuice.HapticMilliseconds(style, ScoreTier.Tier4));
            Assert.AreEqual(style.hapticLightAmplitude, MergeJuice.HapticAmplitude(style, ScoreTier.Tier1));
            Assert.AreEqual(style.hapticStrongAmplitude, MergeJuice.HapticAmplitude(style, ScoreTier.Tier4));
            Assert.Less(MergeJuice.HapticMilliseconds(style, ScoreTier.Tier2), MergeJuice.HapticMilliseconds(style, ScoreTier.Tier3));
        }

        [Test]
        public void TheDefaultJuiceSwitches_AreAllOn_AndTheGameOverSequenceIsShort()
        {
            Assert.IsTrue(style.rippleEnabled && style.tierFeedbackEnabled && style.shakeEnabled && style.shapedParticlesEnabled
                && style.hapticsEnabled && style.gameOverSequenceEnabled);
            float duration = GameOverSequence.Duration(style.gameOverDimSpreadSeconds, style.gameOverDimSeconds,
                style.gameOverFlickerStartSeconds, style.gameOverFlickerSeconds, style.gameOverPanelDelaySeconds);
            Assert.Less(duration, 1.2f);
        }

        // ------------------------------------------------------------------ ripple slots

        [Test]
        public void ARippleTakesAFreeSlot_AndCountsAsActiveBeforeItStarts()
        {
            var ripples = new GridRipples();
            int a = ripples.Start(new Vector2(0.5f, 0.5f), startTime: 1f, 5f, 2f, 0.8f, 0.8f, now: 0.9f);
            int b = ripples.Start(new Vector2(2.5f, 1.5f), 1f, 5f, 2f, 0.8f, 0.8f, 0.9f);
            Assert.AreNotEqual(a, b);
            Assert.AreEqual(2, ripples.ActiveCount(0.9f), "Both are waiting to start.");
            Assert.AreEqual(2, ripples.ActiveCount(1.5f));
            Assert.AreEqual(0, ripples.ActiveCount(1.81f), "Both have finished.");
            Assert.IsTrue(ripples.IsActiveAtCell(new Vector2Int(2, 1), 1.2f));
            Assert.IsFalse(ripples.IsActiveAtCell(new Vector2Int(3, 3), 1.2f));
            Assert.AreEqual(2, ripples.StartedCount);
        }

        [Test]
        public void AFinishedRippleSlotIsReused()
        {
            var ripples = new GridRipples();
            int first = ripples.Start(Vector2.zero, 0f, 5f, 2f, 0.5f, 0.8f, 0f);
            int second = ripples.Start(Vector2.one, 0f, 5f, 2f, 0.5f, 0.8f, 0f);
            Assert.AreNotEqual(first, second);
            int reused = ripples.Start(Vector2.one * 2f, 5f, 5f, 2f, 0.5f, 0.8f, 5f); // long after both finished
            Assert.AreEqual(first, reused, "The first free slot is taken.");
        }

        [Test]
        public void WhenEverySlotIsBusy_TheOldestRippleIsReplaced()
        {
            var ripples = new GridRipples();
            var slots = new int[GridRipples.Capacity];
            for (int i = 0; i < GridRipples.Capacity; i++)
                slots[i] = ripples.Start(Vector2.one * i, startTime: 1f + i * 0.1f, 5f, 2f, 5f, 0.8f, now: 1f);
            Assert.AreEqual(GridRipples.Capacity, ripples.ActiveCount(1f));

            int replaced = ripples.Start(Vector2.one * 9f, 2f, 5f, 2f, 5f, 0.8f, 1.2f);
            Assert.AreEqual(slots[0], replaced, "The one that started first goes.");
            Assert.AreEqual(GridRipples.Capacity, ripples.ActiveCount(1.2f), "Still no more than the capacity.");
        }

        [Test]
        public void Consume_ZeroesFinishedRipplesSoTheShaderSkipsThem()
        {
            var ripples = new GridRipples();
            int slot = ripples.Start(Vector2.one, 0f, 5f, 2f, 0.5f, 0.8f, 0f);
            ripples.Consume(0.1f);
            Assert.IsFalse(ripples.NeedsUpdate(0.2f), "Nothing to do while it runs.");
            Assert.IsTrue(ripples.NeedsUpdate(0.6f), "Once it finishes the slot needs clearing.");
            ripples.Consume(0.6f);
            Assert.AreEqual(Vector4.zero, ripples.B[slot]);
            Assert.IsFalse(ripples.NeedsUpdate(0.7f));
        }

        // ------------------------------------------------------------------ camera shake

        [Test]
        public void TheShake_StartsAtItsTime_WobblesWithinItsAmplitude_AndEndsAtExactlyZero()
        {
            var shake = new CameraShake();
            shake.Start(startTime: 1f, seconds: 0.2f, amplitudeWorld: 0.1f, frequency: 20f);
            Assert.IsTrue(shake.Active);
            Assert.AreEqual(Vector2.zero, shake.Offset(0.9f), "Nothing before it starts.");

            float biggest = 0f;
            for (float t = 1.001f; t < 1.2f; t += 0.003f)
                biggest = Mathf.Max(biggest, shake.Offset(t).magnitude);
            Assert.Greater(biggest, 0.01f, "It moves.");
            Assert.LessOrEqual(biggest, 0.1f * Mathf.Sqrt(2f), "Never beyond the amplitude (per axis).");

            Assert.IsTrue(shake.Tick(1.1f));
            Assert.AreEqual(Vector2.zero, shake.Offset(1.2f), "Exactly zero at the end.");
            Assert.IsFalse(shake.Tick(1.2f));
            Assert.IsFalse(shake.Active);
        }

        [Test]
        public void AShakeStartedWhileOneRuns_ExtendsItAndKeepsTheLargerAmplitude()
        {
            var shake = new CameraShake();
            shake.Start(1f, 0.2f, 0.05f, 20f);
            shake.Start(1.1f, 0.2f, 0.08f, 20f);
            Assert.AreEqual(2, shake.StartedCount);
            Assert.AreEqual(0.08f, shake.LargestAmplitude, 1e-6f);
            Assert.IsTrue(shake.Tick(1.25f), "The second shake extends the first.");
            Assert.IsFalse(shake.Tick(1.31f));
        }

        [Test]
        public void AnAxisShake_OffsetsOnlyAlongItsAxis_AndEndsAtZero()
        {
            var horizontal = new CameraShake();
            horizontal.Start(1f, 0.2f, 0.1f, 20f, Vector2.right);
            var vertical = new CameraShake();
            vertical.Start(1f, 0.2f, 0.1f, 20f, new Vector2(0f, -3f)); // not normalised: the axis is normalised
            float biggestX = 0f, biggestY = 0f;
            for (float t = 1.001f; t < 1.2f; t += 0.003f)
            {
                Vector2 h = horizontal.Offset(t);
                Vector2 v = vertical.Offset(t);
                Assert.AreEqual(0f, h.y, "A horizontal shake never moves y.");
                Assert.AreEqual(0f, v.x, "A vertical shake never moves x.");
                biggestX = Mathf.Max(biggestX, Mathf.Abs(h.x));
                biggestY = Mathf.Max(biggestY, Mathf.Abs(v.y));
            }
            Assert.Greater(biggestX, 0.01f);
            Assert.LessOrEqual(biggestX, 0.1f);
            Assert.Greater(biggestY, 0.01f);
            Assert.LessOrEqual(biggestY, 0.1f);
            Assert.AreEqual(Vector2.zero, horizontal.Offset(1.2f));
            Assert.AreEqual(Vector2.zero, vertical.Offset(1.2f));
        }

        [Test]
        public void TheOldShakeOverload_StillWobblesInBothAxes()
        {
            var shake = new CameraShake();
            shake.Start(1f, 0.2f, 0.1f, 20f);
            var same = new CameraShake();
            same.Start(1f, 0.2f, 0.1f, 20f, Vector2.zero);
            bool movedY = false;
            for (float t = 1.001f; t < 1.2f; t += 0.003f)
            {
                Assert.AreEqual(shake.Offset(t), same.Offset(t), "A zero axis is the 2D wobble.");
                movedY |= Mathf.Abs(shake.Offset(t).y) > 0.001f;
            }
            Assert.IsTrue(movedY);
        }

        [Test]
        public void ARunningShake_KeepsItsAxis_WhenAnotherStarts()
        {
            var shake = new CameraShake();
            shake.Start(1f, 0.2f, 0.05f, 20f, Vector2.right);
            shake.Start(1.05f, 0.2f, 0.08f, 20f, Vector2.up);
            for (float t = 1.001f; t < 1.25f; t += 0.003f)
                Assert.AreEqual(0f, shake.Offset(t).y);
            Assert.AreEqual(0.08f, shake.LargestAmplitude, 1e-6f);
        }

        // ------------------------------------------------------------------ game over

        [Test]
        public void TilesDim_OneDiagonalAfterAnother_AndEndAtTheLevel()
        {
            float spread = 0.4f;
            float first = GameOverSequence.TileDelay(0, 0, 5, 5, spread);
            float middle = GameOverSequence.TileDelay(2, 2, 5, 5, spread);
            float last = GameOverSequence.TileDelay(4, 4, 5, 5, spread);
            Assert.AreEqual(0f, first);
            Assert.AreEqual(spread, last, 1e-5f);
            Assert.Less(first, middle);
            Assert.Less(middle, last);
            Assert.AreEqual(0f, GameOverSequence.TileDelay(0, 0, 1, 1, spread), "A 1 x 1 board has no diagonals.");

            Assert.AreEqual(1f, GameOverSequence.TileBrightness(0.1f, 0.2f, 0.25f, 0.2f), "Not started yet.");
            float half = GameOverSequence.TileBrightness(0.325f, 0.2f, 0.25f, 0.2f);
            Assert.Less(half, 1f);
            Assert.Greater(half, 0.2f);
            Assert.AreEqual(0.2f, GameOverSequence.TileBrightness(0.45f, 0.2f, 0.25f, 0.2f), 1e-5f, "Fully dimmed.");
            Assert.AreEqual(0.2f, GameOverSequence.TileBrightness(1000f, 0.2f, 0.25f, 0.2f), 1e-5f);
        }

        [Test]
        public void TheGrid_StaysBrightUntilTheFlicker_BlinksWhileItFades_AndEndsExactlyAtItsLevel()
        {
            Assert.AreEqual(1f, GameOverSequence.GridBrightness(0.1f, 0.25f, 0.4f, 0.15f));
            Assert.AreEqual(0.15f, GameOverSequence.GridBrightness(0.66f, 0.25f, 0.4f, 0.15f), 1e-4f);
            Assert.AreEqual(0.15f, GameOverSequence.GridBrightness(1000f, 0.25f, 0.4f, 0.15f));

            bool blinkedOff = false, blinkedOn = false;
            float previousFade = 1f;
            for (float age = 0.26f; age < 0.64f; age += 0.01f)
            {
                float b = GameOverSequence.GridBrightness(age, 0.25f, 0.4f, 0.15f);
                Assert.That(b, Is.InRange(0f, 1f));
                float t = (age - 0.25f) / 0.4f;
                float fade = Mathf.Lerp(1f, 0.15f, t * t);
                if (b < fade * 0.5f) blinkedOff = true;
                if (Mathf.Approximately(b, fade)) blinkedOn = true;
                Assert.LessOrEqual(fade, previousFade + 1e-5f, "The underlying fade never brightens.");
                previousFade = fade;
            }
            Assert.IsTrue(blinkedOff && blinkedOn, "The grid blinks off and on while it fades.");
        }

        [Test]
        public void TheSequenceLasts_AtLeastAsLongAsThePanelDelay_AndAsItsPartsNeed()
        {
            Assert.AreEqual(0.8f, GameOverSequence.Duration(0.35f, 0.25f, 0.25f, 0.4f, 0.8f), 1e-5f);
            Assert.AreEqual(1.5f, GameOverSequence.Duration(1f, 0.5f, 0f, 0.1f, 0.8f), 1e-5f, "A long dim keeps it running past the panel delay.");
        }
    }
}
