# Architecture — Arena Knockout

## Authority

- **SpacetimeDB module** owns combat simulation at 60 Hz via scheduled `SimTick`.
- **Unity client** renders interpolated snapshots from subscribed tables.
- Clients write only through reducers (`SubmitInput`, room actions).

## Data flow

```
Unity InputCapture → SubmitInput(frame, mask)
SpacetimeDB SimTick → fighter_state / match_state / match_events
Room-scoped subscriptions → MatchRenderStateAdapter → FighterView / HUD
Lobby SendChat → chat_message (lobby/char select only)
Match end → MatchReplayRecorder → persistentDataPath/replays/*.json
```

## Frozen client contract

Unity gameplay code reads **`MatchRenderSnapshot`** only (see `Assets/Scripts/Data/MatchRenderState.cs`), not raw DB rows.

## Module layout

| Folder | Role |
|--------|------|
| `Tables.cs` | DB schema |
| `Lib.cs` | Reducers (room, match, input) |
| `Sim/MatchSim.cs` | 60 Hz combat loop |
| `Sim/PhysicsSim.cs` | Collision, knockback math |
| `Data/CharacterData.cs` | 4 character movesets |
| `Data/StageData.cs` | 3 stage colliders + blast zones |

## Match lifecycle

`Lobby → CharSelect → Live → Results → (Rematch → CharSelect)`

## Netcode (MVP)

- Fixed 60 Hz server tick (`16_666µs` interval)
- 3-frame input delay (`GameConstants.InputDelayFrames`)
- Client interpolation + optional soft prediction for local player

See [`NETCODE.md`](NETCODE.md) for tuning notes.
