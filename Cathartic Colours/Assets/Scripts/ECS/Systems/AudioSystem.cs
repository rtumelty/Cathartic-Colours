using ECS.Components;
using ECS.Utilities;
using Unity.Collections;
using Unity.Entities;

namespace ECS.Systems
{
    // Plays audio events created by BoardStepSystem in the same frame. Managed (not Burst): FMOD RuntimeManager.
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(BoardStepSystem))]
    public partial struct AudioSystem : ISystem
    {
        public void OnUpdate(ref SystemState state)
        {
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (audioEvent, entity) in SystemAPI.Query<RefRO<AudioEventComponent>>().WithEntityAccess())
            {
                // Play the FMOD event
                SafeOneShot.Play(audioEvent.ValueRO.EventPath.ToString());
                ecb.DestroyEntity(entity);
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}