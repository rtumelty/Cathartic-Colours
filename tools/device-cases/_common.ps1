# _common.ps1
# Shared helpers for the device case scripts in this folder (CC-047.4). Dot-source it; it is not a case itself.
# Every case script drives the phone only through tools\device.ps1 (plus read-only adb for md5 and process checks) and
# ends with one line "RESULT: PASS <detail>" or "RESULT: FAIL <detail>".
# Exit codes of a case: 0 pass; 1 fail; 2 setup problem (or the save could not be restored); 3 phone not ready.

$script:DeviceScript = Join-Path (Split-Path -Parent $PSScriptRoot) 'device.ps1'
$script:RepoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$script:RunsRoot = Join-Path $script:RepoRoot 'TestResults\device-runs'
$script:Adb = 'C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe'
$script:GamePackage = 'com.catharticcolours.game'
$script:DataDir = "/storage/emulated/0/Android/data/$($script:GamePackage)/files"
$script:Utf8 = New-Object Text.UTF8Encoding($false)
$script:CaseId = ''
$script:RunDir = ''
$script:PhoneSerial = ''
$script:BackedUp = $false

function Get-Prop {
    param($Object, [string]$Name, $Default = $null)
    if ($null -eq $Object) { return $Default }
    $p = $Object.PSObject.Properties[$Name]
    if ($null -eq $p) { return $Default }
    return $p.Value
}

# Verdicts are thrown and sorted out in Invoke-Case, so the restore step always runs.
function Pass { param([string]$Detail) throw "CASE_PASS|$Detail" }
function Fail { param([string]$Detail) throw "CASE_FAIL|$Detail" }
function Stop-Setup { param([string]$Detail) throw "CASE_SETUP|$Detail" }

function Invoke-Native {
    param([string]$Exe, [string[]]$Arguments)
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $output = & $Exe @Arguments 2>&1
        $code = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $previous
    }
    return [pscustomobject]@{ Output = ((@($output | ForEach-Object { [string]$_ }) -join "`n").Trim()); Code = $code }
}

# Read-only adb, for md5 sums, the process list and the phone's clock.
function Invoke-Adb {
    param([string[]]$Arguments)
    $all = @()
    if ($script:PhoneSerial) { $all += @('-s', $script:PhoneSerial) }
    return Invoke-Native -Exe $script:Adb -Arguments ($all + $Arguments)
}

function Initialize-Case {
    param([string]$CaseId, [string]$Run, [string]$Serial)
    $script:CaseId = $CaseId
    $script:PhoneSerial = $Serial
    if (-not (Test-Path -LiteralPath $script:Adb -PathType Leaf)) { Stop-Setup "adb not found at $($script:Adb)" }
    if ([string]::IsNullOrWhiteSpace($Run)) {
        $newRunArgs = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $script:DeviceScript, 'new-run', $CaseId)
        if ($Serial) { $newRunArgs += @('-Serial', $Serial) }
        $r = Invoke-Native -Exe 'powershell.exe' -Arguments $newRunArgs
        Write-Host $r.Output
        $current = Join-Path $script:RunsRoot 'current.txt'
        if ($r.Code -ne 0 -or -not (Test-Path -LiteralPath $current)) { Stop-Setup 'device.ps1 new-run failed' }
        $Run = ([IO.File]::ReadAllText($current)).Trim()
    }
    $script:RunDir = [IO.Path]::GetFullPath($Run)
    if (-not (Test-Path -LiteralPath $script:RunDir -PathType Container)) { Stop-Setup "Run folder not found: $($script:RunDir)" }
    if (-not $script:PhoneSerial) {
        $devs = @((Invoke-Adb @('devices')).Output -split "`n" | Where-Object { $_ -match '^\S+\s+device\s*$' } | ForEach-Object { ($_ -split '\s+')[0] })
        if ($devs.Count -eq 1) { $script:PhoneSerial = $devs[0] }
        elseif ($devs.Count -eq 0) { throw 'CASE_NOTREADY|no phone is connected over adb' }
        else { Stop-Setup 'More than one phone is connected; pass -Serial.' }
    }
}

# Runs one device.ps1 command in the run folder. Exit code 3 ends the case at once (phone not ready).
# Returns Output and Code; a non-zero code other than 3 is the caller's to judge (see Step for the strict form).
function Invoke-Dev {
    param([string[]]$DevArgs, [switch]$AllowNotReady)
    $all = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $script:DeviceScript) + $DevArgs + @('-Run', $script:RunDir)
    if ($script:PhoneSerial) { $all += @('-Serial', $script:PhoneSerial) }
    Write-Host ('> device.ps1 ' + ($DevArgs -join ' '))
    $r = Invoke-Native -Exe 'powershell.exe' -Arguments $all
    Write-Host $r.Output
    if ($r.Code -eq 3 -and -not $AllowNotReady) { throw 'CASE_NOTREADY|phone not ready (device.ps1 exit 3)' }
    return $r
}

function Get-LastLine {
    param([string]$Text)
    $lines = @($Text -split "`n" | Where-Object { $_.Trim() -ne '' })
    if ($lines.Count -eq 0) { return '' }
    return $lines[$lines.Count - 1].Trim()
}

# Like Invoke-Dev, but a failed step fails the case.
function Step {
    param([string[]]$DevArgs)
    $r = Invoke-Dev -DevArgs $DevArgs
    if ($r.Code -eq 2) { Stop-Setup ("device.ps1 {0} gave a usage or setup error: {1}" -f ($DevArgs -join ' '), (Get-LastLine $r.Output)) }
    if ($r.Code -ne 0) { Fail ("step '{0}' failed: {1}" -f ($DevArgs -join ' '), (Get-LastLine $r.Output)) }
    return $r
}

function Get-State {
    $file = Join-Path $script:RunDir 'state-latest.json'
    if (-not (Test-Path -LiteralPath $file)) { Stop-Setup 'No state-latest.json in the run folder.' }
    return ([IO.File]::ReadAllText($file, $script:Utf8) | ConvertFrom-Json)
}

# Asks for a fresh state and returns it.
function Read-State {
    [void](Step @('state'))
    return (Get-State)
}

function Get-GameField {
    param($State, [string]$Name)
    $game = Get-Prop $State 'game'
    if ($null -eq $game -or (Get-Prop $game 'present' $false) -ne $true) { return $null }
    return (Get-Prop $game $Name)
}

function Describe-State {
    param($State)
    $game = Get-Prop $State 'game'
    if ($null -ne $game -and (Get-Prop $game 'present' $false) -eq $true) {
        return ("scene {0}, moves {1}, score {2}, gameOver {3}" -f (Get-Prop $State 'scene' '?'), (Get-Prop $game 'moves' '?'), (Get-Prop $game 'score' '?'), (Get-Prop $game 'gameOver' '?'))
    }
    return ("scene {0}, no game" -f (Get-Prop $State 'scene' '?'))
}

function Test-AppAlive {
    $r = Invoke-Adb @('shell', "pidof $($script:GamePackage)")
    return ($r.Code -eq 0 -and $r.Output -match '^\d+')
}

function Get-PhoneMd5 {
    param([string]$Name)
    $out = (Invoke-Adb @('shell', "md5sum $($script:DataDir)/$Name")).Output
    if ($out -match '^([0-9a-f]{32})') { return $Matches[1] }
    return $null
}

function Get-BackupFiles {
    $dir = Join-Path $script:RunDir 'save-backup'
    if (-not (Test-Path -LiteralPath $dir)) { return @() }
    return @(Get-ChildItem -LiteralPath $dir -File | Where-Object { $_.Name -match '^savegame' })
}

function Get-BackupMd5 {
    param($File)
    return (Get-FileHash -LiteralPath $File.FullName -Algorithm MD5).Hash.ToLowerInvariant()
}

# True when every backed-up file is on the phone with the same md5.
function Test-SaveMatchesBackup {
    foreach ($f in (Get-BackupFiles)) {
        if ((Get-PhoneMd5 $f.Name) -ne (Get-BackupMd5 $f)) { return $false }
    }
    return $true
}

# Backs up the phone's save into <run>\save-backup. A backup that is already there (from an earlier case of this run) is
# only reused, with -Force, when the phone's save is identical to it, so a real save is never overwritten by a changed one.
function Backup-Save {
    $existing = @(Get-BackupFiles)
    $backupArgs = @('save-backup')
    if ($existing.Count -gt 0) {
        if (-not (Test-SaveMatchesBackup)) {
            Stop-Setup "A save backup from an earlier step is in $($script:RunDir)\save-backup but the phone's save differs from it. Not overwriting it; restore it by hand."
        }
        $backupArgs += '-Force'
    }
    $r = Invoke-Dev -DevArgs $backupArgs
    if ($r.Code -ne 0) { Stop-Setup ("save-backup failed: " + (Get-LastLine $r.Output)) }
    $script:BackedUp = $true
}

# Runs the case body. $Restore: 'Always' puts the backup back, 'IfChanged' only when the phone's save differs, 'None' skips
# the backup altogether. Always prints one final RESULT line and exits with the case's code.
function Invoke-Case {
    param([scriptblock]$Body, [ValidateSet('Always', 'IfChanged', 'None')][string]$Restore = 'Always')
    $code = 2
    $line = 'RESULT: FAIL setup problem'
    try {
        try {
            if ($Restore -ne 'None') { Backup-Save }
            & $Body
            $code = 1; $line = 'RESULT: FAIL the case ended without a verdict'
        } catch {
            $m = $_.Exception.Message
            if ($m -like 'CASE_PASS|*') { $code = 0; $line = 'RESULT: PASS ' + $m.Substring(10) }
            elseif ($m -like 'CASE_FAIL|*') { $code = 1; $line = 'RESULT: FAIL ' + $m.Substring(10) }
            elseif ($m -like 'CASE_NOTREADY|*') { $code = 3; $line = 'RESULT: FAIL ' + $m.Substring(14) }
            elseif ($m -like 'CASE_SETUP|*') { $code = 2; $line = 'RESULT: FAIL setup: ' + $m.Substring(11) }
            else { $code = 2; $line = 'RESULT: FAIL script error: ' + $m; Write-Host ($_ | Out-String) }
        }
    } finally {
        if ($script:BackedUp) {
            $need = $true
            if ($Restore -eq 'IfChanged') {
                try { $need = -not (Test-SaveMatchesBackup) } catch { $need = $true }
            }
            if ($need) {
                $restoreOk = $true
                try {
                    $r = Invoke-Dev -DevArgs @('save-restore') -AllowNotReady
                    $restoreOk = ($r.Code -eq 0)
                } catch { $restoreOk = $false }
                if (-not $restoreOk) {
                    Write-Host '!!! SAVE RESTORE FAILED !!! The owner save on the phone may have changed.' -ForegroundColor Red
                    Write-Host "!!! The backup is in $($script:RunDir)\save-backup. Put it back before using the phone's game." -ForegroundColor Red
                    $line = 'RESULT: FAIL save restore failed, the phone save may differ from the backup (' + $line.Substring(8) + ')'
                    $code = 2
                } else {
                    Write-Host 'Save restored from the backup.'
                    if ($Restore -eq 'IfChanged' -and $code -eq 0) { $code = 1; $line = 'RESULT: FAIL the save changed during the case and was restored (' + $line.Substring(8) + ')' }
                }
            }
        }
    }
    Write-Host $line
    exit $code
}

# Swipes in a direction and returns the state afterwards.
function Swipe-And-Read {
    param([string]$Direction, [int]$Distance = 0)
    $a = @('swipe', $Direction)
    if ($Distance -gt 0) { $a += @('-Distance', [string]$Distance) }
    [void](Step $a)
    return (Read-State)
}

function Start-NewGame {
    [void](Step @('tap', 'start-button'))
    [void](Step @('wait-for', 'Gameplay scene'))
}

# The start of every case script: sets up the run, and turns "phone not ready" into exit 3.
function Initialize-CaseOrExit {
    param([string]$CaseId, [string]$Run, [string]$Serial)
    try { Initialize-Case -CaseId $CaseId -Run $Run -Serial $Serial } catch {
        $m = $_.Exception.Message
        if ($m -like 'CASE_NOTREADY|*') { Write-Host 'RESULT: FAIL phone not ready'; exit 3 }
        if ($m -like 'CASE_SETUP|*') { $m = $m.Substring(11) }
        Write-Host ('RESULT: FAIL setup: ' + $m)
        exit 2
    }
}
