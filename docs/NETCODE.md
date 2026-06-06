# Netcode — Arena Knockout

## Model

Server-authoritative fixed timestep. Not rollback (post-MVP).

## Timing

| Constant | Value | Location |
|----------|-------|----------|
| Sim rate | 60 Hz | `GameConstants.TickIntervalMicros` |
| Input delay | 3 frames (~50 ms) | `GameConstants.InputDelayFrames` |
| Match length | 8 minutes | `GameConstants.MatchDurationMs` |

## Client pipeline

1. `InputCapture` increments local frame each Unity frame.
2. Sends `SubmitInput(localFrame + INPUT_DELAY, mask)`.
3. Server applies input at `simFrame - INPUT_DELAY`.
4. `FighterInterpolator` smooths positions; local player gets soft prediction.

## Tuning

- Increase `InputDelayFrames` if hits feel unfair online.
- Decrease `smoothTime` in `FighterInterpolator` for snappier visuals (more jitter).
- Increase `predictionStrength` cautiously (causes rubber-banding on reconcile).

## Desync debugging

Log `match_state.sim_frame` and input frames from both clients. Server sim is deterministic for a given input stream.

Post-MVP: input replay tool logging `input_buffer` rows per match.

## Disconnect policy

After 30s disconnected (`DisconnectForfeitMs`), fighter stocks set to 0 and match can end.
