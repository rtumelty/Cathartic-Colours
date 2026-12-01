// CC-018.5: the start delay of each tile in a cascade (many tiles appearing with no move). A diagonal sweep from the
// bottom-left cell, and the whole cascade, including the last tile's appear, ends within the cap on any board size.
using Gameplay.Board;
using NUnit.Framework;

namespace Gameplay.Tests
{
    public class CascadeTimingTests
    {
        const float Step = 0.025f, Cap = 0.6f, Appear = 0.25f;

        static float Delay(int x, int y, int w, int h) => CascadeTiming.Delay(x, y, w, h, Step, Cap, Appear);

        static readonly int[] Sizes = { 3, 4, 5, 6, 7, 8 };

        [Test]
        public void TheBottomLeftCell_StartsAtOnce([ValueSource(nameof(Sizes))] int w, [ValueSource(nameof(Sizes))] int h)
        {
            Assert.AreEqual(0f, Delay(0, 0, w, h));
        }

        [Test]
        public void ACellFurtherAlongTheDiagonal_NeverStartsEarlier([ValueSource(nameof(Sizes))] int w, [ValueSource(nameof(Sizes))] int h)
        {
            for (int ax = 0; ax < w; ax++)
                for (int ay = 0; ay < h; ay++)
                    for (int bx = 0; bx < w; bx++)
                        for (int by = 0; by < h; by++)
                        {
                            float a = Delay(ax, ay, w, h), b = Delay(bx, by, w, h);
                            if (ax + ay == bx + by)
                                Assert.AreEqual(a, b, 1e-6f, $"({ax},{ay}) and ({bx},{by}) share a diagonal on {w}x{h}.");
                            else if (ax + ay < bx + by)
                                Assert.Less(a, b, $"({ax},{ay}) before ({bx},{by}) on {w}x{h}.");
                        }
        }

        [Test]
        public void TheWholeCascadeEndsWithinTheCap_OnEveryBoardSize([ValueSource(nameof(Sizes))] int w, [ValueSource(nameof(Sizes))] int h)
        {
            float last = Delay(w - 1, h - 1, w, h);
            Assert.LessOrEqual(last + Appear, Cap + 1e-5f, $"{w}x{h}: last tile starts at {last}.");
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                    Assert.LessOrEqual(Delay(x, y, w, h), last + 1e-6f);
        }

        [Test]
        public void ASmallBoard_KeepsTheWantedStep()
        {
            Assert.AreEqual(Step, Delay(1, 0, 3, 3), 1e-6f);
            Assert.AreEqual(4 * Step, Delay(2, 2, 3, 3), 1e-6f);
        }

        [Test]
        public void ABigBoard_ShortensTheStepToFitTheCap()
        {
            // 8x8 has 14 diagonals after the first, so 14 * 0.025 = 0.35 would end at 0.6 exactly; 16x16 must shorten.
            Assert.Less(CascadeTiming.Step(16, 16, Step, Cap, Appear), Step);
            Assert.LessOrEqual(Delay(15, 15, 16, 16) + Appear, Cap + 1e-5f);
        }

        [Test]
        public void NonSquareBoards_StayWithinTheCap()
        {
            foreach (var (w, h) in new[] { (3, 8), (8, 3), (2, 12), (12, 2), (1, 20), (20, 1), (5, 7) })
                Assert.LessOrEqual(Delay(w - 1, h - 1, w, h) + Appear, Cap + 1e-5f, $"{w}x{h}");
        }

        [Test]
        public void AOneByOneBoard_HasNoDelay()
        {
            Assert.AreEqual(0f, CascadeTiming.Step(1, 1, Step, Cap, Appear));
            Assert.AreEqual(0f, Delay(0, 0, 1, 1));
        }

        [Test]
        public void ACapShorterThanTheAppear_StartsEveryTileTogether()
        {
            Assert.AreEqual(0f, CascadeTiming.Step(8, 8, Step, 0.1f, Appear));
            Assert.AreEqual(0f, CascadeTiming.Delay(7, 7, 8, 8, Step, 0.1f, Appear));
        }

        [Test]
        public void AZeroStep_StartsEveryTileTogether()
        {
            Assert.AreEqual(0f, CascadeTiming.Delay(7, 7, 8, 8, 0f, Cap, Appear));
        }
    }
}
