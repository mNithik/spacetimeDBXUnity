#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"
spacetime generate --lang csharp \
  --out-dir "unity/ArenaKnockout/Assets/Scripts/Networking/module_bindings" \
  --module-path "spacetimedb/spacetimedb"
