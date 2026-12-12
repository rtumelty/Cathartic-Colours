// CC-075.1 (ADR-012) named the block colours after paint; CC-075.3 (ADR-013) gave them neutral names, with palette maps
// naming them on screen. The values never changed, so these tests pin each name and each board-notation letter to its
// number, and check that the names describe the mixes the bits make. The notation keeps the paint letters R Y B O P G A
// whatever palette is shown. SimulationAssemblySmokeTests pins the enum values too.
using NUnit.Framework;

namespace Simulation.Tests
{
    public class ColorNamesTests
    {
        [TestCase(BlockColor.PrimaryA, 1)]
        [TestCase(BlockColor.PrimaryB, 2)]
        [TestCase(BlockColor.PrimaryC, 4)]
        [TestCase(BlockColor.MixAB, 3)]
        [TestCase(BlockColor.MixAC, 5)]
        [TestCase(BlockColor.MixBC, 6)]
        [TestCase(BlockColor.All, 7)]
        public void EachNeutralName_IsItsColourNumber(BlockColor colour, int value)
        {
            Assert.AreEqual(value, (int)colour);
        }

        [TestCase('R', 1)]
        [TestCase('Y', 2)]
        [TestCase('B', 4)]
        [TestCase('O', 3)]
        [TestCase('P', 5)]
        [TestCase('G', 6)]
        [TestCase('A', 7)]
        public void EachNotationLetter_IsItsColourNumber(char letter, int value)
        {
            var colour = (BlockColor)value;

            Assert.AreEqual(colour, TestBoards.ParseBlock(letter + "s").Color, "parse");
            Assert.AreEqual(letter, TestBoards.ColorLetter(colour), "format");
            Assert.AreEqual(letter + "m", TestBoards.FormatBlock(Block.Of(colour, BlockSize.Medium)), "round trip");
        }

        [TestCase('Y', 2)]
        [TestCase('R', 1)]
        [TestCase('B', 4)]
        public void ADecidedIndicator_UsesThePrimarysLetter(char letter, int value)
        {
            Assert.AreEqual("i" + letter, TestBoards.FormatBlock(Block.IndicatorOf((BlockColor)value)));
        }

        [Test]
        public void TheLightLetters_AreGone()
        {
            foreach (char old in "CMW")
                Assert.Throws<System.ArgumentException>(() => TestBoards.ParseBlock(old + "s"), $"'{old}' is no longer a colour letter");
        }

        [Test]
        public void TheNames_SayWhichPrimariesMakeEachMix()
        {
            Assert.AreEqual(BlockColor.MixAB, ColorBits.Combine(BlockColor.PrimaryA, BlockColor.PrimaryB), "A + B");
            Assert.AreEqual(BlockColor.MixAC, ColorBits.Combine(BlockColor.PrimaryA, BlockColor.PrimaryC), "A + C");
            Assert.AreEqual(BlockColor.MixBC, ColorBits.Combine(BlockColor.PrimaryB, BlockColor.PrimaryC), "B + C");
            Assert.AreEqual(BlockColor.All, ColorBits.Combine(BlockColor.MixAB, BlockColor.PrimaryC), "AB + C");
            Assert.AreEqual(BlockColor.All, ColorBits.Combine(BlockColor.MixAC, BlockColor.PrimaryB), "AC + B");
            Assert.AreEqual(BlockColor.All, ColorBits.Combine(BlockColor.MixBC, BlockColor.PrimaryA), "BC + A");
        }

        [Test]
        public void PrimaryABC_ArePrimaries_AndMixABACBC_AreMixes()
        {
            Assert.IsTrue(ColorBits.IsPrimary(BlockColor.PrimaryA));
            Assert.IsTrue(ColorBits.IsPrimary(BlockColor.PrimaryB));
            Assert.IsTrue(ColorBits.IsPrimary(BlockColor.PrimaryC));
            Assert.IsTrue(ColorBits.IsSecondary(BlockColor.MixAB));
            Assert.IsTrue(ColorBits.IsSecondary(BlockColor.MixAC));
            Assert.IsTrue(ColorBits.IsSecondary(BlockColor.MixBC));
            Assert.IsFalse(ColorBits.IsPrimary(BlockColor.All) || ColorBits.IsSecondary(BlockColor.All));
        }
    }
}
