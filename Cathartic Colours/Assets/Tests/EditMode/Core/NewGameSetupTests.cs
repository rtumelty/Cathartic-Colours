// CC-007.2: the first indicator of a new game is placed in Core (NewGameSetup), its colour drawn from the game's own
// random state by the spawn rule, so Presentation never draws from it.
using ECS.Components;
using ECS.Utilities;
using NUnit.Framework;
using Simulation;
using Unity.Mathematics;

namespace ECS.Tests
{
    public class NewGameSetupTests
    {
        static BlockColor ColourFromRoll(int roll) => roll == 0 ? BlockColor.PrimaryA : roll == 1 ? BlockColor.PrimaryB : BlockColor.PrimaryC;

        [TestCase(5, 7, 2, 3)]
        [TestCase(4, 4, 2, 2)]
        public void PlaceFirstIndicator_PutsADecidedIndicatorInTheCentre_FromTheGamesSeed(int width, int height, int cx, int cy)
        {
            string row = string.Join(" ", System.Linq.Enumerable.Repeat(".", width));
            string board = string.Join("|", System.Linq.Enumerable.Repeat(row, height));
            using (var world = new BoardStepTestWorld(GameMode.Standard, board, spawnEnabled: true, seed: 4242u))
            {
                var rules = GameRules.For(GameMode.Standard, StepSettings.Default);
                var expected = new Random(4242u);
                var colour = ColourFromRoll(expected.NextInt(0, 3));

                NewGameSetup.PlaceFirstIndicator(world.EntityManager, world.GameStateEntity, rules, width, height);

                Assert.AreEqual(1, world.BlockCount);
                var block = world.BlockOf(world.EntityAt(cx, cy));
                Assert.IsTrue(block.IsNextColorIndicator);
                Assert.AreEqual(BlockSize.Small, block.Size);
                Assert.AreEqual(colour, block.Color, "the first draw from the game's seed");
                Assert.AreEqual(expected.state, world.GameState.Random.state, "the draw is written back to the game state");
            }
        }

        [Test]
        public void PlaceFirstIndicator_WithTheSpawnToggleOff_IsStillDecided()
        {
            using (var world = new BoardStepTestWorld(GameMode.ColorMerge, ". . .|. . .|. . .", spawnEnabled: false, seed: 99u))
            {
                var settings = StepSettings.Default;
                settings.SpawnEnabled = false;

                NewGameSetup.PlaceFirstIndicator(world.EntityManager, world.GameStateEntity, GameRules.For(GameMode.ColorMerge, settings), 3, 3);

                var block = world.BlockOf(world.EntityAt(1, 1));
                Assert.That(block.Color, Is.EqualTo(BlockColor.PrimaryA).Or.EqualTo(BlockColor.PrimaryB).Or.EqualTo(BlockColor.PrimaryC));
            }
        }

        [Test]
        public void PlaceFirstIndicator_UnderTheWildcardRule_PlacesAWildcard_AndDrawsNothing()
        {
            using (var world = new BoardStepTestWorld(GameMode.Standard, ". . .|. . .|. . .", spawnEnabled: true, seed: 99u))
            {
                var rules = GameRules.For(GameMode.Standard, StepSettings.Default);
                rules.Spawn = SpawnRuleKind.WildcardPrimary;
                uint before = world.GameState.Random.state;

                NewGameSetup.PlaceFirstIndicator(world.EntityManager, world.GameStateEntity, rules, 3, 3);

                var block = world.BlockOf(world.EntityAt(1, 1));
                Assert.IsTrue(block.IsNextColorIndicator);
                Assert.AreEqual(BlockColor.All, block.Color);
                Assert.AreEqual(before, world.GameState.Random.state);
            }
        }
    }
}
