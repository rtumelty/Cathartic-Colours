# check-probe.ps1
# Checks whether a built APK contains the development-only state probe (CC-047.3, ADR-007). Targets Windows PowerShell 5.1.
#
#   powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\check-probe.ps1 -Apk <path> -Expect (Absent | Present)
#
# Release builds must not contain the probe (-Expect Absent); development builds must (-Expect Present). The probe's
# C# type names (DevStateProbe, DevStateProbeRunner, DevAudioRecorderSystem) end up in IL2CPP's global-metadata.dat
# and the managed assemblies when it is compiled in, so the script searches every file in the APK for them.
#
# Exit codes: 0 the APK is as expected; 1 it isn't; 2 usage error or the APK can't be read.

param(
    [string]$Apk,
    [ValidateSet('Absent', 'Present')][string]$Expect
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($Apk) -or [string]::IsNullOrWhiteSpace($Expect)) {
    Write-Host 'Usage: tools\check-probe.ps1 -Apk <path> -Expect (Absent | Present)'
    exit 2
}
if (-not (Test-Path -LiteralPath $Apk -PathType Leaf)) {
    Write-Host "APK not found: $Apk" -ForegroundColor Red
    exit 2
}

$names = @('DevStateProbe', 'DevStateProbeRunner', 'DevAudioRecorderSystem', 'DevLaunchSettings')
# Latin-1 maps every byte to one character, so an ordinal string search finds the ASCII names in binary files.
$latin1 = [Text.Encoding]::GetEncoding(28591)

Add-Type -AssemblyName System.IO.Compression.FileSystem
$found = @{}
try {
    $zip = [IO.Compression.ZipFile]::OpenRead([IO.Path]::GetFullPath($Apk))
} catch {
    Write-Host "Can't open $Apk as a zip: $($_.Exception.Message)" -ForegroundColor Red
    exit 2
}
try {
    foreach ($entry in $zip.Entries) {
        if ($entry.Length -eq 0) { continue }
        $stream = $entry.Open()
        try {
            $buffer = New-Object IO.MemoryStream
            $stream.CopyTo($buffer)
            $bytes = $buffer.ToArray()
        } finally {
            $stream.Dispose()
        }
        $text = $latin1.GetString($bytes)
        foreach ($name in $names) {
            if ($text.IndexOf($name, [StringComparison]::Ordinal) -ge 0) {
                if (-not $found.ContainsKey($name)) { $found[$name] = @() }
                $found[$name] += $entry.FullName
            }
        }
    }
} finally {
    $zip.Dispose()
}

$present = $found.Count -gt 0
foreach ($name in $names) {
    if ($found.ContainsKey($name)) { Write-Host ("{0}: found in {1}" -f $name, (($found[$name] | Select-Object -Unique) -join ', ')) }
    else { Write-Host ("{0}: not found" -f $name) }
}
if (($Expect -eq 'Absent' -and -not $present) -or ($Expect -eq 'Present' -and $present)) {
    Write-Host "OK: the state probe is $($Expect.ToLower()) in $Apk" -ForegroundColor Green
    exit 0
}
$actual = if ($present) { 'present' } else { 'absent' }
Write-Host "FAIL: expected the state probe to be $($Expect.ToLower()), but it is $actual in $Apk" -ForegroundColor Red
exit 1
