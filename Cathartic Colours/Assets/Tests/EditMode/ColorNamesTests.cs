// CC-075.1 (ADR-012): the block colours are named after paint, not light. The values didn't change, so these tests pin
// each name and each board-notation letter to its number (Green moved from 2 to 6 in the rename, the easy mistake),
// and check that the names describe the mixes the bits make. SimulationAssemblySmokeTests pins the enum values too.
using NUnit.Framework;

namespace Simulation.Tests
{
    public class ColorNamesTests
    {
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
        public void ThePaintNames_DescribeTheMixesTheBitsMake()
        {
            Assert.AreEqual(BlockColor.Orange, ColorBits.Combine(BlockColor.Red, BlockColor.Yellow), "Red + Yellow");
            Assert.AreEqual(BlockColor.Purple, ColorBits.Combine(BlockColor.Red, BlockColor.Blue), "Red + Blue");
            Assert.AreEqual(BlockColor.Green, ColorBits.Combine(BlockColor.Yellow, BlockColor.Blue), "Yellow + Blue");
            Assert.AreEqual(BlockColor.Rainbow, ColorBits.Combine(BlockColor.Orange, BlockColor.Blue), "Orange + Blue");
            Assert.AreEqual(BlockColor.Rainbow, ColorBits.Combine(BlockColor.Purple, BlockColor.Yellow), "Purple + Yellow");
            Assert.AreEqual(BlockColor.Rainbow, ColorBits.Combine(BlockColor.Green, BlockColor.Red), "Green + Red");
        }

        [Test]
        public void ThePrimaries_AreRedYellowBlue_AndTheMixesOrangePurpleGreen()
        {
            Assert.IsTrue(ColorBits.IsPrimary(BlockColor.Red));
            Assert.IsTrue(ColorBits.IsPrimary(BlockColor.Yellow));
            Assert.IsTrue(ColorBits.IsPrimary(BlockColor.Blue));
            Assert.IsTrue(ColorBits.IsSecondary(BlockColor.Orange));
            Assert.IsTrue(ColorBits.IsSecondary(BlockColor.Purple));
            Assert.IsTrue(ColorBits.IsSecondary(BlockColor.Green));
            Assert.IsFalse(ColorBits.IsPrimary(BlockColor.Rainbow) || ColorBits.IsSecondary(BlockColor.Rainbow));
        }
    }
}
