# TP-DROID-15: every block the game holds is drawn on the phone's screen (CC-049).
# powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\device-cases\TP-DROID-15.ps1 [-Run <dir>] [-Serial <id>]
# Ends with one line "RESULT: PASS|FAIL <detail>". Exit 0 pass, 1 fail, 2 setup problem, 3 phone not ready.
#
# The state probe's view gives each grid cell's centre on screen and the token the game holds there (CC-049). The case
# samples a screenshot at each centre: a cell holding a block must differ clearly from an empty cell's colour, and an
# empty cell must look like one. Since CC-018 the empty-cell colour is measured on the screen (the median of the cells
# the game says are empty), because the neon board's empty cells are drawn by shaders, not in one profile colour. It checks a resumed game (where CC-049 drew no blocks), then a new game after a move.
param([string]$Run, [string]$Serial)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_common.ps1')
Add-Type -AssemblyName System.Drawing

Initialize-CaseOrExit -CaseId 'TP-DROID-15' -Run $Run -Serial $Serial

# A sample further than this (RGB distance, 0 to 441) from the empty-cell colour counts as a drawn block. On the S23
# empty cells sample at distance 0 to 1 and the dimmest block, the small white next-colour indicator, at about 28.
$script:DrawnDistance = 12

function ConvertFrom-Hex {
    param([string]$Hex)
    return @([Convert]::ToInt32($Hex.Substring(0, 2), 16), [Convert]::ToInt32($Hex.Substring(2, 2), 16), [Convert]::ToInt32($Hex.Substring(4, 2), 16))
}

# Compares a state's view with the screenshot taken straight after it. Returns @{ Ok; Detail }.
function Compare-ScreenWithProbe {
    param($State, [string]$Shot)
    $game = Get-Prop $State 'game'
    $view = Get-Prop $State 'view'
    if ($null -eq $view -or (Get-Prop $view 'present' $false) -ne $true) { Stop-Setup 'the probe has no view: the installed build is older than CC-049' }
    $png = Join-Path $script:RunDir "screenshots\$Shot.png"
    $bmp = New-Object System.Drawing.Bitmap $png
    try {
        $scale = $bmp.Width / [double](Get-Prop $State 'screenWidth' $bmp.Width)
        $half = [Math]::Max(1, [int]([int](Get-Prop $view 'cellPixels' 30) * $scale / 12))
        $measured = @()
        foreach ($c in @(Get-Prop $view 'cells' @())) {
            $cx = [int]([int]$c.sx * $scale); $cy = [int]([int]$c.sy * $scale)
            $r = 0; $g = 0; $b = 0; $n = 0
            for ($dy = -$half; $dy -le $half; $dy++) {
                for ($dx = -$half; $dx -le $half; $dx++) {
                    $px = $cx + $dx; $py = $cy + $dy
                    if ($px -lt 0 -or $py -lt 0 -or $px -ge $bmp.Width -or $py -ge $bmp.Height) { continue }
                    $p = $bmp.GetPixel($px, $py); $r += $p.R; $g += $p.G; $b += $p.B; $n++
                }
            }
            if ($n -eq 0) { $measured += @{ Cell = $c; Off = $true; At = "$cx,$cy" }; continue }
            $measured += @{ Cell = $c; Off = $false; R = $r / $n; G = $g / $n; B = $b / $n }
        }
        # The empty-cell colour: per channel, the median over the cells the game says are empty.
        $empty = @($measured | Where-Object { -not $_.Off -and $_.Cell.token -eq '.' })
        if ($empty.Count -gt 0) {
            $grid = @('R', 'G', 'B' | ForEach-Object { $k = $_; $v = @($empty | ForEach-Object { $_[$k] } | Sort-Object); $v[[int][Math]::Floor($v.Count / 2)] })
        } else {
            $grid = ConvertFrom-Hex (Get-Prop $view 'gridColor' '000000')
        }
        $drawn = 0; $wrong = @(); $samples = @()
        foreach ($m in $measured) {
            $c = $m.Cell
            if ($m.Off) { $wrong += "($($c.x),$($c.y)) $($c.token) is off the screen at $($m.At)"; continue }
            $r = $m.R; $g = $m.G; $b = $m.B
            $dist = [Math]::Sqrt(($r - $grid[0]) * ($r - $grid[0]) + ($g - $grid[1]) * ($g - $grid[1]) + ($b - $grid[2]) * ($b - $grid[2]))
            $looksDrawn = $dist -gt $script:DrawnDistance
            $holds = $c.token -ne '.'
            if ($looksDrawn) { $drawn++ }
            $samples += ('({0},{1}) {2} rgb {3:0},{4:0},{5:0} d {6:0}' -f $c.x, $c.y, $c.token, $r, $g, $b, $dist)
            if ($holds -and -not $looksDrawn) { $wrong += "($($c.x),$($c.y)) holds $($c.token) but looks empty (distance $([int]$dist))" }
            if (-not $holds -and $looksDrawn) { $wrong += "($($c.x),$($c.y)) is empty but looks drawn (distance $([int]$dist))" }
        }
    } finally {
        $bmp.Dispose()
    }
    $blocks = [int](Get-Prop $game 'blocks' 0)
    $visuals = [int](Get-Prop $view 'visuals' 0)
    Write-Host ("Empty-cell colour for {0}: rgb {1:0},{2:0},{3:0}" -f $Shot, $grid[0], $grid[1], $grid[2])
    Write-Host "Samples for ${Shot}: $($samples -join '; ')"
    $detail = "game blocks $blocks, renderer visuals $visuals, drawn on screen $drawn"
    if ($visuals -ne $blocks) { $wrong += "the renderer holds $visuals block visuals for $blocks blocks" }
    if ($wrong.Count -gt 0) { return @{ Ok = $false; Detail = "$detail; " + ($wrong -join '; ') } }
    return @{ Ok = $true; Detail = $detail }
}

# Resumes the owner's save and starts a new game, which replaces the save, so the save is backed up and restored.
Invoke-Case -Restore Always -Body {
    [void](Step @('launch'))
    $w = Invoke-Dev -DevArgs @('wait-for', 'resume-game-button')
    if ($w.Code -ne 0) { Stop-Setup 'the Resume button is not visible: this case needs a saved game on the phone' }
    [void](Step @('tap', 'resume-game-button'))
    [void](Step @('wait-for', 'Gameplay scene'))
    Start-Sleep -Seconds 2   # let the appear animations finish
    $resumed = Read-State
    [void](Step @('screenshot', 'TP-DROID-15-resumed'))
    if ([int](Get-GameField $resumed 'blocks') -le 0) { Stop-Setup 'the saved game has no blocks: this case needs a save with blocks on the board' }
    $a = Compare-ScreenWithProbe $resumed 'TP-DROID-15-resumed'

    [void](Step @('tap', 'footer-main-menu-button'))
    [void](Step @('wait-for', 'start-button'))
    Start-NewGame
    $null = Swipe-And-Read 'left'
    Start-Sleep -Seconds 2
    $fresh = Read-State
    [void](Step @('screenshot', 'TP-DROID-15-new-game'))
    $b = Compare-ScreenWithProbe $fresh 'TP-DROID-15-new-game'

    if (-not $a.Ok) { Fail "resumed game: $($a.Detail)" }
    if (-not $b.Ok) { Fail "new game: $($b.Detail)" }
    Pass "resumed game: $($a.Detail); new game after a move: $($b.Detail)"
}
