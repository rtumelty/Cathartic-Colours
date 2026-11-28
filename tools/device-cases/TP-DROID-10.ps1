# TP-DROID-10: Home and return keep the game (CC-047.4).
# powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\device-cases\TP-DROID-10.ps1 [-Run <dir>] [-Serial <id>]
# Ends with one line "RESULT: PASS|FAIL <detail>". Exit 0 pass, 1 fail, 2 setup problem, 3 phone not ready.
param([string]$Run, [string]$Serial)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_common.ps1')

Initialize-CaseOrExit -CaseId 'TP-DROID-10' -Run $Run -Serial $Serial

# Starts a new game, which replaces the save, so the owner's save is backed up and restored.
Invoke-Case -Restore Always -Body {
    [void](Step @('launch'))
    Start-NewGame
    $a = Swipe-And-Read 'left'
    [void](Step @('key', 'home'))
    Start-Sleep -Seconds 3
    $alive = Test-AppAlive
    $l = Step @('launch')
    $launchKind = if ($l.Output -match 'OK: (\w+),') { $Matches[1] } else { '?' }
    $b = Read-State
    [void](Step @('screenshot', 'TP-DROID-10-returned'))

    $aGame = Get-Prop $a 'game'; $bGame = Get-Prop $b 'game'
    $info = "process alive after Home: $alive; return was a $launchKind start"
    if ((Get-Prop $b 'scene' '') -ne 'Gameplay scene') { Fail "after returning the scene is $(Get-Prop $b 'scene' '?'), not the gameplay scene ($info)" }
    if ($null -eq $bGame -or (Get-Prop $bGame 'present' $false) -ne $true) { Fail "after returning there is no game state ($info)" }
    foreach ($f in @('board', 'moves', 'score')) {
        $x = [string](Get-Prop $aGame $f); $y = [string](Get-Prop $bGame $f)
        if ($x -ne $y) { Fail "after returning $f differs: before '$x', after '$y' ($info)" }
    }
    $c = Swipe-And-Read 'right'
    $m0 = [int](Get-Prop $bGame 'moves'); $m1 = [int](Get-GameField $c 'moves')
    if ($m1 -ne $m0 + 1) { Fail "the game kept its state but the next swipe took moves from $m0 to $m1, not $($m0 + 1) ($info)" }
    Pass "board, moves ($m0) and score unchanged after Home and return; a swipe then made moves $m1 ($info)"
}
