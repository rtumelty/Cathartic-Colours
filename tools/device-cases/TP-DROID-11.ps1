# TP-DROID-11: the Back key (CC-047.4). Today the game ignores Back: the menu and the game stay as they are.
# powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\device-cases\TP-DROID-11.ps1 [-Run <dir>] [-Serial <id>]
# Ends with one line "RESULT: PASS|FAIL <detail>". Exit 0 pass, 1 fail, 2 setup problem, 3 phone not ready.
param([string]$Run, [string]$Serial)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_common.ps1')

Initialize-CaseOrExit -CaseId 'TP-DROID-11' -Run $Run -Serial $Serial

# Starts a new game, which replaces the save, so the owner's save is backed up and restored.
Invoke-Case -Restore Always -Body {
    $problems = @()

    # 1. Back on the main menu.
    [void](Step @('launch'))
    [void](Step @('key', 'back'))
    Start-Sleep -Seconds 2
    $aliveMenu = Test-AppAlive
    $menuState = $null
    $r = Invoke-Dev -DevArgs @('state')
    if ($r.Code -eq 0) { $menuState = Get-State }
    if (-not $aliveMenu -or $null -eq $menuState -or (Get-Prop $menuState 'scene' '') -ne 'MainMenu') {
        $what = if ($null -eq $menuState) { 'the state probe gave no answer' } else { 'scene ' + (Get-Prop $menuState 'scene' '?') }
        $problems += "Back on the main menu: process alive $aliveMenu, $what (expected: app still running on MainMenu)"
        [void](Step @('screenshot', 'TP-DROID-11-menu-after-back'))
        [void](Step @('launch'))
    }

    # 2. Back during a game.
    Start-NewGame
    $a = Swipe-And-Read 'left'
    [void](Step @('key', 'back'))
    Start-Sleep -Seconds 2
    $aliveGame = Test-AppAlive
    [void](Step @('screenshot', 'TP-DROID-11-after-back'))
    $r = Invoke-Dev -DevArgs @('state')
    if ($r.Code -ne 0) {
        $problems += "Back during a game: process alive $aliveGame, the state probe gave no answer afterwards (the app closed or is in the background)"
    } else {
        $b = Get-State
        $aGame = Get-Prop $a 'game'; $bGame = Get-Prop $b 'game'
        if ((Get-Prop $b 'scene' '') -ne (Get-Prop $a 'scene' '')) {
            $problems += "Back during a game: scene went from $(Get-Prop $a 'scene' '?') to $(Get-Prop $b 'scene' '?')"
        } elseif ($null -eq $bGame -or (Get-Prop $bGame 'present' $false) -ne $true) {
            $problems += 'Back during a game: no game state afterwards'
        } else {
            foreach ($f in @('board', 'moves', 'score')) {
                $x = [string](Get-Prop $aGame $f); $y = [string](Get-Prop $bGame $f)
                if ($x -ne $y) { $problems += "Back during a game: $f changed from '$x' to '$y'" }
            }
            if (-not $aliveGame) { $problems += 'Back during a game: the process is not alive' }
        }
    }

    if ($problems.Count -gt 0) { Fail ($problems -join '; ') }
    Pass "Back is ignored: on the menu the app stayed on MainMenu, and during a game scene, board, moves ($(Get-GameField $a 'moves')) and score were unchanged; process alive"
}
