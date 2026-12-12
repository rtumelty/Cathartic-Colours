using System;
using System.Linq;
using Gameplay.Board;
using NUnit.Framework;
using Simulation;
using UnityEngine;

namespace Gameplay.Tests
{
    /// <summary>CC-075.2: which colour draws as a rainbow, and the hues a rainbow burst gives its particles.</summary>
    public class RainbowHueTests
    {
        [Test]
        public void OnlyValueSeven_IsRainbow()
        {
            Assert.IsTrue(RainbowHue.IsRainbow(BlockColor.Rainbow));
            Assert.IsFalse(RainbowHue.IsRainbow(BlockColor.None), "A clear's merge colour is None; the renderer maps it to Rainbow first.");
            foreach (BlockColor colour in Enum.GetValues(typeof(BlockColor)))
            {
                if (colour == BlockColor.Rainbow) continue;
                Assert.IsFalse(RainbowHue.IsRainbow(colour), colour + " is not a rainbow.");
            }
            Assert.AreEqual(7, (int)BlockColor.Rainbow, "Value 7: all three primaries.");
        }

        static float HueOf(Color colour)
        {
            Color.RGBToHSV(colour, out float hue, out _, out _);
            return hue;
        }

        static float TurnDistance(float a, float b)
        {
            float d = Mathf.Abs(a - b) % 1f;
            return Mathf.Min(d, 1f - d);
        }

        [Test]
        public void SpreadHues_GivesNEvenlySpacedSaturatedColours([Values(1, 2, 3, 5, 8, 12)] int count, [Values(0f, 0.3f, 0.77f)] float startHue)
        {
            var colours = new Color[count];
            RainbowHue.SpreadHues(count, startHue, colours);

            for (int i = 0; i < count; i++)
            {
                Color.RGBToHSV(colours[i], out _, out float saturation, out float value);
                Assert.AreEqual(1f, saturation, 1e-3f, $"Colour {i} is fully saturated.");
                Assert.AreEqual(1f, value, 1e-3f, $"Colour {i} is full brightness.");
                Assert.AreEqual(1f, colours[i].a, "Opaque.");
            }
            for (int i = 0; i < count; i++)
                for (int j = i + 1; j < count; j++)
                    Assert.GreaterOrEqual(TurnDistance(HueOf(colours[i]), HueOf(colours[j])), 1f / (2f * count) - 1e-3f,
                        $"Hues {i} and {j} of {count} are not closer than half a step.");
            if (count > 1)
                Assert.AreEqual(1f / count, TurnDistance(HueOf(colours[0]), HueOf(colours[1])), 2e-3f, "Neighbouring hues are one step apart.");
        }

        [Test]
        public void SpreadHues_DifferentStartHues_GiveDifferentFirstColours()
        {
            var a = new Color[4];
            var b = new Color[4];
            RainbowHue.SpreadHues(4, 0.1f, a);
            RainbowHue.SpreadHues(4, 0.6f, b);
            Assert.AreNotEqual(a[0], b[0]);
            Assert.AreEqual(0.1f, HueOf(a[0]), 2e-3f, "The first colour has the start hue.");
        }

        [Test]
        public void SpreadHues_StartHuesOutsideZeroToOne_Wrap()
        {
            var a = new Color[3];
            var b = new Color[3];
            RainbowHue.SpreadHues(3, 0.25f, a);
            RainbowHue.SpreadHues(3, 1.25f, b);
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(HueOf(a[i]), HueOf(b[i]), 2e-3f);
        }

        [Test]
        public void HueAt_MatchesSpreadHues()
        {
            var colours = new Color[6];
            RainbowHue.SpreadHues(6, 0.4f, colours);
            for (int i = 0; i < 6; i++)
                Assert.AreEqual(colours[i], RainbowHue.HueAt(i, 6, 0.4f));
            Assert.AreEqual(6, colours.Distinct().Count());
        }
    }
}
