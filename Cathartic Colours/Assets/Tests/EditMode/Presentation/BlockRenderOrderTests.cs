using Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gameplay.Tests
{
    /// <summary>
    /// The draw order of the board (CC-049, rewritten in CC-018.3). The old blocks (the jelly shader) were opaque
    /// but never wrote depth, so the order against the grid was a render-queue trick (CC-049). Tiles are now real
    /// opaque meshes that write depth, in the opaque queue. The grid, the halos and the indicator are additive
    /// quads that come after them: the grid's own queue is "Transparent-10", and it tests depth, so a tile in front
    /// hides the grid's glow instead of being covered by it. The merge particles (transparent) still draw over all.
    /// </summary>
    public class BlockRenderOrderTests
    {
        const string StylePath = "Assets/Data/Board Styles/DefaultBoardStyle.asset";

        BoardStyle style;
        Material tile, grid, halo, ping;

        [SetUp]
        public void SetUp()
        {
            style = AssetDatabase.LoadAssetAtPath<BoardStyle>(StylePath);
            Assert.IsNotNull(style, $"{StylePath} not found");
            tile = new Material(style.tileShader);
            grid = new Material(style.gridShader);
            halo = new Material(style.haloShader);
            ping = new Material(style.pingShader);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var material in new[] { tile, grid, halo, ping })
                if (material != null) Object.DestroyImmediate(material);
        }

        [Test]
        public void Tiles_AreOpaqueAndDrawBeforeEverythingAdditive()
        {
            Assert.AreEqual("Opaque", tile.GetTag("RenderType", false), "the tile shader is opaque, so it writes depth");
            Assert.LessOrEqual(tile.renderQueue, (int)RenderQueue.GeometryLast, $"tiles (queue {tile.renderQueue}) are in the opaque queue");
            Assert.Greater(grid.renderQueue, tile.renderQueue, "the grid draws after the tiles, so they hide its glow");
        }

        [Test]
        public void GridHalosAndIndicator_DrawAfterTheOpaqueTiles()
        {
            foreach (var material in new[] { grid, halo, ping })
                Assert.Greater(material.renderQueue, (int)RenderQueue.GeometryLast, $"{material.shader.name} (queue {material.renderQueue}) draws after the opaque queue");
        }

        [Test]
        public void Tiles_DrawBeforeTransparentEffects()
        {
            // The merge particles and other transparent effects (queue 3000 and up) still draw over the tiles.
            Assert.Less(tile.renderQueue, (int)RenderQueue.Transparent);
        }
    }
}
