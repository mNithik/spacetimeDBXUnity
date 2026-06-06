# GDD — Arena Knockout MVP

## Win condition

Last fighter with stocks remaining (or highest stocks when timer hits 0).

## Rules

- 3 stocks per fighter
- Damage 0–999% scales knockback
- Ring out = lose stock + respawn with invulnerability
- 4-player FFA

## Characters

| ID | Name | Archetype |
|----|------|-----------|
| 0 | Astra | All-rounder |
| 1 | Blitz | Rusher |
| 2 | Granite | Heavy |
| 3 | Echo | Zoner |

## Stages

| ID | Name |
|----|------|
| 0 | Flat Battlefield |
| 1 | Sky Platforms |
| 2 | Drift Arena |

## Out of scope (MVP)

- Items, ranked, rollback, cosmetics

## Balance pass (v0.1)

Tune in `Data/CharacterData.cs` and `Constants.cs`:

- Rusher: +run speed, -kill power
- Heavy: +knockback, -speed
- Zoner: +special range, -weight
- Match timer: 480s default
