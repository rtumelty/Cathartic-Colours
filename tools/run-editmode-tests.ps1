# run-editmode-tests.ps1
# Runs the EditMode test suite in Unity batchmode with a hard time limit, then prints a summary and the failed tests.
# Used as the EditMode gate of the release workflow (CC-071, .github/workflows/release-test-track.yml) and usable by hand.
# Targets Windows PowerShell 5.1.
#
#   powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\run-editmode-tests.ps1 [-TimeoutMinutes <n>] [-ResultsDir <dir>] [-UnityExe <path>]
#
# Close the Unity editor on this project first: batchmode can't open a project that's already open.
# Results: <ResultsDir>\editmode.xml (NUnit XML) and <ResultsDir>\editmode.log (the Unity log). ResultsDir defaults to
# TestResults\ in the repo root, which is git-ignored.
#
# Exit codes: 0 all tests passed · 1 one or more tests failed · 2 the suite could not run (editor missing, Unity error,
# no results file, or the time limit passed; the Unity process is stopped in that case).

[CmdletBinding()]
param(
    [int]$TimeoutMinutes = 30,
    [string]$ResultsDir,
    [string]$UnityExe
)

$ErrorActionPreference = 'Stop'

$RepoRoot = Split-Path -Parent $PSScriptRoot
$ProjectDir = Join-Path $RepoRoot 'Cathartic Colours'
. (Join-Path $PSScriptRoot 'unity-editor.ps1')
if (-not $UnityExe) { $UnityExe = Get-UnityEditorPath }
if (-not $ResultsDir) { $ResultsDir = Join-Path $RepoRoot 'TestResults' }

if (-not (Test-Path -LiteralPath $UnityExe -PathType Leaf)) {
    Write-Host "Unity editor not found: $UnityExe" -ForegroundColor Red
    Write-Host 'Install the version in ProjectSettings/ProjectVersion.txt, or set UNITY_EDITORS_DIR.' -ForegroundColor Red
    exit 2
}
if (Test-Path -LiteralPath (Join-Path $ProjectDir 'Temp\UnityLockfile')) {
    # The lock file stays after a crash too, so only warn: Unity itself refuses if the project really is open.
    Write-Host 'Temp\UnityLockfile exists. If the editor has this project open, close it first.' -ForegroundColor Yellow
}

New-Item -ItemType Directory -Force -Path $ResultsDir | Out-Null
$ResultsFile = Join-Path $ResultsDir 'editmode.xml'
$LogFile = Join-Path $ResultsDir 'editmode.log'
Remove-Item -LiteralPath $ResultsFile, $LogFile -ErrorAction SilentlyContinue

# -quit must not be passed with -runTests: Unity quits by itself when the run ends.
$unityArgs = @(
    '-batchmode',
    '-projectPath', ('"{0}"' -f $ProjectDir),
    '-runTests', '-testPlatform', 'EditMode',
    '-testResults', ('"{0}"' -f $ResultsFile),
    '-logFile', ('"{0}"' -f $LogFile)
)

Write-Host "Running the EditMode tests (time limit $TimeoutMinutes minutes)..."
$started = Get-Date
$process = Start-Process -FilePath $UnityExe -ArgumentList $unityArgs -PassThru -NoNewWindow
$null = $process.Handle  # keeps the exit code readable after the process ends
$finished = $process.WaitForExit($TimeoutMinutes * 60 * 1000)
$elapsed = (Get-Date) - $started

if (-not $finished) {
    Write-Host ('The EditMode tests passed the {0}-minute limit. Stopping Unity (PID {1}).' -f $TimeoutMinutes, $process.Id) -ForegroundColor Red
    & taskkill.exe /PID $process.Id /T /F | Out-Null
    if (Test-Path -LiteralPath $LogFile) {
        Write-Host 'Last lines of the Unity log:'
        Get-Content -LiteralPath $LogFile -Tail 20 | ForEach-Object { Write-Host "  $_" }
    }
    exit 2
}

$exitCode = $process.ExitCode
Write-Host ('Unity exit code {0}, elapsed {1:hh\:mm\:ss}' -f $exitCode, $elapsed)

if (-not (Test-Path -LiteralPath $ResultsFile -PathType Leaf)) {
    Write-Host "No results file was written. See the Unity log: $LogFile" -ForegroundColor Red
    if (Test-Path -LiteralPath $LogFile) {
        Get-Content -LiteralPath $LogFile -Tail 20 | ForEach-Object { Write-Host "  $_" }
    }
    exit 2
}

[xml]$results = Get-Content -LiteralPath $ResultsFile -Raw
$run = $results.'test-run'
Write-Host ('EditMode: {0} total, {1} passed, {2} failed, {3} skipped, {4} inconclusive' -f $run.total, $run.passed, $run.failed, $run.skipped, $run.inconclusive)

$failedCases = @($results.SelectNodes("//test-case[@result='Failed']"))
foreach ($case in $failedCases) {
    Write-Host "FAILED: $($case.fullname)" -ForegroundColor Red
    $message = $case.failure.message.InnerText
    if ($message) {
        ($message.Trim() -split "`r?`n") | Select-Object -First 5 | ForEach-Object { Write-Host "    $_" }
    }
}

if ([int]$run.failed -gt 0 -or $failedCases.Count -gt 0) {
    Write-Host 'The EditMode tests failed.' -ForegroundColor Red
    exit 1
}
if ($exitCode -ne 0) {
    Write-Host "Unity exited with code $exitCode although no test failed. See the Unity log: $LogFile" -ForegroundColor Red
    exit 2
}
Write-Host 'The EditMode tests passed.' -ForegroundColor Green
exit 0
