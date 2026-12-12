// CC-075.5: the colour-naming help texts are built from the active palette's names, so paint and light both read right.
using Data;
using NUnit.Framework;
using Simulation;
using UnityEditor;

namespace ECS.Tests
{
    public class ColorHelpTextTests
    {
        const string DefaultAssetPath = "Assets/Data/Color Profiles/DefaultColorProfile.asset";

        static ColorProfile LoadShipped()
        {
            var profile = AssetDatabase.LoadAssetAtPath<ColorProfile>(DefaultAssetPath);
            Assert.IsNotNull(profile, $"{DefaultAssetPath} not found");
            return profile;
        }

        static string InGame(GameMode mode, ColorScheme scheme)
        {
            var profile = LoadShipped();
            return ColorHelpText.InGame(mode, scheme, color => profile.GetName(color, scheme));
        }

        static string Menu(GameMode mode, ColorScheme scheme)
        {
            var profile = LoadShipped();
            return ColorHelpText.MenuDescription(mode, scheme, color => profile.GetName(color, scheme));
        }

        [Test]
        public void InGame_ColorMerge_PaintAndLight()
        {
            Assert.AreEqual(
                "Mix colors like paint\n(Red+Yellow=Orange, Red+Blue=Purple, Yellow+Blue=Green)\nMix + its missing color = Rainbow (clears)",
                InGame(GameMode.ColorMerge, ColorScheme.Paint));
            Assert.AreEqual(
                "Mix colors like light\n(Red+Green=Yellow, Red+Blue=Magenta, Green+Blue=Cyan)\nMix + its missing color = Rainbow (clears)",
                InGame(GameMode.ColorMerge, ColorScheme.Light));
        }

        [Test]
        public void InGame_AdvancedColorMerge_NamesRainbowInBothSchemes([Values] ColorScheme scheme)
        {
            Assert.AreEqual(
                "Small same color → Medium\nMedium different colors → Large mix\nLarge mix + its missing Medium color → Rainbow\nRainbow + Rainbow → Clear",
                InGame(GameMode.AdvancedColorMerge, scheme));
        }

        [Test]
        public void InGame_Standard_NamesNoColours([Values] ColorScheme scheme)
        {
            Assert.AreEqual("Merge matching tiles\nSmall → Medium → Large → Clear", InGame(GameMode.Standard, scheme));
        }

        [Test]
        public void Menu_PaintDescriptions()
        {
            Assert.AreEqual("Match color and size to merge.\nSmall → Medium → Large → Clear", Menu(GameMode.Standard, ColorScheme.Paint));
            Assert.AreEqual("Mix colors like paint.\nMix + its missing color = Rainbow (clears)", Menu(GameMode.ColorMerge, ColorScheme.Paint));
            Assert.AreEqual("Merge by size and color.\nBuild up to Rainbow blocks, then clear", Menu(GameMode.AdvancedColorMerge, ColorScheme.Paint));
        }

        [Test]
        public void Menu_ColorMergeSaysLightInTheLightScheme()
        {
            Assert.AreEqual("Mix colors like light.\nMix + its missing color = Rainbow (clears)", Menu(GameMode.ColorMerge, ColorScheme.Light));
            Assert.AreEqual(Menu(GameMode.AdvancedColorMerge, ColorScheme.Paint), Menu(GameMode.AdvancedColorMerge, ColorScheme.Light));
        }

        [Test]
        public void NoTextEverNamesWhiteOrSecondary([Values] ColorScheme scheme, [Values] GameMode mode)
        {
            foreach (var text in new[] { InGame(mode, scheme), Menu(mode, scheme) })
                foreach (var banned in new[] { "White", "Secondary", "secondary" })
                    StringAssert.DoesNotContain(banned, text);
        }
    }
}
