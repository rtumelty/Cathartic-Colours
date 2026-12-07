using Simulation;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// How one mode's next-colour spawn leans towards the colours the board needs (CC-035 D5 to D8). One asset per
    /// tuned mode, set in that mode's slot on <see cref="GameConfiguration"/>; an empty slot means an even split.
    /// <see cref="ToSettings"/> hands the values to the simulation. The profile is read when a game starts or resumes
    /// and is never saved, so changing it changes games already in progress the next time they are resumed.
    /// </summary>
    [CreateAssetMenu(fileName = "SpawnBiasProfile", menuName = "CatharticColors/Spawn Bias Profile")]
    public class SpawnBiasProfile : ScriptableObject
    {
        [Header("Policy")]
        [Tooltip("Uniform: every colour is equally likely, as before. NeedBiased: lean towards the colours the board needs.")]
        public SpawnColorPolicyKind policy = SpawnColorPolicyKind.NeedBiased;

        [Header("Need: which colours does the board want?")]
        [Tooltip("MergePotential counts every block on the board. Local counts only blocks in the new block's row and column.")]
        public NeedMeasure needMeasure = NeedMeasure.MergePotential;

        [Tooltip("How many merges of a colour with itself to follow when judging what a block needs. 0 is only the colour's Small block.")]
        [Range(0, SpawnNeed.MaxDepth)]
        public int needDepth = 2;

        [Header("Danger: how much trouble is the player in?")]
        [Tooltip("How much a full board counts towards danger, in percent.")]
        [Range(0, 100)]
        public int dangerFillWeight = 50;

        [Tooltip("How much a lack of available merges counts towards danger, in percent.")]
        [Range(0, 100)]
        public int dangerMergeWeight = 50;

        [Tooltip("This many available merges or more count as plenty, so a lack of merges adds no danger.")]
        [Min(1)]
        public int dangerMergeCap = 4;

        [Header("Help: lean towards what the board needs")]
        [Tooltip("Danger (percent) above which the lean starts. Below it the colour is an even split.")]
        [Range(0, 100)]
        public int helpThreshold = 30;

        [Tooltip("How fast the lean grows from the threshold to full danger. 1 is a straight line, above 1 starts slowly, 0 jumps to the cap at once.")]
        [Min(0f)]
        public float helpExponent = 1.5f;

        [Tooltip("The most any spawn goes by need, in percent. The rest is an even split.")]
        [Range(0, 100)]
        public int helpCap = 50;

        [Header("Comfort: lean away from need while the player is safe")]
        [Tooltip("Switches the two-way side on. Off, a calm board gets an even split.")]
        public bool comfortEnabled = false;

        [Tooltip("Danger (percent) below which the lean away starts.")]
        [Range(0, 100)]
        public int comfortThreshold = 25;

        [Tooltip("How fast the lean away grows as danger falls to 0. 1 is a straight line.")]
        [Min(0f)]
        public float comfortExponent = 1f;

        [Tooltip("The most any spawn leans away from need, in percent.")]
        [Range(0, 100)]
        public int comfortCap = 30;

        /// <summary>The profile's values as the simulation's settings.</summary>
        public SpawnBiasSettings ToSettings() => new SpawnBiasSettings
        {
            Need = new NeedSettings { Measure = needMeasure, Depth = needDepth },
            Danger = new DangerSettings { FillWeight = dangerFillWeight, MergeWeight = dangerMergeWeight, MergeCap = dangerMergeCap },
            HelpThreshold = helpThreshold,
            HelpExponent = helpExponent,
            HelpCap = helpCap,
            ComfortEnabled = comfortEnabled,
            ComfortThreshold = comfortThreshold,
            ComfortExponent = comfortExponent,
            ComfortCap = comfortCap
        };
    }
}
