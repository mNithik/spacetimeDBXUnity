# Build Windows standalone (requires Unity Hub + Unity 6000.0.33f1 or 2022.3 LTS)
param(
    [string]$UnityPath = "",
    [string]$OutputDir = "build/windows"
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
$Project = Join-Path $Root "unity/ArenaKnockout"

if ([string]::IsNullOrWhiteSpace($UnityPath)) {
    $candidates = @(
        "${env:ProgramFiles}\Unity\Hub\Editor\*\Editor\Unity.exe",
        "${env:ProgramFiles(x86)}\Unity\Hub\Editor\*\Editor\Unity.exe"
    )
    foreach ($pattern in $candidates) {
        $found = Get-Item $pattern -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
        if ($found) {
            $UnityPath = $found.FullName
            break
        }
    }
}

if (-not (Test-Path $UnityPath)) {
    Write-Error "Unity.exe not found. Pass -UnityPath or install Unity Hub."
}

$out = Join-Path $Root $OutputDir
New-Item -ItemType Directory -Force -Path $out | Out-Null

Write-Host "Building Windows player to $out using $UnityPath"
& $UnityPath -quit -batchmode -nographics `
    -projectPath $Project `
    -buildWindows64Player (Join-Path $out "ArenaKnockout.exe") `
    -logFile (Join-Path $out "build.log")

if ($LASTEXITCODE -ne 0) {
    Write-Error "Unity build failed. See $(Join-Path $out 'build.log')"
}

Write-Host "Build complete: $(Join-Path $out 'ArenaKnockout.exe')"
