// Release builds must not contain the development-only state probe (CC-047.3, ADR-007). The probe's source is wrapped
// in "#if DEVELOPMENT_BUILD || UNITY_EDITOR", so it is compiled into a player only when the build is a development
// build. These tests check both halves: the release profile isn't a development build and doesn't define
// DEVELOPMENT_BUILD itself, and the probe's whole file sits inside that #if. tools/check-probe.ps1 then checks a built
// release APK for the probe's type names.
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build.Profile;

namespace CatharticColours.Build.Tests
{
    public class ReleaseBuildProbeTests
    {
        const string ProbeSource = "Assets/Scripts/Gameplay/Dev/DevStateProbe.cs";
        const string Guard = "#if DEVELOPMENT_BUILD || UNITY_EDITOR";

        static BuildProfile LoadProfile(string name)
        {
            var profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(AndroidBuildArgs.ProfileAssetPath(name));
            Assert.IsNotNull(profile, $"The '{name}' build profile is missing at {AndroidBuildArgs.ProfileAssetPath(name)}.");
            return profile;
        }

        [Test]
        public void ReleaseProfile_IsNotADevelopmentBuild()
        {
            AndroidBuild.ReadProfileSettings(LoadProfile("Release"), "Release", out bool development, out _);
            Assert.IsFalse(development, "The release profile is a development build, so the state probe would ship.");
        }

        [Test]
        public void DevelopmentProfile_IsADevelopmentBuild()
        {
            AndroidBuild.ReadProfileSettings(LoadProfile("Development"), "Development", out bool development, out _);
            Assert.IsTrue(development, "The development profile should include the state probe for agents.");
        }

        [Test]
        public void ReleaseProfile_DoesNotDefineDevelopmentBuildItself()
        {
            var defines = LoadProfile("Release").scriptingDefines ?? new string[0];
            CollectionAssert.DoesNotContain(defines.Select(d => d.Trim()).ToArray(), "DEVELOPMENT_BUILD");
        }

        [Test]
        public void ProbeSource_IsWhollyInsideTheDevelopmentGuard()
        {
            Assert.IsTrue(File.Exists(ProbeSource), "Probe source not found: " + ProbeSource);
            var code = File.ReadAllLines(ProbeSource)
                .Select(l => l.Trim())
                .Where(l => l.Length > 0 && !l.StartsWith("//"))
                .ToArray();
            Assert.AreEqual(Guard, code.First(), "The first code line of the probe must be the development-build guard.");
            Assert.AreEqual("#endif", code.Last(), "The probe's last line must close the guard.");
            Assert.AreEqual(1, code.Count(l => l.StartsWith("#if")), "One #if only, so the guard can't be closed early.");
            Assert.AreEqual(1, code.Count(l => l.StartsWith("#endif")), "One #endif only, so the guard can't be closed early.");
        }
    }
}
