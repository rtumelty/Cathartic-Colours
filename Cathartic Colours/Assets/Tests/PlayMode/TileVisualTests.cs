// CC-018.3: every block entity is drawn by exactly one visual, with the shape its colour has in the BoardStyle and
// the width its size has, after a move and after a resume. The indicator is drawn as the ping, not as a tile.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Data;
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
            BlockColor.PrimaryA, BlockColor.PrimaryB, BlockColor.PrimaryC, BlockColor.MixAB, BlockColor.MixAC, BlockColor.MixBC, BlockColor.All,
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
                    bool neutral = block.Color == BlockColor.All || block.Color == BlockColor.None;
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


        // ------------------------------------------------------------------ CC-075.2: the rainbow tile

        [UnityTest]
        public IEnumerator ARainbowTile_HasRainbowOnItsTileAndHalo_AndEveryOtherColourHasNone()
        {
            yield return Driver.ResumeWith(FullBoard(), GameMode.AdvancedColorMerge);
            yield return GameDriver.Frames(2);
            yield return GameDriver.WaitForVisualsIdle();

            int rainbows = 0, others = 0;
            foreach (var visual in PresentationRegistry.ActiveGameRenderer.TileVisuals.Values)
            {
                if (visual.IsIndicator) continue;
                float expected = visual.Colour == BlockColor.All ? 1f : 0f;
                string label = $"{visual.Colour} {visual.Size}";
                Assert.AreEqual(expected, visual.TileProperty("_Rainbow"), $"{label}: the tile's _Rainbow.");
                Assert.AreEqual(expected, visual.HaloProperty("_Rainbow"), $"{label}: the halo's _Rainbow.");
                if (expected > 0f) rainbows++; else others++;
            }
            Assert.AreEqual(3, rainbows, "A Rainbow tile of each size.");
            Assert.AreEqual(Colours.Length * 3 - 3, others);
        }

        [UnityTest]
        public IEnumerator ARainbowTile_KeepsRainbowWhenItFlashesAndDims()
        {
            yield return Driver.ResumeWith(FullBoard(), GameMode.AdvancedColorMerge);
            yield return GameDriver.Frames(2);
            yield return GameDriver.WaitForVisualsIdle();

            var renderer = PresentationRegistry.ActiveGameRenderer;
            var pool = renderer.TilePool;
            var rainbow = renderer.TileVisuals.Values.First(v => !v.IsIndicator && v.Colour == BlockColor.All && v.Size == BlockSize.Large);
            var red = renderer.TileVisuals.Values.First(v => !v.IsIndicator && v.Colour == BlockColor.PrimaryA && v.Size == BlockSize.Large);

            foreach (var visual in new[] { rainbow, red })
            {
                float expected = visual == rainbow ? 1f : 0f;
                pool.SetFlash(visual, 0.6f);
                Assert.AreEqual(0.6f, visual.TileProperty("_Flash"), 1e-4f, visual.Colour + ": the flash is written.");
                Assert.AreEqual(expected, visual.TileProperty("_Rainbow"), visual.Colour + ": the flash keeps _Rainbow.");

                float level = renderer.Style.gameOverTileLevel;
                pool.SetBrightness(visual, level);
                Assert.AreEqual(level * pool.Fade, visual.DrawnBrightness, 1e-4f, visual.Colour + ": dims like every tile.");
                Assert.AreEqual(level * pool.Fade, visual.TileProperty("_Brightness"), 1e-4f);
                Assert.AreEqual(level * pool.Fade, visual.HaloProperty("_Brightness"), 1e-4f, visual.Colour + ": the halo dims too.");
                Assert.AreEqual(expected, visual.TileProperty("_Rainbow"), visual.Colour + ": the dim keeps the tile's _Rainbow.");
                Assert.AreEqual(expected, visual.HaloProperty("_Rainbow"), visual.Colour + ": the dim keeps the halo's _Rainbow.");
                Assert.AreEqual(0.6f, visual.TileProperty("_Flash"), 1e-4f, visual.Colour + ": the dim keeps the flash.");
            }
        }

        [UnityTest]
        public IEnumerator TheWildcardIndicator_StaysTheNeutralPing_NotARainbow()
        {
            yield return Driver.ResumeWith(FullBoard(), GameMode.AdvancedColorMerge);
            yield return GameDriver.Frames(2);
            yield return GameDriver.WaitForVisualsIdle();

            var renderer = PresentationRegistry.ActiveGameRenderer;
            var indicator = renderer.TileVisuals.Values.Single(v => v.IsIndicator);
            Assert.AreEqual(BlockColor.All, indicator.Colour, "The indicator is the wildcard (value 7).");
            Assert.IsNull(indicator.Shape, "No tile shape.");
            Assert.AreEqual(renderer.Style.pingColor, indicator.PingColour, "The neutral ping colour.");
            Assert.IsTrue(TileVisualPool.IsNeutralPing(BlockColor.All));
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

        // CC-075.4: the colour scheme setting restyles the tiles already on the board, on the next frames, with no move.
        [UnityTest]
        public IEnumerator ChangingTheColourScheme_RestylesTheTilesOnTheBoard()
        {
            try
            {
                yield return Driver.ResumeWith(BoardNotation.Build(4, 3, (0, 0, "Ys"), (1, 0, "Rs"), (2, 0, "Bs")), GameMode.AdvancedColorMerge);
                yield return GameDriver.Frames(2);
                yield return GameDriver.WaitForVisualsIdle();
                var renderer = PresentationRegistry.ActiveGameRenderer;
                var yellowTile = renderer.TileVisuals.Values.First(v => !v.IsIndicator && v.Colour == BlockColor.PrimaryB);
                var paint = ColorProfileMap(ColorScheme.Paint);
                var light = ColorProfileMap(ColorScheme.Light);
                Assert.AreEqual(ColorScheme.Paint, GameManager.ColorScheme, "paint is the default");
                AssertSameColour(paint, yellowTile.TileColour, "PrimaryB is drawn yellow in the paint scheme");

                GameManager.SetColorScheme(ColorScheme.Light);
                yield return GameDriver.Frames(2);
                AssertSameColour(light, yellowTile.TileColour, "the same tile is drawn green in the light scheme");
                Assert.AreNotEqual(paint, light);

                GameManager.SetColorScheme(ColorScheme.Paint);
                yield return GameDriver.Frames(2);
                AssertSameColour(paint, yellowTile.TileColour, "and yellow again");
                AssertEveryBlockHasOneMatchingVisual("After the scheme changes");
            }
            finally
            {
                GameManager.SetColorScheme(ColorScheme.Paint);
            }
        }

        static void AssertSameColour(Color expected, Color actual, string message)
        {
            Assert.AreEqual(expected.r, actual.r, 1e-3f, message + " (red)");
            Assert.AreEqual(expected.g, actual.g, 1e-3f, message + " (green)");
            Assert.AreEqual(expected.b, actual.b, 1e-3f, message + " (blue)");
        }

        static Color ColorProfileMap(ColorScheme scheme) =>
            GameManager.ActiveColorProfile.GetColor(BlockColor.PrimaryB, scheme);
    }
}
