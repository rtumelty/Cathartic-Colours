# TP-DROID-12: real touch swipes on the phone move the board, and a short drag does not (CC-047.4).
# powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\device-cases\TP-DROID-12.ps1 [-Run <dir>] [-Serial <id>]
# Ends with one line "RESULT: PASS|FAIL <detail>". Exit 0 pass, 1 fail, 2 setup problem, 3 phone not ready.
param([string]$Run, [string]$Serial)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_common.ps1')

Initialize-CaseOrExit -CaseId 'TP-DROID-12' -Run $Run -Serial $Serial

# Starts a new game, which replaces the save, so the owner's save is backed up and restored.
Invoke-Case -Restore Always -Body {
    [void](Step @('launch'))
    Start-NewGame
    $s = Read-State
    $moves = Get-GameField $s 'moves'
    if ($null -eq $moves) { Fail 'the new game has no game state' }
    $moves = [int]$moves
    $trail = @("start $moves")
    $bad = @()
    foreach ($dir in @('left', 'up', 'right', 'down')) {
        $s = Swipe-And-Read $dir
        $now = [int](Get-GameField $s 'moves')
        $trail += "$dir $now"
        if ($now -ne $moves + 1) { $bad += "$dir swipe took moves from $moves to $now (expected $($moves + 1))" }
        $moves = $now
    }
    $s = Swipe-And-Read 'left' 20
    $now = [int](Get-GameField $s 'moves')
    $trail += "20 px drag $now"
    if ($now -ne $moves) { $bad += "a 20 px drag changed moves from $moves to $now (expected no change)" }
    [void](Step @('screenshot', 'TP-DROID-12-after'))
    $counts = $trail -join ', '
    if ($bad.Count -gt 0) { Fail (($bad -join '; ') + " [moves: $counts]") }
    Pass "each of left, up, right, down raised moves by 1 and the short drag did not [moves: $counts]"
}
