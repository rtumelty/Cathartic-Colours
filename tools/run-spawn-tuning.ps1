# run-spawn-tuning.ps1
# Runs the spawn tuning tool (CC-035.4): seeded games on the pure simulation, played by a greedy bot, for each spawn
# colour profile, with a report of game length, droughts, help and hopeless endings. Targets Windows PowerShell 5.1.
#
#   powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\run-spawn-tuning.ps1 [-Games 200] [-Modes AdvancedColorMerge,ColorMerge,Standard] [-Profiles tools\spawn-tuning\profiles.txt] [-TimeoutMinutes 20] [-UnityExe <path>]
#
#   -Games           games per mode and profile (seeds 1..N, the same for every profile), default 200
#   -Modes           game modes, comma-separated, default AdvancedColorMerge,ColorMerge,Standard
#   -Profiles        the profiles file, default tools\spawn-tuning\profiles.txt (format: see that file)
#   -TimeoutMinutes  hard time limit for the Unity run, default 20. When it passes, Unity is stopped, the end of its
#                    log is printed and the script exits 1.
#
# Writes TestResults\spawn-tuning\<yyyyMMdd-HHmmss>\ with report.md, games.csv, results.xml and unity.log. Unity runs the
# explicit EditMode test Simulation.Tests.SpawnTuningTests.RunTuning in batch mode. Close the Unity editor first. Run it in
# the agent sandbox only.
#
# Exit codes: 0 the test passed and report.md exists; 1 the test failed, the report is missing or the time limit passed;
# 2 usage or setup error (no Unity, project open in the editor, profiles file missing).

param(
    [int]$Games = 200,
    [string[]]$Modes = @('AdvancedColorMerge', 'ColorMerge', 'Standard'),
    [string]$Profiles,
    [int]$TimeoutMinutes = 20,
    [string]$UnityExe
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

. (Join-Path $PSScriptRoot 'unity-editor.ps1')
if (-not $UnityExe) { $UnityExe = Get-UnityEditorPath }

$RepoRoot = Split-Path -Parent $PSScriptRoot
$ProjectDir = Join-Path $RepoRoot 'Cathartic Colours'
$LockFile = Join-Path $ProjectDir 'Temp\UnityLockfile'
$EditorSettings = 'Cathartic Colours/ProjectSettings/EditorBuildSettings.asset'

if ($Games -lt 1) { Write-Host '-Games must be at least 1.' -ForegroundColor Red; exit 2 }
if ($TimeoutMinutes -lt 1) { Write-Host '-TimeoutMinutes must be at least 1.' -ForegroundColor Red; exit 2 }
$modeList = @($Modes | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ -ne '' })
if ($modeList.Count -eq 0) { Write-Host '-Modes is empty.' -ForegroundColor Red; exit 2 }
if ([string]::IsNullOrWhiteSpace($Profiles)) { $Profiles = Join-Path $RepoRoot 'tools\spawn-tuning\profiles.txt' }
$Profiles = [IO.Path]::GetFullPath($Profiles)
if (-not (Test-Path -LiteralPath $Profiles -PathType Leaf)) {
    Write-Host "Profiles file not found: $Profiles" -ForegroundColor Red
    exit 2
}
if (-not (Test-Path -LiteralPath $UnityExe -PathType Leaf)) {
    Write-Host "Unity.exe not found at: $UnityExe" -ForegroundColor Red
    Write-Host "Install Unity $(Get-UnityEditorVersion) (the version in ProjectSettings/ProjectVersion.txt) under $(Get-UnityEditorsDir), set UNITY_EDITORS_DIR to the folder that holds your editors, or pass the editor location with -UnityExe <path>." -ForegroundColor Red
    exit 2
}

# True when the Unity lock file exists and another process holds it open, which means the editor has the project.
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

# Runs git in the repo, tolerating stderr output; returns the output text and exit code.
function Invoke-Git {
    param([string[]]$GitArgs)
    $previousPreference = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $output = & git -C $RepoRoot @GitArgs 2>&1
        $code = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $previousPreference
    }
    return [pscustomobject]@{ Output = (@($output | ForEach-Object { [string]$_ }) -join "`n").Trim(); Code = $code }
}

if (Test-UnityLocked -Path $LockFile) {
    Write-Host "The project is open in Unity ($LockFile is in use)." -ForegroundColor Red
    Write-Host 'Close the editor and try again. Batch runs need the project closed.' -ForegroundColor Red
    exit 2
}

$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$OutDir = [IO.Path]::GetFullPath((Join-Path $RepoRoot ('TestResults\spawn-tuning\' + $stamp)))
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$resultsXml = Join-Path $OutDir 'results.xml'
$unityLog = Join-Path $OutDir 'unity.log'
$reportPath = Join-Path $OutDir 'report.md'

$env:CC_SPAWN_TUNING = '1'
$env:CC_SPAWN_TUNING_OUT = $OutDir
$env:CC_SPAWN_TUNING_PROFILES = $Profiles
$env:CC_SPAWN_TUNING_GAMES = [string]$Games
$env:CC_SPAWN_TUNING_MODES = ($modeList -join ',')

# Do not pass -quit with -runTests. Paths are absolute: a relative -testResults is resolved against the Unity project.
$unityArgs = @(
    '-batchmode',
    '-projectPath', ('"{0}"' -f $ProjectDir),
    '-runTests',
    '-testPlatform', 'EditMode',
    '-testFilter', '"Simulation.Tests.SpawnTuningTests.RunTuning"',
    '-testResults', ('"{0}"' -f $resultsXml),
    '-logFile', ('"{0}"' -f $unityLog)
)
Write-Host "Spawn tuning: $Games games per profile, modes $($modeList -join ', '), profiles $Profiles"
Write-Host "Output: $OutDir (time limit $TimeoutMinutes minutes)"

$started = Get-Date
$timedOut = $false
$unityExit = $null
try {
    # No -Wait: it would wait for every child process too. Wait with a limit and stop the process tree if it overruns.
    $process = Start-Process -FilePath $UnityExe -ArgumentList $unityArgs -PassThru -NoNewWindow
    $null = $process.Handle # PowerShell 5.1 only reports ExitCode if the handle was opened before the process exits
    $timedOut = -not $process.WaitForExit($TimeoutMinutes * 60 * 1000)
    if ($timedOut) {
        & taskkill.exe /T /F /PID $process.Id 2>&1 | Out-Null
        $process.WaitForExit(30000) | Out-Null
    } else {
        $unityExit = $process.ExitCode
    }
} finally {
    Remove-Item Env:CC_SPAWN_TUNING -ErrorAction SilentlyContinue
    Remove-Item Env:CC_SPAWN_TUNING_OUT -ErrorAction SilentlyContinue
    Remove-Item Env:CC_SPAWN_TUNING_PROFILES -ErrorAction SilentlyContinue
    Remove-Item Env:CC_SPAWN_TUNING_GAMES -ErrorAction SilentlyContinue
    Remove-Item Env:CC_SPAWN_TUNING_MODES -ErrorAction SilentlyContinue
}
$duration = (Get-Date) - $started

# Batch mode rewrites line endings in this file on some runs. Revert it only when that is all it changed.
$status = Invoke-Git @('status', '--porcelain', '--', $EditorSettings)
if ($status.Output -ne '') {
    $diff = Invoke-Git @('diff', '--ignore-cr-at-eol', '--quiet', '--', $EditorSettings)
    if ($diff.Code -eq 0) { Invoke-Git @('checkout', '--', $EditorSettings) | Out-Null }
}

function Show-LogTail {
    if (Test-Path -LiteralPath $unityLog) {
        Write-Host '--- last lines of unity.log ---'
        Get-Content -LiteralPath $unityLog -Tail 40 | ForEach-Object { Write-Host $_ }
        Write-Host '--- end of log ---'
    } else {
        Write-Host "No log was written ($unityLog)."
    }
}

Write-Host ('Finished in {0:hh\:mm\:ss}.' -f $duration)
if ($timedOut) {
    Write-Host "Unity did not finish within $TimeoutMinutes minutes; stopped it." -ForegroundColor Red
    Show-LogTail
    exit 1
}

# The test passed when results.xml says so. Unity's own exit code is 2 for failed tests.
$passed = $false
if (Test-Path -LiteralPath $resultsXml) {
    [xml]$xml = [IO.File]::ReadAllText($resultsXml)
    $runNode = $xml.SelectSingleNode('/test-run')
    if ($null -ne $runNode) {
        $passed = ($runNode.GetAttribute('result') -like 'Passed*') -and ([int]$runNode.GetAttribute('passed') -ge 1)
        Write-Host ("Test run: result {0}, passed {1}, failed {2}, skipped {3}" -f $runNode.GetAttribute('result'), $runNode.GetAttribute('passed'), $runNode.GetAttribute('failed'), $runNode.GetAttribute('skipped'))
    }
}
if (-not $passed -or -not (Test-Path -LiteralPath $reportPath)) {
    if (-not (Test-Path -LiteralPath $resultsXml)) {
        Write-Host "Unity exited with code $unityExit and wrote no results. Search $unityLog for 'error CS' (compile errors)." -ForegroundColor Red
    } else {
        Write-Host 'The spawn tuning test did not pass, or it wrote no report.md.' -ForegroundColor Red
    }
    Show-LogTail
    exit 1
}

Write-Host "Report: $reportPath"
exit 0
