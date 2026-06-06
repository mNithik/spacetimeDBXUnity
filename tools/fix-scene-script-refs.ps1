param(
    [string]$ScenePath = (Join-Path (Split-Path -Parent $PSScriptRoot) "unity/ArenaKnockout/Assets/Scenes/Main.unity"),
    [string]$ScriptsRoot = (Join-Path (Split-Path -Parent $PSScriptRoot) "unity/ArenaKnockout/Assets/Scripts"),
    [string]$SdkScriptPath = (Join-Path (Split-Path -Parent $PSScriptRoot) "unity/ArenaKnockout/Library/PackageCache")
)

$ErrorActionPreference = "Stop"

function Get-ClassGuidMap {
    param([string]$Root)
    $map = @{}
    if (Test-Path $Root) {
        Get-ChildItem -Path $Root -Recurse -Filter "*.cs.meta" -ErrorAction SilentlyContinue | ForEach-Object {
            $className = [System.IO.Path]::GetFileNameWithoutExtension($_.Name)
            if ($className.EndsWith(".cs")) { $className = $className.Substring(0, $className.Length - 3) }
            $guidLine = Select-String -Path $_.FullName -Pattern "^guid: " | Select-Object -First 1
            if ($guidLine) {
                $guid = $guidLine.Line -replace "^guid: ", "" -replace "\s", ""
                $map[$className] = $guid
            }
        }
    }
    return $map
}

$guidByClass = Get-ClassGuidMap $ScriptsRoot
$spacetimeManagerMeta = Get-ChildItem -Path $SdkScriptPath -Recurse -Filter "SpacetimeDBNetworkManager.cs.meta" -ErrorAction SilentlyContinue | Select-Object -First 1
if ($spacetimeManagerMeta) {
    $guidLine = Select-String -Path $spacetimeManagerMeta.FullName -Pattern "^guid: " | Select-Object -First 1
    if ($guidLine) {
        $guidByClass["SpacetimeDBNetworkManager"] = ($guidLine.Line -replace "^guid: ", "" -replace "\s", "")
    }
}

$lines = [System.Collections.Generic.List[string]]::new()
$lines.AddRange([string[]](Get-Content -LiteralPath $ScenePath))

$fileIdToClass = @{}
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match '^--- !u!115 &(\d+)$') {
        $fileId = [long]$Matches[1]
        for ($j = $i + 1; $j -lt $lines.Count; $j++) {
            if ($lines[$j] -match '^--- !u!') { break }
            if ($lines[$j] -match '^\s+m_ClassName:\s+(.+)$') {
                $fileIdToClass[$fileId] = $Matches[1].Trim()
                break
            }
        }
    }
}

$fileIdToGuid = @{}
foreach ($entry in $fileIdToClass.GetEnumerator()) {
    $className = $entry.Value
    if ($guidByClass.ContainsKey($className)) {
        $fileIdToGuid[$entry.Key] = $guidByClass[$className]
    } else {
        Write-Warning "No GUID for class '$className'"
    }
}

$replacements = 0
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match '^\s+m_Script: \{fileID: (\d+)\}$') {
        $fileId = [long]$Matches[1]
        if ($fileId -eq 11500000) { continue }
        if ($fileIdToGuid.ContainsKey($fileId)) {
            $guid = $fileIdToGuid[$fileId]
            $lines[$i] = "  m_Script: {fileID: 11500000, guid: $guid, type: 3}"
            $replacements++
        }
    }
}

$removeStarts = @()
foreach ($fileId in $fileIdToClass.Keys) {
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -eq "--- !u!115 &$fileId") {
            $removeStarts += $i
            break
        }
    }
}

$removeStarts = $removeStarts | Sort-Object -Descending
foreach ($start in $removeStarts) {
    $end = $start + 1
    while ($end -lt $lines.Count -and -not $lines[$end].StartsWith("--- !u!")) {
        $end++
    }
    $lines.RemoveRange($start, $end - $start)
}

[System.IO.File]::WriteAllLines($ScenePath, $lines)
Write-Host "Fixed $replacements script reference(s) in $ScenePath; removed $($fileIdToClass.Count) MonoScript stub(s)."
