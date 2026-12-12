// CC-079: the on-phone test app is built with the Android Development build profile, so it is a development APK
// whatever settings a release build left in the editor.
using System.Linq;
using CatharticColours.TestPlayer;
using NUnit.Framework;
using UnityEditor;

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

        // CC-075.3: the Test Framework adds its test scene to the profile's own scene list, so a profile that uses the
        // shared list built a test app with no game scenes.
        [Test]
        public void TestApp_ListsTheGamesScenes_WithoutChangingTheProfileAsset()
        {
            var profile = TestPlayerBuildModifier.DevelopmentProfile();
            Assume.That(profile.overrideGlobalScenes, Is.False, "The Development profile uses the shared scene list.");
            var shared = EditorBuildSettings.scenes;
            Assert.That(shared.Select(s => s.path), Has.Some.EndsWith("MainMenu.unity"));

            var built = TestPlayerBuildModifier.WithSharedScenes(profile, shared);

            Assert.AreNotSame(profile, built, "The asset itself must not be changed.");
            Assert.IsTrue(built.overrideGlobalScenes);
            CollectionAssert.AreEqual(shared.Select(s => s.path), built.scenes.Select(s => s.path));
            Assert.IsFalse(profile.overrideGlobalScenes, "The profile asset still uses the shared list.");
            UnityEngine.Object.DestroyImmediate(built);
        }
    }
}
