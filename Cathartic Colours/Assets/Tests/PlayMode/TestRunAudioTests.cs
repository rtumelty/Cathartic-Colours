// CC-081: an unattended PlayMode run is silent, and FMOD events still play while it is.
using System.Collections;
using ECS.Utilities;
using FMODUnity;
using NUnit.Framework;
using TestSupport;
using UnityEngine;
using UnityEngine.TestTools;

namespace PlayModeTests
{
    public class TestRunAudioTests : PlaythroughTest
    {
        [UnityTest]
        public IEnumerator UnattendedRun_IsMuted_AndARealEventStillPlays()
        {
            yield return Driver.OpenMenu();
            if (!AudioMute.ShouldMuteTestRun(Application.isEditor, Application.isBatchMode))
                Assert.Ignore("Started from the editor's Test Runner window, where the sound stays on by design.");

            Assert.IsTrue(AudioMute.IsMuted(), "FMOD's master channel group is muted in an unattended run.");

            string path = FMODEventPaths.BlockMove.ToString();
            FMOD.Studio.EventDescription description = RuntimeManager.GetEventDescription(path);
            SafeOneShot.ResetReported();
            SafeOneShot.Play(path);
            RuntimeManager.StudioSystem.update();
            Assert.AreEqual(FMOD.RESULT.OK, description.getInstanceCount(out int playing));
            Assert.Greater(playing, 0, "The event was created and is playing, only silently.");
        }
    }
}
