# Smoke Test — Arena Knockout

Run with local SpacetimeDB + two Unity instances (Editor + standalone build, or two builds).

## Prep

- [ ] `spacetime start`
- [ ] `./tools/publish-local.ps1`
- [ ] Unity scene wired per `SETUP.md`

## Two-client checklist

### Lobby

- [ ] Client A: Register name, Create Room → room code shown
- [ ] Client B: Join with code → both see 2 members
- [ ] Lobby chat: A sends message, B sees it (not during live match)
- [ ] Host: Go To Character Select

### Auth token

- [ ] Restart Unity Editor; same player identity persists (room/forfeit behavior consistent)

### Character select

- [ ] Each client picks different character (0–3)
- [ ] Host picks stage from dropdown
- [ ] Both toggle Ready
- [ ] Host: Start Match

### Match

- [ ] Both see fighters spawn on stage
- [ ] Movement syncs (A/D, jump)
- [ ] Attacks connect; damage % increases on HUD
- [ ] Ring-out removes stock and respawns fighter
- [ ] Match ends when one player has stocks left (or timer)
- [ ] Results screen shows winner

### Rematch

- [ ] Host: Rematch → returns to character select
- [ ] Leave room returns to main menu

### Replay

- [ ] After match ends, verify JSON replay written under `%USERPROFILE%\\AppData\\LocalLow\\<Company>\\ArenaKnockout\\replays\\` (or Unity persistentDataPath)

## Four-client checklist

- [ ] 4 joins, unique characters, full FFA completes without crash

## Disconnect

- [ ] Kill one client mid-match; after 30s that player forfeits

## Record

Date: __________  
Build: __________  
Pass/Fail: __________  
Notes: __________
