using Unity.Mathematics;

namespace Simulation
{
    /// <summary>
    /// How danger is measured (CC-035 D4). Weights are whole-number percentages, so 50 and 50 mean
    /// <c>0.5 × fill + 0.5 × fill × (1 − min(merges, cap) / cap)</c>. Either weight can be 0; fill 100 and merges 0 is
    /// the fill-only curve. The merge term is scaled by fill so that an empty or sparse board, which has few merges
    /// only because it has few blocks, isn't counted as dangerous (CC-035.2 divergence). Part of the colour policy's
    /// settings, never saved.
    /// </summary>
    public struct DangerSettings
    {
        /// <summary>Weight of how full the board is, in percent.</summary>
        public int FillWeight;

        /// <summary>Weight of how few merges are available, in percent.</summary>
        public int MergeWeight;

        /// <summary>
        /// How many available merges count as "plenty": at this many or more the merge term is 0. Values below 1
        /// count as 1.
        /// </summary>
        public int MergeCap;

        public static DangerSettings Default => new DangerSettings { FillWeight = 50, MergeWeight = 50, MergeCap = 4 };
    }

    /// <summary>
    /// How much danger the player is in, as a whole-number percentage 0 to 100, blending how full the board is with
    /// how few merges are available (CC-035 D4). Integer maths only, so Burst and managed code agree (D6). Pure,
    /// unmanaged and Burst-compatible.
    /// </summary>
    public static class BoardDanger
    {
        /// <summary>
        /// <c>fill × (FillWeight + MergeWeight × (cap − min(merges, cap)) / cap)</c> with fill = occupied / cells,
        /// rounded down once and clamped to 0..100. Indicators count as occupied, as they do for game over. 0 on an
        /// empty board; FillWeight + MergeWeight on a full board with no merges.
        /// </summary>
        public static int Percent(in GameRules rules, in BoardState board, in DangerSettings settings)
        {
            int cells = board.Cells.Length;
            int occupied = cells - board.CountEmpty();
            int cap = math.max(1, settings.MergeCap);
            int merges = settings.MergeWeight == 0 ? 0 : math.min(CountAvailableMerges(rules, board), cap);

            long numerator = (long)occupied * ((long)settings.FillWeight * cap + (long)settings.MergeWeight * (cap - merges));
            long denominator = (long)cells * cap;
            return (int)math.clamp(numerator / denominator, 0L, 100L);
        }

        /// <summary>
        /// The number of block pairs a slide could merge now: two blocks in the same row or column with only empty
        /// cells between them, where the mode's merge rule allows either onto the other. Each pair counts once.
        /// Indicators never merge and block the line.
        /// </summary>
        public static int CountAvailableMerges(in GameRules rules, in BoardState board)
        {
            int width = board.Width;
            int height = board.Height;
            int count = 0;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var block = board.Cells[x + y * width];
                    if (block.IsEmpty)
                        continue;

                    // The next block to the right, then the next one up: each pair is seen once, from its lower end.
                    for (int nx = x + 1; nx < width; nx++)
                    {
                        var other = board.Cells[nx + y * width];
                        if (other.IsEmpty)
                            continue;
                        if (Merges(rules, block, other))
                            count++;
                        break;
                    }
                    for (int ny = y + 1; ny < height; ny++)
                    {
                        var other = board.Cells[x + ny * width];
                        if (other.IsEmpty)
                            continue;
                        if (Merges(rules, block, other))
                            count++;
                        break;
                    }
                }
            }
            return count;
        }

        private static bool Merges(in GameRules rules, Block a, Block b) =>
            rules.CanMerge(a, b) || rules.CanMerge(b, a);
    }
}
