$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
Set-Location $Root

$dbName = "arena-knockout"
Write-Host "Publishing module to Maincloud database '$dbName'..."

spacetime publish $dbName --module-path "spacetimedb/spacetimedb" --server maincloud -y
Write-Host "Published to Maincloud: https://maincloud.spacetimedb.com"
