# unity-editor.ps1
# Shared helper that finds the Unity editor the project asks for (CC-072). Dot-source it; it only defines functions.
# Targets Windows PowerShell 5.1.
#
#   . (Join-Path $PSScriptRoot 'unity-editor.ps1')
#   if (-not $UnityExe) { $UnityExe = Get-UnityEditorPath }
#
# The version comes from "Cathartic Colours/ProjectSettings/ProjectVersion.txt" (m_EditorVersion), so an editor upgrade
# needs no script edits. The path is the Unity Hub default install location and is not checked for existence: callers
# do that and print their own errors.
#   Get-UnityEditorVersion [-ProjectVersionFile <path>]   e.g. 6000.7.0f1
#   Get-UnityEditorPath [-Version <v>]                    ...\Hub\Editor\<v>\Editor\Unity.exe
#   Get-UnityAndroidSdkDir [-UnityExe <path>]             the editor's bundled Android SDK folder
#   Get-UnityAdbPath [-UnityExe <path>]                   adb.exe in that SDK's platform-tools

function Get-UnityEditorVersion {
    param([string]$ProjectVersionFile)
    if (-not $ProjectVersionFile) {
        $repoRoot = Split-Path -Parent $PSScriptRoot
        $ProjectVersionFile = Join-Path $repoRoot 'Cathartic Colours\ProjectSettings\ProjectVersion.txt'
    }
    if (-not (Test-Path -LiteralPath $ProjectVersionFile -PathType Leaf)) {
        throw "Unity project version file not found: $ProjectVersionFile"
    }
    foreach ($line in (Get-Content -LiteralPath $ProjectVersionFile)) {
        if ($line -match '^\s*m_EditorVersion:\s*(\S+)\s*$') { return $Matches[1] }
    }
    throw "No 'm_EditorVersion: <version>' line found in $ProjectVersionFile"
}

function Get-UnityEditorPath {
    param([string]$Version)
    if (-not $Version) { $Version = Get-UnityEditorVersion }
    return "C:\Program Files\Unity\Hub\Editor\$Version\Editor\Unity.exe"
}

function Get-UnityAndroidSdkDir {
    param([string]$UnityExe)
    if (-not $UnityExe) { $UnityExe = Get-UnityEditorPath }
    return Join-Path (Split-Path -Parent $UnityExe) 'Data\PlaybackEngines\AndroidPlayer\SDK'
}

function Get-UnityAdbPath {
    param([string]$UnityExe)
    return Join-Path (Get-UnityAndroidSdkDir -UnityExe $UnityExe) 'platform-tools\adb.exe'
}
