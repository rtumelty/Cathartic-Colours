// CC-081: which test runs are silent.
using ECS.Utilities;
using NUnit.Framework;

namespace ECS.Tests
{
    public class AudioMuteTests
    {
        [Test]
        public void HeadlessEditorRun_IsMuted() => Assert.IsTrue(AudioMute.ShouldMuteTestRun(isEditor: true, isBatchMode: true));

        [Test]
        public void TestRunnerWindowInTheEditor_KeepsItsSound() => Assert.IsFalse(AudioMute.ShouldMuteTestRun(isEditor: true, isBatchMode: false));

        [Test]
        public void TestAppOnThePhone_IsMuted() => Assert.IsTrue(AudioMute.ShouldMuteTestRun(isEditor: false, isBatchMode: false));
    }
}
