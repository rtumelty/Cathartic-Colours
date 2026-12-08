// The Android package id is the game's permanent identity on Google Play: once a build is uploaded it can never
// change (CC-070). These tests pin the id in the project settings and check the test and look-dev apps are named
// after it, so a stray settings change or an old constant can't bring back a previous id unnoticed.
using CatharticColours.TestPlayer;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;

namespace CatharticColours.Build.Tests
{
    public class PackageIdTests
    {
        const string GameId = "com.eggspree.colors";

        [Test]
        public void AndroidId_IsTheEggSpreeId()
        {
            Assert.AreEqual(GameId, PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android));
        }

        [Test]
        public void StandaloneId_MatchesTheGame()
        {
            Assert.AreEqual(GameId, PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Standalone));
        }

        [Test]
        public void CompanyName_IsEggSpreeGames()
        {
            Assert.AreEqual("Egg Spree Games", PlayerSettings.companyName);
        }

        [Test]
        public void TestAppId_IsTheGameIdWithATestsSuffix()
        {
            Assert.AreEqual(GameId + ".tests", TestPlayerBuildModifier.TestAppId);
        }

        [Test]
        public void LookDevAppId_IsTheGameIdWithALookDevSuffix()
        {
            Assert.AreEqual(GameId + ".lookdev", LookDevBuild.AppId);
        }
    }
}
