// CC-075.3: the block colours of the shipped profile map every BlockColor and stay apart in OKLab, and so do the
// candidate paint palettes the phone comparison sheet shows (TestSupport.PaintPalettes).
using System;
using Data;
using NUnit.Framework;
using Simulation;
using TestSupport;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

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

        static readonly ColorScheme[] Schemes = { ColorScheme.Paint, ColorScheme.Light };

        [Test]
        public void ShippedProfile_MapsAndNamesEveryBlockColorInBothSchemes([ValueSource(nameof(Schemes))] ColorScheme scheme)
        {
            var profile = LoadShipped();
            var so = new SerializedObject(profile);
            var mappings = so.FindProperty(scheme == ColorScheme.Paint ? "paintMappings" : "lightMappings");
            Assert.IsNotNull(mappings, $"{scheme} mappings are serialized");
            var names = new System.Collections.Generic.Dictionary<int, string>();
            for (int i = 0; i < mappings.arraySize; i++)
            {
                var element = mappings.GetArrayElementAtIndex(i);
                names[element.FindPropertyRelative("blockColor").intValue] = element.FindPropertyRelative("displayName").stringValue;
            }
            foreach (BlockColor colour in Enum.GetValues(typeof(BlockColor)))
            {
                Assert.IsTrue(names.ContainsKey((int)colour), $"DefaultColorProfile has no {scheme} mapping for BlockColor.{colour} ({(int)colour}).");
                if (colour != BlockColor.None)
                    Assert.IsNotEmpty(names[(int)colour], $"BlockColor.{colour} has no {scheme} name.");
            }
            Assert.AreEqual("", profile.GetName(BlockColor.None, scheme));
        }

        [Test]
        public void ShippedProfile_ColoursAreFarEnoughApart([ValueSource(nameof(Schemes))] ColorScheme scheme)
        {
            var profile = LoadShipped();
            AssertApart(c => profile.GetColor(c, scheme), $"Shipped profile, {scheme}");
        }

        [Test]
        public void ShippedProfile_PaintMapIsCandidateC()
        {
            var profile = LoadShipped();
            foreach (var pair in PaintPalettes.Cc.Colours)
            {
                var actual = profile.GetColor(pair.Key, ColorScheme.Paint);
                Assert.AreEqual(pair.Value.r, actual.r, 1e-6f, $"{pair.Key} red");
                Assert.AreEqual(pair.Value.g, actual.g, 1e-6f, $"{pair.Key} green");
                Assert.AreEqual(pair.Value.b, actual.b, 1e-6f, $"{pair.Key} blue");
                Assert.AreEqual(1f, actual.a, 1e-6f, $"{pair.Key} alpha");
            }
            Assert.AreEqual(Color.white, profile.GetColor(BlockColor.All, ColorScheme.Paint), "Rainbow's fallback is white");
        }

        [Test]
        public void ShippedProfile_NamesTheBlockColoursByScheme()
        {
            var profile = LoadShipped();
            var paint = new[] { "Red", "Yellow", "Orange", "Blue", "Purple", "Green" };
            var light = new[] { "Red", "Green", "Yellow", "Blue", "Magenta", "Cyan" };
            for (int i = 0; i < PaintPalettes.Compared.Length; i++)
            {
                Assert.AreEqual(paint[i], profile.GetName(PaintPalettes.Compared[i], ColorScheme.Paint), $"paint {PaintPalettes.Compared[i]}");
                Assert.AreEqual(light[i], profile.GetName(PaintPalettes.Compared[i], ColorScheme.Light), $"light {PaintPalettes.Compared[i]}");
            }
            Assert.AreEqual("Rainbow", profile.GetName(BlockColor.All, ColorScheme.Paint));
            Assert.AreEqual("Rainbow", profile.GetName(BlockColor.All, ColorScheme.Light));
        }

        [Test]
        public void ShippedProfile_LightMapKeepsTheOldColours()
        {
            // The colours the profile had before CC-075 (its old colorMappings field migrated to lightMappings).
            var profile = LoadShipped();
            Assert.AreEqual(new Color(1f, 0.15f, 0.2f, 1f), profile.GetColor(BlockColor.PrimaryA, ColorScheme.Light));
            Assert.AreEqual(new Color(0.2f, 1f, 0.35f, 1f), profile.GetColor(BlockColor.PrimaryB, ColorScheme.Light));
            Assert.AreEqual(new Color(0.15f, 0.35f, 1f, 1f), profile.GetColor(BlockColor.PrimaryC, ColorScheme.Light));
            Assert.AreEqual(Color.cyan, profile.GetColor(BlockColor.MixBC, ColorScheme.Light));
        }

        [Test]
        public void GetColorAndGetName_FollowTheScheme()
        {
            var profile = Object.Instantiate(LoadShipped());
            try
            {
                Assert.AreEqual(ColorScheme.Paint, profile.Scheme, "a new profile reads the paint map");
                Assert.AreEqual(profile.GetColor(BlockColor.PrimaryB, ColorScheme.Paint), profile.GetColor(BlockColor.PrimaryB));
                Assert.AreEqual("Yellow", profile.GetName(BlockColor.PrimaryB));

                profile.Scheme = ColorScheme.Light;
                Assert.AreEqual(profile.GetColor(BlockColor.PrimaryB, ColorScheme.Light), profile.GetColor(BlockColor.PrimaryB));
                Assert.AreNotEqual(profile.GetColor(BlockColor.PrimaryB, ColorScheme.Paint), profile.GetColor(BlockColor.PrimaryB));
                Assert.AreEqual("Green", profile.GetName(BlockColor.PrimaryB));
            }
            finally
            {
                Object.DestroyImmediate(profile);
            }
        }

        [Test]
        public void CodeDefaults_MatchTheShippedPaintMap()
        {
            var profile = ScriptableObject.CreateInstance<ColorProfile>();
            try
            {
                foreach (var pair in PaintPalettes.Cc.Colours)
                    Assert.AreEqual(pair.Value, profile.GetColor(pair.Key, ColorScheme.Paint), $"{pair.Key}");
                Assert.AreEqual("Orange", profile.GetName(BlockColor.MixAB, ColorScheme.Paint));
                Assert.AreEqual("Cyan", profile.GetName(BlockColor.MixBC, ColorScheme.Light));
            }
            finally
            {
                Object.DestroyImmediate(profile);
            }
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
