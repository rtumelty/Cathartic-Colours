using Simulation;
using Unity.Entities;
using Unity.Mathematics;

namespace ECS.Components
{
    public struct MergeEventComponent : IComponentData
    {
        public int2 Position;       // Grid position where merge occurred (the target's cell)
        public int2 From;           // The mover's cell before the move (CC-018.4: it slides from here into Position)
        public ScoreTier Tier;      // Scoring tier for this merge
        public BlockColor Color;    // Colour of resulting block
        public int Points;          // Points scored by this merge (already added to ScoreComponent)
    }

    public struct ScoreComponent : IComponentData
    {
        public int TotalScore;
        public int CurrentFrameScore;
    }
}