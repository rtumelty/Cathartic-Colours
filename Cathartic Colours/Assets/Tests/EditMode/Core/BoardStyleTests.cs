// CC-018.2: the BoardStyle defaults are sane, and the default asset loads with both shaders set.
using Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ECS.Tests
{
    public class BoardStyleTests
    {
        const string DefaultAssetPath = "Assets/Data/Board Styles/DefaultBoardStyle.asset";

        static void AssertSane(BoardStyle style)
        {
            Assert.GreaterOrEqual(style.gridLineWidth, 0f);
            Assert.Greater(style.gridGlowWidth, 0f, "The glow falloff divides by this.");
            Assert.GreaterOrEqual(style.gridGlowIntensity, 0f);
            Assert.GreaterOrEqual(style.bloomIntensity, 0f);
            Assert.GreaterOrEqual(style.bloomThreshold, 0f);
            Assert.That(style.bloomScatter, Is.InRange(0f, 1f));
            Assert.That(style.backgroundVignette, Is.InRange(0f, 1f));
        }

        [Test]
        public void CodeDefaults_AreSane()
        {
            var style = ScriptableObject.CreateInstance<BoardStyle>();
            try { AssertSane(style); }
            finally { Object.DestroyImmediate(style); }
        }

        [Test]
        public void DefaultAsset_LoadsWithBothShadersAndSaneValues()
        {
            var style = AssetDatabase.LoadAssetAtPath<BoardStyle>(DefaultAssetPath);
            Assert.IsNotNull(style, $"{DefaultAssetPath} not found");
            Assert.IsNotNull(style.gridShader, "gridShader");
            Assert.IsNotNull(style.backgroundShader, "backgroundShader");
            Assert.AreEqual("CatharticColours/NeonGrid", style.gridShader.name);
            Assert.AreEqual("CatharticColours/NeonBackground", style.backgroundShader.name);
            AssertSane(style);
        }
    }
}
