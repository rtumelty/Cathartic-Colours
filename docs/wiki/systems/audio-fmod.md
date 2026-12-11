# Audio and FMOD

## Purpose
Describes how the game plays sound: simulation systems create audio event entities carrying an FMOD event path, `AudioSystem` plays them as one-shots, and FMOD for Unity loads banks that were built from the separate FMOD Studio project. Also records what the FMOD Studio project and the built banks contain, and how to rebuild the banks.

Unity paths are relative to the Unity project folder (`Cathartic Colours/`); FMOD Studio paths are relative to the repo root and start with `Cathartic Colours - FMOD/`.

## Key files
| File | Role |
|---|---|
| `Assets/Scripts/ECS/Utilities/FMODEventPaths.cs` | The event path constants, six `event:/SFX/…` paths, all in the FMOD project and banks (since CC-066) |
| `Assets/Scripts/ECS/Utilities/SafeOneShot.cs` | Plays a one-shot without throwing; reports a missing event once per path (CC-064) |
| `Assets/Scripts/ECS/Utilities/AudioMute.cs`, `Assets/Tests/Support/TestRunAudio.cs` | Mute FMOD's output in unattended test runs (CC-081, [below](#silent-test-runs-cc-081)) |
| `Assets/Scripts/ECS/Components/AudioEventComponent.cs` | Event entity component (`FixedString64Bytes EventPath`) |
| `Assets/Scripts/ECS/Systems/AudioSystem.cs` | Plays and destroys audio event entities |
| `Assets/Scripts/ECS/Systems/BoardStepSystem.cs` | Emits move, merge and game-over sounds for accepted moves (since CC-006.3) |
| `Packages/com.fmod.fmod-for-unity.v204/` | FMOD for Unity 2.04.00, an embedded UPM package ([ADR-003](../decisions/ADR-003-fmod-embedded-package.md)); was `Assets/Plugins/FMOD/` (2.03.11) before CC-033 |
| `Assets/Resources/FMOD/FMODStudioSettings.asset` | FMOD for Unity settings (the event cache `FMODStudioCache.asset` beside it is gitignored) |
| `Assets/Scenes/MainMenu.unity`, `Assets/Scenes/Gameplay scene.unity` | Each has an FMOD `StudioListener` component (on the camera object) |
| `Cathartic Colours - FMOD/Cathartic Colours - FMOD.fspro` | FMOD Studio project file |
| `Cathartic Colours - FMOD/Build/Desktop/Master.bank`, `Master.strings.bank` | Built Desktop banks for the editor and Windows builds (committed) |
| `Cathartic Colours - FMOD/Build/Mobile/Master.bank`, `Master.strings.bank` | Built Mobile banks for Android builds (committed) |
| `Cathartic Colours - FMOD/.gitignore` | Ignores FMOD Studio's per-machine folders `.cache/`, `.user/` and `.unsaved/` |
| `tools/build-fmod-banks.ps1` | Rebuilds the banks from the command line ([Rebuilding the banks](#rebuilding-the-banks)) |

## How it works

### Event entities and `AudioSystem`
- `AudioEventComponent` holds one field, `FixedString64Bytes EventPath` (`Assets/Scripts/ECS/Components/AudioEventComponent.cs`).
- `AudioSystem` is `partial struct AudioSystem : ISystem` in `SimulationSystemGroup`, with no ordering attributes and no `RequireForUpdate`. Each frame it queries every `AudioEventComponent`, calls `SafeOneShot.Play(path.ToString())` (since CC-064; it wraps `RuntimeManager.PlayOneShot` at the origin) and queues `DestroyEntity` on an `EntityCommandBuffer` (`Assets/Scripts/ECS/Systems/AudioSystem.cs`). All sounds therefore play at the origin; there is no 3D positioning, parameter setting or event-instance handle.
- It is unordered against the systems that create events, so a sound may play in the frame it was created or one frame later ([ecs-frame-order.md](ecs-frame-order.md)).
- **Missing events (CC-064).** `RuntimeManager.PlayOneShot(string, Vector3)` catches `EventNotFoundException` (thrown by `PathToGUID` when the path is not in the loaded banks) and logs `"[FMOD] Event not found: <path>"` on every call (`Packages/com.fmod.fmod-for-unity.v204/src/RuntimeManager.cs`). It does not throw, but a sound that is not in the banks yet would flood the Console. `SafeOneShot.Play` (`Assets/Scripts/ECS/Utilities/SafeOneShot.cs`) looks the path up itself, then plays the GUID; any failure (missing event, FMOD not ready) is caught and logged as one `[Audio] Could not play <path>` warning per path for the rest of the session, and later failures are silent. The event entity is destroyed either way. The once-per-path bookkeeping is `SafeOneShot.ShouldReport` (pure, tested in `SafeOneShotTests`).
- **Missing events turn a test red (CC-068).** `SafeOneShot` only warns at runtime, so the EditMode test `Gameplay.Tests.FMODEventPathTests` (`Assets/Tests/EditMode/Presentation/FMODEventPathTests.cs`) checks the built banks instead. It creates its own FMOD Studio system (no-sound output), and for **every platform folder** under the FMOD settings' `SourceBankPath` (today `Desktop` and `Mobile`; a new one is picked up with no test change) loads every `.bank` and lists the events with `getEventList` and `getPath`. Every static `FMODEventPaths` property is found by reflection, so a new path is checked automatically. Any missing path fails the test, with one line per path and platform. There is **no allow-list by design** (Ronan, 2026-12-07): the test stays red while the code asks for a sound the banks lack, as with `InvalidMove` until CC-066 added it. It also fails if it finds no platform folders, a folder with no banks, or no events, so it can't pass on an empty list. It reads the bank files rather than FMOD's editor cache (`EventManager`), which covers one platform and can be stale.

### Event paths and where they are emitted
`Assets/Scripts/ECS/Utilities/FMODEventPaths.cs` (`static class`, each member a `FixedString64Bytes` property):

| Constant | Path | Emitted by |
|---|---|---|
| `BlockMove` | `event:/SFX/BlockMove` | `BoardStepSystem`, once per accepted move (a move that is rejected because the game is over or not waiting for input makes no sound; an invalid move makes only the `InvalidMove` sound, CC-064) |
| `BlockMergeSmall` | `event:/SFX/BlockMergeSmall` | `BoardStepSystem.MergeAudioPath` |
| `BlockMergeMedium` | `event:/SFX/BlockMergeMedium` | `BoardStepSystem.MergeAudioPath` |
| `BlockMergeLarge` | `event:/SFX/BlockMergeLarge` | `BoardStepSystem.MergeAudioPath`; also directly when a merge destroys both blocks (`SimEvent.DestroysBoth`) |
| `GameOver` | `event:/SFX/GameOver` | `BoardStepSystem`, when the move ends the game |
| `InvalidMove` | `event:/SFX/InvalidMove` | `BoardStepSystem`, once for an invalid move (a swipe where nothing can slide or merge, CC-064). Sound added in FMOD Studio by Ronan in CC-066 (a short soft thud from `collision_hallow_01.wav`) |

`MergeAudioPath(moverSize, resultSize)` is called with the moving block's size before the merge and the merge result's size. It returns Small if either is Small, else Medium if either is Medium, else Large. Because a merge result is never smaller than the input, the sound is effectively chosen by the moving block's original size: Small blocks merging gives the Small sound, Medium the Medium sound, Large the Large sound. A merge that clears both blocks always plays the Large sound (`Assets/Scripts/ECS/Systems/BoardStepSystem.cs`, `WriteBack`).

No other script or scene references FMOD events: there are no `StudioEventEmitter` components, no music and no UI sounds (search of `Assets/Scripts` and scenes; the only FMOD components in the two scenes are `StudioListener`).

### FMOD for Unity settings
`Assets/Resources/FMOD/FMODStudioSettings.asset` (the main `FMODUnity.Settings` object):

| Setting | Value | Meaning |
|---|---|---|
| `HasSourceProject` | 1 | A Studio project is linked |
| `sourceProjectPath` | `../Cathartic Colours - FMOD/Cathartic Colours - FMOD.fspro` | Relative to the Unity project folder |
| `sourceBankPath` | `../Cathartic Colours - FMOD/Build` | Bank source folder; per-platform subfolder is appended (see below) |
| `ImportType` | 0 (`StreamingAssets`) | Banks are loaded from streaming assets in builds; the other option is AssetBundle (`Packages/com.fmod.fmod-for-unity.v204/src/Settings.cs`) |
| `TargetAssetPath` | `FMODBanks` | Only used for the AssetBundle import type |
| `BankLoadType` | 0 (`All`) | Load the master banks and all banks listed in `Banks` at start-up |
| `MasterBanks` | `Master` | Loads `Master.strings` then `Master` (`RuntimeManager.BanksToLoad`) |
| `Banks`, `BanksToLoad` | empty | No other banks |
| `AutomaticEventLoading` | 1 | Legacy settings flag; start-up loading is driven by `BankLoadType` (meaning of this flag not confirmed in the plugin source) |
| `AutomaticSampleLoading` | 0 | Bank sample data is not pre-loaded at start-up (`RuntimeManager.cs`) |
| `LoggingLevel` | 1 | |
| `LiveUpdatePort` | 9264 | (per-platform LiveUpdate values are all "not overridden") |
| `AndroidUseOBB` / `AndroidPatchBuild` | 0 / 0 | |
| `Platforms` | 12 entries (Default, Play In Editor, Windows, Mac, Linux, Android, iOS, tvOS, visionOS, WebGL, Mobile Low, Mobile High) | `Default`, `PlayInEditor` and `Android` have `active: 1`; only `Android` overrides `BuildDirectory` (`Mobile`, since CC-004) |

Only start-up bank loading for `ImportType.StreamingAssets` is done by `RuntimeManager.LoadBanks` (`Packages/com.fmod.fmod-for-unity.v204/src/RuntimeManager.cs`). In the Editor the plugin reads banks straight from the source bank path; in a player build the Unity build step copies them to StreamingAssets (standard FMOD for Unity behaviour; not exercised in this repo). `Assets/StreamingAssets` does not exist on disk, and the Unity `.gitignore` ignores `.bank` files under `Assets/StreamingAssets/` (`Cathartic Colours/.gitignore`).

Platform build folders (checked 2026-11-19 in the package source, and on a device in CC-004):
- `Platform.cs` line 720 defaults a platform's `BuildDirectory` to `Desktop`. A property is read from the first platform up the parent chain that is `active` and has the value (`PropertyAccessor.Get`, `Platform.cs` line 584), so the editor and Windows builds read `Build/Desktop/`.
- `PlatformMobileLow.cs` lines 21-25 declare the Android and iOS runtime platforms as the Mobile platform template (`PlatformMobileHigh` inherits it, `PlatformMobileHigh.cs` line 13). Neither sets a build directory.
- Before CC-004, the Android entry was inactive with no `BuildDirectory`, so an Android build packed the **Desktop** banks (checked by MD5 of the APK's `assets/Master.bank`). Since [CC-004](https://github.com/rtumelty/Cathartic-Colours/issues/10), the `PlatformAndroid` entry has `active: 1` and `BuildDirectory: Mobile` (the same as adding an Android override in the FMOD settings window), and the APK's `Master.bank` is byte-identical to `Build/Mobile/Master.bank`. While the editor's build target is Android, play-in-editor reads the Mobile banks too.

The Android native libraries are present under `Packages/com.fmod.fmod-for-unity.v204/platforms/android/lib/`.

### Silent test runs (CC-081)
Unattended test runs make no sound: the command-line PlayMode suite and `tools/run-playthrough.ps1` (editor batch mode), and the on-phone test app (`com.eggspree.colors.tests`). A `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` hook in `CatharticColours.TestSupport`, an assembly that exists only in the editor and in players built with the tests, calls `AudioMute.MuteAll()` when `AudioMute.ShouldMuteTestRun(isEditor, isBatchMode)` is true (any player, or the editor in batch mode). The log says `[Audio] Muted for an unattended test run (CC-081)`.
- It mutes the FMOD core system's master channel group, the last stage before the speakers. Events are still created and play (silently), so `SafeOneShot`, its "Could not play" warning, the CC-068 event-path test and the probe's recent-event list behave as before. `TestRunAudioTests` checks that a real event still has a playing instance while muted.
- Unchanged: play in the editor, tests started from the editor's Test Runner window, and the game on the phone (release and development builds, including the one the `DROID` device cases drive). Audio never feeds the simulation, so recorded-game hashes and timing don't change.

### Local changes to the FMOD package
The package folder is vendor code ([ADR-003](../decisions/ADR-003-fmod-embedded-package.md)). These are the only local changes to it, so the next FMOD update can redo or drop them:
- **`.meta` files re-saved in the Unity 6.6 format (CC-033, 2026-11-19).** 56 files that FMOD 2.04 ships in an older format, below Unity 6.6's minimum, so the editor warned "Open and re-save the file to upgrade" on every open:
  - 29 native plugin metas under `platforms/` (PluginImporter version 1 → 3)
  - 27 editor icon metas under `images/` (TextureImporter version 2 or 9 → 10)

  They were re-saved with `AssetDatabase.ForceReserializeAssets(…, ReserializeMetadata)` from a throwaway editor script. Each plugin keeps the platforms it's enabled for. The only change there is that `libresonanceaudio.so` drops `LinuxUniversal`, a platform Unity 6.6 no longer has. After an FMOD update, check the first editor open for this warning and repeat the re-save if it appears.

### FMOD Studio project layout
`Cathartic Colours - FMOD/` is saved in FMOD Studio 2.04 (checked 2026-11-19). Tracked paths:

| Path | Contents |
|---|---|
| `Cathartic Colours - FMOD.fspro` | Project stub: an empty `<objects serializationModel="Studio.02.04.00" />` |
| `Metadata/` | The saved project: one XML file per object. Subfolders (file counts): `Asset` 1, `AudioFile` 120, `Bank` 1 (`Master`), `BankFolder` 1, `CurvePresetFolder` 1, `DataFile` 2, `EffectPresetFolder` 1, `EncodingSetting` 2, `Event` 5, `EventFolder` 1, `ParameterPresetFolder` 1, `Platform` 2, `ProfilerFolder` 1, `Return` 1, `SandboxFolder` 1, `SnapshotGroup` 1 (the other subfolders are empty); plus `Master.xml`, `Mixer.xml`, `Tags.xml`, `Workspace.xml` |
| `Metadata/Event/` | The six game events (in the `SFX` event folder, `Metadata/EventFolder/`), matching the `FMODEventPaths` constants |
| `Assets/` | 122 source audio files |
| `Build/Desktop/` | `Master.bank` (88,512 bytes), `Master.strings.bank` (972 bytes) |
| `Build/Mobile/` | `Master.bank` (174,912 bytes), `Master.strings.bank` (972 bytes) |
| `.gitignore` | Ignores the three folders below |

Ignored (per-machine, not in git since CC-003):

| Path | Contents |
|---|---|
| `.cache/` | Build cache and build records; FMOD uses it to skip banks that are up to date |
| `.user/` | Per-user editor layout |
| `.unsaved/` | FMOD Studio's store of unsaved edits. FMOD Studio 2.04 also writes per-user layout copies here when it closes |

Of the metadata files, 12 carry `Studio.02.04.00` and 134 still carry `Studio.02.03.00`. That is normal: FMOD rewrites a file only when it changes. Do not edit them by hand.

### Platforms and encodings
The project has two platforms, each with its own bank subfolder and encoding:

| Platform | Id | Subdirectory | Encoding |
|---|---|---|---|
| Desktop | `{37b3f97d-8431-4d11-921a-8c684c5c3073}` | `Desktop` | Vorbis, quality 37 (`encodingFormat` 3) |
| Mobile | `{f18948da-0041-47ce-a9e1-bfa9fb3c5bb5}` | `Mobile` | FADPCM, 24 kHz (`encodingFormat` 1, `sampleRate` 24000) |

The encodings were kept as Ronan set them (decision D3 of CC-003). Revisit them in CC-017 (performance). Which of the two folders Unity uses on each platform: see "Platform build folders" above.

### Rebuilding the banks
The banks in `Build/` are committed so Unity builds and plays from a clean checkout without FMOD Studio. After any change in FMOD Studio:
1. Save the project in FMOD Studio (Ctrl+S), then close FMOD Studio. Unsaved changes are not built.
2. Run the script from the repo root:
   `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\build-fmod-banks.ps1`
3. Commit the changed files in `Build/` together with the changed files in `Metadata/`.

Options: `-Platforms Desktop,Mobile` (default: both), `-Diagnostic` (validate the project, then build), `-FmodStudioCl <path>`, `-LogDir <dir>`. The script wraps `fmodstudiocl.exe -build` from FMOD Studio 2.04.00 (default path `C:\Program Files\FMOD SoundSystem\FMOD Studio 2.04.00\fmodstudiocl.exe`), writes logs to `%TEMP%\fmod-bank-build-<timestamp>`, lists the banks written and returns the tool's exit code. If the tool is missing it prints a message and exits 1.

Notes:
- FMOD skips banks whose build records in `.cache/` are current, so a run on an unchanged project may write nothing.
- A build from a fresh checkout (no `.cache/`) wrote banks byte-identical to the committed ones (checked 2026-11-19), and `-Diagnostic` reported no errors or warnings.
- Never run it against a project that is open in FMOD Studio. Agents run it only in the sandbox copy.

## Interactions with other systems
- Event entities are created inside the simulation: [ecs-frame-order.md](ecs-frame-order.md) (event entity table, unordered `AudioSystem`) and [merge-rules.md](merge-rules.md) (which merges happen).
- No presentation code plays sound; there is no audio setting in the menu or in `GameConfiguration` ([configuration.md](configuration.md)).
- Android builds pack the Mobile banks, and sound plays on a device (verified in [CC-004](https://github.com/rtumelty/Cathartic-Colours/issues/10): Ronan's smoke test on a Samsung SM-S911B, 2026-11-19).

## Known issues
- `AudioSystem` is unordered against the systems that create events, so playback timing is not deterministic. [ecs-frame-order.md](ecs-frame-order.md)
- Note (design, confirmed by Ronan 2026-11-18): the merge sound is selected from the moving block's size, i.e. the *input* size, not the size produced (e.g. Medium + Medium plays `BlockMergeMedium` although a Large block results). This is a naming choice, not an issue (`Assets/Scripts/ECS/Systems/BoardStepSystem.cs`, `MergeAudioPath`).

## Related test cases
- [Audio](../test-plan.md#audio-audio): TP-AUDIO-01 to TP-AUDIO-07; [Editor and tooling](../test-plan.md#editor-and-tooling-tool): TP-TOOL-04.
