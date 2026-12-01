using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gameplay.Tests
{
    /// <summary>
    /// CC-049: blocks must draw after the grid. The jelly shader is opaque but never writes depth (so the
    /// wobbling spheres aren't clipped by what they touch), which means nothing stops a grid drawn later
    /// from covering a block. With both in the opaque queue the order was up to Unity's sort, and on Android a
    /// resumed game drew every block under its cell. The block material's render queue puts blocks after the grid
    /// (CC-018.2: the grid is one additive quad, set to GameRenderer.GridRenderQueue).
    /// </summary>
    public class BlockRenderOrderTests
    {
        private static Material PrefabMaterial(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, $"{path} not found");
            var renderer = prefab.GetComponent<Renderer>();
            Assert.IsNotNull(renderer, $"{path} has no renderer");
            Assert.IsNotNull(renderer.sharedMaterial, $"{path} has no material");
            return renderer.sharedMaterial;
        }

        [Test]
        public void Blocks_DrawAfterTheGrid()
        {
            var block = PrefabMaterial("Assets/Prefabs/Block.prefab");

            Assert.Greater(block.renderQueue, GameRenderer.GridRenderQueue,
                $"{block.name} (queue {block.renderQueue}) must draw after the grid (queue {GameRenderer.GridRenderQueue})");
        }

        [Test]
        public void Blocks_DrawBeforeTransparentEffects()
        {
            // The merge particles and other transparent effects (queue 3000 and up) still draw over the blocks.
            var block = PrefabMaterial("Assets/Prefabs/Block.prefab");
            Assert.Less(block.renderQueue, (int)UnityEngine.Rendering.RenderQueue.Transparent);
        }

        [Test]
        public void JellyRuntimeCopy_KeepsTheRenderQueue()
        {
            // JellyManager draws blocks with a copy of the material, made with new Material(...).
            var block = PrefabMaterial("Assets/Prefabs/Block.prefab");
            var copy = new Material(block);
            try
            {
                Assert.AreEqual(block.renderQueue, copy.renderQueue);
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }
    }
}
