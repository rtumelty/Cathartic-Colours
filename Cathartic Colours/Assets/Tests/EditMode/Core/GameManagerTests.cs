// CC-025: GameManager.Initialize rejects a missing configuration or colour profile without replacing the current state.
// CC-051: the resume choice is held in memory, and the old PlayerPrefs resume key is deleted at startup.
using System.Text.RegularExpressions;
using Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace ECS.Tests
{
    public class GameManagerTests
    {
        [TearDown]
        public void TearDown()
        {
            GameManager.RequestNewGame();
            GameManager.SetColorScheme(ColorScheme.Paint);
            foreach (var o in Resources.FindObjectsOfTypeAll<GameConfiguration>())
                if (!UnityEditor.EditorUtility.IsPersistent(o)) Object.DestroyImmediate(o);
            foreach (var o in Resources.FindObjectsOfTypeAll<ColorProfile>())
                if (!UnityEditor.EditorUtility.IsPersistent(o)) Object.DestroyImmediate(o);
        }

        static GameConfiguration NewConfig(int width)
        {
            var config = ScriptableObject.CreateInstance<GameConfiguration>();
            config.gridWidth = width;
            return config;
        }

        static ColorProfile NewProfile(string name)
        {
            var profile = ScriptableObject.CreateInstance<ColorProfile>();
            profile.name = name;
            return profile;
        }

        [Test]
        public void Initialize_WithANullColorProfile_LogsAnErrorAndKeepsTheCurrentState()
        {
            GameManager.Initialize(NewConfig(4), NewProfile("Before"));
            var configBefore = GameManager.ActiveConfiguration;
            var profileBefore = GameManager.ActiveColorProfile;

            LogAssert.Expect(LogType.Error, new Regex("null color profile"));
            Assert.DoesNotThrow(() => GameManager.Initialize(NewConfig(7), null));

            Assert.AreSame(configBefore, GameManager.ActiveConfiguration, "the configuration is not half-replaced");
            Assert.AreSame(profileBefore, GameManager.ActiveColorProfile);
        }

        [Test]
        public void Initialize_WithANullConfiguration_LogsAnErrorAndKeepsTheCurrentState()
        {
            GameManager.Initialize(NewConfig(4), NewProfile("Before"));
            var configBefore = GameManager.ActiveConfiguration;
            var profileBefore = GameManager.ActiveColorProfile;

            LogAssert.Expect(LogType.Error, new Regex("null config"));
            GameManager.Initialize(null, NewProfile("After"));

            Assert.AreSame(configBefore, GameManager.ActiveConfiguration);
            Assert.AreSame(profileBefore, GameManager.ActiveColorProfile);
        }

        [Test]
        public void Initialize_UsesRuntimeCopies()
        {
            var config = NewConfig(5);
            var profile = NewProfile("Profile");

            GameManager.Initialize(config, profile);

            Assert.AreNotSame(config, GameManager.ActiveConfiguration);
            Assert.AreEqual(5, GameManager.ActiveConfiguration.gridWidth);
            Assert.AreNotSame(profile, GameManager.ActiveColorProfile);
        }

        [Test]
        public void ColorScheme_DefaultsToPaint_AndSetColorSchemeChangesTheActiveProfile()
        {
            Assert.AreEqual(ColorScheme.Paint, GameManager.ColorScheme, "paint is the default");
            GameManager.Initialize(NewConfig(4), NewProfile("Profile"));
            Assert.AreEqual(ColorScheme.Paint, GameManager.ActiveColorProfile.Scheme);

            GameManager.SetColorScheme(ColorScheme.Light);

            Assert.AreEqual(ColorScheme.Light, GameManager.ColorScheme);
            Assert.AreEqual(ColorScheme.Light, GameManager.ActiveColorProfile.Scheme);
        }

        [Test]
        public void ColorScheme_CanBeSetBeforeAnyProfileExists_AndLaterProfilesUseIt()
        {
            GameManager.SetColorScheme(ColorScheme.Light);

            GameManager.Initialize(NewConfig(4), NewProfile("Menu"));
            Assert.AreEqual(ColorScheme.Light, GameManager.ActiveColorProfile.Scheme, "Initialize applies the stored scheme");

            GameManager.StartResumedGame(NewConfig(8), NewProfile("Resumed"));
            Assert.AreEqual(ColorScheme.Light, GameManager.ActiveColorProfile.Scheme, "a resumed game uses the setting, not the save");

            GameManager.Initialize(NewConfig(4), NewProfile("Again"));
            Assert.AreEqual(ColorScheme.Light, GameManager.ActiveColorProfile.Scheme, "a menu reload keeps the setting");
        }

        [Test]
        public void Initialize_SetsTheMenuAndActiveConfigurationToTheSameInstance()
        {
            GameManager.Initialize(NewConfig(5), NewProfile("Profile"));

            Assert.AreSame(GameManager.MenuConfiguration, GameManager.ActiveConfiguration);
            Assert.IsTrue(GameManager.IsInitialized);
        }

        [Test]
        public void StartResumedGame_ChangesTheActiveConfigurationAndProfileButNotTheMenuConfiguration()
        {
            GameManager.Initialize(NewConfig(4), NewProfile("Menu"));
            var menu = GameManager.MenuConfiguration;
            var profileBefore = GameManager.ActiveColorProfile;
            var resumedProfile = NewProfile("Resumed");

            GameManager.StartResumedGame(NewConfig(8), resumedProfile);

            Assert.AreSame(menu, GameManager.MenuConfiguration);
            Assert.AreEqual(4, GameManager.MenuConfiguration.gridWidth);
            Assert.AreNotSame(menu, GameManager.ActiveConfiguration);
            Assert.AreEqual(8, GameManager.ActiveConfiguration.gridWidth);
            Assert.AreNotSame(profileBefore, GameManager.ActiveColorProfile);
            Assert.AreNotSame(resumedProfile, GameManager.ActiveColorProfile, "a runtime copy");
            StringAssert.StartsWith("Resumed", GameManager.ActiveColorProfile.name);
        }

        [Test]
        public void UseMenuConfiguration_SwitchesTheActiveConfigurationBackToTheMenuConfiguration()
        {
            GameManager.Initialize(NewConfig(4), NewProfile("Menu"));
            GameManager.StartResumedGame(NewConfig(8), NewProfile("Resumed"));

            GameManager.UseMenuConfiguration();

            Assert.AreSame(GameManager.MenuConfiguration, GameManager.ActiveConfiguration);
            Assert.AreEqual(4, GameManager.ActiveConfiguration.gridWidth);
        }

        [Test]
        public void StartResumedGame_WithANullConfiguration_LogsAnErrorAndChangesNothing()
        {
            GameManager.Initialize(NewConfig(4), NewProfile("Menu"));
            var menu = GameManager.MenuConfiguration;
            var active = GameManager.ActiveConfiguration;
            var profileBefore = GameManager.ActiveColorProfile;

            LogAssert.Expect(LogType.Error, new Regex("null config"));
            GameManager.StartResumedGame(null, NewProfile("Resumed"));

            Assert.AreSame(menu, GameManager.MenuConfiguration);
            Assert.AreSame(active, GameManager.ActiveConfiguration);
            Assert.AreSame(profileBefore, GameManager.ActiveColorProfile);
        }

        [Test]
        public void StartResumedGame_WithANullColorProfile_LogsAnErrorAndChangesNothing()
        {
            GameManager.Initialize(NewConfig(4), NewProfile("Menu"));
            var menu = GameManager.MenuConfiguration;
            var active = GameManager.ActiveConfiguration;
            var profileBefore = GameManager.ActiveColorProfile;

            LogAssert.Expect(LogType.Error, new Regex("null color profile"));
            GameManager.StartResumedGame(NewConfig(8), null);

            Assert.AreSame(menu, GameManager.MenuConfiguration);
            Assert.AreSame(active, GameManager.ActiveConfiguration);
            Assert.AreSame(profileBefore, GameManager.ActiveColorProfile);
        }

        [Test]
        public void TakeResumeRequest_ByDefault_IsFalse()
        {
            Assert.IsFalse(GameManager.TakeResumeRequest());
        }

        [Test]
        public void RequestResume_ThenTakeResumeRequest_ReturnsTrueOnceThenFalse()
        {
            GameManager.RequestResume();

            Assert.IsTrue(GameManager.TakeResumeRequest());
            Assert.IsFalse(GameManager.TakeResumeRequest(), "the choice is used once");
        }

        [Test]
        public void RequestNewGame_AfterRequestResume_ClearsTheChoice()
        {
            GameManager.RequestResume();

            GameManager.RequestNewGame();

            Assert.IsFalse(GameManager.TakeResumeRequest());
        }

        [Test]
        public void DeleteLegacyLoadFromSaveKey_RemovesTheOldPlayerPrefsKey()
        {
            const string key = GameManager.LegacyLoadFromSaveKey;
            bool hadKey = PlayerPrefs.HasKey(key);
            string before = PlayerPrefs.GetString(key, "");
            try
            {
                PlayerPrefs.SetString(key, "true");

                GameManager.DeleteLegacyLoadFromSaveKey();

                Assert.IsFalse(PlayerPrefs.HasKey(key));
            }
            finally
            {
                if (hadKey) PlayerPrefs.SetString(key, before);
                else PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }
    }
}
