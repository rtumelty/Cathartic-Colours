using Unity.Entities;
using Unity.Mathematics;

namespace ECS.Components
{
    /// <summary>
    /// One-off event entity (CC-064): the player swiped in a direction where nothing could slide or merge, so the
    /// move was rejected. Created by <c>BoardStepSystem</c>, consumed and destroyed by <c>InvalidMoveEffectsSystem</c>,
    /// which shakes the camera along the swipe axis.
    /// </summary>
    public struct InvalidMoveEventComponent : IComponentData
    {
        /// <summary>The rejected swipe, as (+-1, 0) or (0, +-1).</summary>
        public int2 Direction;
    }
}
