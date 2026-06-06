# Setup — Arena Knockout

## Prerequisites

- Windows 10/11 (or macOS/Linux for module-only work)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) + WASI workload (installed automatically by `spacetime build`)
- [SpacetimeDB CLI 2.4+](https://spacetimedb.com/install)
- Unity **2022.3.32f1 LTS** or **Unity 6** (6000.0.33f1 tested)

## 1. SpacetimeDB module

```powershell
cd FINALSPACTIMEDB
spacetime start
./tools/publish-local.ps1
```

Database name: `arena-knockout`  
Local host: `http://127.0.0.1:3000`

## 2. Generate Unity bindings

After any module schema/reducer change:

```powershell
./tools/generate-bindings.ps1
```

Output: `unity/ArenaKnockout/Assets/Scripts/Networking/module_bindings/`

## 3. Unity project

1. Open `unity/ArenaKnockout` in Unity Hub.
2. Wait for SpacetimeDB SDK import from git (`com.clockworklabs.spacetimedbsdk`).
3. Run menu **Arena Knockout → Setup Main Scene And Save** (creates `Assets/Scenes/Main.unity` with wired UI, prefabs, and build settings).
4. Press Play — `SpacetimeDBNetworkManager` (SDK) drives frame ticks; no manual Inspector wiring required after the setup menu.

## 4. Two-client smoke test

See [`SMOKE_TEST.md`](SMOKE_TEST.md).

## Troubleshooting

| Issue | Fix |
|-------|-----|
| `dotnet SDK 8.0.100 not found` | Install .NET 8 SDK; keep `spacetimedb/global.json` at 8.0.x |
| Unity compile errors on bindings | Re-run `generate-bindings.ps1` after `spacetime build` |
| `CS8773 file-scoped namespace` | Ensure [`Assets/csc.rsp`](unity/ArenaKnockout/Assets/csc.rsp) contains `-langversion:10`, then reimport scripts |
| `TMPro not found` | Confirm [`ArenaKnockout.Game.asmdef`](unity/ArenaKnockout/Assets/Scripts/ArenaKnockout.Game.asmdef) references `Unity.TextMeshPro` |
| No movement sync | Ensure `SpacetimeDBNetworkManager` is on `GameManager` (added by scene setup) and SpacetimeDB is running locally |
| Module publish fails | Run from repo root; module path is `spacetimedb/spacetimedb/StdbModule.csproj` |
