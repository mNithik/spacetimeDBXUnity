param(
    [string]$UnityPath = "",
    [string]$ProjectPath = (Join-Path (Split-Path -Parent $PSScriptRoot) "unity/ArenaKnockout"),
    [string]$LogDir = (Join-Path (Split-Path -Parent $PSScriptRoot) "build")
)

$ErrorActionPreference = "Stop"
New-Item -ItemType Directory -Force -Path $LogDir | Out-Null

if ([string]::IsNullOrWhiteSpace($UnityPath)) {
    $versionFile = Join-Path $ProjectPath "ProjectSettings/ProjectVersion.txt"
    if (Test-Path $versionFile) {
        $editorVersion = (Select-String -Path $versionFile -Pattern "m_EditorVersion:\s*(.+)" | Select-Object -First 1).Matches.Groups[1].Value.Trim()
        $candidate = "C:\Program Files\Unity\Hub\Editor\$editorVersion\Editor\Unity.exe"
        if (Test-Path $candidate) {
            $UnityPath = $candidate
            Write-Host "Using Unity $editorVersion from ProjectVersion.txt"
        }
    }
    if ([string]::IsNullOrWhiteSpace($UnityPath)) {
        $UnityPath = "C:\Program Files\Unity\Hub\Editor\6000.4.10f1\Editor\Unity.exe"
    }
}

if (-not (Test-Path $UnityPath)) {
    throw "Unity not found at '$UnityPath'. Install the editor version in ProjectSettings/ProjectVersion.txt or pass -UnityPath."
}

function Invoke-UnityBatch {
    param([string[]]$ExtraArgs, [string]$LogName)
    $log = Join-Path $LogDir $LogName
    Write-Host "Unity -> $LogName"
    & $UnityPath -quit -batchmode -nographics -projectPath $ProjectPath -logFile $log @ExtraArgs
    if ($LASTEXITCODE -ne 0) {
        Get-Content $log -Tail 40
        throw "Unity failed ($LogName) exit $LASTEXITCODE"
    }
}

# Pass 1: resolve packages + compile scripts
Invoke-UnityBatch @() "unity-setup-pass1.log"
# Pass 2: run scene setup after compile
Invoke-UnityBatch @("-executeMethod", "ArenaKnockout.Editor.ArenaKnockoutSceneSetup.BatchSetup") "unity-setup-pass2.log"

# Pass 3: belt-and-suspenders YAML script GUID fix (Unity 6000.4 embedded MonoScript stubs)
& (Join-Path (Split-Path -Parent $PSScriptRoot) "tools/fix-scene-script-refs.ps1")

Write-Host "Scene setup complete. See Assets/Scenes/Main.unity"
