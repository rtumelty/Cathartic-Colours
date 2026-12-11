using Unity.Collections;

namespace ECS.Utilities
{
    public static class FMODEventPaths
    {
        public static FixedString64Bytes BlockMove => "event:/SFX/BlockMove";
        public static FixedString64Bytes BlockMergeSmall => "event:/SFX/BlockMergeSmall";
        public static FixedString64Bytes BlockMergeMedium => "event:/SFX/BlockMergeMedium";
        public static FixedString64Bytes BlockMergeLarge => "event:/SFX/BlockMergeLarge";
        public static FixedString64Bytes GameOver => "event:/SFX/GameOver";
        /// <summary>CC-064: a swipe that can't slide or merge anything (sound added in CC-066).</summary>
        public static FixedString64Bytes InvalidMove => "event:/SFX/InvalidMove";
    }
}