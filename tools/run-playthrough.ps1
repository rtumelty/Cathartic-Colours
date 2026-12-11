# run-playthrough.ps1
# Runs the PlayMode playthrough tests for test-plan cases (CC-046) and writes a report for people and agents.
# Targets Windows PowerShell 5.1.
#
#   powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\run-playthrough.ps1 (-Case TP-STD-04[,TP-STD-05] | -Area STD | -All) [-Device [-Serial <id>] [-SkipBuild <apk>] [-DeviceTimeoutMinutes <n>]] [-UnityExe <path>] [-OutDir <dir>]
#
# Choose exactly one selection:
#   -Case  one or more test-plan case ids, comma-separated or repeated (TP-STD-04, TP-STD-05)
#   -Area  one area code, case-insensitive (MENU, STD, CM, ACM, HUD, OVER, SAVE, AUDIO, ...)
#   -All   every case in the eight automated areas: MENU STD CM ACM HUD OVER SAVE AUDIO. It does not include the
#          device-only cases (area DROID): run those with -Area DROID or -Case, together with -Device.
#
# Each run writes to TestResults\playthrough\<yyyyMMdd-HHmmss>\ (or -OutDir):
#   report.md     one line per case in the selection, with its status, details and screenshot links
#   results.xml   Unity's NUnit results
#   unity.log     Unity's log (search it for "error CS" if the tests did not compile)
#   screenshots\  the screenshots the cases saved, named by case id (TP-STD-04-after.png)
#
# Unity runs in batch mode with -runTests and the PlayMode platform, filtered by the NUnit categories of the cases
# (TP-STD-04 is category TP_STD_04, an area is TP_<AREA>). Close the Unity editor first: a project that is open in the
# editor can't be opened in batch mode. Run this in the agent sandbox only. Cases are read from docs/wiki/test-plan.md.
#
# Where a case runs comes from the suffix of its Automated row in the test plan: "`<test>` - editor, device" runs in both,
# "- editor; device skipped (CC-nnn)" is skipped on the phone until that bug is fixed, "- editor" is editor only, and a
# "`<script>.ps1` - device" driver script is device only. A bare "`<test>`" counts as editor only.
#
# -Device runs the cases on a connected Android phone instead of in the editor (CC-047). It calls tools\device-tests.ps1,
# which builds a test app, installs it on the phone, runs the chosen tests there and pulls results.xml, screenshots,
# logcat.txt and summary.txt into the run folder; the report is then built from those as for an editor run. Cases that are
# device-skipped or editor only are listed with their reason.
# Driver-script cases (tools\device-cases\<case id>.ps1, CC-047.4) run after the test-app run, one after the other, on the
# phone through tools\device.ps1. Each script gets -Run <run folder>\device (+ -Serial), writes its whole output to
# <run folder>\<case id>.log and ends with a "RESULT: PASS|FAIL <detail>" line. Its exit code is 0 pass, 1 fail, 2 setup
# problem (the case is NOT RUN), 3 phone not ready (it and the remaining script cases are NOT RUN, and the run exits 3).
# Its screenshots are copied into screenshots\ and its device steps are in device\report.md. A selection with only script
# cases doesn't start the test app at all, and a test-app run that found the phone not ready stops before the scripts.
#   -Serial     the phone's adb serial when more than one is connected (only with -Device)
#   -SkipBuild  an APK from an earlier run to install instead of building (only with -Device). The APK runs the tests
#               built into it (its own selection); the report still lists only this run's selected cases.
#   -DeviceTimeoutMinutes  hard limit for the device-tests.ps1 run, default 120 (only with -Device). When it passes, the
#               script stops that process and its children, writes the report with a setup problem and exits 2 (CC-053).
# The phone must be connected over USB with USB debugging on, awake and unlocked. device-tests.ps1 does its own checks
# (phone ready, project not open in the editor); this script skips the editor run and its lock-file check with -Device.
#
# Exit codes: 0 nothing failed; 1 a test failed; 2 usage or setup error, an unknown case id (with nothing failed), a
# project open in Unity, or Unity exited with a code other than 0 or 2 (2 is Unity's code for failed tests); with -Device,
# also a failed build or install, or the test app crashed or timed out, or a case script had a setup problem; 3 (-Device
# only) the phone isn't connected, awake and unlocked.
# Writes the report in every case that gets as far as a selection, so a failure can still be read from report.md.

param(
    [string[]]$Case,
    [string]$Area,
    [switch]$All,
    [switch]$Device,
    [string]$Serial,
    [string]$SkipBuild,
    [int]$DeviceTimeoutMinutes = 120,
    [string]$UnityExe,
    [string]$OutDir
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

. (Join-Path $PSScriptRoot 'unity-editor.ps1')
if (-not $UnityExe) { $UnityExe = Get-UnityEditorPath }

$RepoRoot = Split-Path -Parent $PSScriptRoot
$ProjectDir = Join-Path $RepoRoot 'Cathartic Colours'
$LockFile = Join-Path $ProjectDir 'Temp\UnityLockfile'
$PlanFile = Join-Path $RepoRoot 'docs\wiki\test-plan.md'
$EditorSettings = 'Cathartic Colours/ProjectSettings/EditorBuildSettings.asset'
$AutomatedAreas = @('MENU', 'STD', 'CM', 'ACM', 'HUD', 'OVER', 'SAVE', 'AUDIO')
$AllCategories = 'TP_MENU;TP_STD;TP_CM;TP_ACM;TP_HUD;TP_OVER;TP_SAVE;TP_AUDIO'

function Show-Usage {
    Write-Host 'Usage: powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\run-playthrough.ps1 (-Case TP-STD-04[,TP-STD-05] | -Area STD | -All) [-Device [-Serial <id>] [-SkipBuild <apk>] [-DeviceTimeoutMinutes <n>]] [-UnityExe <path>] [-OutDir <dir>]'
    Write-Host '  -Case  one or more test-plan case ids, e.g. TP-STD-04'
    Write-Host '  -Area  one area code, e.g. STD or MENU'
    Write-Host '  -All   every case in the automated areas: MENU STD CM ACM HUD OVER SAVE AUDIO'
    Write-Host '  -Device  run on a connected Android phone (awake, unlocked) instead of in the editor; -Serial and -SkipBuild only work with it'
}

# Runs git in the repo and returns its output and exit code. git writes progress to stderr, which 'Stop' would turn
# into an exception, so errors are allowed here.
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
    $text = (@($output | ForEach-Object { [string]$_ }) -join "`n").Trim()
    return [pscustomobject]@{ Output = $text; Code = $code }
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

# Escapes text for one markdown table cell: one line, no pipes, short.
function Format-Cell {
    param([string]$Text)
    if ([string]::IsNullOrEmpty($Text)) { return '' }
    $single = ($Text -replace '\s*[\r\n]+\s*', ' ').Trim()
    if ($single.Length -gt 300) { $single = $single.Substring(0, 297) + '...' }
    return $single.Replace('|', '\|')
}

# The first non-empty line of a node's text, or '' when the node is missing.
function Get-FirstLine {
    param($Node)
    if ($null -eq $Node) { return '' }
    foreach ($line in ([string]$Node.InnerText -split "`r?`n")) {
        if ($line.Trim() -ne '') { return $line.Trim() }
    }
    return ''
}

# 1. Test plan: every "### TP-<AREA>-<nn> - <title>" heading and its Automated row.
if (-not (Test-Path -LiteralPath $PlanFile -PathType Leaf)) {
    Write-Host "Test plan not found: $PlanFile" -ForegroundColor Red
    exit 2
}
$plan = New-Object System.Collections.ArrayList
$current = $null
foreach ($line in [IO.File]::ReadAllLines($PlanFile, [Text.Encoding]::UTF8)) {
    if ($line -match '^### (TP-([A-Z]+)-(\d{2})) \u2014 (.+)$') {
        $current = [pscustomobject]@{
            Id = $Matches[1]; Area = $Matches[2]; Title = $Matches[4].Trim()
            Category = 'TP_' + $Matches[2] + '_' + $Matches[3]
            Automated = $false; Unknown = $false; Reason = 'the test plan has no Automated row'
            Editor = $false; Device = $false; DeviceSkip = ''; Script = ''; EditorReason = ''
        }
        [void]$plan.Add($current)
    } elseif ($null -ne $current -and $line -match '^\|\s*Automated\s*\|\s*(.*?)\s*\|\s*$') {
        $value = $Matches[1]
        if ($value -match '^`([^`]+)`\s*(.*)$') {
            # "`<name>` - editor, device" / "- editor; device skipped (CC-nnn)" / "- editor[: reason]" / "- device".
            # A bare name (the old format) is editor only; a .ps1 name is a device-only driver script.
            $name = $Matches[1]
            $suffix = ($Matches[2] -replace '^[\s\u2014-]+', '').Trim()
            $current.Automated = $true
            $current.Reason = ''
            $current.Editor = $true
            if ($name -match '\.ps1$') {
                $current.Script = $name
                $current.Editor = $false
                $current.Device = $true
            } elseif ($suffix -match '^device\b') {
                $current.Editor = $false
                $current.Device = $true
            } elseif ($suffix -match '^editor\b') {
                if ($suffix -match '^editor\s*,\s*device\b') {
                    $current.Device = $true
                } elseif ($suffix -match '^editor\s*;\s*device skipped\s*\(\s*(CC-[0-9.]+)\s*\)') {
                    $current.Device = $true
                    $current.DeviceSkip = $Matches[1]
                } elseif ($suffix -match '^editor\s*:\s*(.+)$') {
                    $current.EditorReason = $Matches[1].Trim()
                }
            }
        } elseif ($value -match '^manual\b[\s\u2014-]*(.*)$') {
            $current.Reason = $Matches[1]
        } else {
            $current.Reason = $value
        }
        $current = $null
    }
}

# 2. Selection, and argument checks.
$caseIds = @()
if ($Case) {
    $caseIds = @($Case | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim().ToUpperInvariant() } | Where-Object { $_ -ne '' } | Select-Object -Unique)
}
$hasCase = $caseIds.Count -gt 0
$hasArea = -not [string]::IsNullOrWhiteSpace($Area)
$selectionCount = ([int]$hasCase) + ([int]$hasArea) + ([int][bool]$All)
if ($selectionCount -ne 1) {
    Show-Usage
    exit 2
}
if (-not $Device -and ($Serial -or $SkipBuild)) {
    Write-Host '-Serial and -SkipBuild only work with -Device.' -ForegroundColor Red
    exit 2
}

$selected = @()
$selectionText = ''
$areaCode = ''
if ($hasCase) {
    $selectionText = '-Case ' + ($caseIds -join ',')
    $selected = @(foreach ($id in $caseIds) {
        $known = @($plan | Where-Object { $_.Id -eq $id })
        if ($known.Count -gt 0) {
            $known[0]
        } else {
            [pscustomobject]@{ Id = $id; Area = ''; Title = ''; Category = ''; Automated = $false; Unknown = $true; Reason = 'not in the test plan'; Editor = $false; Device = $false; DeviceSkip = ''; Script = ''; EditorReason = '' }
        }
    })
} elseif ($hasArea) {
    $areaCode = $Area.Trim().ToUpperInvariant()
    $selectionText = '-Area ' + $areaCode
    $selected = @($plan | Where-Object { $_.Area -eq $areaCode })
    if ($selected.Count -eq 0) {
        Write-Host "No test-plan cases for area '$areaCode'. Areas are the codes in docs/wiki/test-plan.md, e.g. STD or MENU." -ForegroundColor Red
        exit 2
    }
} else {
    $selectionText = '-All'
    $selected = @($plan | Where-Object { $AutomatedAreas -contains $_.Area })
}

if ($Device) {
    # On the phone: cases whose test runs there and isn't skipped there; driver-script cases run after the test app.
    $toRun = @($selected | Where-Object { -not $_.Unknown -and $_.Automated -and $_.Device -and $_.Script -eq '' -and $_.DeviceSkip -eq '' })
    $scriptCases = @($selected | Where-Object { -not $_.Unknown -and $_.Automated -and $_.Device -and $_.Script -ne '' })
} else {
    $toRun = @($selected | Where-Object { -not $_.Unknown -and $_.Automated -and $_.Editor })
    $scriptCases = @()
}
$runCategories = ''
if ($toRun.Count -gt 0) {
    if ($Device -or $hasCase) { $runCategories = (@($toRun | ForEach-Object { $_.Category }) -join ';') }
    elseif ($hasArea) { $runCategories = 'TP_' + $areaCode }
    else { $runCategories = $AllCategories }
}

# 3. Output folder, and the Unity run.
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
if ([string]::IsNullOrWhiteSpace($OutDir)) {
    $OutDir = Join-Path $RepoRoot ('TestResults\playthrough\' + $stamp)
}
$OutDir = [IO.Path]::GetFullPath($OutDir)
$ShotDir = Join-Path $OutDir 'screenshots'
$resultsXml = Join-Path $OutDir 'results.xml'
$unityLog = Join-Path $OutDir 'unity.log'
New-Item -ItemType Directory -Force -Path $ShotDir | Out-Null

$unityRan = $false
$unityExit = $null
$duration = $null
$setupProblem = ''
$phoneNotReady = $false
$timedOut = $false
$summaryFile = Join-Path $OutDir 'summary.txt'
$phoneText = ''
if ($toRun.Count -gt 0 -and $Device) {
    # The phone run: device-tests.ps1 builds the test app, runs it on the phone and fills this folder.
    $deviceScript = Join-Path $PSScriptRoot 'device-tests.ps1'
    $childArgs = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', ('"{0}"' -f $deviceScript),
        '-Category', ('"{0}"' -f $runCategories), '-OutDir', ('"{0}"' -f $OutDir), '-UnityExe', ('"{0}"' -f $UnityExe))
    if ($Serial) { $childArgs += @('-Serial', ('"{0}"' -f $Serial)) }
    if ($SkipBuild) { $childArgs += @('-SkipBuild', ('"{0}"' -f $SkipBuild)) }
    Write-Host "Running PlayMode tests on the phone for $selectionText (categories $runCategories)"
    Write-Host "Output: $OutDir"
    $started = Get-Date
    # No -Wait: it also waits for every process the child started, and an adb server started during the run outlives it (CC-053).
    $process = Start-Process -FilePath 'powershell.exe' -ArgumentList $childArgs -PassThru -NoNewWindow
    $null = $process.Handle # PowerShell 5.1 only reports ExitCode if the handle was opened before the process exits
    $timedOut = -not $process.WaitForExit($DeviceTimeoutMinutes * 60 * 1000)
    if ($timedOut) {
        & taskkill.exe /T /F /PID $process.Id 2>&1 | Out-Null
        $process.WaitForExit(30000) | Out-Null
        $unityExit = 2
    } else {
        $unityExit = $process.ExitCode
    }
    $duration = (Get-Date) - $started
    $unityRan = $true

    $summaryLines = @()
    if (Test-Path -LiteralPath $summaryFile) {
        $summaryLines = @([IO.File]::ReadAllLines($summaryFile) | Where-Object { $_.Trim() -ne '' })
    }
    foreach ($summaryLine in $summaryLines) {
        if ($summaryLine -match '^Phone:\s*(.+)$') { $phoneText = $Matches[1].Trim(); break }
    }
    $lastSummary = if ($summaryLines.Count -gt 0) { $summaryLines[$summaryLines.Count - 1].Trim() } else { '' }
    if ($timedOut) {
        $setupProblem = "tools\device-tests.ps1 did not finish within $DeviceTimeoutMinutes minutes; stopped it. Last line of summary.txt: $lastSummary"
    } elseif ($unityExit -eq 3) {
        $phoneNotReady = $true
        $setupProblem = "Phone not ready. $lastSummary"
    } elseif ($unityExit -eq 2 -or $unityExit -eq 4) {
        $setupProblem = "tools\device-tests.ps1 exited with code $unityExit. Last line of summary.txt: $lastSummary"
    } elseif ($unityExit -ne 0 -and $unityExit -ne 1) {
        $setupProblem = "tools\device-tests.ps1 exited with code $unityExit. Read $summaryFile."
    } elseif (-not (Test-Path -LiteralPath $resultsXml)) {
        $setupProblem = "The device run did not write $resultsXml. Read $summaryFile."
    }
} elseif ($toRun.Count -gt 0) {
    if (-not (Test-Path -LiteralPath $UnityExe -PathType Leaf)) {
        Write-Host "Unity.exe not found at: $UnityExe" -ForegroundColor Red
        Write-Host "Install Unity $(Get-UnityEditorVersion) (the version in ProjectSettings/ProjectVersion.txt) under $(Get-UnityEditorsDir), set UNITY_EDITORS_DIR to the folder that holds your editors, or pass the editor location with -UnityExe <path>." -ForegroundColor Red
        exit 2
    }
    if (Test-UnityLocked -Path $LockFile) {
        Write-Host "The project is open in Unity ($LockFile is in use)." -ForegroundColor Red
        Write-Host 'Close the editor and try again. Batch runs need the project closed.' -ForegroundColor Red
        exit 2
    }

    $unityArgs = @(
        '-batchmode',
        '-projectPath', ('"{0}"' -f $ProjectDir),
        '-runTests',
        '-testPlatform', 'PlayMode',
        '-testCategory', ('"{0}"' -f $runCategories),
        '-testResults', ('"{0}"' -f $resultsXml),
        '-logFile', ('"{0}"' -f $unityLog)
    )
    Write-Host "Running PlayMode tests for $selectionText (categories $runCategories)"
    Write-Host "Output: $OutDir"
    $env:CC_PLAYTHROUGH_REPORT_DIR = $ShotDir
    $started = Get-Date
    try {
        $process = Start-Process -FilePath $UnityExe -ArgumentList $unityArgs -Wait -PassThru -NoNewWindow
        $unityExit = $process.ExitCode
    } finally {
        Remove-Item Env:CC_PLAYTHROUGH_REPORT_DIR -ErrorAction SilentlyContinue
    }
    $duration = (Get-Date) - $started
    $unityRan = $true

    # Batch mode rewrites line endings in this file on some runs. Revert it only when that is all it changed.
    $status = Invoke-Git @('status', '--porcelain', '--', $EditorSettings)
    if ($status.Output -ne '') {
        $diff = Invoke-Git @('diff', '--ignore-cr-at-eol', '--quiet', '--', $EditorSettings)
        if ($diff.Code -eq 0) {
            Invoke-Git @('checkout', '--', $EditorSettings) | Out-Null
            Write-Host 'Reverted line-ending changes to EditorBuildSettings.asset (no other change).'
        }
    }

    if ($unityExit -ne 0 -and $unityExit -ne 2) {
        $setupProblem = "Unity exited with code $unityExit. Search $unityLog for 'error CS' (compile errors) and read the end of the log."
    } elseif (-not (Test-Path -LiteralPath $resultsXml)) {
        $setupProblem = "Unity did not write $resultsXml. Read the end of $unityLog."
    }
}

# 3b. Driver-script cases on the phone (CC-047.4). Not run when the test-app run found the phone not ready.
$scriptResults = @{}
$scriptsRan = $false
$scriptRunDir = Join-Path $OutDir 'device'
if ($scriptCases.Count -gt 0 -and -not $phoneNotReady) {
    New-Item -ItemType Directory -Force -Path $scriptRunDir | Out-Null
    $scriptStarted = Get-Date
    $stopScripts = $false
    foreach ($rec in $scriptCases) {
        if ($stopScripts) {
            $scriptResults[$rec.Id] = [pscustomobject]@{ Status = 'NOT RUN'; Detail = 'phone not ready'; Log = '' }
            continue
        }
        $scriptPath = Join-Path $RepoRoot $rec.Script
        if (-not (Test-Path -LiteralPath $scriptPath -PathType Leaf)) {
            $scriptResults[$rec.Id] = [pscustomobject]@{ Status = 'NOT RUN'; Detail = "script not found: $($rec.Script)"; Log = '' }
            if ($setupProblem -eq '') { $setupProblem = "Case script not found: $($rec.Script)" }
            continue
        }
        $scriptsRan = $true
        $logName = $rec.Id + '.log'
        $logPath = Join-Path $OutDir $logName
        $scriptArgs = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $scriptPath, '-Run', $scriptRunDir)
        if ($Serial) { $scriptArgs += @('-Serial', $Serial) }
        Write-Host "Running $($rec.Id) on the phone: $($rec.Script)"
        $previousPreference = $ErrorActionPreference
        $ErrorActionPreference = 'Continue'
        try {
            $lines = @(& powershell.exe @scriptArgs 2>&1 | ForEach-Object { $t = [string]$_; Write-Host $t; $t })
            $scriptExit = $LASTEXITCODE
        } finally {
            $ErrorActionPreference = $previousPreference
        }
        [IO.File]::WriteAllText($logPath, (($lines -join "`r`n") + "`r`n"), (New-Object Text.UTF8Encoding($false)))
        $verdict = ''
        foreach ($l in $lines) { if ($l -match '^RESULT:\s*(PASS|FAIL)\s*(.*)$') { $verdict = $Matches[2].Trim() } }
        $shots = Join-Path $scriptRunDir 'screenshots'
        if (Test-Path -LiteralPath $shots) {
            Get-ChildItem -LiteralPath $shots -Filter '*.png' | Where-Object { $_.Name.StartsWith($rec.Id) } | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $ShotDir $_.Name) -Force }
        }
        if ($scriptExit -eq 0) {
            $scriptResults[$rec.Id] = [pscustomobject]@{ Status = 'PASS'; Detail = $verdict; Log = $logName }
        } elseif ($scriptExit -eq 1) {
            $scriptResults[$rec.Id] = [pscustomobject]@{ Status = 'FAIL'; Detail = $verdict; Log = $logName }
        } elseif ($scriptExit -eq 3) {
            $scriptResults[$rec.Id] = [pscustomobject]@{ Status = 'NOT RUN'; Detail = 'phone not ready'; Log = $logName }
            $phoneNotReady = $true
            $stopScripts = $true
            if ($setupProblem -eq '') { $setupProblem = "Phone not ready (during $($rec.Id))." }
        } else {
            $scriptResults[$rec.Id] = [pscustomobject]@{ Status = 'NOT RUN'; Detail = "script error, see $logName"; Log = $logName }
            if ($setupProblem -eq '') { $setupProblem = "Case script $($rec.Script) exited with code $scriptExit (setup problem). Read $logPath." }
        }
    }
    if ($unityRan) { $duration = (Get-Date) - $started } else { $duration = (Get-Date) - $scriptStarted }
}

# 4. Results: every test-case node, grouped by its categories.
$allTestCases = @()
$byCategory = @{}
$runTotals = $null
if (Test-Path -LiteralPath $resultsXml) {
    [xml]$xml = [IO.File]::ReadAllText($resultsXml)
    $runNode = $xml.SelectSingleNode('/test-run')
    if ($null -ne $runNode) {
        $runTotals = [pscustomobject]@{
            Total = $runNode.GetAttribute('total'); Passed = $runNode.GetAttribute('passed')
            Failed = $runNode.GetAttribute('failed'); Skipped = $runNode.GetAttribute('skipped')
        }
    }
    $allTestCases = @($xml.SelectNodes('//test-case'))
    foreach ($tc in $allTestCases) {
        $categories = @($tc.SelectNodes("properties/property[@name='Category']") | ForEach-Object { $_.GetAttribute('value') })
        foreach ($category in $categories) {
            if (-not $byCategory.ContainsKey($category)) { $byCategory[$category] = @() }
            $byCategory[$category] += $tc
        }
    }
}

# Status of one test-case node. Worst first: FAIL, NOT RUN, SKIPPED, PASS.
function Get-TestStatus {
    param($TestCase)
    switch ($TestCase.GetAttribute('result')) {
        'Passed' { return 'PASS' }
        'Failed' { return 'FAIL' }
        'Skipped' { return 'SKIPPED' }
        default { return 'NOT RUN' }
    }
}
$rank = @{ 'FAIL' = 0; 'NOT RUN' = 1; 'SKIPPED' = 2; 'PASS' = 3 }

function Get-ScreenshotLinks {
    param([string]$CaseId)
    if (-not (Test-Path -LiteralPath $ShotDir)) { return @() }
    $files = @(Get-ChildItem -LiteralPath $ShotDir -Filter '*.png' | Where-Object { $_.Name.StartsWith($CaseId) } | Sort-Object Name)
    return @($files | ForEach-Object { '[{0}](screenshots/{0})' -f $_.Name })
}

# 5. Rows of the report.
$rows = @()
$counts = @{ 'PASS' = 0; 'FAIL' = 0; 'SKIPPED' = 0; 'NOT RUN' = 0; 'NOT AUTOMATED' = 0; 'UNKNOWN CASE' = 0 }
foreach ($rec in $selected) {
    $links = @()
    $status = ''
    $details = ''
    if ($rec.Unknown) {
        $status = 'UNKNOWN CASE'
        $details = $rec.Reason
    } elseif (-not $rec.Automated) {
        $status = 'NOT AUTOMATED'
        $details = $rec.Reason
    } elseif (-not $Device -and -not $rec.Editor) {
        $status = 'NOT AUTOMATED'
        $details = 'device only (run with -Device)'
    } elseif ($Device -and $rec.Script -ne '') {
        $links = @(Get-ScreenshotLinks -CaseId $rec.Id)
        if ($scriptResults.ContainsKey($rec.Id)) {
            $sr = $scriptResults[$rec.Id]
            $status = $sr.Status
            $details = $sr.Detail
            if ($sr.Log -ne '') { $links = @("[$($sr.Log)]($($sr.Log))") + $links }
        } else {
            $status = 'NOT RUN'
            $details = 'driver script not run: ' + $rec.Script
        }
    } elseif ($Device -and -not $rec.Device) {
        $status = 'NOT AUTOMATED'
        $details = 'editor only'
        if ($rec.EditorReason -ne '') { $details += ': ' + $rec.EditorReason }
    } elseif ($Device -and $rec.DeviceSkip -ne '') {
        $status = 'SKIPPED'
        $details = 'device skipped: ' + $rec.DeviceSkip
    } else {
        $links = @(Get-ScreenshotLinks -CaseId $rec.Id)
        $caseNodes = @()
        if ($byCategory.ContainsKey($rec.Category)) { $caseNodes = @($byCategory[$rec.Category]) }
        if ($caseNodes.Count -eq 0) {
            $status = 'NOT RUN'
            $details = if ($unityRan) { 'no result in results.xml' } else { 'not run' }
        } else {
            $worst = $null
            foreach ($tc in $caseNodes) {
                $s = Get-TestStatus -TestCase $tc
                if ($null -eq $worst -or $rank[$s] -lt $rank[$worst.Status]) { $worst = [pscustomobject]@{ Status = $s; Node = $tc } }
            }
            $status = $worst.Status
            if ($status -eq 'FAIL') { $details = Get-FirstLine -Node $worst.Node.SelectSingleNode('failure/message') }
            elseif ($status -eq 'SKIPPED') { $details = Get-FirstLine -Node $worst.Node.SelectSingleNode('reason/message') }
        }
    }
    $counts[$status] = $counts[$status] + 1
    $cell = (@(Format-Cell -Text $details) + $links) -join ' '
    $rows += ('| {0} | {1} | {2} | {3} |' -f $rec.Id, (Format-Cell -Text $rec.Title), $status, $cell.Trim())
}

# Failed tests that are not test-plan cases.
$planCategories = @($plan | ForEach-Object { $_.Category })
$otherFailures = @()
foreach ($tc in $allTestCases) {
    if ($tc.GetAttribute('result') -ne 'Failed') { continue }
    $categories = @($tc.SelectNodes("properties/property[@name='Category']") | ForEach-Object { $_.GetAttribute('value') })
    if (@($categories | Where-Object { $planCategories -contains $_ }).Count -eq 0) {
        $otherFailures += ('- `{0}`: {1}' -f $tc.GetAttribute('fullname'), (Format-Cell -Text (Get-FirstLine -Node $tc.SelectSingleNode('failure/message'))))
    }
}

# 6. The report.
$failedCount = $counts['FAIL'] + $otherFailures.Count
$totalsText = 'not available (Unity did not write results)'
if ($null -ne $runTotals) {
    $totalsText = 'passed {0}, failed {1}, skipped {2} (of {3} tests in the run)' -f $runTotals.Passed, $runTotals.Failed, $runTotals.Skipped, $runTotals.Total
}
$unityText = if ($unityRan) { [string]$unityExit } else { 'not run (no test-app case selected)' }
$exitLabel = if ($Device) { 'Device run exit code' } else { 'Unity exit code' }
$platformText = 'editor'
if ($Device) {
    $platformText = if ($phoneText -ne '') { "device ($phoneText)" } else { 'device' }
}
$durationText = if ($null -ne $duration) { '{0:hh\:mm\:ss}' -f $duration } else { 'not run' }
$branch = (Invoke-Git @('rev-parse', '--abbrev-ref', 'HEAD')).Output
$commit = (Invoke-Git @('rev-parse', '--short', 'HEAD')).Output

$report = @()
$report += '# Playthrough report'
$report += ''
$report += "- Date: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
$report += "- Branch: $branch (commit $commit)"
$report += "- Selection: $selectionText"
$report += "- Platform: $platformText"
$report += "- ${exitLabel}: $unityText"
$report += "- Totals: $totalsText"
$report += "- Duration: $durationText"
if ($Device) {
    $report += '- Results: [results.xml](results.xml), Log: [unity.log](unity.log), [logcat.txt](logcat.txt), [summary.txt](summary.txt), Screenshots: [screenshots](screenshots/)'
    if ($scriptsRan) { $report += '- Case scripts: one log per case (linked in the table); device steps in [device/report.md](device/report.md)' }
} else {
    $report += '- Results: [results.xml](results.xml), Log: [unity.log](unity.log), Screenshots: [screenshots](screenshots/)'
}
if ($setupProblem -ne '') { $report += "- Problem: $setupProblem" }
$report += ''
$report += '| Case | Title | Result | Details |'
$report += '|---|---|---|---|'
$report += $rows
$report += ''
$report += '## Failed tests that are not test-plan cases'
$report += ''
if ($otherFailures.Count -eq 0) { $report += 'None.' } else { $report += $otherFailures }
$report += ''

$reportPath = Join-Path $OutDir 'report.md'
[IO.File]::WriteAllText($reportPath, (($report -join "`n") + "`n"), (New-Object Text.UTF8Encoding($false)))

Write-Host ''
Write-Host "Report: $reportPath"
Write-Host ("Summary: {0} cases: {1} passed, {2} failed, {3} skipped, {4} not run, {5} not automated, {6} unknown. Other failed tests: {7}." -f $selected.Count, $counts['PASS'], $counts['FAIL'], $counts['SKIPPED'], $counts['NOT RUN'], $counts['NOT AUTOMATED'], $counts['UNKNOWN CASE'], $otherFailures.Count)

if ($setupProblem -ne '') {
    Write-Host $setupProblem -ForegroundColor Red
    if ($phoneNotReady) { exit 3 }
    exit 2
}
if ($failedCount -gt 0) {
    Write-Host 'Some tests failed. Read the report and the screenshots.' -ForegroundColor Red
    exit 1
}
if ($counts['UNKNOWN CASE'] -gt 0) {
    Write-Host 'Unknown case id(s) given. They are listed as UNKNOWN CASE in the report.' -ForegroundColor Red
    exit 2
}
exit 0
