# TP-DROID-14: Start Game after the app was killed starts a new game, not the old save (CC-051).
# powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\device-cases\TP-DROID-14.ps1 [-Run <dir>] [-Serial <id>]
# Ends with one line "RESULT: PASS|FAIL <detail>". Exit 0 pass, 1 fail, 2 setup problem, 3 phone not ready.
param([string]$Run, [string]$Serial)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_common.ps1')

Initialize-CaseOrExit -CaseId 'TP-DROID-14' -Run $Run -Serial $Serial

# Needs a saved game with moves on the phone. Starting a new game replaces the save, so it is backed up and restored.
Invoke-Case -Restore Always -Body {
    [void](Step @('launch'))
    $w = Invoke-Dev -DevArgs @('wait-for', 'resume-game-button')
    if ($w.Code -ne 0) { Stop-Setup 'the Resume button is not visible: this case needs a saved game on the phone' }
    [void](Step @('tap', 'resume-game-button'))
    [void](Step @('wait-for', 'Gameplay scene'))
    $resumed = Read-State
    $savedMoves = Get-GameField $resumed 'moves'
    if ($null -eq $savedMoves -or [int]$savedMoves -le 0) { Stop-Setup 'the saved game has no moves: this case needs a save with at least one move' }

    # Kill the app straight after Resume, as Android does when it reclaims memory, then start a new game.
    [void](Step @('stop'))
    [void](Step @('launch'))
    Start-NewGame
    $after = Read-State
    [void](Step @('screenshot', 'TP-DROID-14-new-game'))

    $moves = Get-GameField $after 'moves'
    if ($null -eq $moves) { Fail "after Start Game there is no game state ($(Describe-State $after))" }
    if ([int]$moves -ne 0) { Fail "Start Game after a kill resumed the old save: moves $moves, expected 0 (the save had $savedMoves)" }
    Pass "Start Game after a kill began a new game with moves 0; the save had $savedMoves moves"
}
