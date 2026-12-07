using ECS.Components;
using Simulation;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace ECS.Utilities
{
    /// <summary>
    /// Core steps of starting a new game that draw from the game's random state (CC-007 D4). Presentation calls these
    /// instead of making the draws itself, so every draw of a game happens in Core and the simulation's rules.
    /// </summary>
    public static class NewGameSetup
    {
        /// <summary>
        /// Places a new game's first indicator in the centre cell (x = width / 2, y = height / 2). Its colour comes
        /// from the game's spawn rule through <see cref="SpawnRules.FirstIndicator"/>: decided with one draw from
        /// <see cref="GameStateComponent.Random"/> (written back), or a wildcard with no draw under the wildcard rule.
        /// Call it after the game state and rules entities exist.
        /// </summary>
        public static Entity PlaceFirstIndicator(EntityManager entityManager, Entity gameStateEntity, in GameRules rules,
            int width, int height)
        {
            var state = entityManager.GetComponentData<GameStateComponent>(gameStateEntity);
            Block block;
            using (var emptyBoard = new BoardState(width, height, Allocator.Temp))
                block = SpawnRules.FirstIndicator(rules, emptyBoard, width / 2 + height / 2 * width, ref state.Random);
            entityManager.SetComponentData(gameStateEntity, state);

            var entity = entityManager.CreateEntity();
            entityManager.AddComponentData(entity, new BlockComponent
            {
                Color = block.Color,
                Size = block.Size,
                GridPosition = new int2(width / 2, height / 2),
                IsNextColorIndicator = true
            });
            return entity;
        }
    }
}
