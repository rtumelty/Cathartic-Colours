using Simulation;
using Unity.Entities;
using Unity.Mathematics;

namespace ECS.Components
{
    public struct BlockComponent : IComponentData
    {
        public BlockColor Color;
        public BlockSize Size;
        public int2 GridPosition;
        public bool IsNextColorIndicator; // An indicator: Color is the colour it will become, or Rainbow for a wildcard (CC-007)

        public Simulation.Block ToSimulationBlock() => new Simulation.Block
        {
            Color = Color,
            Size = Size,
            IsIndicator = IsNextColorIndicator
        };
    }
}

