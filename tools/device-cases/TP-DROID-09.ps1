# TP-DROID-09: cold start time to the main menu (CC-047.4). A cold start is a start right after force-stop.
# powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\device-cases\TP-DROID-09.ps1 [-Run <dir>] [-Serial <id>]
# Ends with one line "RESULT: PASS|FAIL <detail>". Exit 0 pass, 1 fail, 2 setup problem, 3 phone not ready.
param([string]$Run, [string]$Serial)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_common.ps1')

Initialize-CaseOrExit -CaseId 'TP-DROID-09' -Run $Run -Serial $Serial

# The case makes no move; the save is only restored if it changed.
Invoke-Case -Restore IfChanged -Body {
    [void](Step @('stop'))
    Start-Sleep -Seconds 2
    $l = Step @('launch')
    if ($l.Output -notmatch 'TotalTime (\d+) ms, ready (\d+) ms') { Stop-Setup 'Could not read TotalTime and ready from the launch output.' }
    $total = [int]$Matches[1]; $ready = [int]$Matches[2]
    $launchState = if ($l.Output -match 'OK: (\w+),') { $Matches[1] } else { '?' }
    [void](Step @('wait-for', 'start-button'))
    [void](Step @('screenshot', 'TP-DROID-09-menu'))
    $state = Get-State
    $names = @(@(Get-Prop $state 'ui' @()) | Where-Object { (Get-Prop $_ 'visible' $false) -eq $true } | ForEach-Object { Get-Prop $_ 'name' '' })
    # A development build is ready in about 4.5 s on the S23 since CC-050 turned off Autoconnect Profiler; with it on,
    # each start waited 12 s for a profiler, so a start over the limit most likely means that setting is back on.
    $note = if ($ready -gt 10000) { ' (slow start: check Autoconnect Profiler is off in the Development build profile, CC-050)' } else { '' }
    $detail = "$launchState start, TotalTime $total ms, ready $ready ms$note"
    if ((Get-Prop $state 'scene' '') -ne 'MainMenu') { Fail "$detail; scene is $(Get-Prop $state 'scene' '?'), not MainMenu" }
    if ($names -notcontains 'start-button') { Fail "$detail; start-button is not visible" }
    if ($ready -gt 10000) { Fail "$detail; over the 10000 ms limit" }
    Pass "$detail; MainMenu with start-button visible"
}
