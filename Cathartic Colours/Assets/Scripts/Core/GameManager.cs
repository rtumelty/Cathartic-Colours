using Data;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

/// <summary>
/// The runtime copies of the active configuration and colour profile. The presentation objects
/// live in PresentationRegistry (Presentation assembly) since CC-002.
/// </summary>
[NoAutoStaticsCleanup]
public static class GameManager
{
    private static GameConfiguration _menuConfiguration;
    private static GameConfiguration _activeConfiguration;
    private static ColorProfile _activeColorProfile;
    private static bool _resumeRequested;
    private static ColorScheme _colorScheme = ColorScheme.Paint;

    /// <summary>
    /// The PlayerPrefs key the menu used to set to ask the gameplay scene to load the save (before CC-051). Nothing writes
    /// it any more; it stays only so <see cref="DeleteLegacyLoadFromSaveKey"/> can remove it from installs that still have
    /// it, where a stale "true" made Start Game resume the old save after the app was killed.
    /// </summary>
    internal const string LegacyLoadFromSaveKey = "LoadFromSave";

    /// <summary>
    /// The main menu's runtime copy: the menu reads and edits only this. A resumed game never replaces it (CC-027).
    /// </summary>
    public static GameConfiguration MenuConfiguration
    {
        get
        {
            if (_menuConfiguration == null)
            {
                Debug.LogWarning("GameConfigurationManager not initialized. Call Initialize() first.");
            }
            return _menuConfiguration;
        }
    }

    /// <summary>The configuration of the game being played (the menu's copy for a new game).</summary>
    public static GameConfiguration ActiveConfiguration
    {
        get
        {
            if (_activeConfiguration == null)
            {
                Debug.LogWarning("GameConfigurationManager not initialized. Call Initialize() first.");
            }
            return _activeConfiguration;
        }
    }

    public static ColorProfile ActiveColorProfile
    {
        get
        {
            if (_activeColorProfile == null)
            {
                Debug.LogWarning("GameConfigurationManager not initialized. Call Initialize() first.");
            }
            return _activeColorProfile;
        }
    }
    

    /// <summary>
    /// The colour scheme setting (CC-075): which palette map the active colour profile reads. A player preference, so it
    /// outlives the runtime profile copies: menu and scene reloads keep it, and a new copy starts with it. It is not
    /// part of a save (blocks are saved by number). Saving it between launches is CC-055.
    /// </summary>
    public static ColorScheme ColorScheme => _colorScheme;

    /// <summary>Sets the colour scheme; the active profile restyles from the next frame the board is drawn.</summary>
    public static void SetColorScheme(ColorScheme scheme)
    {
        _colorScheme = scheme;
        if (_activeColorProfile != null)
        {
            _activeColorProfile.Scheme = scheme;
        }
    }

    /// <summary>
    /// Initialize with a runtime copy of the configurations
    /// </summary>
    public static void Initialize(GameConfiguration defaultConfig, ColorProfile defaultColorProfile)
    {
        if (defaultConfig == null)
        {
            Debug.LogError("Cannot initialize GameConfigurationManager with null config!");
            return;
        }

        if (defaultColorProfile == null)
        {
            Debug.LogError("Cannot initialize GameConfigurationManager with null color profile!");
            return;
        }

        // Create a runtime copy that's not bound to an asset file
        // A new game is played with the menu's settings, so both slots share one instance.
        _menuConfiguration = Object.Instantiate(defaultConfig);
        _activeConfiguration = _menuConfiguration;
        _activeColorProfile = Object.Instantiate(defaultColorProfile);
        _activeColorProfile.Scheme = _colorScheme;
    }

    /// <summary>
    /// Starts a resumed game: sets the active configuration and colour profile to runtime copies of the given ones
    /// without touching <see cref="MenuConfiguration"/>.
    /// </summary>
    public static void StartResumedGame(GameConfiguration resumedConfig, ColorProfile profile)
    {
        if (resumedConfig == null)
        {
            Debug.LogError("Cannot start a resumed game with a null config!");
            return;
        }

        if (profile == null)
        {
            Debug.LogError("Cannot start a resumed game with a null color profile!");
            return;
        }

        _activeConfiguration = Object.Instantiate(resumedConfig);
        _activeColorProfile = Object.Instantiate(profile);
        _activeColorProfile.Scheme = _colorScheme;

        // Not expected (the menu initialises first), but never leave the menu slot null.
        if (_menuConfiguration == null)
        {
            _menuConfiguration = _activeConfiguration;
        }
    }

    /// <summary>Makes the menu's configuration the active one: called when a new game starts from the menu.</summary>
    public static void UseMenuConfiguration()
    {
        if (_menuConfiguration == null)
        {
            Debug.LogWarning("GameConfigurationManager not initialized. Call Initialize() first.");
            return;
        }

        _activeConfiguration = _menuConfiguration;
    }

    /// <summary>
    /// The main menu's Resume button calls this before loading the gameplay scene. The choice lives in memory only, so a
    /// killed app can never leave it set (CC-051); the menu and the game run in one process.
    /// </summary>
    public static void RequestResume() => _resumeRequested = true;

    /// <summary>The main menu's Start Game button calls this: the gameplay scene starts a new game (CC-051).</summary>
    public static void RequestNewGame() => _resumeRequested = false;

    /// <summary>
    /// Returns whether the gameplay scene should resume the saved game, and clears the choice so it is used once (CC-051).
    /// </summary>
    public static bool TakeResumeRequest()
    {
        bool requested = _resumeRequested;
        _resumeRequested = false;
        return requested;
    }

    /// <summary>
    /// Removes the pre-CC-051 PlayerPrefs resume flag once at startup, so an old install can't resume a stale save.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    internal static void DeleteLegacyLoadFromSaveKey()
    {
        if (!PlayerPrefs.HasKey(LegacyLoadFromSaveKey)) return;

        PlayerPrefs.DeleteKey(LegacyLoadFromSaveKey);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Reset static fields on play mode entry (handles Fast Enter Play Mode)
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _resumeRequested = false;
        _menuConfiguration = null;
        _activeConfiguration = null;
        _activeColorProfile = null;
        _colorScheme = ColorScheme.Paint;
    }

    /// <summary>
    /// Check if the manager has been initialized (the menu configuration exists)
    /// </summary>
    public static bool IsInitialized => _menuConfiguration != null;
}
