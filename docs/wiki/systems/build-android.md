# Android build

## Overview
Describes how an Android development APK of Cathartic Colours is built from the command line, what the Android player settings and build profiles are, and how to install the result on a phone. The build is set up by [CC-004](https://github.com/rtumelty/Cathartic-Colours/issues/10) (see [the feature page](../features/CC-004-android-dev-builds.md)). Release builds are signed with the upload key from environment variables since [CC-071](https://github.com/rtumelty/Cathartic-Colours/issues/165) (see [Release signing](#release-signing-cc-071)); publishing to Google Play is being added by the same item.

Unity paths are relative to the Unity project folder (`Cathartic Colours/`); repo paths are relative to the repo root.

## Key files
| File | Role |
|---|---|
| `tools/build-android.ps1` | Command-line wrapper: fetches `develop`, works out the version code, passes `-versionBase <n> -versionAhead <n>` to Unity, runs it in batch mode, prints the APK path. `-PrintVersionCode` prints the code without building |
| `Cathartic Colours/Assets/Editor/Build/AndroidBuild.cs` | Editor entry points `CatharticColours.Build.AndroidBuild.CommandLine` (any profile) and `AndroidBuild.Release` (the release profile, signed, probe-checked; CC-071) |
| `Cathartic Colours/Assets/Editor/Build/AndroidBuildArgs.cs` | Pure helpers: `-versionCode` parsing, `-versionBase` and `-versionAhead` parsing, composition of the version code with its limits (`TryComposeVersionCode`), the output file name, and since CC-071 reading the signing variables (`TryReadReleaseSigning`) and the release probe check (`TryCheckReleaseHasNoProbe`) |
| `Cathartic Colours/Assets/Editor/Build/CatharticColours.Build.Editor.asmdef` | The editor-only assembly `CatharticColours.Build.Editor` |
| `Cathartic Colours/Assets/Tests/EditMode/Build/` | EditMode tests for `AndroidBuildArgs` (assembly `CatharticColours.Build.Editor.Tests`) |
| `Cathartic Colours/Assets/Settings/Build Profiles/Android™ Development.asset` | The development build profile used by the script by default |
| `Cathartic Colours/Assets/Settings/Build Profiles/Android™ Development (Debuggable).asset` | The same with script debugging on, built with `-Profile Debuggable` (CC-043) |
| `Cathartic Colours/Builds/Android/` | Output folder for APKs (git-ignored by `/[Bb]uilds/`) |

## Player settings
Set in `Cathartic Colours/ProjectSettings/ProjectSettings.asset`:

| Setting | Value | Notes |
|---|---|---|
| Application id | `com.eggspree.colors` (company name `Egg Spree Games`) | Permanent once the app is on Google Play. Set by [CC-070](https://github.com/rtumelty/Cathartic-Colours/issues/162), replacing `com.catharticcolours.game` ([CC-004 D1](../features/CC-004-android-dev-builds.md#decisions)) |
| Version name | `bundleVersion` = `0.0.1` | Bumped by hand |
| Version code | `base × 100 + ahead` (see below) | Set on each build and restored afterwards, so the working tree stays clean |
| Minimum API level | 26 | |
| Target API level | highest installed | `AndroidTargetSdkVersion` is 0 |
| Scripting backend | IL2CPP | |
| Target architecture | ARM64 only | |

The version code is `base × 100 + ahead` ([CC-039](../features/CC-039-version-codes.md)):
- `base` is the number of commits on `develop` where the build's branch left it, that is `git rev-list --count` at the merge base with `origin/develop`.
- `ahead` is the number of commits the build is past `develop`: `0` on `develop`, at most `99`.

Why: pull requests are squash-merged, so a merge adds one commit to `develop` while the branch may have many. The old code (the branch's own commit count) let a feature build outrank a later `develop` build, and Android refused to install over it without an uninstall, which deletes the saved game. A merge raises `base` by one, which is worth 100, so every `develop` build after a merge beats every build from the merged branch. Rebasing onto or merging `develop` also raises `base`. This supersedes [CC-004](../features/CC-004-android-dev-builds.md) decision D2. Develop's code was 7900 when this was built; the codes on the phone were about 90, so no uninstall was needed.

Limits and trade-offs:
- `ahead` over 99 fails the build and asks for a rebase onto or merge of `develop`.
- The code must stay within Google Play's maximum of 2,100,000,000.
- Two branches cut from the same `develop` commit can get the same code. That is fine for development builds, which are installed one at a time. Store builds come from `master` and are settled in [CC-036](https://github.com/rtumelty/Cathartic-Colours/issues/57).

The version name does not change by itself.

## Build profiles
Profiles are in `Cathartic Colours/Assets/Settings/Build Profiles/`.

| Profile | `-Profile` | Settings | Use |
|---|---|---|---|
| Android™ Development | `Development` (default) | Development build on, **Autoconnect Profiler off**, **script debugging off**, debug symbols **Symbol Table**, APK | Everyday device testing |
| Android™ Development (Debuggable) | `Debuggable` | The same, but script debugging on (wait for managed debugger off) and Autoconnect Profiler on | When a C# debugger has to attach, or for profiling from the first frame ([CC-017](https://github.com/rtumelty/Cathartic-Colours/issues/29)) |
| Android™ | `Release` | Release settings, symbols Symbol Table, builds an App Bundle, signed with the upload key (CC-071) | Google Play uploads ([Release signing](#release-signing-cc-071)) |

The development settings were chosen in [CC-043](https://github.com/rtumelty/Cathartic-Colours/issues/76) ([feature page](../features/CC-043-android-build-times.md#cc-0432--experiments-2026-11-20)):
- **Debug symbols Symbol Table (was Full):** Gradle no longer extracts full native debug data from the IL2CPP library on every changed build. Native crash stacks keep function names but lose file and line numbers.
- **Script debugging off (was on):** IL2CPP no longer adds debugger code to every method. The library drops from 352 MB to 96 MB, and a clean build from about 31 to 14 minutes. The cost is that no C# debugger can attach; use the Debuggable profile for that.
- **Autoconnect Profiler off in Development, on in Debuggable** ([CC-050](https://github.com/rtumelty/Cathartic-Colours/issues/111)): with it on, each cold start waited about 12 s for a profiler when none was listening (measured in CC-047). A development build can still be profiled without it: open the Profiler in the editor and pick the phone in its target list after the app has started. Use the Debuggable profile when the profiler has to be attached from the first frame (CC-017).

**Getting a debuggable build:** `tools\build-android.ps1 -Profile Debuggable`, then install it as usual. The app starts without waiting for a debugger, and a debugger can attach later ([D3](../features/CC-004-android-dev-builds.md#decisions)). Both development profiles write the same `...-dev.apk` file name. **Switching profiles costs one full C++ rebuild:** the first build after a switch recompiles all IL2CPP C++, about 14 to 30 minutes, and so does switching back.

## Build code
- The build class lives in its own editor-only assembly, `CatharticColours.Build.Editor`, so its EditMode tests can reference it ([D4](../features/CC-004-android-dev-builds.md#decisions)). This follows the `CatharticColours.Simulation` pattern.
- `AndroidBuild.CommandLine` (the script's entry point; `AndroidBuild.Development` is kept and does the same):
  - reads `-versionCode <n>`, or `-versionBase <n>` and `-versionAhead <n>` to compose the code (`AndroidBuildArgs.TryComposeVersionCode`), and the optional `-buildProfile <name>` from the command line;
  - loads the profile from `AndroidBuildArgs.ProfileAssetPath`;
  - sets the version code and calls `BuildPipeline.BuildPlayer` with the profile;
  - restores the previous version code in a `finally` block and saves the assets.
- The profile's own `m_Development` and `m_BuildAppBundle` flags are read through `SerializedObject`, without changing the asset. They name the output `Cathartic Colours/Builds/Android/CatharticColours-<versionName>-<versionCode>-<dev|release>.<apk|aab>` (`AndroidBuildArgs.OutputFileName`). The log line is `APK: <path>` or `AAB: <path>`.
- Exit codes: `0` success, `1` build failed (the build report's errors are logged), `2` bad arguments (missing or non-numeric `-versionCode`; `-versionBase` or `-versionAhead` missing or non-numeric; `ahead` over 99; a composed code over 2,100,000,000; empty `-buildProfile`; a profile name with path characters; since CC-071 also a missing signing variable or keystore file, a release build that is a development build or defines `DEVELOPMENT_BUILD`, or `AndroidBuild.Release` given another profile), `3` build profile not found.
- Only the argument parsing, profile names, file name, signing variables and release probe check are unit-tested (`AndroidBuildArgsTests`, `ReleaseSigningTests`). The Unity build call is not.

## Running a build
From the repo root, with the Unity editor closed:

```
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\build-android.ps1
```

Options:
- `-Profile <name>`: the build profile. `Development` (the default) is `Android™ Development`. `Release` is `Android™`, the release profile, which makes an App Bundle (`...-release.aab`) signed with the upload key. It needs the four `CC_ANDROID_*` variables ([Release signing](#release-signing-cc-071)) and is probe-checked after the build. Any other name is the asset name of a profile in `Assets/Settings/Build Profiles/` ([CC-043](https://github.com/rtumelty/Cathartic-Colours/issues/76)).
- `-VersionCode <n>`: use this code instead of the composed code. Git is not used.
- `-PrintVersionCode`: prints `Develop base`, `Commits ahead of develop` and `Version code`, then exits 0 without starting Unity. With `-VersionCode <n>` it prints that code only.
- `-UnityExe <path>`: the Unity editor. The default is `<editors folder>\<version>\Editor\Unity.exe`, worked out by `tools/unity-editor.ps1` (CC-072). The version comes from `ProjectSettings/ProjectVersion.txt`. The editors folder is the `UNITY_EDITORS_DIR` environment variable, or the Unity Hub default `C:\Program Files\Unity\Hub\Editor` when it isn't set. Now that's `C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe`. If that editor isn't installed, the script names the version it needs.
- `-LogDir <dir>`: where `unity-build.log` goes, default a new folder under `%TEMP%`.
- `-SkipVersionCode`: leaves all version arguments (`-versionCode`, `-versionBase`, `-versionAhead`) off the Unity command line. Only for testing the failure path (TP-DROID-02).

**Fetch behaviour:** before working out the code, the script runs `git fetch origin develop`, so `base` is current. If the fetch fails (for example offline), it prints a yellow warning and uses the local `origin/develop`, which may be out of date. If there is no `origin/develop` at all, the script fails and asks for a fetch or `-VersionCode <n>`.

The script exits with Unity's exit code. It refuses to start if the project looks open in the editor (`Temp/UnityLockfile` exists).

Notes:
- Run it in the agent sandbox only (`CLAUDE.local.md`), never in the manual copy that Ronan has open in Unity.
- **Build times** (CC-043, development profile, warm `Library/` unless noted; see [the feature page](../features/CC-043-android-build-times.md#results)):

  | Build | Before CC-043 | After |
  |---|---|---|
  | Clean (`Library/Bee` deleted) | 31:14 | 13:17 |
  | Unchanged rebuild | 1:05 | 1:11 |
  | One-line C# change | 4:33 | about 1:50 |
  | First build after switching profile | about 30 min | 12:19 back to Development; 28:15 to Debuggable |

  The 17 to 21 minute builds seen before CC-043 followed C# changes on other branches, which made IL2CPP recompile hundreds of C++ files.
- **Windows Defender exclusions** (Ronan's machine, set in CC-043; they save about 25 s per build). Windows Security → Virus & threat protection → Manage settings → Exclusions → Folder:
  - `E:\Projects\Cathartic-Colours\Cathartic Colours\Library`
  - `E:\Projects\Cathartic-Colours\Cathartic Colours\Temp`
  - `%USERPROFILE%\.gradle`
  - `C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Data\PlaybackEngines\AndroidPlayer` (the folder of the editor in use, so it needs adding again after each editor upgrade)

  Exclusions lower protection for those folders. They are a security setting, so only Ronan changes them.
- **After a code change the APK file can carry dead space** (for example 235 MB for 136 MB of contents). Gradle's incremental packaging leaves the old copy of the replaced library in the file. It installs normally.
- **Unity Services Symbol Upload** (about 7 s per build) runs because Unity's Engine Diagnostics is on. With no Unity Cloud token it uploads nothing. Turning Diagnostics off is project-wide, also affects release, and recompiles all C++, so it's left to [CC-036](https://github.com/rtumelty/Cathartic-Colours/issues/57). Build profiles also carry their own `m_BuildProfileEngineDiagnosticsState`, which may allow a development-only switch.
- Output: the APK, plus a `_BackUpThisFolder_ButDontShipItWithYourGame` folder holding the IL2CPP symbols. Keep the symbols for crash reports; do not ship them.
- Run the script from Git Bash or a normal terminal. A background PowerShell runner once killed the wrapper (exit 255) while Unity carried on building. Once (CC-043), with output redirected to a file, the script's last `Write-Host` failed with an empty error and the script exited 1 after Unity had exited 0 and written the APK. If that happens, check `Exit code:` in the output and the `APK:` line in the log.

## Reading a slow build
Added by [CC-043](https://github.com/rtumelty/Cathartic-Colours/issues/76) ([feature page](../features/CC-043-android-build-times.md)). Unity's own records are enough to see where the time went. No custom tooling is needed.

| Source | Where | What it shows |
|---|---|---|
| Unity build trace | `Library/Bee/buildreport.json` (overwritten by each build; copy it to keep it) | The whole player build as a timeline: every step Unity, IL2CPP, the C++ compiler, the linker and the post-process tasks take, per thread. Chrome trace format. |
| Bee backend traces | `Library/Bee/backend*.traceevents` (rotating) | The same backend steps, plus why each node ran: `OutputFilesMissingFor <node>` means its output was missing, `CheckInputSignature` that its inputs were checked. |
| Editor log | the `-LogDir` folder, `unity-build.log` | `Android PostProcess task "<name>" took <n> ms` lines (Gradle, symbol upload, moving the output), `Asset Pipeline Refresh ... Total` at startup, and the `Android build Succeeded: ... <time>` summary. |

To open a trace, go to `ui.perfetto.dev` (it runs locally in the browser and uploads nothing) or `chrome://tracing`, and load the file. In the `Unity` process, `Build player` → `Postprocess built player` holds most of the time. Inside it, `Incremental player build` is the IL2CPP and C++ part. `Building Gradle project` is Gradle. Look for `IL2CPP_CodeGen`, `C_Android_arm64` (one per C++ object file compiled), `Link_Android_arm64` and the `CopyFiles` of `libil2cpp.so`.

For a quick text summary of the log:

```
Select-String -Path "<log dir>\unity-build.log" -Pattern 'PostProcess task .* took \d{4,}|Android build Succeeded|InitialRefreshV2'
```

**Not used:** the Build Report Inspector package (`com.unity.build-report-inspector` 0.3.0-preview, from 2022) doesn't compile on Unity 6.6. The analyzer rejects its use of `BinaryFormatter` (error UAC0023). Gradle's online build scans publish to an outside service, so they aren't used either.

## Checking an APK
The Android SDK is installed with Unity at `C:\Program Files\Unity\Hub\Editor\<version>\Editor\Data\PlaybackEngines\AndroidPlayer\SDK` (now 6000.7.0f1; `Get-UnityAndroidSdkDir` in `tools/unity-editor.ps1` returns it). To check the package and version code:

```
"<SDK>\build-tools\36.0.0\aapt.exe" dump badging "<apk>"
```

The first line shows `package: name='com.eggspree.colors' ... versionCode='<n>' versionName='0.0.1'`.

## Installing on a phone
Ronan's phone needs Developer options and USB debugging on, and the phone must accept the "Allow USB debugging" prompt.

```
"<SDK>\platform-tools\adb.exe" devices
"<SDK>\platform-tools\adb.exe" install -r "<apk>"
```

`devices` should list the phone as `device`. `install -r` replaces an older build and keeps its data, so the saved game survives ([TP-DROID-03](../test-plan.md#android-build-droid)).

## Development builds and the state probe (CC-047)
- **State probe:** development builds (both development profiles, and the test app) contain a read-only state probe, which lets an agent read the game on the phone. Release builds don't. See [the state probe](test-automation.md#the-state-probe-development-builds) and [ADR-007](../decisions/ADR-007-device-test-automation.md). Check a package with `tools\check-probe.ps1 -Apk <package> -Expect Absent` (the release `.aab`) or `-Expect Present` (a development `.apk`).
- **Cold start:** the Android Development profile has Autoconnect Profiler off since CC-050 ([#111](https://github.com/rtumelty/Cathartic-Colours/issues/111)), so a cold start no longer waits about 12 s for a profiler: on the S23 a development build is ready in about 4.5 s, down from 14 s (measured 2026-11-30), and TP-DROID-09's limit is 10 s. The Debuggable profile still waits, because it keeps Autoconnect on.
- **Test apps:** `tools/device-tests.ps1` installs the Test Framework's test app as `com.eggspree.colors.tests` (named "Cathartic Colours Tests"). It installs beside the game and never replaces it.
- **Settings files:** a build rewrites `Cathartic Colours/ProjectSettings/ProjectSettings.asset` and `Cathartic Colours/Assets/Graphics/UniversalRenderPipelineGlobalSettings.asset` with no real changes. `tools/device-tests.ps1` restores them itself. After a manual build, run `git diff --ignore-cr-at-eol -- <file>`; if it prints nothing, revert the file with `git checkout -- <file>`.

## Release signing (CC-071)
Release builds (`-Profile Release`) are signed with the **upload key** ([CC-071](https://github.com/rtumelty/Cathartic-Colours/issues/165), [feature page](../features/CC-071-play-test-track-publishing.md) D5, D6). Google Play App Signing holds the app signing key; ours only proves an upload is ours, and Play support can reset it if it's lost.

The key is never in git or in any clone. The build reads it from four environment variables:

| Variable | Holds |
|---|---|
| `CC_ANDROID_KEYSTORE_PATH` | Full path to the upload keystore file |
| `CC_ANDROID_KEYSTORE_PASS` | The keystore password |
| `CC_ANDROID_KEY_ALIAS` | The key alias (`upload`) |
| `CC_ANDROID_KEY_ALIAS_PASS` | The key password (the same as the keystore password for a PKCS12 keystore, which `keytool` makes by default) |

- `build-android.ps1 -Profile Release` checks all four are set and the keystore file exists before starting Unity, and exits 2 naming the missing **variables** (never their values). It builds through `AndroidBuild.Release`, which checks them again and refuses a development profile or a `DEVELOPMENT_BUILD` define (the state probe would ship, [ADR-007](../decisions/ADR-007-device-test-automation.md)). After the build the script runs `tools\check-probe.ps1 -Expect Absent` on the `.aab` and exits 1 if the probe is in it.
- During the build `AndroidBuild` puts the signing values into the player settings in memory and restores the old ones afterwards, so `ProjectSettings.asset` is unchanged. Nothing logs the values. Unity does write them into the generated Gradle project under `Library/Bee/` for the build, which is git-ignored and stays on the PC.
- Development builds ignore the variables and stay debug-signed.
- In CI the variables come from GitHub Actions secrets with the same names (CC-071.3).

### Creating the upload keystore (MANUAL, Ronan, once)
Only Ronan holds the key that proves future uploads are his, so only he creates it and types its password.
1. Make a folder outside every clone, for example `%USERPROFILE%\AndroidKeys`.
2. In PowerShell, run `keytool` from Unity's JDK. It asks for the password twice and for your name and organisation; it does not echo the password, and nothing goes into the shell history:
   ```
   & "C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe" -genkeypair -v -keystore "$env:USERPROFILE\AndroidKeys\eggspree-colors-upload.keystore" -alias upload -keyalg RSA -keysize 2048 -validity 10000
   ```
   `-validity 10000` is about 27 years; Google asks for at least 25. Use a long, unique password and save it in your password manager.
3. Back up the `.keystore` file off the machine (for example as an attachment in the password manager, or on an encrypted drive).
4. Check it: `keytool -list -keystore "$env:USERPROFILE\AndroidKeys\eggspree-colors-upload.keystore"` asks for the password and lists one `PrivateKeyEntry` named `upload`.

### Signing a build by hand
Set the variables for this PowerShell window only (not as permanent user variables), then build:
```
$env:CC_ANDROID_KEYSTORE_PATH = "$env:USERPROFILE\AndroidKeys\eggspree-colors-upload.keystore"
$env:CC_ANDROID_KEY_ALIAS = 'upload'
$secure = Read-Host 'Upload keystore password' -AsSecureString
$env:CC_ANDROID_KEYSTORE_PASS = [Runtime.InteropServices.Marshal]::PtrToStringBSTR([Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure))
$env:CC_ANDROID_KEY_ALIAS_PASS = $env:CC_ANDROID_KEYSTORE_PASS
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\build-android.ps1 -Profile Release
```
Close the window afterwards so the password leaves the environment. Agents never run this with the real key; they test signing with a throwaway keystore.

## FMOD banks
Android builds pack the Mobile banks, `Cathartic Colours - FMOD/Build/Mobile/`, not the Desktop ones. This is set by the `PlatformAndroid` entry in `Assets/Resources/FMOD/FMODStudioSettings.asset` ([CC-004](https://github.com/rtumelty/Cathartic-Colours/issues/10)). See [Audio and FMOD](audio-fmod.md#fmod-for-unity-settings) for the settings and the bank layout.

## Working tree after a build
The five settings files that Unity 6.6 re-saved on every build (adding default fields from the upgrade) were committed with their new defaults in [CC-040](https://github.com/rtumelty/Cathartic-Colours/issues/69), so a build leaves the working tree clean, apart from the two settings files in [Development builds and the state probe](#development-builds-and-the-state-probe-cc-047). The Android version code is still set and restored by the build itself.

## Later work
- [CC-071](https://github.com/rtumelty/Cathartic-Colours/issues/165): release signing (done in CC-071.1), Play Console setup and automatic upload to the closed testing track on every merge to `develop`.
- [CC-036](https://github.com/rtumelty/Cathartic-Colours/issues/57): the production launch.
- [CC-017](https://github.com/rtumelty/Cathartic-Colours/issues/29): profiling on device, which uses this build.

## Related test cases
- [Android build](../test-plan.md#android-build-droid): TP-DROID-01 to TP-DROID-15.
