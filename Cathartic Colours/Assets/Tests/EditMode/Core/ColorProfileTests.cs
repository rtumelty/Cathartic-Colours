// CC-075.3: the block colours of the shipped profile map every BlockColor and stay apart in OKLab, and so do the
// candidate paint palettes the phone comparison sheet shows (TestSupport.PaintPalettes).
using System;
using Data;
using NUnit.Framework;
using Simulation;
using TestSupport;
using UnityEditor;
using UnityEngine;

namespace ECS.Tests
{
    public class ColorProfileTests
    {
        const string DefaultAssetPath = "Assets/Data/Color Profiles/DefaultColorProfile.asset";

        static ColorProfile LoadShipped()
        {
            var profile = AssetDatabase.LoadAssetAtPath<ColorProfile>(DefaultAssetPath);
            Assert.IsNotNull(profile, $"{DefaultAssetPath} not found");
            return profile;
        }

        static void AssertApart(Func<BlockColor, Color> colourOf, string what)
        {
            for (int i = 0; i < PaintPalettes.Compared.Length; i++)
                for (int j = i + 1; j < PaintPalettes.Compared.Length; j++)
                {
                    var a = PaintPalettes.Compared[i];
                    var b = PaintPalettes.Compared[j];
                    double d = PaintPalettes.Distance(colourOf(a), colourOf(b));
                    Assert.GreaterOrEqual(d, PaintPalettes.MinDistance,
                        $"{what}: {a} and {b} are {d:F3} apart in OKLab, under the minimum {PaintPalettes.MinDistance:F2}.");
                }
            var closest = PaintPalettes.ClosestPair(colourOf);
            TestContext.WriteLine($"{what}: closest pair {closest.First}/{closest.Second} at {closest.Distance:F3}");
        }

        [Test]
        public void ShippedProfile_MapsEveryBlockColor()
        {
            var profile = LoadShipped();
            var so = new SerializedObject(profile);
            var mappings = so.FindProperty("colorMappings");
            var mapped = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < mappings.arraySize; i++)
                mapped.Add(mappings.GetArrayElementAtIndex(i).FindPropertyRelative("blockColor").intValue);
            foreach (BlockColor colour in Enum.GetValues(typeof(BlockColor)))
                Assert.IsTrue(mapped.Contains((int)colour), $"DefaultColorProfile has no mapping for BlockColor.{colour} ({(int)colour}).");
        }

        [Test]
        public void ShippedProfile_ColoursAreFarEnoughApart()
        {
            var profile = LoadShipped();
            AssertApart(profile.GetColor, "Shipped profile");
        }

        [TestCaseSource(typeof(PaintPalettes), nameof(PaintPalettes.All))]
        public void CandidatePalette_ColoursAreFarEnoughApart(PaintPalettes.Candidate candidate)
        {
            AssertApart(c => candidate.Colours[c], $"Candidate {candidate.Name}");
        }

        [Test]
        public void OkLab_KnownValues()
        {
            Assert.AreEqual(0.0, PaintPalettes.Distance(Color.red, Color.red), 1e-9);
            var white = PaintPalettes.ToOkLab(Color.white);
            Assert.AreEqual(1.0, white.L, 1e-3);
            Assert.AreEqual(0.0, white.a, 1e-3);
            Assert.AreEqual(0.0, white.b, 1e-3);
            var red = PaintPalettes.ToOkLab(Color.red); // published value for sRGB red: 0.628, 0.225, 0.126
            Assert.AreEqual(0.628, red.L, 2e-3);
            Assert.AreEqual(0.225, red.a, 2e-3);
            Assert.AreEqual(0.126, red.b, 2e-3);
        }
    }
}
