// CC-081: unattended test runs are silent. This assembly exists only in the editor and in players built with the
// tests, so the game (including the development build the device cases drive) never runs this.
using ECS.Utilities;
using UnityEngine;

namespace TestSupport
{
    public static class TestRunAudio
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void MuteUnattendedRun()
        {
            if (!AudioMute.ShouldMuteTestRun(Application.isEditor, Application.isBatchMode))
                return;
            if (AudioMute.MuteAll())
                Debug.Log("[Audio] Muted for an unattended test run (CC-081). Events still play.");
            else
                Debug.LogWarning("[Audio] Could not mute FMOD for an unattended test run (CC-081).");
        }
    }
}
