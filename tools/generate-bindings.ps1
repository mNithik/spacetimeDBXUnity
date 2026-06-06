$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
Set-Location $Root
spacetime generate --lang csharp `
  --out-dir "unity/ArenaKnockout/Assets/Scripts/Networking/module_bindings" `
  --module-path "spacetimedb/spacetimedb"
Write-Host "Bindings generated."
