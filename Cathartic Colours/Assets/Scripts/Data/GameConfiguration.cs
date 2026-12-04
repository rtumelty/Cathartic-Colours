using Simulation;
using ECS.Components;
using UnityEngine;

namespace Data
{
    [CreateAssetMenu(fileName = "GameConfiguration", menuName = "CatharticColors/GameConfiguration")]
    public class GameConfiguration : ScriptableObject
    {
        [Header("Gameplay Settings")] 
        public GameMode gameMode = GameMode.Standard;

        [Header("Grid Settings")]
        [SerializeField] public int gridWidth = 6;
        [SerializeField] public int gridHeight = 6;

        [Header("Active systems")] 
        public bool spawnNextColourSystem = true;

        [Header("Scoring Configuration")]
        [SerializeField] public int tier1Points = 10;   // Basic merges
        [SerializeField] public int tier2Points = 50;   // Medium complexity merges  
        [SerializeField] public int tier3Points = 100;  // High complexity merges
        [SerializeField] public int tier4Points = 200;  // Special/rare merges

        [Header("Spawn colour bias (CC-035)")]
        [Tooltip("Empty means an even split, as before. Never saved: a resumed game uses the slot as it is now.")]
        public SpawnBiasProfile standardSpawnBias;
        [Tooltip("Empty means an even split, as before.")]
        public SpawnBiasProfile colorMergeSpawnBias;
        [Tooltip("Empty means an even split, as before.")]
        public SpawnBiasProfile advancedColorMergeSpawnBias;

        /// <summary>The spawn bias profile in the slot for <paramref name="mode"/>; null (an even split) when the slot is empty.</summary>
        public SpawnBiasProfile ProfileFor(GameMode mode)
        {
            return mode switch
            {
                GameMode.Standard => standardSpawnBias,
                GameMode.ColorMerge => colorMergeSpawnBias,
                GameMode.AdvancedColorMerge => advancedColorMergeSpawnBias,
                _ => null
            };
        }

        /// <summary>
        /// Copies each non-empty spawn bias slot of <paramref name="source"/> into this configuration. An empty slot
        /// in the source leaves this configuration's profile alone, so a preset without a profile never wipes one.
        /// </summary>
        public void CopySpawnBiasSlotsFrom(GameConfiguration source)
        {
            if (source == null) return;
            if (source.standardSpawnBias != null) standardSpawnBias = source.standardSpawnBias;
            if (source.colorMergeSpawnBias != null) colorMergeSpawnBias = source.colorMergeSpawnBias;
            if (source.advancedColorMergeSpawnBias != null) advancedColorMergeSpawnBias = source.advancedColorMergeSpawnBias;
        }

        public int GetPointsForTier(ScoreTier tier)
        {
            return tier switch
            {
                ScoreTier.Tier1 => tier1Points,
                ScoreTier.Tier2 => tier2Points,
                ScoreTier.Tier3 => tier3Points,
                ScoreTier.Tier4 => tier4Points,
                _ => 0
            };
        }
    }
}