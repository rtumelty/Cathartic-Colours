# TP-DROID-08 (also TP-DROID-03): installing over the installed build keeps the saved game (CC-047.4).
# powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\device-cases\TP-DROID-08.ps1 [-Run <dir>] [-Serial <id>] [-Apk <file>]
# Ends with one line "RESULT: PASS|FAIL <detail>". Exit 0 pass, 1 fail, 2 setup problem, 3 phone not ready.
param([string]$Run, [string]$Serial, [string]$Apk)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_common.ps1')

Initialize-CaseOrExit -CaseId 'TP-DROID-08' -Run $Run -Serial $Serial

# No move is made, so the save is only restored if its md5 changed (and then the case fails).
Invoke-Case -Restore IfChanged -Body {
    if ([string]::IsNullOrWhiteSpace($Apk)) {
        $found = Get-ChildItem -Path (Join-Path $script:RepoRoot 'Cathartic Colours\Builds\Android') -Filter '*-dev.apk' -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
        if ($null -eq $found) { Stop-Setup 'No *-dev.apk in Cathartic Colours\Builds\Android.' }
        $Apk = $found.FullName
    }

    # The backup was taken by Invoke-Case; it fails with a reason when the phone has no save.
    $saveFile = Join-Path $script:RunDir 'save-backup\savegame.json'
    if (-not (Test-Path -LiteralPath $saveFile)) { Fail 'the phone has no savegame.json to carry over' }
    $backupMd5 = Get-BackupMd5 (Get-Item -LiteralPath $saveFile)
    $save = [IO.File]::ReadAllText($saveFile, $script:Utf8) | ConvertFrom-Json
    $saveMoves = Get-Prop $save 'moveCount'
    $saveScore = Get-Prop $save 'totalScore'
    if ($null -eq $saveMoves -or $null -eq $saveScore) {
        Stop-Setup ('savegame.json has no moveCount/totalScore; fields: ' + (($save.PSObject.Properties | ForEach-Object { $_.Name }) -join ', '))
    }
    Write-Host "Saved game: moveCount $saveMoves, totalScore $saveScore, md5 $backupMd5"

    $pkg = (Invoke-Adb @('shell', "dumpsys package $($script:GamePackage)")).Output
    $installedCode = if ($pkg -match 'versionCode=(\d+)') { $Matches[1] } else { 'none' }

    $inst = Invoke-Dev -DevArgs @('install', $Apk)
    if ($inst.Code -eq 2) { Stop-Setup ('install setup error: ' + (Get-LastLine $inst.Output)) }
    if ($inst.Code -ne 0) {
        $why = if ($inst.Output -match 'INSTALL_FAILED_VERSION_DOWNGRADE') { 'INSTALL_FAILED_VERSION_DOWNGRADE (the installed build is newer)' } else { Get-LastLine $inst.Output }
        Fail "install failed: $why"
    }
    if ($inst.Output -match 'INSTALL_FAILED_VERSION_DOWNGRADE') { Fail 'install reported INSTALL_FAILED_VERSION_DOWNGRADE' }
    $newCode = if ($inst.Output -match '-> (\d+)') { $Matches[1] } else { '?' }
    $kind = if ($installedCode -eq $newCode) { "reinstalled the same version $newCode" } else { "updated $installedCode -> $newCode" }

    $afterMd5 = Get-PhoneMd5 'savegame.json'
    if ($afterMd5 -ne $backupMd5) { Fail "$kind, but the save changed on the phone (md5 $afterMd5, was $backupMd5)" }

    [void](Step @('launch'))
    [void](Step @('wait-for', 'resume-game-button'))
    [void](Step @('tap', 'resume-game-button'))
    [void](Step @('wait-for', 'Gameplay scene'))
    $state = Read-State
    [void](Step @('screenshot', 'TP-DROID-08-resumed'))
    $moves = Get-GameField $state 'moves'
    $score = Get-GameField $state 'score'
    if ($null -eq $moves) { Fail "$kind, save kept, but the resumed game has no game state (scene $(Get-Prop $state 'scene' '?'))" }
    if ([int]$moves -ne [int]$saveMoves -or [int]$score -ne [int]$saveScore) {
        Fail "$kind, save file kept, but the resumed game shows moves $moves / score $score; the save has $saveMoves / $saveScore"
    }
    Pass "$kind; save file md5 unchanged; resumed game shows moves $moves, score $score as saved"
}
