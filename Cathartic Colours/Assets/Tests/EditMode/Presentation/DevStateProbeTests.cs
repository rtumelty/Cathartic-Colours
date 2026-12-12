// EditMode tests for the development-build state probe (CC-047.3): the board notation, the game readout from an ECS
// world, the UI element list, and the request/answer files. The probe itself only exists in development builds and
// the editor; ReleaseBuildProbeTests checks that release builds leave it out.
using System.Collections.Generic;
using System.IO;
using ECS.Components;
using Gameplay.Dev;
using NUnit.Framework;
using Simulation;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Gameplay.Tests
{
    public class DevStateProbeTests
    {
        static BlockComponent B(BlockColor color, BlockSize size, int x, int y) =>
            new BlockComponent { Color = color, Size = size, GridPosition = new int2(x, y) };

        static BlockComponent Indicator(int x, int y) =>
            new BlockComponent { Color = BlockColor.All, Size = BlockSize.Small, GridPosition = new int2(x, y), IsNextColorIndicator = true };

        // CC-069: on Android 17 the app doesn't see files adb's shell user writes in its external folder, so an Android
        // player keeps the probe in its internal files folder (reached with run-as); everything else is unchanged.
        [Test]
        public void ResolveBaseFolder_AndroidPlayer_UsesTheInternalFilesFolder()
        {
            string folder = DevStateProbe.ResolveBaseFolder(false, RuntimePlatform.Android, "/storage/emulated/0/Android/data/p/files", () => "/data/user/0/p/files");
            Assert.AreEqual("/data/user/0/p/files", folder);
        }

        [Test]
        public void ResolveBaseFolder_EditorAndOtherPlayers_UsePersistentDataPath()
        {
            Assert.AreEqual("pdp", DevStateProbe.ResolveBaseFolder(true, RuntimePlatform.Android, "pdp", () => "/data/user/0/p/files"), "editor with Android target");
            Assert.AreEqual("pdp", DevStateProbe.ResolveBaseFolder(true, RuntimePlatform.WindowsEditor, "pdp", () => "x"), "editor");
            Assert.AreEqual("pdp", DevStateProbe.ResolveBaseFolder(false, RuntimePlatform.WindowsPlayer, "pdp", () => "x"), "desktop player");
        }

        [Test]
        public void ResolveBaseFolder_AndroidPlayerWithoutTheInternalFolder_FallsBackToPersistentDataPath()
        {
            Assert.AreEqual("pdp", DevStateProbe.ResolveBaseFolder(false, RuntimePlatform.Android, "pdp", () => null), "no folder");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("CC-PROBE can't read the internal files folder"));
            Assert.AreEqual("pdp", DevStateProbe.ResolveBaseFolder(false, RuntimePlatform.Android, "pdp", () => throw new System.InvalidOperationException("no activity")), "JNI failure");
        }

        [Test]
        public void FormatBoard_WritesRowsTopFirstInTestPlanNotation()
        {
            using var blocks = new NativeArray<BlockComponent>(new[]
            {
                B(BlockColor.PrimaryA, BlockSize.Small, 2, 0),
                B(BlockColor.PrimaryA, BlockSize.Small, 3, 0),
                B(BlockColor.MixBC, BlockSize.Large, 0, 3),
                Indicator(1, 2)
            }, Allocator.Temp);

            Assert.AreEqual("Gl . . .|. i . .|. . . .|. . Rs Rs", DevStateProbe.FormatBoard(4, 4, blocks));
        }

        [TestCase(BlockColor.PrimaryA, "iR")]
        [TestCase(BlockColor.PrimaryB, "iY")]
        [TestCase(BlockColor.PrimaryC, "iB")]
        [TestCase(BlockColor.All, "i")]
        [TestCase(BlockColor.None, "i")]
        public void CellToken_WritesADecidedIndicatorWithItsColour_AndAWildcardAsI(BlockColor color, string token)
        {
            // CC-007: same tokens as the test plan's notation (BoardNotation).
            var indicator = new BlockComponent { Color = color, Size = BlockSize.Small, GridPosition = new int2(0, 0), IsNextColorIndicator = true };
            Assert.AreEqual(token, DevStateProbe.CellToken(indicator));
        }

        [Test]
        public void FormatBoard_ShowsTwoBlocksInOneCellAsABangAndSkipsBlocksOutsideTheGrid()
        {
            using var blocks = new NativeArray<BlockComponent>(new[]
            {
                B(BlockColor.PrimaryB, BlockSize.Medium, 0, 0),
                B(BlockColor.PrimaryC, BlockSize.Medium, 0, 0),
                B(BlockColor.PrimaryC, BlockSize.Medium, 5, 0)
            }, Allocator.Temp);

            Assert.AreEqual(". .|! .", DevStateProbe.FormatBoard(2, 2, blocks));
        }

        [Test]
        public void CaptureGame_ReadsTheBoardAndCountersFromTheWorld()
        {
            using var world = new World("ProbeTest");
            var em = world.EntityManager;
            em.AddComponentData(em.CreateEntity(), new GridConfigComponent { Width = 4, Height = 4 });
            em.AddComponentData(em.CreateEntity(), new GameStateComponent { MoveCount = 3, WaitingForInput = true });
            em.AddComponentData(em.CreateEntity(), new ScoreComponent { TotalScore = 40 });
            em.AddComponentData(em.CreateEntity(), new GameModeComponent { Mode = GameMode.ColorMerge });
            em.AddComponentData(em.CreateEntity(), B(BlockColor.MixAB, BlockSize.Small, 3, 0));

            var game = DevStateProbe.CaptureGame(world);

            Assert.IsTrue(game.present);
            Assert.AreEqual("ColorMerge", game.mode);
            Assert.AreEqual(4, game.width);
            Assert.AreEqual(4, game.height);
            Assert.AreEqual(". . . .|. . . .|. . . .|. . . Os", game.board);
            Assert.AreEqual(1, game.blocks);
            Assert.AreEqual(40, game.score);
            Assert.AreEqual(3, game.moves);
            Assert.IsFalse(game.gameOver);
            Assert.IsTrue(game.waitingForInput);
        }

        [Test]
        public void CaptureGame_SaysNoGameWithoutAWorldOrItsSingletons()
        {
            Assert.IsFalse(DevStateProbe.CaptureGame(null).present);
            using var world = new World("ProbeTestEmpty");
            Assert.IsFalse(DevStateProbe.CaptureGame(world).present);
        }

        [Test]
        public void CaptureGame_LeavesTheWorldUnchanged()
        {
            using var world = new World("ProbeTestReadOnly");
            var em = world.EntityManager;
            em.AddComponentData(em.CreateEntity(), new GridConfigComponent { Width = 2, Height = 2 });
            em.AddComponentData(em.CreateEntity(), new GameStateComponent { MoveCount = 1 });
            em.AddComponentData(em.CreateEntity(), B(BlockColor.PrimaryA, BlockSize.Small, 0, 0));
            int entitiesBefore = em.UniversalQuery.CalculateEntityCount();

            DevStateProbe.CaptureGame(world);

            Assert.AreEqual(entitiesBefore, em.UniversalQuery.CalculateEntityCount());
            using var q = em.CreateEntityQuery(typeof(GameStateComponent));
            Assert.AreEqual(1, q.GetSingleton<GameStateComponent>().MoveCount);
            using var blocks = em.CreateEntityQuery(typeof(BlockComponent));
            var block = blocks.GetSingleton<BlockComponent>();
            Assert.AreEqual(new int2(0, 0), block.GridPosition);
            Assert.AreEqual(BlockColor.PrimaryA, block.Color);
        }

        [Test]
        public void CollectElements_ListsNamedElementsWithTheirTextOrValue()
        {
            var root = new VisualElement { name = "root" };
            root.Add(new Label("Score: 40") { name = "score-label" });
            root.Add(new Button { name = "start-button", text = "Start Game" });
            root.Add(new Toggle { name = "indicator-toggle", value = true });
            root.Add(new SliderInt(4, 10) { name = "width-slider", value = 6 });
            root.Add(new VisualElement()); // unnamed: left out

            var list = new List<ProbeElement>();
            DevStateProbe.CollectElements(root, 1f, "Menu", list);

            var names = list.ConvertAll(e => e.name);
            foreach (var expected in new[] { "root", "score-label", "start-button", "indicator-toggle", "width-slider" })
                CollectionAssert.Contains(names, expected);
            var score = list.Find(e => e.name == "score-label");
            Assert.AreEqual("Score: 40", score.text);
            Assert.AreEqual("Label", score.type);
            Assert.AreEqual("Menu", score.document);
            Assert.IsFalse(score.visible, "An element outside any panel has no layout, so it isn't visible.");
            Assert.AreEqual("Start Game", list.Find(e => e.name == "start-button").text);
            Assert.AreEqual("true", list.Find(e => e.name == "indicator-toggle").text);
            Assert.AreEqual("6", list.Find(e => e.name == "width-slider").text);
            Assert.IsFalse(list.Exists(e => string.IsNullOrEmpty(e.name)), "Unnamed elements are left out.");
        }

        [Test]
        public void CellTokens_HoldsEachBlocksTokenAndNullForEmptyCells()
        {
            using var blocks = new NativeArray<BlockComponent>(new[]
            {
                B(BlockColor.PrimaryA, BlockSize.Small, 0, 0),
                Indicator(1, 1),
                B(BlockColor.PrimaryC, BlockSize.Large, 9, 9)
            }, Allocator.Temp);

            var cells = DevStateProbe.CellTokens(2, 2, blocks);

            Assert.AreEqual("Rs", cells[0, 0]);
            Assert.AreEqual("i", cells[1, 1]);
            Assert.IsNull(cells[1, 0]);
            Assert.IsNull(cells[0, 1]);
        }

        [Test]
        public void ProjectCells_WorksThroughAPerspectiveCamera()
        {
            // The game camera is perspective since CC-059.2. A 90 degree camera 2 units in front of the grid sees 4 units
            // of height on 200 pixels: 50 pixels per unit at the grid's depth, the same numbers as the orthographic case.
            var go = new GameObject("ProbeTestCamera");
            var texture = new RenderTexture(100, 200, 0);
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.orthographic = false;
                camera.fieldOfView = 90f;
                camera.targetTexture = texture;
                go.transform.position = new Vector3(0.5f, 0.5f, -2f);
                var tokens = new string[2, 2];

                var cells = DevStateProbe.ProjectCells(camera, 2, 2, (x, y) => new Vector3(x, y, 0f), tokens);

                Assert.AreEqual((25, 75), (cells[0].sx, cells[0].sy));
                Assert.AreEqual((25, 125), (cells[2].sx, cells[2].sy));
                Assert.AreEqual(50, DevStateProbe.CellPixels(camera, new Vector3(0, 0, 0f), 1f));
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void ProjectCells_GivesEachCellsScreenCentreWithATopLeftOrigin()
        {
            // A 2x2 grid of 1-unit cells (centres 0 and 1) seen by a 100x200 pixel orthographic camera, 4 units tall,
            // centred on the grid: 50 pixels per unit.
            var go = new GameObject("ProbeTestCamera");
            var texture = new RenderTexture(100, 200, 0);
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 2f;
                camera.targetTexture = texture;
                go.transform.position = new Vector3(0.5f, 0.5f, -10f);
                var tokens = new string[2, 2];
                tokens[0, 0] = "Rs";

                var cells = DevStateProbe.ProjectCells(camera, 2, 2, (x, y) => new Vector3(x, y, -1), tokens);

                Assert.AreEqual(4, cells.Length);
                var topLeft = cells[0];
                Assert.AreEqual((0, 1, "."), (topLeft.x, topLeft.y, topLeft.token), "Rows top first, as in the board notation.");
                Assert.AreEqual((25, 75), (topLeft.sx, topLeft.sy));
                var bottomLeft = cells[2];
                Assert.AreEqual((0, 0, "Rs"), (bottomLeft.x, bottomLeft.y, bottomLeft.token));
                Assert.AreEqual((25, 125), (bottomLeft.sx, bottomLeft.sy), "A lower cell has a larger y on screen.");
                Assert.AreEqual(50, DevStateProbe.CellPixels(camera, new Vector3(0, 0, -1), 1f));
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void CaptureView_SaysNotPresentWithoutARenderer()
        {
            using var world = new World("ProbeViewTest");
            var view = DevStateProbe.CaptureView(null, null, world);
            Assert.IsFalse(view.present);
            Assert.IsNotNull(view.cells);
        }

        [Test]
        public void AnswerRequest_DeletesTheRequestAndWritesStateWithItsId()
        {
            string folder = Path.Combine(Application.temporaryCachePath, "cc-probe-test-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                Assert.IsFalse(DevStateProbe.AnswerRequest(folder), "No request, no answer.");

                File.WriteAllText(Path.Combine(folder, DevStateProbe.RequestFileName), "req-42\n");
                Assert.IsTrue(DevStateProbe.AnswerRequest(folder));

                Assert.IsFalse(File.Exists(Path.Combine(folder, DevStateProbe.RequestFileName)));
                Assert.IsFalse(File.Exists(Path.Combine(folder, DevStateProbe.StateFileName + ".tmp")));
                var state = JsonUtility.FromJson<ProbeState>(File.ReadAllText(Path.Combine(folder, DevStateProbe.StateFileName)));
                Assert.AreEqual("req-42", state.requestId);
                Assert.AreEqual(Screen.width, state.screenWidth);
                Assert.IsNotNull(state.game);
                Assert.IsNotNull(state.ui);
                Assert.IsNotNull(state.audio);
                Assert.IsNotNull(state.view);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        // ---- CC-035.5: spawn colour fields

        static NativeArray<BlockComponent> PurpleHeavyBoard() => new NativeArray<BlockComponent>(new[]
        {
            B(BlockColor.MixAC, BlockSize.Large, 0, 3), B(BlockColor.MixAC, BlockSize.Large, 1, 3), B(BlockColor.MixAC, BlockSize.Large, 2, 3),
            B(BlockColor.MixAC, BlockSize.Large, 0, 2), B(BlockColor.MixAC, BlockSize.Large, 1, 2), B(BlockColor.PrimaryA, BlockSize.Small, 2, 2),
            B(BlockColor.PrimaryC, BlockSize.Medium, 0, 1)
        }, Allocator.Temp);

        [Test]
        public void CaptureSpawn_Uniform_ReportsEvenWeightsAndTheBoardsDanger()
        {
            using var blocks = PurpleHeavyBoard();
            var game = new ProbeGame();

            DevStateProbe.CaptureSpawn(game, GameRules.For(GameMode.AdvancedColorMerge, StepSettings.Default), 4, 4, blocks);

            Assert.AreEqual("Uniform", game.spawnPolicy);
            Assert.AreEqual(1, game.spawnWeights.primaryA);
            Assert.AreEqual(1, game.spawnWeights.primaryB);
            Assert.AreEqual(1, game.spawnWeights.primaryC);
            Assert.Greater(game.danger, 0);
            Assert.LessOrEqual(game.danger, 100);
        }

        [Test]
        public void CaptureSpawn_NeedBiased_ReportsTheWeightsThePolicyWouldDrawWith()
        {
            var profile = ScriptableObject.CreateInstance<Data.SpawnBiasProfile>();
            profile.helpThreshold = 0;
            profile.helpExponent = 0f;
            profile.helpCap = 100;
            var config = ScriptableObject.CreateInstance<Data.GameConfiguration>();
            config.gameMode = GameMode.AdvancedColorMerge;
            config.advancedColorMergeSpawnBias = profile;
            var rules = GameRulesComponent.From(config).Rules;
            using var blocks = PurpleHeavyBoard();
            var game = new ProbeGame();

            DevStateProbe.CaptureSpawn(game, rules, 4, 4, blocks);

            Assert.AreEqual("NeedBiased", game.spawnPolicy);
            Assert.Greater(game.spawnWeights.primaryB, game.spawnWeights.primaryA);
            Assert.Greater(game.spawnWeights.primaryB, game.spawnWeights.primaryC);
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(profile);
        }

        [Test]
        public void CaptureSpawn_WithNoGame_LeavesTheDefaults()
        {
            var game = new ProbeGame();

            Assert.AreEqual("", game.spawnPolicy);
            Assert.AreEqual(-1, game.danger);
            Assert.AreEqual(0, game.spawnWeights.primaryA + game.spawnWeights.primaryB + game.spawnWeights.primaryC);
        }

        [Test]
        public void SpawnFields_AreInTheSerialisedState()
        {
            var state = new ProbeState();
            state.game.spawnPolicy = "NeedBiased";
            state.game.danger = 42;
            state.game.spawnWeights = new ProbeWeights { primaryA = 3, primaryB = 5, primaryC = 7 };

            var back = JsonUtility.FromJson<ProbeState>(JsonUtility.ToJson(state));

            Assert.AreEqual("NeedBiased", back.game.spawnPolicy);
            Assert.AreEqual(42, back.game.danger);
            Assert.AreEqual(3, back.game.spawnWeights.primaryA);
            Assert.AreEqual(5, back.game.spawnWeights.primaryB);
            Assert.AreEqual(7, back.game.spawnWeights.primaryC);
            StringAssert.Contains("\"spawnWeights\"", JsonUtility.ToJson(state));
        }
    }
}
