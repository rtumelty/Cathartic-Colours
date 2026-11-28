# TP-DROID-13: the cost of saving after each move, from the game's own SaveTiming log lines (CC-047.4).
# powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\device-cases\TP-DROID-13.ps1 [-Run <dir>] [-Serial <id>]
# Ends with one line "RESULT: PASS|FAIL <detail>". Exit 0 pass, 1 fail, 2 setup problem, 3 phone not ready.
param([string]$Run, [string]$Serial)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_common.ps1')

Initialize-CaseOrExit -CaseId 'TP-DROID-13' -Run $Run -Serial $Serial

# Nearest-rank percentile of a sorted list of numbers.
function Get-Percentile {
    param([double[]]$Sorted, [double]$P)
    $rank = [int][Math]::Ceiling($P / 100.0 * $Sorted.Count)
    if ($rank -lt 1) { $rank = 1 }
    return $Sorted[$rank - 1]
}

# Starts a new game, which replaces the save, so the owner's save is backed up and restored.
Invoke-Case -Restore Always -Body {
    # The phone's clock before the launch: only log lines at or after it count (logcat -v time prints "MM-dd HH:mm:ss.fff").
    $since = (Invoke-Adb @('shell', "date '+%m-%d %H:%M:%S'")).Output.Trim()
    if ($since -notmatch '^\d\d-\d\d \d\d:\d\d:\d\d$') { Stop-Setup "Could not read the phone's clock: '$since'" }

    [void](Step @('launch'))
    Start-NewGame
    $dirs = @('left', 'up', 'right', 'down')
    $made = 0
    $overNote = ''
    for ($i = 0; $i -lt 20; $i++) {
        $s = Swipe-And-Read $dirs[$i % 4]
        $made++
        if ((Get-GameField $s 'gameOver') -eq $true) { $overNote = " (game over after $made swipes, stopped early)"; break }
    }
    [void](Step @('logcat', '-Tag', 'Unity'))

    $logFile = Join-Path $script:RunDir 'logcat.txt'
    $total = @()
    foreach ($ln in [IO.File]::ReadAllLines($logFile, $script:Utf8)) {
        if ($ln -notmatch '^(\d\d-\d\d \d\d:\d\d:\d\d)\.\d+') { continue }
        if ([string]::CompareOrdinal($Matches[1], $since) -lt 0) { continue }
        if ($ln -match 'SaveTiming move=(\d+) blocks=(\d+) gatherMs=([\d.,]+) writeMs=([\d.,]+) totalMs=([\d.,]+)') {
            $total += [double]::Parse(($Matches[5] -replace ',', '.'), [Globalization.CultureInfo]::InvariantCulture)
        }
    }
    $outFile = Join-Path $script:RunDir 'TP-DROID-13-savetiming.txt'
    if ($total.Count -lt 10) {
        [IO.File]::WriteAllText($outFile, "Only $($total.Count) SaveTiming lines since $since after $made swipes$overNote.`r`n", $script:Utf8)
        Fail "only $($total.Count) SaveTiming lines found since the launch after $made swipes$overNote (need at least 10)"
    }
    $sorted = @($total | Sort-Object)
    $median = Get-Percentile $sorted 50
    $p95 = Get-Percentile $sorted 95
    $max = $sorted[$sorted.Count - 1]
    $ci = [Globalization.CultureInfo]::InvariantCulture
    $text = "count {0}`r`nmedian totalMs {1}`r`np95 totalMs {2}`r`nmax totalMs {3}`r`nswipes {4}{5}`r`nvalues {6}`r`n" -f $sorted.Count, $median.ToString('0.00', $ci), $p95.ToString('0.00', $ci), $max.ToString('0.00', $ci), $made, $overNote, (($total | ForEach-Object { $_.ToString('0.00', $ci) }) -join ' ')
    [IO.File]::WriteAllText($outFile, $text, $script:Utf8)
    $detail = "{0} saves, median {1} ms, p95 {2} ms, max {3} ms (limits 8 and 16 ms; CC-042 measured 2.84 / 3.60 ms){4}" -f $sorted.Count, $median.ToString('0.00', $ci), $p95.ToString('0.00', $ci), $max.ToString('0.00', $ci), $overNote
    if ($median -gt 8 -or $p95 -gt 16) { Fail $detail }
    Pass $detail
}
