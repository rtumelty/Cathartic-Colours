using Unity.Entities;
using Unity.Mathematics;

namespace ECS.Components
{
    public struct GameStateComponent : IComponentData
    {
        public bool WaitingForInput;
        public bool GameOver;
        public bool LevelComplete;
        public int MoveCount;
        public Unity.Mathematics.Random Random;

        // Direction of the last accepted move, for presentation (unused since the jelly wobble went in CC-018.3; CC-018.4 slides use it). Not saved.
        public int2 LastMoveDirection;
    }
}
