using Unity.Collections;

namespace ECS.Utilities
{
    public static class FMODEventPaths
    {
        public static FixedString64Bytes BlockMove => "event:/Block_Move";
        public static FixedString64Bytes BlockMergeSmall => "event:/Block_Merge_Small";
        public static FixedString64Bytes BlockMergeMedium => "event:/Block_Merge_Medium";
        public static FixedString64Bytes BlockMergeLarge => "event:/Block_Merge_Large";
        public static FixedString64Bytes GameOver => "event:/GameOver";
        /// <summary>CC-064: a swipe that can't slide or merge anything. Added to the FMOD project later; until then it is skipped with one warning.</summary>
        public static FixedString64Bytes InvalidMove => "event:/SFX/InvalidMove";
    }
}