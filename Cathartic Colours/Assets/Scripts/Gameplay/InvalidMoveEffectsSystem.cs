using ECS.Components;
using Unity.Collections;
using Unity.Entities;

namespace ECS.Systems
{
    /// <summary>
    /// Turns invalid-move events (CC-064) into a camera shake along the swipe axis and destroys them. The sound is an
    /// ordinary audio event played by <see cref="AudioSystem"/>, so a missing renderer only loses the shake.
    /// Managed (not Burst): it calls the <c>GameRenderer</c> MonoBehaviour.
    /// </summary>
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    [UpdateBefore(typeof(SaveGameSystem))]
    public partial struct InvalidMoveEffectsSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<InvalidMoveEventComponent>();
        }

        public void OnUpdate(ref SystemState state)
        {
            var gameRenderer = PresentationRegistry.ActiveGameRenderer;
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (invalidMove, entity) in SystemAPI.Query<RefRO<InvalidMoveEventComponent>>().WithEntityAccess())
            {
                if (gameRenderer != null)
                    gameRenderer.PlayInvalidMoveFeedback(invalidMove.ValueRO.Direction);
                ecb.DestroyEntity(entity);
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
