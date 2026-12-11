# device.ps1
# Drives the game on a connected Android phone, one step at a time, and keeps a report of the steps (CC-047.4, ADR-007).
# Targets Windows PowerShell 5.1.
#
#   powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\device.ps1 <command> [arg] [-Run <dir>] [-Serial <id>] [-Package <id>]
#
# Commands:
#   new-run [name]                 Make TestResults\device-runs\<yyyyMMdd-HHmmss>[-name]\ with screenshots\ and report.md,
#                                  and remember it in TestResults\device-runs\current.txt
#   install [apk]                  adb install -r the newest "Cathartic Colours\Builds\Android\*-dev.apk" (or the one given).
#                                  Only the game or the test app is accepted (checked with aapt). Never -d, never uninstalls.
#   launch [-Fov <5-90>] [-TiltArg <x,y>] [-NoProbe]
#                                  Start the app, then wait (up to 20 s) for the state probe to answer: "ready ms".
#                                  -Fov / -TiltArg pass the camera's field of view and a fixed tilt (degrees) to a development
#                                  build as launch extras (am start --ef cc_fov / --es cc_tilt; CC-059.4). -NoProbe skips the
#                                  probe wait and reports am start's result only.
#   stop                           am force-stop the app
#   state                          Ask the probe for the game state and print it (scene, board, visible UI elements)
#   tap <element-name | x,y>       Tap a visible UI element by name (centre of its rectangle), or a screen point
#   swipe up|down|left|right       From the screen centre; [-Distance 600] [-DurationMs 150]. Up = finger moves up the screen
#   key back|home                  The only two keys this script will ever send
#   tilt <x> <y> | tilt off        Hold the camera's tilt at x, y degrees (the probe's override, so screenshots are repeatable),
#                                  or give it back to the phone. Prints the tilt, the override and the sensor source (CC-059.3)
#   screenshot <name>              Save screenshots\<name>.png (binary-safe)
#   logcat [-Tag Unity]            Save logcat.txt for the run, from the first launch of the run if one was recorded
#   save-backup                    Stop the app and copy its savegame* files to <run>\save-backup\ (refuses to overwrite one)
#   save-restore                   Stop the app, delete its savegame* files and put the backed-up ones back, checking md5
#   wait-for <scene | element>     Poll the state every 500 ms until the scene has that name or a visible element does
#                                  [-TimeoutSeconds 15]
#
# Every command except new-run first checks the phone is connected, awake and unlocked, then adds a row to the run's
# report.md: | Step | Time | Command | Result | Details |. Without -Run the run in current.txt is used (or a new one is made).
# Exit codes: 0 ok; 1 the step failed; 2 usage or setup error; 3 the phone isn't connected, awake and unlocked.
#
# The state probe exists in development builds only (see docs/wiki/systems/test-automation.md). The script writes a request
# id to cc-probe/request in the app's internal files folder and reads cc-probe/state.json, which the app writes within
# about 0.25 s. Both go through `adb shell run-as <package>`, which works because development builds are debuggable
# (CC-069: on Android 17 the app doesn't see files the shell user writes in its external folder).
#
# Phone safety: never uninstalls, never clears data, never changes settings, only sends the BACK and HOME keys, and only
# installs the game or the test app. Save files are only touched by save-backup and save-restore.

param(
    [Parameter(Position = 0)][string]$Command,
    [Parameter(Position = 1)][string]$Target,
    [Parameter(Position = 2)][string]$Extra,
    [string]$Run,
    [string]$Serial,
    [string]$Package = 'com.eggspree.colors',
    [int]$Distance = 600,
    [int]$DurationMs = 150,
    [int]$TimeoutSeconds = 15,
    [string]$Tag,
    [switch]$Force,
    [string]$Fov,
    [string]$TiltArg,
    [switch]$NoProbe,
    [string]$UnityExe
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

. (Join-Path $PSScriptRoot 'unity-editor.ps1')
if (-not $UnityExe) { $UnityExe = Get-UnityEditorPath }

$GameId = 'com.eggspree.colors'
$TestAppId = 'com.eggspree.colors.tests'
$Activity = 'com.unity3d.player.UnityPlayerGameActivity'
$RepoRoot = Split-Path -Parent $PSScriptRoot
$RunsRoot = Join-Path $RepoRoot 'TestResults\device-runs'
$SdkDir = Get-UnityAndroidSdkDir -UnityExe $UnityExe
$Adb = Get-UnityAdbPath -UnityExe $UnityExe
$DataDir = "/storage/emulated/0/Android/data/$Package/files"
# Relative to the app's data folder, where run-as starts: <internal files>/cc-probe (DevStateProbe.Folder in a player).
$ProbeDir = 'files/cc-probe'
# Where the shell user copies the answer out, for adb pull (run-as can read the app's folder; adb pull can't).
$ProbeCopy = '/data/local/tmp/cc-probe-state.json'
$Utf8 = New-Object Text.UTF8Encoding($false)

function Show-Usage {
    Write-Host 'Usage: tools\device.ps1 <command> [arg] [-Run <dir>] [-Serial <id>] [-Package <id>]'
    Write-Host '  commands: new-run [name] | install [apk] | launch | stop | state | tap <name|x,y> | swipe up|down|left|right'
    Write-Host '            key back|home | tilt <x> <y>|off | screenshot <name> | logcat [-Tag Unity] | save-backup | save-restore | wait-for <scene|element>'
    Write-Host '  options:  -Distance 600 -DurationMs 150 -TimeoutSeconds 15 -Force (save-backup only)'
    Write-Host '  launch:   -Fov <5-90> -TiltArg <x,y> -NoProbe (e.g. launch -Fov 35 -TiltArg 10,0 -NoProbe)'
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
        Write-Host 'adb start-server did not finish within 30 seconds.' -ForegroundColor Red
        exit 2
    }
}

function Invoke-Git {
    param([string[]]$GitArgs)
    return Invoke-Native -Exe 'git' -Arguments (@('-C', $RepoRoot) + $GitArgs)
}

function Get-Prop {
    param($Object, [string]$Name, $Default = $null)
    if ($null -eq $Object) { return $Default }
    $p = $Object.PSObject.Properties[$Name]
    if ($null -eq $p) { return $Default }
    return $p.Value
}

function Get-PackageInfo {
    $out = (Invoke-Adb @('shell', "dumpsys package $Package")).Output
    $code = if ($out -match 'versionCode=(\d+)') { $Matches[1] } else { $null }
    $name = if ($out -match 'versionName=(\S+)') { $Matches[1] } else { $null }
    if ($null -eq $code) { return [pscustomobject]@{ Installed = $false; VersionCode = ''; VersionName = ''; Text = 'not installed' } }
    return [pscustomobject]@{ Installed = $true; VersionCode = $code; VersionName = $name; Text = "versionCode $code ($name)" }
}

function Find-Devices {
    $list = @((Invoke-Adb @('devices')).Output -split "`n" | Where-Object { $_ -match '^\S+\s+device\s*$' } | ForEach-Object { ($_ -split '\s+')[0] })
    if ($Serial) { $list = @($list | Where-Object { $_ -eq $Serial }) }
    return $list
}

# Exit 3 unless exactly one phone is connected, awake and unlocked. No waiting, no retries.
function Assert-PhoneReady {
    $devices = @(Find-Devices)
    if ($devices.Count -ne 1) {
        $what = if ($devices.Count -eq 0) { 'no matching phone is connected over adb' } else { 'more than one phone is connected; pass -Serial <id>' }
        Write-Host "Phone not ready: $what. Connect it over USB with USB debugging on, unlocked and awake." -ForegroundColor Red
        exit 3
    }
    $script:Serial = $devices[0]
    $power = (Invoke-Adb @('shell', 'dumpsys', 'power')).Output
    $window = (Invoke-Adb @('shell', 'dumpsys', 'window')).Output
    if ($power -notmatch 'mWakefulness=Awake' -or $window -match 'isKeyguardShowing=true') {
        Write-Host "Phone not ready: $($script:Serial) is asleep or locked. Wake and unlock it." -ForegroundColor Red
        exit 3
    }
}

function New-Run {
    param([string]$Name, [bool]$Quiet = $false)
    $folder = Get-Date -Format 'yyyyMMdd-HHmmss'
    if (-not [string]::IsNullOrWhiteSpace($Name)) { $folder += '-' + ($Name -replace '[^A-Za-z0-9._-]', '_') }
    $dir = Join-Path $RunsRoot $folder
    New-Item -ItemType Directory -Force -Path (Join-Path $dir 'screenshots') | Out-Null

    $phone = 'unknown (no phone found)'
    $devices = @(Find-Devices)
    if ($devices.Count -eq 1) {
        if (-not $script:Serial) { $script:Serial = $devices[0] }
        $model = (Invoke-Adb @('shell', 'getprop', 'ro.product.model')).Output
        $phone = "$model ($($script:Serial))"
    }
    $pkg = if ($devices.Count -eq 1) { (Get-PackageInfo).Text } else { 'unknown' }
    $branch = (Invoke-Git @('rev-parse', '--abbrev-ref', 'HEAD')).Output
    $commit = (Invoke-Git @('rev-parse', '--short', 'HEAD')).Output
    $title = if ($Name) { "Device run: $Name" } else { 'Device run' }
    $lines = @(
        "# $title", '',
        "- Date: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')",
        "- Branch: $branch, commit $commit",
        "- Phone: $phone",
        "- Package: $Package, $pkg", '',
        '| Step | Time | Command | Result | Details |',
        '|---|---|---|---|---|'
    )
    [IO.File]::WriteAllText((Join-Path $dir 'report.md'), (($lines -join "`r`n") + "`r`n"), $Utf8)
    [IO.File]::WriteAllText((Join-Path $dir 'step.txt'), '0', $Utf8)
    [IO.File]::WriteAllText((Join-Path $RunsRoot 'current.txt'), $dir, $Utf8)
    if (-not $Quiet) { Write-Host "Run folder: $dir" }
    return $dir
}

function Resolve-Run {
    if ($Run) {
        $dir = [IO.Path]::GetFullPath($Run)
        if (-not (Test-Path -LiteralPath $dir -PathType Container)) {
            Write-Host "Run folder not found: $dir (make one with new-run)." -ForegroundColor Red
            exit 2
        }
        New-Item -ItemType Directory -Force -Path (Join-Path $dir 'screenshots') | Out-Null
        return $dir
    }
    $current = Join-Path $RunsRoot 'current.txt'
    if (Test-Path -LiteralPath $current) {
        $dir = ([IO.File]::ReadAllText($current)).Trim()
        if ($dir -and (Test-Path -LiteralPath (Join-Path $dir 'report.md'))) { return $dir }
    }
    return (New-Run -Name '' -Quiet $false)
}

function Get-NextStep {
    $file = Join-Path $script:RunDir 'step.txt'
    $n = 0
    if (Test-Path -LiteralPath $file) { [void][int]::TryParse(([IO.File]::ReadAllText($file)).Trim(), [ref]$n) }
    $n++
    [IO.File]::WriteAllText($file, [string]$n, $Utf8)
    return $n
}

function Add-Row {
    param([string]$Result, [string]$Details)
    $report = Join-Path $script:RunDir 'report.md'
    $cmd = if ($Target) { "$Command $Target" } else { $Command }
    $row = '| {0} | {1} | {2} | {3} | {4} |' -f $script:Step, (Get-Date -Format 'HH:mm:ss'), ($cmd -replace '\|', '/'), $Result, (($Details -replace '\|', '/') -replace '\s*\r?\n\s*', ' ')
    [IO.File]::AppendAllText($report, $row + "`r`n", $Utf8)
}

function Complete-Step {
    param([bool]$Ok, [string]$Details)
    Add-Row -Result $(if ($Ok) { 'OK' } else { 'FAIL' }) -Details $Details
    if ($Ok) { Write-Host "OK: $Details"; exit 0 }
    Write-Host "FAIL: $Details" -ForegroundColor Red
    exit 1
}

# Asks the probe for the state and waits for the answer. Returns $null on timeout. The state is saved to $OutFile.
function Get-ProbeState {
    param([string]$Id, [string]$OutFile, [int]$TimeoutMs = 5000)
    $req = "$ProbeDir/request"
    $st = "$ProbeDir/state.json"
    $as = "run-as $Package"
    $ask = "$as rm -f $st; echo $Id | $as tee $req >/dev/null"
    Invoke-Adb @('shell', "$as mkdir -p $ProbeDir; $ask") | Out-Null
    # The app writes state.json whole (temporary file, then a move), so once it exists it can be copied out. If the
    # request went and no answer came (the app was restarting), ask again.
    $poll = "if $as test -e $st; then $as cat $st > $ProbeCopy && echo READY; elif ! $as test -e $req; then echo $Id | $as tee $req >/dev/null; fi"
    $sw = [Diagnostics.Stopwatch]::StartNew()
    while ($true) {
        $out = (Invoke-Adb @('shell', $poll)).Output
        if ($out -match 'not debuggable|unknown package') {
            Write-Host "run-as can't reach $Package ($($out.Trim())). The probe needs a development build." -ForegroundColor Red
            return $null
        }
        if ($out -match 'READY') {
            Invoke-Adb @('pull', $ProbeCopy, $OutFile) | Out-Null
            if (Test-Path -LiteralPath $OutFile) {
                $state = $null
                try { $state = [IO.File]::ReadAllText($OutFile, $Utf8) | ConvertFrom-Json } catch { }
                if ($null -ne $state -and "$((Get-Prop $state 'requestId' ''))" -eq "$Id") { return $state }
                # An answer to an older request: clear it and ask again.
                Invoke-Adb @('shell', $ask) | Out-Null
            }
        }
        if ($sw.ElapsedMilliseconds -gt $TimeoutMs) { return $null }
        Start-Sleep -Milliseconds 150
    }
}

function Save-StateLatest {
    param([string]$File)
    Copy-Item -LiteralPath $File -Destination (Join-Path $script:RunDir 'state-latest.json') -Force
}

function Get-VisibleElements {
    param($State)
    return @(@(Get-Prop $State 'ui' @()) | Where-Object { $_ -and ((Get-Prop $_ 'visible' $false) -eq $true) -and (Get-Prop $_ 'name' '') })
}

function Short-Text {
    param($Text, [int]$Max = 40)
    $t = ([string]$Text) -replace '\s+', ' '
    if ($t.Length -gt $Max) { return $t.Substring(0, $Max - 1) + '~' }
    return $t
}

function Show-State {
    param($State)
    Write-Host ("Scene: {0}  (screen {1}x{2}, frame {3})" -f (Get-Prop $State 'scene' '?'), (Get-Prop $State 'screenWidth' '?'), (Get-Prop $State 'screenHeight' '?'), (Get-Prop $State 'frame' '?'))
    $game = Get-Prop $State 'game'
    if ($null -ne $game -and (Get-Prop $game 'present' $false) -eq $true) {
        Write-Host ("Game: {0} {1}x{2}, moves {3}, score {4}, gameOver {5}, waitingForInput {6}" -f (Get-Prop $game 'mode' '?'), (Get-Prop $game 'width' '?'), (Get-Prop $game 'height' '?'), (Get-Prop $game 'moves' '?'), (Get-Prop $game 'score' '?'), (Get-Prop $game 'gameOver' '?'), (Get-Prop $game 'waitingForInput' '?'))
        foreach ($row in ([string](Get-Prop $game 'board' '')) -split '\|') { Write-Host "  $row" }
    }
    foreach ($e in (Get-VisibleElements $State)) {
        Write-Host ("  {0}  [{1}]  '{2}'  at {3},{4}" -f (Get-Prop $e 'name' ''), (Get-Prop $e 'type' ''), (Short-Text (Get-Prop $e 'text' '')), (Get-Prop $e 'cx' '?'), (Get-Prop $e 'cy' '?'))
    }
}

function Get-StateSummary {
    param($State)
    $game = Get-Prop $State 'game'
    $s = "scene $(Get-Prop $State 'scene' '?')"
    if ($null -ne $game -and (Get-Prop $game 'present' $false) -eq $true) {
        $s += ", moves $(Get-Prop $game 'moves' '?'), score $(Get-Prop $game 'score' '?')"
    }
    return $s
}

function Get-DeviceMd5 {
    param([string]$Path)
    $out = (Invoke-Adb @('shell', "md5sum $Path")).Output
    if ($out -match '^([0-9a-f]{32})') { return $Matches[1] }
    return $null
}

function Get-SaveFileNames {
    $ls = Invoke-Adb @('shell', "ls -1 $DataDir")
    if ($ls.Code -ne 0) { return @() }
    return @($ls.Output -split "`n" | ForEach-Object { $_.Trim() } | Where-Object { $_ -match '^savegame[^/]*$' })
}

# 0. Arguments.
$commands = @('new-run', 'install', 'launch', 'stop', 'state', 'tap', 'swipe', 'key', 'tilt', 'screenshot', 'logcat', 'save-backup', 'save-restore', 'wait-for')
if ([string]::IsNullOrWhiteSpace($Command) -or $commands -notcontains $Command) {
    Show-Usage
    exit 2
}
if ($Package -ne $GameId -and $Package -ne $TestAppId) {
    Write-Host "Refusing -Package ${Package}: only $GameId and $TestAppId are allowed." -ForegroundColor Red
    exit 2
}
$needsTarget = @('tap', 'swipe', 'key', 'tilt', 'screenshot', 'wait-for')
if ($needsTarget -contains $Command -and [string]::IsNullOrWhiteSpace($Target)) {
    Show-Usage
    exit 2
}
if (-not (Test-Path -LiteralPath $Adb -PathType Leaf)) {
    Write-Host "adb not found at $Adb. Install Unity's Android module, or pass -UnityExe for the editor that has it." -ForegroundColor Red
    exit 2
}
Start-AdbServer
if ($Command -eq 'swipe' -and @('up', 'down', 'left', 'right') -notcontains $Target) { Show-Usage; exit 2 }
if ($Command -eq 'key' -and @('back', 'home') -notcontains $Target) { Show-Usage; exit 2 }
$numberPattern = '^-?\d+(\.\d+)?$'
if ($Fov -and (($Fov -notmatch $numberPattern) -or ([double]::Parse($Fov, [Globalization.CultureInfo]::InvariantCulture) -lt 5) -or ([double]::Parse($Fov, [Globalization.CultureInfo]::InvariantCulture) -gt 90))) {
    Write-Host '-Fov must be a number from 5 to 90.' -ForegroundColor Red; exit 2
}
if ($TiltArg -and ($TiltArg -notmatch '^-?\d+(\.\d+)?,-?\d+(\.\d+)?$')) {
    Write-Host '-TiltArg must be x,y in degrees, e.g. 10,0 or -5.5,3.' -ForegroundColor Red; exit 2
}
$TiltRequest = $null
if ($Command -eq 'tilt') {
    $number = '-?\d+(\.\d+)?'
    if ($Target -eq 'off' -and [string]::IsNullOrWhiteSpace($Extra)) { $TiltRequest = 'tilt off' }
    elseif ($Target -match "^($number),($number)$") { $TiltRequest = "tilt $($Matches[1]) $($Matches[3])" }
    elseif ($Target -match "^$number$" -and $Extra -match "^$number$") { $TiltRequest = "tilt $Target $Extra" }
    else { Show-Usage; exit 2 }
}
if ($Command -eq 'screenshot' -and $Target -notmatch '^[A-Za-z0-9._-]+$') {
    Write-Host 'Screenshot names may only use letters, digits, dot, dash and underscore.' -ForegroundColor Red
    exit 2
}

if ($Command -eq 'new-run') {
    [void](New-Run -Name $Target)
    exit 0
}

# 1. The phone, then the run.
Assert-PhoneReady
$script:RunDir = Resolve-Run
$script:Step = Get-NextStep
$RunDir = $script:RunDir
$Step = $script:Step
$StepId = [string]$Step

switch ($Command) {

    'install' {
        $apk = $Target
        if ([string]::IsNullOrWhiteSpace($apk)) {
            $found = Get-ChildItem -Path (Join-Path $RepoRoot 'Cathartic Colours\Builds\Android') -Filter '*-dev.apk' -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
            if ($null -eq $found) { Complete-Step $false 'No *-dev.apk in Cathartic Colours\Builds\Android.' }
            $apk = $found.FullName
        }
        $apk = [IO.Path]::GetFullPath($apk)
        if (-not (Test-Path -LiteralPath $apk -PathType Leaf)) { Complete-Step $false "APK not found: $apk" }
        $aapt = Get-ChildItem -Path (Join-Path $SdkDir 'build-tools') -Filter 'aapt.exe' -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($null -eq $aapt) { Complete-Step $false "aapt.exe not found under $SdkDir\build-tools, so the APK's package can't be checked." }
        $badging = (Invoke-Native -Exe $aapt.FullName -Arguments @('dump', 'badging', $apk)).Output
        if ($badging -notmatch "package: name='([^']+)'") { Complete-Step $false "aapt could not read $apk." }
        $apkPackage = $Matches[1]
        if ($apkPackage -ne $GameId -and $apkPackage -ne $TestAppId) {
            Complete-Step $false "Refusing to install ${apk}: its package is $apkPackage."
        }
        $apkVersion = if ($badging -match "versionCode='(\d+)'") { $Matches[1] } else { '?' }
        # Report the versions of the package being installed, not necessarily -Package.
        $script:Package = $apkPackage
        $before = Get-PackageInfo
        $install = Invoke-Adb @('install', '-r', $apk)
        if ($install.Code -ne 0 -or $install.Output -notmatch 'Success') { Complete-Step $false "adb install failed: $($install.Output)" }
        $after = Get-PackageInfo
        Complete-Step $true ("{0} {1}: versionCode {2} -> {3} (apk {4})" -f $apkPackage, (Split-Path -Leaf $apk), $before.VersionCode, $after.VersionCode, $apkVersion)
    }

    'launch' {
        $epoch = (Invoke-Adb @('shell', 'date', '+%s')).Output.Trim()
        $timeFile = Join-Path $RunDir 'launch-time.txt'
        if (($epoch -match '^\d+$') -and -not (Test-Path -LiteralPath $timeFile)) { [IO.File]::WriteAllText($timeFile, $epoch, $Utf8) }
        $sw = [Diagnostics.Stopwatch]::StartNew()
        $startArgs = @('shell', 'am', 'start', '-W', '-n', "$Package/$Activity")
        if ($Fov) { $startArgs += @('--ef', 'cc_fov', $Fov) }
        if ($TiltArg) { $startArgs += @('--es', 'cc_tilt', $TiltArg) }
        $start = Invoke-Adb $startArgs
        if ($start.Output -notmatch 'Status: ok') { Complete-Step $false "am start failed: $($start.Output)" }
        $total = if ($start.Output -match 'TotalTime:\s*(\d+)') { $Matches[1] } else { '?' }
        $launchState = if ($start.Output -match 'LaunchState:\s*(\w+)') { $Matches[1] } else { '?' }
        $extras = (@(if ($Fov) { "fov=$Fov" }; if ($TiltArg) { "tilt=$TiltArg" }) -join ' ')
        if ($NoProbe) { Complete-Step $true ("Started ({0}, TotalTime {1} ms), probe not waited for{2}" -f $launchState, $total, $(if ($extras) { ", extras $extras" } else { '' })) }
        $stateFile = Join-Path $RunDir "state-$Step.json"
        $remaining = [Math]::Max(1000, 20000 - [int]$sw.ElapsedMilliseconds)
        $state = Get-ProbeState -Id $StepId -OutFile $stateFile -TimeoutMs $remaining
        $ready = $sw.ElapsedMilliseconds
        if ($null -eq $state) {
            Complete-Step $false "Started ($launchState, TotalTime $total ms) but the probe gave no state within 20 s. Is this a development build?"
        }
        Save-StateLatest $stateFile
        Complete-Step $true ("{0}, TotalTime {1} ms, ready {2} ms, {3}" -f $launchState, $total, $ready, (Get-StateSummary $state))
    }

    'stop' {
        $r = Invoke-Adb @('shell', 'am', 'force-stop', $Package)
        if ($r.Code -ne 0) { Complete-Step $false "force-stop failed: $($r.Output)" }
        Complete-Step $true "Stopped $Package"
    }

    'state' {
        $stateFile = Join-Path $RunDir "state-$Step.json"
        $state = Get-ProbeState -Id $StepId -OutFile $stateFile
        if ($null -eq $state) {
            Complete-Step $false 'No answer from the state probe within 5 s. The app may not be running, or may not be a development build.'
        }
        Save-StateLatest $stateFile
        Show-State $state
        Complete-Step $true ("[state-$Step.json](state-$Step.json) " + (Get-StateSummary $state))
    }

    'tap' {
        if ($Target -match '^(\d+),(\d+)$') {
            $x = [int]$Matches[1]; $y = [int]$Matches[2]
            $label = "point $x,$y"
        } else {
            $stateFile = Join-Path $RunDir "state-$Step.json"
            $state = Get-ProbeState -Id $StepId -OutFile $stateFile
            if ($null -eq $state) { Complete-Step $false 'No answer from the state probe, so the element could not be found.' }
            Save-StateLatest $stateFile
            $visible = @(Get-VisibleElements $state)
            $hit = @($visible | Where-Object { (Get-Prop $_ 'name' '') -eq $Target }) | Select-Object -First 1
            if ($null -eq $hit) {
                $needle = $Target.ToLowerInvariant()
                $similar = @($visible | Where-Object { $n = ([string](Get-Prop $_ 'name' '')).ToLowerInvariant(); $n.Contains($needle) -or $needle.Contains($n) } | ForEach-Object { Get-Prop $_ 'name' '' })
                if ($similar.Count -eq 0) { $similar = @($visible | ForEach-Object { Get-Prop $_ 'name' '' }) }
                Complete-Step $false ("No visible element named '{0}' (scene {1}). Visible/similar: {2}" -f $Target, (Get-Prop $state 'scene' '?'), (($similar | Select-Object -First 15) -join ', '))
            }
            $x = [int][Math]::Round([double](Get-Prop $hit 'cx' 0))
            $y = [int][Math]::Round([double](Get-Prop $hit 'cy' 0))
            $label = "$Target at $x,$y"
        }
        $r = Invoke-Adb @('shell', 'input', 'tap', [string]$x, [string]$y)
        if ($r.Code -ne 0) { Complete-Step $false "input tap failed: $($r.Output)" }
        Start-Sleep -Milliseconds 500
        Complete-Step $true "Tapped $label"
    }

    'swipe' {
        $w = 0; $h = 0
        $latest = Join-Path $RunDir 'state-latest.json'
        if (Test-Path -LiteralPath $latest) {
            try {
                $s = [IO.File]::ReadAllText($latest, $Utf8) | ConvertFrom-Json
                $w = [int](Get-Prop $s 'screenWidth' 0); $h = [int](Get-Prop $s 'screenHeight' 0)
            } catch { $w = 0; $h = 0 }
        }
        if ($w -le 0 -or $h -le 0) {
            $size = (Invoke-Adb @('shell', 'wm', 'size')).Output
            if ($size -match '(\d+)x(\d+)\s*$') { $w = [int]$Matches[1]; $h = [int]$Matches[2] }
        }
        if ($w -le 0 -or $h -le 0) { Complete-Step $false 'Could not work out the screen size.' }
        $cx = [int]($w / 2); $cy = [int]($h / 2)
        $dx = 0; $dy = 0
        switch ($Target) {
            'up' { $dy = -$Distance }
            'down' { $dy = $Distance }
            'left' { $dx = -$Distance }
            'right' { $dx = $Distance }
        }
        $x2 = [Math]::Max(1, [Math]::Min($w - 1, $cx + $dx))
        $y2 = [Math]::Max(1, [Math]::Min($h - 1, $cy + $dy))
        $r = Invoke-Adb @('shell', 'input', 'swipe', [string]$cx, [string]$cy, [string]$x2, [string]$y2, [string]$DurationMs)
        if ($r.Code -ne 0) { Complete-Step $false "input swipe failed: $($r.Output)" }
        Start-Sleep -Milliseconds 500
        Complete-Step $true "Swiped $Target from $cx,$cy to $x2,$y2 in $DurationMs ms"
    }

    'key' {
        $code = if ($Target -eq 'back') { 'KEYCODE_BACK' } else { 'KEYCODE_HOME' }
        $r = Invoke-Adb @('shell', 'input', 'keyevent', $code)
        if ($r.Code -ne 0) { Complete-Step $false "input keyevent failed: $($r.Output)" }
        Start-Sleep -Milliseconds 500
        Complete-Step $true "Sent $code"
    }

    'tilt' {
        # The probe applies the request, and the camera follows on the next frame, so ask again for the state it then reports.
        $first = Join-Path $RunDir "state-$Step-request.json"
        $answer = Get-ProbeState -Id $TiltRequest -OutFile $first
        if ($null -eq $answer) { Complete-Step $false 'No answer from the state probe. The app may not be running, or may not be a development build.' }
        Start-Sleep -Milliseconds 400
        $stateFile = Join-Path $RunDir "state-$Step.json"
        $state = Get-ProbeState -Id $StepId -OutFile $stateFile
        if ($null -eq $state) { Complete-Step $false 'No answer from the state probe after the tilt request.' }
        Save-StateLatest $stateFile
        $t = Get-Prop $state 'tilt'
        if ($null -eq $t -or (Get-Prop $t 'present' $false) -ne $true) { Complete-Step $false 'The probe reports no tilt: is the game scene showing?' }
        $summary = "{0}: tilt {1:N1}, {2:N1}; override {3}; tilt enabled {4}; sensor {5}; phone {6:N1}, {7:N1}" -f $TiltRequest,
            (Get-Prop $t 'x' 0), (Get-Prop $t 'y' 0), (Get-Prop $t 'overrideActive' $false), (Get-Prop $t 'enabled' $false),
            (Get-Prop $t 'source' '?'), (Get-Prop $t 'phoneX' 0), (Get-Prop $t 'phoneY' 0)
        Complete-Step $true $summary
    }

    'screenshot' {
        $file = Join-Path $RunDir "screenshots\$Target.png"
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $file) | Out-Null
        # PowerShell pipelines corrupt binary data, so read adb's stdout stream directly.
        $psi = New-Object Diagnostics.ProcessStartInfo
        $psi.FileName = $Adb
        $psi.Arguments = '-s {0} exec-out screencap -p' -f $Serial
        $psi.UseShellExecute = $false
        $psi.RedirectStandardOutput = $true
        $psi.CreateNoWindow = $true
        $proc = [Diagnostics.Process]::Start($psi)
        $ms = New-Object IO.MemoryStream
        $proc.StandardOutput.BaseStream.CopyTo($ms)
        [void]$proc.WaitForExit(15000)
        $bytes = $ms.ToArray()
        $isPng = $bytes.Length -gt 8 -and $bytes[0] -eq 0x89 -and $bytes[1] -eq 0x50 -and $bytes[2] -eq 0x4E -and $bytes[3] -eq 0x47
        if (-not $isPng) { Complete-Step $false "screencap did not return a PNG ($($bytes.Length) bytes)." }
        [IO.File]::WriteAllBytes($file, $bytes)
        Complete-Step $true ("[screenshots/$Target.png](screenshots/$Target.png) {0:N0} KB" -f ($bytes.Length / 1KB))
    }

    'logcat' {
        $args2 = @('logcat', '-d', '-v', 'time')
        $since = 'all of the buffer'
        $timeFile = Join-Path $RunDir 'launch-time.txt'
        if (Test-Path -LiteralPath $timeFile) {
            $epoch = ([IO.File]::ReadAllText($timeFile)).Trim()
            if ($epoch -match '^\d+$') { $args2 += @('-T', "$epoch.000"); $since = "since the first launch ($epoch)" }
        }
        if ($Tag) { $args2 += @('-s', $Tag) }
        $log = Invoke-Adb $args2
        $file = Join-Path $RunDir 'logcat.txt'
        [IO.File]::WriteAllText($file, $log.Output, $Utf8)
        $lines = @($log.Output -split "`n").Count
        if ($log.Code -ne 0) { Complete-Step $false "logcat failed: $($log.Output)" }
        $tagText = if ($Tag) { ", tag $Tag" } else { '' }
        Complete-Step $true "[logcat.txt](logcat.txt) $lines lines, $since$tagText"
    }

    'save-backup' {
        $backup = Join-Path $RunDir 'save-backup'
        if ((Test-Path -LiteralPath $backup) -and @(Get-ChildItem -LiteralPath $backup -File).Count -gt 0 -and -not $Force) {
            Complete-Step $false "A backup already exists in $backup. It is kept as is; pass -Force only if you are sure the save on the phone is still the original."
        }
        Invoke-Adb @('shell', 'am', 'force-stop', $Package) | Out-Null
        $names = @(Get-SaveFileNames)
        if ($names.Count -eq 0) { Complete-Step $false "No savegame* file in $DataDir." }
        New-Item -ItemType Directory -Force -Path $backup | Out-Null
        $parts = @()
        foreach ($n in $names) {
            $remote = "$DataDir/$n"
            $local = Join-Path $backup $n
            $pull = Invoke-Adb @('pull', $remote, $local)
            $md5 = Get-DeviceMd5 $remote
            if ($pull.Code -ne 0 -or -not (Test-Path -LiteralPath $local)) { Complete-Step $false "Could not pull ${n}: $($pull.Output)" }
            $localMd5 = (Get-FileHash -LiteralPath $local -Algorithm MD5).Hash.ToLowerInvariant()
            if ($md5 -ne $localMd5) { Complete-Step $false "Copy of $n differs from the phone's file (device $md5, local $localMd5)." }
            Write-Host "  $n  $md5"
            $parts += "$n $md5"
        }
        Complete-Step $true ("Backed up to save-backup\: " + ($parts -join '; '))
    }

    'save-restore' {
        $backup = Join-Path $RunDir 'save-backup'
        $files = @()
        if (Test-Path -LiteralPath $backup) { $files = @(Get-ChildItem -LiteralPath $backup -File | Where-Object { $_.Name -match '^savegame' }) }
        if ($files.Count -eq 0) { Complete-Step $false "No backup in $backup (run save-backup first)." }
        Invoke-Adb @('shell', 'am', 'force-stop', $Package) | Out-Null
        foreach ($n in @(Get-SaveFileNames)) { Invoke-Adb @('shell', "rm -f $DataDir/$n") | Out-Null }
        $parts = @()
        $bad = @()
        foreach ($f in $files) {
            $remote = "$DataDir/$($f.Name)"
            $push = Invoke-Adb @('push', $f.FullName, $remote)
            $want = (Get-FileHash -LiteralPath $f.FullName -Algorithm MD5).Hash.ToLowerInvariant()
            $got = Get-DeviceMd5 $remote
            Write-Host "  $($f.Name)  $got"
            $parts += "$($f.Name) $got"
            if ($push.Code -ne 0 -or $got -ne $want) { $bad += "$($f.Name) (backup $want, phone $got)" }
        }
        if ($bad.Count -gt 0) { Complete-Step $false ("MD5 mismatch after restore: " + ($bad -join '; ')) }
        Complete-Step $true ("Restored, md5 matches the backup: " + ($parts -join '; '))
    }

    'wait-for' {
        $deadline = [Diagnostics.Stopwatch]::StartNew()
        $stateFile = Join-Path $RunDir "state-$Step.json"
        $k = 0
        $last = $null
        while ($deadline.Elapsed.TotalSeconds -lt $TimeoutSeconds) {
            $k++
            $state = Get-ProbeState -Id "$StepId-$k" -OutFile $stateFile -TimeoutMs 2000
            if ($null -ne $state) {
                $last = $state
                $hit = ((Get-Prop $state 'scene' '') -eq $Target)
                $what = 'scene'
                if (-not $hit) {
                    $hit = @(Get-VisibleElements $state | Where-Object { (Get-Prop $_ 'name' '') -eq $Target }).Count -gt 0
                    $what = 'element'
                }
                if ($hit) {
                    Save-StateLatest $stateFile
                    Complete-Step $true ("{0} '{1}' after {2:N1} s, [state-{3}.json](state-{3}.json) {4}" -f $what, $Target, $deadline.Elapsed.TotalSeconds, $Step, (Get-StateSummary $state))
                }
            }
            Start-Sleep -Milliseconds 500
        }
        $seen = if ($null -ne $last) { Get-StateSummary $last } else { 'no state received' }
        Complete-Step $false "'$Target' did not appear within $TimeoutSeconds s ($seen)."
    }
}
