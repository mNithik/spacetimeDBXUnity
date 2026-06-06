$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
Set-Location $Root

$dbName = "arena-knockout"
Write-Host "Publishing module to local database '$dbName'..."

spacetime publish $dbName --module-path "spacetimedb/spacetimedb" --server local --clear-database -y
Write-Host "Published. Connect Unity to http://127.0.0.1:3000 module $dbName"
