// CC-079: the on-phone test build is always an APK, whatever "Build App Bundle" a release build left on, and the
// editor's setting is put back afterwards. A fake setting stands in for EditorUserBuildSettings.buildAppBundle, which
// writes through to the active build profile asset.
using CatharticColours.TestPlayer;
using NUnit.Framework;

namespace CatharticColours.Build.Tests
{
    public class TestPlayerBuildModifierTests
    {
        bool bundle;
        int writes;

        bool Get() => bundle;
        void Set(bool value) { bundle = value; writes++; }

        [SetUp]
        public void SetUp()
        {
            TestPlayerBuildModifier.RestoreAppBundle(_ => { }); // nothing left over from an earlier test
            writes = 0;
        }

        [Test]
        public void ForceApk_AfterAReleaseBuild_TurnsTheBundleOffAndCleanupPutsItBack()
        {
            bundle = true; // as a release profile build leaves it

            TestPlayerBuildModifier.ForceApk(Get, Set);
            Assert.IsFalse(bundle, "The test build makes an APK.");

            TestPlayerBuildModifier.RestoreAppBundle(Set);
            Assert.IsTrue(bundle, "The editor's setting is back after the build.");
        }

        [Test]
        public void ForceApk_CalledTwice_StillRestoresTheFirstValue()
        {
            bundle = true;

            TestPlayerBuildModifier.ForceApk(Get, Set);
            TestPlayerBuildModifier.ForceApk(Get, Set);
            TestPlayerBuildModifier.RestoreAppBundle(Set);

            Assert.IsTrue(bundle);
        }

        [Test]
        public void ForceApk_WithTheBundleAlreadyOff_WritesNothing()
        {
            bundle = false;

            TestPlayerBuildModifier.ForceApk(Get, Set);
            TestPlayerBuildModifier.RestoreAppBundle(Set);

            Assert.IsFalse(bundle);
            Assert.AreEqual(0, writes, "An ordinary test build leaves the build profile asset alone.");
        }
    }
}
