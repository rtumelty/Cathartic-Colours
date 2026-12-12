// CC-018.4: the board animates moves (slide, merge, appear, disappear), and once the animations finish every visual
// rests at its block's cell at full size; merged-away visuals go back to the pool. Moves made faster than the
// animations finish the running ones at once, so nothing is left part-way.
using System.Collections;
using System.Linq;
using ECS.Components;
using Gameplay;
using Gameplay.Board;
using NUnit.Framework;
using Simulation;
using TestSupport;
using Unity.Collections;
using UnityEngine;
using UnityEngine.TestTools;

namespace PlayModeTests
{
    public class MotionTests : PlaythroughTest
    {
        internal static void AssertEveryVisualRestsOnItsBlock(string when)
        {
            var renderer = PresentationRegistry.ActiveGameRenderer;
            Assert.IsTrue(renderer.VisualsIdle, $"{when}: nothing is animating.");
            var em = PlayModeTestSupport.EntityManager;
            using var query = em.CreateEntityQuery(typeof(BlockComponent));
            using var entities = query.ToEntityArray(Allocator.Temp);
            using var blocks = query.ToComponentDataArray<BlockComponent>(Allocator.Temp);

            Assert.AreEqual(entities.Length, renderer.TileVisuals.Count, $"{when}: one visual per block.");
            Assert.AreEqual(entities.Length, renderer.TilePool.ActiveCount,
                $"{when}: every visual not drawing a block is back in the pool (none left shrinking or stuck).");
            for (int i = 0; i < entities.Length; i++)
            {
                var block = blocks[i];
                var visual = renderer.TileVisuals[entities[i]];
                string label = $"{when}: {block.Color} {block.Size} at ({block.GridPosition.x}, {block.GridPosition.y})";
                Assert.AreEqual(renderer.CellCentre(block.GridPosition.x, block.GridPosition.y), visual.Position, $"{label}: position.");
                Assert.AreEqual(Vector3.one, visual.AnimationScale, $"{label}: full size.");
                Assert.IsFalse(visual.IsAnimating, label);
                if (!block.IsNextColorIndicator)
                {
                    Assert.AreEqual(block.Size, visual.Size, $"{label}: the look of its size.");
                    Assert.AreEqual(block.Color, visual.Colour, $"{label}: the look of its colour.");
                }
            }
        }

        [UnityTest]
        public IEnumerator AMove_AnimatesThenEveryVisualRestsOnItsCell_AndTheMergedAwayVisualIsReleased()
        {
            // Two Small reds merge (the mover slides into the target), a yellow slides, and the indicator resolves.
            yield return Driver.ResumeWith(BoardNotation.Build(4, 3, (0, 0, "Rs"), (1, 0, "Rs"), (3, 2, "Yl"), (2, 2, "i")), GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            AssertEveryVisualRestsOnItsBlock("Before the move");

            yield return Driver.Move(Direction.Left);
            Assert.AreEqual(1, Driver.MoveCount, "The move was accepted.");
            var renderer = PresentationRegistry.ActiveGameRenderer;
            Assert.IsFalse(renderer.VisualsIdle, "The move animates.");

            yield return GameDriver.WaitForVisualsIdle(1f); // well over the longest animation (about 0.4 s)
            AssertEveryVisualRestsOnItsBlock("After the move");
        }

        [UnityTest, Category("TP_HUD_09")]
        public IEnumerator MovesFasterThanTheAnimations_FinishTheRunningOnesAtOnce_AndLeaveNothingPartWay()
        {
            yield return Driver.StartFromMenu(GameMode.Standard, 5, 5, spawnNextColour: true);
            yield return GameDriver.WaitForVisualsIdle();
            var renderer = PresentationRegistry.ActiveGameRenderer;
            Direction[] directions = { Direction.Left, Direction.Up, Direction.Right, Direction.Down };

            int accepted = 0;
            for (int i = 0; i < 24; i++)
            {
                int before = Driver.MoveCount;
                yield return Driver.Move(directions[i % directions.Length]); // a few frames, much less than one slide
                if (Driver.MoveCount == before)
                    continue;
                accepted++;

                // Every visual is at most one move behind: nothing from an earlier move is still in flight.
                foreach (var visual in renderer.TileVisuals.Values.Where(v => v.IsAnimating))
                    Assert.LessOrEqual(Vector3.Distance(visual.Position, Cell(renderer, visual)), (renderer.cellSize + renderer.cellSpacing) * 1.01f,
                        $"Move {i}: a visual is more than one cell from its block.");
            }
            Assert.Greater(accepted, 4, "Enough moves were accepted to overlap the animations.");

            yield return GameDriver.WaitForVisualsIdle(1f);
            AssertEveryVisualRestsOnItsBlock("After the burst of moves");
        }

        static Vector3 Cell(GameRenderer renderer, TileVisual visual) => renderer.CellCentre(visual.Cell.x, visual.Cell.y);

        [UnityTest]
        public IEnumerator ARestartDuringAnimations_LeavesOnlyTheNewGamesVisuals()
        {
            yield return Driver.ResumeWith(BoardNotation.Build(4, 3, (0, 0, "Rs"), (1, 0, "Rs"), (3, 2, "Yl"), (2, 2, "i")), GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            yield return Driver.Move(Direction.Left);
            var renderer = PresentationRegistry.ActiveGameRenderer;
            Assert.IsFalse(renderer.VisualsIdle, "The move is still animating when the game restarts.");

            renderer.RestartGame();
            yield return GameDriver.Frames(2);
            yield return GameDriver.WaitForVisualsIdle(1f);
            AssertEveryVisualRestsOnItsBlock("After the restart");
        }
    }
}
