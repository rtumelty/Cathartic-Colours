// CC-018.3: every block entity is drawn by exactly one visual, with the shape its colour has in the BoardStyle and
// the width its size has, after a move and after a resume. The indicator is drawn as the ping, not as a tile.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ECS.Components;
using Gameplay;
using Gameplay.Board;
using NUnit.Framework;
using Simulation;
using TestSupport;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.TestTools;

namespace PlayModeTests
{
    public class TileVisualTests : PlaythroughTest
    {
        static readonly BlockColor[] Colours =
        {
            BlockColor.Red, BlockColor.Yellow, BlockColor.Blue, BlockColor.Orange, BlockColor.Purple, BlockColor.Green, BlockColor.Rainbow,
        };

        void AssertEveryBlockHasOneMatchingVisual(string when)
        {
            var renderer = PresentationRegistry.ActiveGameRenderer;
            var style = renderer.Style;
            var em = PlayModeTestSupport.EntityManager;
            using var query = em.CreateEntityQuery(typeof(BlockComponent));
            using var entities = query.ToEntityArray(Allocator.Temp);
            using var blocks = query.ToComponentDataArray<BlockComponent>(Allocator.Temp);

            Assert.AreEqual(entities.Length, renderer.TileVisuals.Count, $"{when}: one visual per block entity.");
            Assert.AreEqual(entities.Length, renderer.BlockVisualCount);
            int drawn = Object.FindObjectsByType<GameObject>().Count(g => g.name == TileVisualPool.TileObjectName);
            Assert.AreEqual(entities.Length, drawn, $"{when}: as many active tile objects as blocks (none left over from earlier moves).");

            var seen = new HashSet<TileVisual>();
            for (int i = 0; i < entities.Length; i++)
            {
                var block = blocks[i];
                string label = $"{when}: {block.Color} {block.Size} at ({block.GridPosition.x}, {block.GridPosition.y})";
                Assert.IsTrue(renderer.TileVisuals.TryGetValue(entities[i], out var visual), $"{label} has a visual.");
                Assert.IsTrue(seen.Add(visual), $"{label} shares its visual with another block.");
                Assert.IsTrue(visual.IsActive, label);
                Assert.AreEqual(block.IsNextColorIndicator, visual.IsIndicator, $"{label}: indicator or tile.");
                Assert.AreEqual(renderer.CellCentre(block.GridPosition.x, block.GridPosition.y), visual.Position, $"{label}: position.");

                if (block.IsNextColorIndicator)
                {
                    // CC-007: the ping shows the incoming tile's shape and colour; a wildcard (Rainbow) stays neutral.
                    bool neutral = block.Color == BlockColor.Rainbow || block.Color == BlockColor.None;
                    Assert.AreEqual(block.Color, visual.Colour, $"{label}: the indicator's colour.");
                    if (neutral)
                    {
                        Assert.IsNull(visual.Shape, $"{label}: a wildcard indicator shows no tile shape.");
                        Assert.AreEqual(style.pingColor, visual.PingColour, $"{label}: a wildcard ping is neutral.");
                    }
                    else
                    {
                        Assert.AreEqual(style.ShapeFor(block.Color), visual.Shape, $"{label}: the ping shows the tile's shape.");
                        Assert.AreNotEqual(style.pingColor, visual.PingColour, $"{label}: the ping shows the tile's colour.");
                    }
                    continue;
                }

                var shape = style.ShapeFor(block.Color);
                Assert.AreEqual(shape, visual.Shape, $"{label}: shape.");
                Assert.AreEqual(block.Color, visual.Colour, label);
                Assert.AreEqual(block.Size, visual.Size, label);
                Assert.AreSame(renderer.TilePool.MeshFor(shape), visual.Mesh, $"{label}: mesh of the shape.");
                Assert.AreEqual(style.StyleFor(block.Size).scale * renderer.cellSize, visual.Width, 1e-4f, $"{label}: width of the size.");
            }
        }

        static string FullBoard()
        {
            var cells = new List<(int x, int y, string token)>();
            string[] sizes = { "l", "m", "s" };
            for (int row = 0; row < sizes.Length; row++)
                for (int column = 0; column < Colours.Length; column++)
                    cells.Add((column, row, BoardNotation.ColorLetter(Colours[column]) + sizes[row]));
            cells.Add((3, 3, "i"));
            return BoardNotation.Build(Colours.Length, 4, cells.ToArray());
        }

        [UnityTest, Category("TP_HUD_08")]
        public IEnumerator AfterAResume_EveryColourAndSizeHasItsOwnVisual()
        {
            yield return Driver.ResumeWith(FullBoard(), GameMode.AdvancedColorMerge);
            yield return GameDriver.Frames(2);
            yield return GameDriver.WaitForVisualsIdle(); // CC-018.4: slides, merges and appears finish first

            AssertEveryBlockHasOneMatchingVisual("After the resume");
            var renderer = PresentationRegistry.ActiveGameRenderer;
            var meshes = renderer.TileVisuals.Values.Where(v => !v.IsIndicator).Select(v => v.Mesh).Distinct().Count();
            Assert.AreEqual(Colours.Length, meshes, "Seven colours, seven different shapes on the board.");
            yield return Driver.Screenshot("CC-018.3-resume");
        }

        [UnityTest]
        public IEnumerator AfterAMove_AMergedPairIsOneTileAndTheOldVisualIsReleased()
        {
            yield return Driver.ResumeWith(BoardNotation.Build(4, 3, (0, 0, "Rs"), (1, 0, "Rs"), (3, 2, "Yl"), (2, 2, "i")), GameMode.Standard);
            yield return GameDriver.Frames(2);
            yield return GameDriver.WaitForVisualsIdle(); // CC-018.4: slides, merges and appears finish first
            AssertEveryBlockHasOneMatchingVisual("Before the move");
            int visualsBefore = PresentationRegistry.ActiveGameRenderer.TilePool.TotalCount;

            yield return Driver.Move(Direction.Left);
            yield return GameDriver.Frames(2);
            yield return GameDriver.WaitForVisualsIdle(); // CC-018.4: slides, merges and appears finish first

            Assert.AreEqual(1, Driver.MoveCount, "The move was accepted.");
            AssertEveryBlockHasOneMatchingVisual("After the move");
            // Since CC-018.4 the merged-away visual is still shrinking when the new indicator appears, so the pool may
            // make one more visual the first time; after that it is reused.
            Assert.LessOrEqual(PresentationRegistry.ActiveGameRenderer.TilePool.TotalCount, visualsBefore + 1,
                "A move makes at most one new visual: the rest come from the pool.");
            yield return Driver.Screenshot("CC-018.3-move");
        }

        [UnityTest]
        public IEnumerator AfterANewGameAndARestart_TheIndicatorIsDrawnAsThePingAndVisualsAreReused()
        {
            yield return Driver.StartFromMenu(GameMode.Standard, 5, 5, spawnNextColour: true);
            yield return GameDriver.Frames(2);
            yield return GameDriver.WaitForVisualsIdle(); // CC-018.4: slides, merges and appears finish first
            AssertEveryBlockHasOneMatchingVisual("At the start");
            var renderer = PresentationRegistry.ActiveGameRenderer;
            // The starting indicator resolves on its own (CC-061): a block and the next indicator.
            Assert.AreEqual(2, renderer.TileVisuals.Count, "the resolved block and the next indicator");
            Assert.AreEqual(1, renderer.TileVisuals.Values.Count(v => v.IsIndicator), "one of them is the indicator");
            int made = renderer.TilePool.TotalCount;

            renderer.RestartGame();
            yield return GameDriver.Frames(5);
            yield return GameDriver.WaitForVisualsIdle();

            AssertEveryBlockHasOneMatchingVisual("After the restart");
            Assert.AreEqual(made, renderer.TilePool.TotalCount, "A restart reuses the pooled visuals.");
        }
    }
}
