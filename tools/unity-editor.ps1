# unity-editor.ps1
# Shared helper that finds the Unity editor the project asks for (CC-072). Dot-source it; it only defines functions.
# Targets Windows PowerShell 5.1.
#
#   . (Join-Path $PSScriptRoot 'unity-editor.ps1')
#   if (-not $UnityExe) { $UnityExe = Get-UnityEditorPath }
#
# The version comes from "Cathartic Colours/ProjectSettings/ProjectVersion.txt" (m_EditorVersion), so an editor upgrade
# needs no script edits. The folder that holds the editors (one sub-folder per version, as Unity Hub lays them out) is
# the UNITY_EDITORS_DIR environment variable when it is set, otherwise the Unity Hub default on Windows. The path is
# not checked for existence: callers do that and print their own errors.
#   Get-UnityEditorVersion [-ProjectVersionFile <path>]   e.g. 6000.7.0f1
#   Get-UnityEditorsDir                                   $env:UNITY_EDITORS_DIR, or C:\Program Files\Unity\Hub\Editor
#   Get-UnityEditorPath [-Version <v>]                    <editors dir>\<v>\Editor\Unity.exe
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

function Get-UnityEditorsDir {
    if ($env:UNITY_EDITORS_DIR) { return $env:UNITY_EDITORS_DIR.TrimEnd('\', '/') }
    return 'C:\Program Files\Unity\Hub\Editor'
}

function Get-UnityEditorPath {
    param([string]$Version)
    if (-not $Version) { $Version = Get-UnityEditorVersion }
    return Join-Path (Join-Path (Get-UnityEditorsDir) $Version) 'Editor\Unity.exe'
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
