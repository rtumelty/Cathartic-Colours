using UnityEngine;

namespace Gameplay
{
    /// <summary>
    /// Runs the game at 60 frames a second on phones (CC-018.4). Android's default is 30, which makes slides and pops
    /// judder; no script set a frame rate before. Desktop and the editor keep their own pacing, so the batchmode tests
    /// aren't slowed down.
    /// </summary>
    public static class FrameRate
    {
        public const int Mobile = 60;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply()
        {
            if (Application.isMobilePlatform)
                Application.targetFrameRate = Mobile;
        }
    }
}
