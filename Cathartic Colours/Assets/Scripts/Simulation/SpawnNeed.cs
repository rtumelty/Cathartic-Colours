using Unity.Mathematics;

namespace Simulation
{
    /// <summary>Which board blocks count towards a colour's need (CC-035 D3).</summary>
    public enum NeedMeasure : byte
    {
        /// <summary>N2: every block on the board.</summary>
        MergePotential = 0,

        /// <summary>N3: only blocks in the spawn cell's row and column. A stronger, more local help.</summary>
        Local = 1
    }

    /// <summary>How need is measured. Part of the colour policy's settings, never saved.</summary>
    public struct NeedSettings
    {
        public NeedMeasure Measure;

        /// <summary>
        /// How many merges of a colour's Small block with copies of itself to follow, 0 to
        /// <see cref="SpawnNeed.MaxDepth"/> (values outside are clamped). 2 by default.
        /// </summary>
        public int Depth;

        public static NeedSettings Default => new NeedSettings { Measure = NeedMeasure.MergePotential, Depth = 2 };
    }

    /// <summary>
    /// How much the board needs each primary colour, judged by the mode's own merge rule (CC-035 D3).
    /// <para>
    /// For each primary, the chain is its Small block, then what that becomes by merging with a copy of itself, up to
    /// <see cref="NeedSettings.Depth"/> merges (Advanced: Small PrimaryB, Medium PrimaryB; Standard: Small, Medium, Large;
    /// Color Merge: Small only, since a primary doesn't merge with itself). Each board block that isn't empty or an
    /// indicator scores, for each colour, the weight of the nearest chain block that merges with it in either
    /// direction: direct 4, one merge away 2, two away 1. A block scores at most once per colour.
    /// </para>
    /// <para>
    /// Pure, unmanaged and Burst-compatible. One pass over the cells; each cell's score depends only on that cell and
    /// the chains, and the sums are integers, so the loop could become a parallel job without changing any result.
    /// </para>
    /// </summary>
    public static class SpawnNeed
    {
        public const int MaxDepth = 2;

        /// <summary>
        /// The need for (PrimaryA, PrimaryB, PrimaryC). <paramref name="cellIndex"/> is the cell that gets the colour; only
        /// <see cref="NeedMeasure.Local"/> uses it, and with a cell outside the board it counts nothing.
        /// </summary>
        public static int3 Compute(in GameRules rules, in BoardState board, int cellIndex, in NeedSettings settings)
        {
            int depth = math.clamp(settings.Depth, 0, MaxDepth);
            var red = Chain.Of(rules, BlockColor.PrimaryA, depth);
            var yellow = Chain.Of(rules, BlockColor.PrimaryB, depth);
            var blue = Chain.Of(rules, BlockColor.PrimaryC, depth);

            bool local = settings.Measure == NeedMeasure.Local;
            int width = board.Width;
            int cx = 0, cy = 0;
            if (local)
            {
                if (cellIndex < 0 || cellIndex >= board.Cells.Length)
                    return int3.zero;
                cx = cellIndex % width;
                cy = cellIndex / width;
            }

            int3 need = int3.zero;
            for (int i = 0; i < board.Cells.Length; i++)
            {
                if (local && (i == cellIndex || (i % width != cx && i / width != cy)))
                    continue;

                var block = board.Cells[i];
                if (block.IsEmpty || block.IsIndicator)
                    continue;

                need.x += red.WeightFor(rules, block);
                need.y += yellow.WeightFor(rules, block);
                need.z += blue.WeightFor(rules, block);
            }
            return need;
        }

        /// <summary>A primary's merge chain: up to three blocks, fixed fields so it stays unmanaged.</summary>
        private struct Chain
        {
            private Block b0, b1, b2;
            private int length;

            public static Chain Of(in GameRules rules, BlockColor primary, int depth)
            {
                var chain = new Chain { b0 = Block.Of(primary, BlockSize.Small), length = 1 };
                var current = chain.b0;
                while (chain.length <= depth)
                {
                    if (!rules.CanMerge(current, current))
                        break;
                    var result = rules.MergeBlocks(current, current);
                    if (result.DestroysBoth || result.Size == BlockSize.None)
                        break;
                    current = Block.Of(result.Color, result.Size);
                    if (chain.length == 1) chain.b1 = current;
                    else chain.b2 = current;
                    chain.length++;
                }
                return chain;
            }

            /// <summary>4, 2 or 1 for the nearest chain block that merges with <paramref name="block"/> either way; 0 if none.</summary>
            public int WeightFor(in GameRules rules, Block block)
            {
                if (Merges(rules, b0, block)) return 4;
                if (length > 1 && Merges(rules, b1, block)) return 2;
                if (length > 2 && Merges(rules, b2, block)) return 1;
                return 0;
            }

            private static bool Merges(in GameRules rules, Block a, Block b) =>
                rules.CanMerge(a, b) || rules.CanMerge(b, a);
        }
    }
}
