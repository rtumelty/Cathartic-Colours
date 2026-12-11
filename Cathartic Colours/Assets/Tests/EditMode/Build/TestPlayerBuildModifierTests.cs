// CC-079: the on-phone test app is built with the Android Development build profile, so it is a development APK
// whatever settings a release build left in the editor.
using CatharticColours.TestPlayer;
using NUnit.Framework;

namespace CatharticColours.Build.Tests
{
    public class TestPlayerBuildModifierTests
    {
        [Test]
        public void TestApp_IsBuiltWithTheAndroidDevelopmentProfile_WhichMakesADevelopmentApk()
        {
            var profile = TestPlayerBuildModifier.DevelopmentProfile();
            Assert.IsNotNull(profile, "Profile asset at " + TestPlayerBuildModifier.DevelopmentProfilePath);

            AndroidBuild.ReadProfileSettings(profile, AndroidBuildArgs.DefaultProfile, out bool development, out bool appBundle);
            Assert.IsTrue(development, "The test app needs a development build.");
            Assert.IsFalse(appBundle, "The test app must be an APK so it can be installed with adb.");
        }
    }
}
