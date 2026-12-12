using System;
using System.Collections.Generic;
using Data;
using Gameplay.Board;
using NUnit.Framework;
using Simulation;
using UnityEditor;
using UnityEngine;

namespace Gameplay.Tests
{
    /// <summary>CC-018.3: the board style gives every colour its own shape, and the indicator has an outline no tile uses.</summary>
    public class BoardStyleTests
    {
        const string StylePath = "Assets/Data/Board Styles/DefaultBoardStyle.asset";

        static readonly BlockColor[] BlockColours =
        {
            BlockColor.PrimaryA, BlockColor.PrimaryB, BlockColor.PrimaryC, BlockColor.MixAB, BlockColor.MixAC, BlockColor.MixBC, BlockColor.All,
        };

        static BoardStyle Asset()
        {
            var style = AssetDatabase.LoadAssetAtPath<BoardStyle>(StylePath);
            Assert.IsNotNull(style, $"{StylePath} not found");
            return style;
        }

        [Test]
        public void EveryColour_HasAShape_AndNoTwoColoursShareOne_InTheDefaultAsset()
        {
            var style = Asset();
            var owner = new Dictionary<TileShape, BlockColor>();
            foreach (var colour in BlockColours)
            {
                var shape = style.ShapeFor(colour);
                Assert.IsTrue(Enum.IsDefined(typeof(TileShape), shape), $"{colour} has a shape");
                Assert.IsFalse(owner.TryGetValue(shape, out var other), $"{colour} and {other} both use {shape}");
                owner[shape] = colour;
            }
        }

        // CC-075.1 (ADR-012): the shape fields were renamed with the colours, and the asset's keys rewritten by hand.
        // Each colour number must keep the shape it had before (checked by number, so a name mix-up can't hide it).
        [TestCase(1, TileShape.Circle)]
        [TestCase(2, TileShape.Triangle)]
        [TestCase(4, TileShape.Square)]
        [TestCase(3, TileShape.Star)]
        [TestCase(5, TileShape.Plus)]
        [TestCase(6, TileShape.Diamond)]
        [TestCase(7, TileShape.Hexagon)]
        public void TheDefaultAsset_KeepsEachColourNumbersShape(int value, TileShape shape)
        {
            Assert.AreEqual(shape, Asset().ShapeFor((BlockColor)value));
        }

        [Test]
        public void TheCodeDefaults_GiveEveryColourItsOwnShape()
        {
            var style = ScriptableObject.CreateInstance<BoardStyle>();
            try
            {
                var seen = new HashSet<TileShape>();
                foreach (var colour in BlockColours)
                    Assert.IsTrue(seen.Add(style.ShapeFor(colour)), $"{colour}'s default shape is used twice");
                Assert.AreEqual(TileShape.Circle, style.ShapeFor(BlockColor.PrimaryA));
                Assert.AreEqual(TileShape.Triangle, style.ShapeFor(BlockColor.PrimaryB));
                Assert.AreEqual(TileShape.Square, style.ShapeFor(BlockColor.PrimaryC));
                Assert.AreEqual(TileShape.Star, style.ShapeFor(BlockColor.MixAB));
                Assert.AreEqual(TileShape.Plus, style.ShapeFor(BlockColor.MixAC));
                Assert.AreEqual(TileShape.Diamond, style.ShapeFor(BlockColor.MixBC));
                Assert.AreEqual(TileShape.Hexagon, style.ShapeFor(BlockColor.All));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(style);
            }
        }

        [Test]
        public void TheAsset_MatchesTheCodeDefaults()
        {
            // The asset holds the values chosen in ADR-008; a new BoardStyle starts with the same ones.
            var asset = Asset();
            var defaults = ScriptableObject.CreateInstance<BoardStyle>();
            try
            {
                foreach (var colour in BlockColours)
                    Assert.AreEqual(defaults.ShapeFor(colour), asset.ShapeFor(colour), colour.ToString());
                foreach (var size in new[] { BlockSize.Small, BlockSize.Medium, BlockSize.Large })
                    Assert.AreEqual(JsonUtility.ToJson(defaults.StyleFor(size)), JsonUtility.ToJson(asset.StyleFor(size)), size.ToString());
                Assert.AreEqual(defaults.tileBevel, asset.tileBevel);
                Assert.AreEqual(defaults.tileDepth, asset.tileDepth);
                Assert.AreEqual(defaults.tilePulseHz, asset.tilePulseHz);
                Assert.AreEqual(defaults.tilePulseDepth, asset.tilePulseDepth);
                Assert.AreEqual(defaults.pingPulseHz, asset.pingPulseHz);
                Assert.AreEqual(defaults.pingRingSpeed, asset.pingRingSpeed);
                Assert.AreEqual(defaults.pingReach, asset.pingReach);
                Assert.AreEqual(defaults.pingQuadCells, asset.pingQuadCells);
                Assert.AreEqual(defaults.pingRevealSeconds, asset.pingRevealSeconds);
                Assert.AreEqual(defaults.cascadeStepSeconds, asset.cascadeStepSeconds);
                Assert.AreEqual(defaults.cascadeCapSeconds, asset.cascadeCapSeconds);
                Assert.AreEqual(defaults.keyLightEuler, asset.keyLightEuler);
                Assert.AreEqual(defaults.keyLightIntensity, asset.keyLightIntensity);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(defaults);
            }
        }

        [Test]
        public void TheAsset_ReferencesEveryShader()
        {
            var style = Asset();
            Assert.IsNotNull(style.tileShader, "tile shader");
            Assert.IsNotNull(style.haloShader, "halo shader");
            Assert.IsNotNull(style.pingShader, "ping shader");
            Assert.IsNotNull(style.gridShader, "grid shader");
            Assert.IsNotNull(style.backgroundShader, "background shader");
        }

        [Test]
        public void SizeStyles_GetBiggerAndThickerWithSize()
        {
            var style = Asset();
            Assert.Less(style.smallTile.scale, style.mediumTile.scale);
            Assert.Less(style.mediumTile.scale, style.largeTile.scale);
            Assert.Less(style.smallTile.depthMultiplier, style.mediumTile.depthMultiplier);
            Assert.Less(style.mediumTile.depthMultiplier, style.largeTile.depthMultiplier);
            Assert.AreEqual(style.smallTile.scale, style.StyleFor(BlockSize.None).scale, "None counts as Small");
        }

        // ---------------------------------------------------------------- the indicator's outline

        [Test]
        public void IndicatorOutline_IsCounterClockwiseAndFitsTheCell()
        {
            var points = TileOutlines.IndicatorOutline();
            Assert.GreaterOrEqual(points.Length, 3);
            Assert.LessOrEqual(points.Length, 48, "the ping shader's outline array holds 48 points");

            float area = 0f;
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 a = points[i], b = points[(i + 1) % points.Length];
                area += a.x * b.y - b.x * a.y;
                Assert.LessOrEqual(Mathf.Abs(a.x), 0.5f + 1e-4f);
                Assert.LessOrEqual(Mathf.Abs(a.y), 0.5f + 1e-4f);
            }
            Assert.Greater(area, 0f, "counter-clockwise");
        }

        [Test]
        public void IndicatorOutline_IsClosedAndStarShapedAroundTheCentre()
        {
            var points = TileOutlines.IndicatorOutline();
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 a = points[i], b = points[(i + 1) % points.Length];
                Assert.Greater(Vector2.Distance(a, b), 1e-4f, $"points {i} and {(i + 1) % points.Length} are the same (a degenerate edge)");
                // Every edge turns left of the centre: the centre is inside, and a fan from it fills the shape.
                Assert.Greater(a.x * b.y - b.x * a.y, 0f, $"edge {i} runs counter-clockwise round the centre");
            }
        }

        [Test]
        public void IndicatorOutline_DiffersFromEveryTileOutline()
        {
            var indicator = TileOutlines.IndicatorOutline();
            foreach (TileShape shape in Enum.GetValues(typeof(TileShape)))
            {
                var outline = TileOutlines.For(shape);
                bool same = outline.Length == indicator.Length;
                for (int i = 0; same && i < outline.Length; i++)
                    same = Vector2.Distance(outline[i], indicator[i]) < 1e-4f;
                Assert.IsFalse(same, $"the indicator's outline equals {shape}'s");
                Assert.AreNotEqual(TileOutlines.CornerCount(shape), indicator.Length, $"{shape} has as many points as the indicator's outline");
            }
        }
    }
}
