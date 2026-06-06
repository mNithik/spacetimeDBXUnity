# Balance tuning notes — v0.1-mvp

Applied defaults in `spacetimedb/spacetimedb/Data/CharacterData.cs`:

| Character | Run | Weight | Kill power |
|-----------|-----|--------|------------|
| Astra | 0.11 | 1.0 | medium |
| Blitz | 0.145 | 0.85 | low kill, fast |
| Granite | 0.085 | 1.35 | high kill, slow |
| Echo | 0.095 | 0.92 | zoning special |

Global constants in `Constants.cs`:

- Stocks: 3
- Input delay: 3 frames
- Match timer: 480s
- Respawn invuln: 120 frames (~2s)
- Disconnect forfeit: 30s

After playtests, adjust `MoveDef` knockback/damage values before tagging `v0.1-mvp`.
