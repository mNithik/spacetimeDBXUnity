# Arena Knockout

2.5D platform fighter MVP (Smash-style) built with **Unity** + **SpacetimeDB**.

## Stack

| Layer | Path |
|-------|------|
| SpacetimeDB C# module | [`spacetimedb/spacetimedb/`](spacetimedb/spacetimedb/) |
| Unity client | [`unity/ArenaKnockout/`](unity/ArenaKnockout/) |
| Docs | [`docs/`](docs/) |

## Quick start

1. Install [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and [SpacetimeDB CLI 2.4+](https://spacetimedb.com/install).
2. Start local SpacetimeDB: `spacetime start`
3. Publish module: `./tools/publish-local.ps1`
4. Regenerate bindings: `./tools/generate-bindings.ps1`
5. Open `unity/ArenaKnockout` in Unity 2022.3 LTS or Unity 6.
6. Add SpacetimeDB Unity SDK via Package Manager (included in `Packages/manifest.json`).
7. Create/open the main scene and attach scripts per [`docs/SETUP.md`](docs/SETUP.md).
8. Press Play with `spacetime start` running.

## Controls (keyboard)

| Key | Action |
|-----|--------|
| A/D or arrows | Move |
| W/Up | Up (attacks / jump context) |
| S/Down | Down (fast-fall / down attack) |
| Space/K | Jump |
| J/Enter | Attack |
| L/Shift | Special |
| Ctrl | Shield |

## MVP features

- 4-player FFA with stocks + damage/knockback
- 4 characters, 3 JSON-driven stages with visual backdrop layers
- Full online loop: lobby → character select → match → results → rematch
- 60 Hz server sim with 3-frame input delay
- Auth token persistence (stable Identity across sessions)
- Room-scoped SpacetimeDB subscriptions
- Lobby chat (disabled during live matches)
- Match replay JSON export (Pushover `.rec`-inspired)
- Disconnect forfeit after 30s
- Soft prediction + interpolation on client

## Version

Target release tag: `v0.1-mvp`
