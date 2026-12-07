// The greedy bot of the spawn tuning tool (CC-035.4): plays the pure simulation by taking the move with the most merges.
using Unity.Collections;
using Unity.Mathematics;
using Random = Unity.Mathematics.Random;

namespace Simulation.Tests
{
    /// <summary>
    /// Picks the direction with the most merges among the directions in which a block slides or merges. Each
    /// direction is tried on a copy of the board with a copy of the game's random state, so trying never consumes
    /// a real draw. Ties are broken with the bot's own random state (one draw, only when several directions tie), so
    /// a game is deterministic for its seed.
    /// </summary>
    internal static class GreedyBot
    {
        /// <summary>The four directions, in the same order as the recorded games try them.</summary>
        public static readonly int2[] Directions = { new int2(1, 0), new int2(-1, 0), new int2(0, 1), new int2(0, -1) };

        /// <summary>Chooses a direction. False when no direction moves or merges anything.</summary>
        public static bool TryChoose(in GameRules rules, in BoardState board, Random gameRandom, ref Random botRandom,
            NativeList<SimEvent> scratchEvents, out int2 direction)
        {
            direction = default;
            var best = new int[Directions.Length];
            int bestCount = 0;
            int bestMerges = -1;

            for (int d = 0; d < Directions.Length; d++)
            {
                var trial = board.Clone(Allocator.Temp);
                var trialRandom = gameRandom;
                scratchEvents.Clear();
                BoardSimulation.Step(ref trial, Directions[d], rules, ref trialRandom, scratchEvents);
                trial.Dispose();

                bool valid = false;
                int merges = 0;
                for (int e = 0; e < scratchEvents.Length; e++)
                {
                    var type = scratchEvents[e].Type;
                    if (type == SimEventType.Merged)
                    {
                        valid = true;
                        merges++;
                    }
                    else if (type == SimEventType.Moved)
                        valid = true;
                }
                if (!valid)
                    continue;

                if (merges > bestMerges)
                {
                    bestMerges = merges;
                    bestCount = 0;
                }
                if (merges == bestMerges)
                    best[bestCount++] = d;
            }

            if (bestCount == 0)
                return false;
            int pick = bestCount == 1 ? 0 : botRandom.NextInt(0, bestCount);
            direction = Directions[best[pick]];
            return true;
        }
    }
}
