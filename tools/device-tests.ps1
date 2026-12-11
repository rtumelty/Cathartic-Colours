# device-tests.ps1
# Runs PlayMode tests on a connected Android phone in a separate test app (CC-047, ADR-007). Targets Windows PowerShell 5.1.
#
#   powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\device-tests.ps1 (-Category "TP_STD_04;TP_STD_05" | -Filter <regex>) [-OutDir <dir>] [-Serial <id>] [-SkipBuild <apk>] [-BuildTimeoutMinutes 40] [-RunTimeoutMinutes 20] [-UnityExe <path>]
#
# What it does, in order. It stops at the first problem and never waits or retries without limit:
#   1. Checks the phone: one device in adb (or -Serial), screen on and unlocked. If not: exit 3.
#   2. Builds the test app with Unity's Test Framework (-runTests -testPlatform Android), build only: the
#      CC_TEST_PLAYER_APK variable makes CatharticColours.TestPlayer.TestPlayerBuildModifier skip the install, launch
#      and editor connection, and exit the editor when the build is done. The chosen tests are built into the app.
#      Unity is killed if it runs past -BuildTimeoutMinutes. Settings files that were unchanged before the build
#      and that Unity rewrote are restored from git.
#   3. Checks the APK's package is com.eggspree.colors.tests. It never installs anything else.
#   4. Installs the test app, launches it, and waits for the "done" marker it writes when the tests finish
#      (TestSupport.DeviceTestResults). Exit 4 if the app stops without it or the run passes -RunTimeoutMinutes.
#   5. Pulls results.xml and the screenshots, saves the app's logcat, and stops the test app.
#
# Output in -OutDir (default TestResults\device\<yyyyMMdd-HHmmss>): results.xml, screenshots\, unity.log, logcat.txt,
# summary.txt and the APK in player\.
# Exit codes: 0 all tests passed; 1 a test failed; 2 usage or setup error (Unity, adb, project open, build failed);
# 3 the phone isn't connected, awake and unlocked; 4 the app crashed, stopped without results, or timed out.
#
# Phone safety: never changes phone settings, never uninstalls anything, and only installs the test app. The game
# (com.eggspree.colors) and its save are never touched. Run it in the agent sandbox only.

param(
    [string]$Category,
    [string]$Filter,
    [string]$OutDir,
    [string]$Serial,
    [string]$SkipBuild,
    [int]$BuildTimeoutMinutes = 40,
    [int]$RunTimeoutMinutes = 20,
    [string]$UnityExe
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

. (Join-Path $PSScriptRoot 'unity-editor.ps1')
if (-not $UnityExe) { $UnityExe = Get-UnityEditorPath }

$TestAppId = 'com.eggspree.colors.tests'
$Activity = 'com.unity3d.player.UnityPlayerGameActivity'
$DeviceFolder = "/storage/emulated/0/Android/data/$TestAppId/files/cc-test-results"
$RepoRoot = Split-Path -Parent $PSScriptRoot
$ProjectDir = Join-Path $RepoRoot 'Cathartic Colours'
$LockFile = Join-Path $ProjectDir 'Temp\UnityLockfile'
$SdkDir = Get-UnityAndroidSdkDir -UnityExe $UnityExe
$Adb = Get-UnityAdbPath -UnityExe $UnityExe
# Settings files the test build may rewrite (CC-047.1, CC-065): the Test Framework changes engine stripping, the
# managed code variant, the app id and the scene list for a test player, and Unity re-serialises the render pipeline
# and build profile assets. Each is read before the build and written back byte for byte afterwards if it changed,
# whatever its git state, so changes someone made before the run are kept and nothing the build wrote stays.
function Get-WatchedSettings {
    $files = @()
    $files += Get-ChildItem -LiteralPath (Join-Path $ProjectDir 'ProjectSettings') -Filter '*.asset' -File
    $files += Get-ChildItem -LiteralPath (Join-Path $ProjectDir 'Assets/Settings/Build Profiles') -Filter '*.asset' -File -ErrorAction SilentlyContinue
    foreach ($relative in @('Assets/Settings/Rendering/UniversalRP.asset', 'Assets/Graphics/UniversalRenderPipelineGlobalSettings.asset')) {
        $path = Join-Path $ProjectDir $relative
        if (Test-Path -LiteralPath $path -PathType Leaf) { $files += Get-Item -LiteralPath $path }
    }
    return @($files | ForEach-Object { $_.FullName })
}

function Show-Usage {
    Write-Host 'Usage: tools\device-tests.ps1 (-Category "TP_STD_04;TP_STD_05" | -Filter <regex>) [-OutDir <dir>] [-Serial <id>] [-SkipBuild <apk>] [-BuildTimeoutMinutes 40] [-RunTimeoutMinutes 20]'
}

# Runs a native command and returns its text output and exit code, without 'Stop' turning stderr into an exception.
function Invoke-Native {
    param([string]$Exe, [string[]]$Arguments)
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $output = & $Exe @Arguments 2>&1
        $code = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $previous
    }
    return [pscustomobject]@{ Output = ((@($output | ForEach-Object { [string]$_ }) -join "`n").Trim()); Code = $code }
}

function Invoke-Adb {
    param([string[]]$Arguments)
    $all = @()
    if ($Serial) { $all += @('-s', $Serial) }
    return Invoke-Native -Exe $Adb -Arguments ($all + $Arguments)
}

# Starts the adb server detached, with no redirected output (CC-053). A server that a captured adb call starts inherits the
# output pipe and the call never returns. Does nothing if the server is already running. Exit 2 if it doesn't start in 30 s.
function Start-AdbServer {
    $p = Start-Process -FilePath $Adb -ArgumentList 'start-server' -WindowStyle Hidden -PassThru
    $null = $p.Handle # PowerShell 5.1 only reports ExitCode if the handle was opened before the process exits
    if (-not $p.WaitForExit(30000)) {
        Write-Summary 'adb start-server did not finish within 30 seconds.'
        exit 2
    }
}

function Test-UnityLocked {
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path)) { return $false }
    try {
        $stream = [IO.File]::Open($Path, [IO.FileMode]::Open, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
        $stream.Close()
        return $false
    } catch {
        return $true
    }
}

function Write-Summary {
    param([string]$Text)
    Add-Content -LiteralPath (Join-Path $OutDir 'summary.txt') -Value $Text -Encoding UTF8
    Write-Host $Text
}

# Stops the test app and keeps whatever it logged. Safe to call more than once.
function Stop-TestApp {
    if ($script:deviceTime) {
        $log = Invoke-Adb @('logcat', '-d', '-v', 'time', '-T', $script:deviceTime)
        [IO.File]::WriteAllText((Join-Path $OutDir 'logcat.txt'), $log.Output, (New-Object Text.UTF8Encoding($false)))
    }
    Invoke-Adb @('shell', 'am', 'force-stop', $TestAppId) | Out-Null
}

# 0. Arguments.
$hasCategory = -not [string]::IsNullOrWhiteSpace($Category)
$hasFilter = -not [string]::IsNullOrWhiteSpace($Filter)
if ([int]$hasCategory + [int]$hasFilter -ne 1) {
    Show-Usage
    exit 2
}
if ([string]::IsNullOrWhiteSpace($OutDir)) {
    $OutDir = Join-Path $RepoRoot ('TestResults\device\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
}
$OutDir = [IO.Path]::GetFullPath($OutDir)
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$script:deviceTime = $null

# 1. The phone.
if (-not (Test-Path -LiteralPath $Adb -PathType Leaf)) {
    Write-Host "adb not found at $Adb. Install Unity's Android module, or pass -UnityExe for the editor that has it." -ForegroundColor Red
    exit 2
}
Start-AdbServer
$devices = @((Invoke-Adb @('devices')).Output -split "`n" | Where-Object { $_ -match "^\S+\s+device\s*$" } | ForEach-Object { ($_ -split '\s+')[0] })
if ($Serial) { $devices = @($devices | Where-Object { $_ -eq $Serial }) }
if ($devices.Count -ne 1) {
    $what = if ($devices.Count -eq 0) { 'No phone is connected over adb' } else { 'More than one phone is connected; pass -Serial <id>' }
    Write-Summary "Phone not ready: $what. Connect it over USB with USB debugging on, unlocked and awake."
    exit 3
}
$Serial = $devices[0]
$power = (Invoke-Adb @('shell', 'dumpsys', 'power')).Output
$window = (Invoke-Adb @('shell', 'dumpsys', 'window')).Output
if ($power -notmatch 'mWakefulness=Awake' -or $window -match 'isKeyguardShowing=true') {
    Write-Summary "Phone not ready: $Serial is asleep or locked. Wake and unlock it (Developer options > Stay awake keeps it on while charging)."
    exit 3
}
$model = (Invoke-Adb @('shell', 'getprop', 'ro.product.model')).Output
Write-Summary "Phone: $model ($Serial)"

# 2. The test app.
$apk = Join-Path $OutDir 'player\CatharticColours-tests.apk'
if ($SkipBuild) {
    $apk = [IO.Path]::GetFullPath($SkipBuild)
    if (-not (Test-Path -LiteralPath $apk -PathType Leaf)) {
        Write-Host "APK not found: $apk" -ForegroundColor Red
        exit 2
    }
    Write-Summary "Build: skipped, using $apk"
} else {
    if (-not (Test-Path -LiteralPath $UnityExe -PathType Leaf)) {
        Write-Host "Unity.exe not found at: $UnityExe" -ForegroundColor Red
        exit 2
    }
    if (Test-UnityLocked -Path $LockFile) {
        Write-Host "The project is open in Unity ($LockFile is in use). Close the editor and try again." -ForegroundColor Red
        exit 2
    }
    $snapshot = @{}
    foreach ($file in (Get-WatchedSettings)) { $snapshot[$file] = [IO.File]::ReadAllBytes($file) }

    $unityLog = Join-Path $OutDir 'unity.log'
    $unityArgs = @(
        '-batchmode',
        '-projectPath', ('"{0}"' -f $ProjectDir),
        '-buildTarget', 'Android',
        '-runTests',
        '-testPlatform', 'Android',
        '-assemblyNames', 'CatharticColours.PlayMode.Tests',
        '-doNotReportTestResultsBackToEditor',
        '-logFile', ('"{0}"' -f $unityLog)
    )
    if ($hasCategory) { $unityArgs += @('-testCategory', ('"{0}"' -f $Category)) }
    else { $unityArgs += @('-testFilter', ('"{0}"' -f $Filter)) }

    Write-Host "Building the test app (limit $BuildTimeoutMinutes min). Log: $unityLog"
    $env:CC_TEST_PLAYER_APK = $apk
    $started = Get-Date
    try {
        $process = Start-Process -FilePath $UnityExe -ArgumentList $unityArgs -PassThru -NoNewWindow
        $null = $process.Handle # PowerShell 5.1 only reports ExitCode if the handle was opened before the process exits
        $finished = $process.WaitForExit($BuildTimeoutMinutes * 60 * 1000)
        if (-not $finished) {
            & taskkill.exe /T /F /PID $process.Id 2>&1 | Out-Null
            $process.WaitForExit(30000) | Out-Null
        }
    } finally {
        Remove-Item Env:CC_TEST_PLAYER_APK -ErrorAction SilentlyContinue
    }
    $buildTime = (Get-Date) - $started

    foreach ($file in $snapshot.Keys) {
        $before = $snapshot[$file]
        $now = if (Test-Path -LiteralPath $file -PathType Leaf) { [IO.File]::ReadAllBytes($file) } else { $null }
        if ($null -eq $now -or -not [Linq.Enumerable]::SequenceEqual([byte[]]$before, [byte[]]$now)) {
            [IO.File]::WriteAllBytes($file, $before)
            Write-Host "Restored $file (Unity rewrote it during the test build)."
        }
    }

    if (-not $finished) {
        Write-Summary ("Build: stopped after {0} min without finishing. Read the end of {1}." -f $BuildTimeoutMinutes, $unityLog)
        exit 2
    }
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $apk -PathType Leaf)) {
        Write-Summary ("Build: failed (Unity exit code {0}). Search {1} for 'error CS' or 'Build Finished'." -f $process.ExitCode, $unityLog)
        exit 2
    }
    Write-Summary ('Build: {0:mm\:ss} ({1})' -f $buildTime, $apk)
}

# Unity's Android build can restart adb and kill the server. Start it again detached before the next captured adb call.
Start-AdbServer

# 3. Only ever install the test app.
# An App Bundle has BundleConfig.pb at its root (CC-079). The test build turns "Build App Bundle" off itself, so this
# only catches an older modifier or a -SkipBuild file that is really a bundle.
function Test-IsAppBundle {
    param([string]$Path)
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    try {
        $zip = [IO.Compression.ZipFile]::OpenRead($Path)
        try { return [bool]($zip.Entries | Where-Object { $_.FullName -eq 'BundleConfig.pb' } | Select-Object -First 1) }
        finally { $zip.Dispose() }
    } catch {
        return $false
    }
}
if (Test-IsAppBundle $apk) {
    Write-Host "Refusing to install ${apk}: it is an Android App Bundle (.aab content), not an APK. Unity built it with 'Build App Bundle' on, which a release build leaves set. Build the Development profile once (tools\build-android.ps1), then run again." -ForegroundColor Red
    exit 2
}
$aapt = Get-ChildItem -Path (Join-Path $SdkDir 'build-tools') -Filter 'aapt.exe' -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
if ($null -eq $aapt) {
    Write-Host "aapt.exe not found under $SdkDir\build-tools, so the APK's package can't be checked." -ForegroundColor Red
    exit 2
}
$badging = (Invoke-Native -Exe $aapt.FullName -Arguments @('dump', 'badging', $apk)).Output
if ($badging -notmatch "package: name='([^']+)'" -or $Matches[1] -ne $TestAppId) {
    Write-Host "Refusing to install ${apk}: its package isn't $TestAppId." -ForegroundColor Red
    exit 2
}

# 4. Install, launch, wait.
$install = Invoke-Adb @('install', '-r', '-d', $apk)
if ($install.Code -ne 0 -or $install.Output -notmatch 'Success') {
    Write-Summary "Install: failed: $($install.Output)"
    exit 2
}
Invoke-Adb @('shell', 'am', 'force-stop', $TestAppId) | Out-Null
Invoke-Adb @('shell', 'rm', '-rf', $DeviceFolder) | Out-Null
# Device clock as epoch seconds: logcat -T takes it without spaces, so no shell quoting is needed.
$script:deviceTime = (Invoke-Adb @('shell', 'date', '+%s')).Output.Trim() + '.000'
$launch = Invoke-Adb @('shell', 'am', 'start', '-W', '-n', "$TestAppId/$Activity")
if ($launch.Output -notmatch 'Status: ok') {
    Write-Summary "Launch: failed: $($launch.Output)"
    Stop-TestApp
    exit 4
}
Write-Host "Running on the phone (limit $RunTimeoutMinutes min)..."
$runStarted = Get-Date
$deadline = $runStarted.AddMinutes($RunTimeoutMinutes)
$seen = 0
$outcome = ''
while ($true) {
    Start-Sleep -Seconds 3
    $progress = @((Invoke-Adb @('logcat', '-d', '-v', 'brief', '-T', $script:deviceTime, '-s', 'Unity')).Output -split "`n" | Where-Object { $_ -match 'CC-TEST (Passed|Failed|Skipped|Inconclusive) ' })
    for ($i = $seen; $i -lt $progress.Count; $i++) {
        Write-Host ('  ' + ($progress[$i] -replace '^.*?CC-TEST ', ''))
    }
    $seen = $progress.Count
    if ((Invoke-Adb @('shell', 'ls', "$DeviceFolder/done")).Code -eq 0) { $outcome = 'done'; break }
    if ((Invoke-Adb @('shell', 'pidof', $TestAppId)).Code -ne 0) {
        Start-Sleep -Seconds 2
        if ((Invoke-Adb @('shell', 'ls', "$DeviceFolder/done")).Code -eq 0) { $outcome = 'done' } else { $outcome = 'stopped' }
        break
    }
    if ((Get-Date) -gt $deadline) { $outcome = 'timeout'; break }
}
$runTime = (Get-Date) - $runStarted

# 5. Results.
$pullDir = Join-Path $OutDir 'device'
New-Item -ItemType Directory -Force -Path $pullDir | Out-Null
$pull = Invoke-Adb @('pull', "$DeviceFolder/.", $pullDir)
Add-Content -LiteralPath (Join-Path $OutDir 'summary.txt') -Value ('Pull: ' + $pull.Output) -Encoding UTF8
Stop-TestApp
$pulledResults = Join-Path $pullDir 'results.xml'
if (Test-Path -LiteralPath $pulledResults) { Copy-Item -LiteralPath $pulledResults -Destination (Join-Path $OutDir 'results.xml') -Force }
$pulledShots = Join-Path $pullDir 'screenshots'
if (Test-Path -LiteralPath $pulledShots) {
    $shotDir = Join-Path $OutDir 'screenshots'
    New-Item -ItemType Directory -Force -Path $shotDir | Out-Null
    Copy-Item -Path (Join-Path $pulledShots '*') -Destination $shotDir -Force
}

if ($outcome -ne 'done') {
    $why = if ($outcome -eq 'timeout') { "didn't finish within $RunTimeoutMinutes min" } else { 'stopped without writing results (crash?)' }
    Write-Summary ('Run: the test app {0} after {1:mm\:ss}. Read {2}.' -f $why, $runTime, (Join-Path $OutDir 'logcat.txt'))
    exit 4
}
[xml]$xml = [IO.File]::ReadAllText((Join-Path $OutDir 'results.xml'))
$run = $xml.SelectSingleNode('/test-run')
Write-Summary ('Run: {0:mm\:ss}; passed {1}, failed {2}, skipped {3} of {4}' -f $runTime, $run.GetAttribute('passed'), $run.GetAttribute('failed'), $run.GetAttribute('skipped'), $run.GetAttribute('total'))
foreach ($tc in @($xml.SelectNodes("//test-case[@result='Failed']"))) {
    Write-Summary ('  FAILED {0}' -f $tc.GetAttribute('fullname'))
}
if ([int]$run.GetAttribute('failed') -gt 0) { exit 1 }
exit 0
