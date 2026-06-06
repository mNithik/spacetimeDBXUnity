using SpacetimeDB;

namespace ArenaKnockout;

public static class MatchSim
{
    public static void ScheduleTick(ReducerContext ctx, uint roomId)
    {
        foreach (var existing in ctx.Db.MatchTick.RoomId.Filter(roomId))
        {
            ctx.Db.MatchTick.ScheduledId.Delete(existing.ScheduledId);
        }

        ctx.Db.MatchTick.Insert(new MatchTick
        {
            ScheduledId = 0,
            ScheduledAt = new ScheduleAt.Interval(new TimeDuration { Microseconds = GameConstants.TickIntervalMicros }),
            RoomId = roomId,
        });
    }

    public static void ClearMatchRows(ReducerContext ctx, uint roomId)
    {
        foreach (var tick in ctx.Db.MatchTick.RoomId.Filter(roomId).ToList())
        {
            ctx.Db.MatchTick.ScheduledId.Delete(tick.ScheduledId);
        }

        foreach (var fighter in ctx.Db.FighterState.RoomId.Filter(roomId).ToList())
        {
            ctx.Db.FighterState.FighterId.Delete(fighter.FighterId);
        }

        foreach (var input in ctx.Db.InputBuffer.RoomId.Filter(roomId).ToList())
        {
            ctx.Db.InputBuffer.InputId.Delete(input.InputId);
        }

        foreach (var evt in ctx.Db.MatchEvent.RoomId.Filter(roomId).ToList())
        {
            ctx.Db.MatchEvent.EventId.Delete(evt.EventId);
        }

        if (ctx.Db.MatchState.RoomId.Find(roomId) is MatchState state)
        {
            ctx.Db.MatchState.RoomId.Delete(roomId);
        }
    }

    public static void RunSimTick(ReducerContext ctx, uint roomId)
    {
        var room = ctx.Db.Room.Id.Find(roomId);
        if (room is null || room.Value.State != RoomState.Live)
        {
            return;
        }

        var match = ctx.Db.MatchState.RoomId.Find(roomId);
        if (match is null)
        {
            return;
        }

        var matchState = match.Value;
        matchState.SimFrame += 1;
        matchState.TimerMs = Math.Max(0, matchState.TimerMs - (GameConstants.TickIntervalMicros / 1000));
        ctx.Db.MatchState.RoomId.Update(matchState);

        var stage = StageData.Get(room.Value.StageId);
        var inputFrame = matchState.SimFrame >= GameConstants.InputDelayFrames
            ? matchState.SimFrame - (uint)GameConstants.InputDelayFrames
            : 0u;

        var fighters = ctx.Db.FighterState.RoomId.Filter(roomId).OrderBy(f => f.PlayerId).ToList();
        var inputsByPlayer = new Dictionary<uint, uint>();
        foreach (var input in ctx.Db.InputBuffer.RoomId.Filter(roomId))
        {
            if (input.Frame == inputFrame)
            {
                inputsByPlayer[input.PlayerId] = input.InputMask;
            }
        }

        foreach (var fighter in fighters)
        {
            if (fighter.Stocks == 0 && fighter.AnimState == FighterAnimState.Dead)
            {
                continue;
            }

            inputsByPlayer.TryGetValue(fighter.PlayerId, out var inputMask);
            var updated = StepFighter(ctx, roomId, matchState, stage, fighter, inputMask);
            ctx.Db.FighterState.FighterId.Update(updated);
        }

        ResolveHits(ctx, roomId, matchState.SimFrame, stage, fighters);
        CheckBlastZones(ctx, roomId, matchState.SimFrame, stage);
        CheckDisconnectForfeit(ctx, roomId, matchState.SimFrame);
        CheckWinCondition(ctx, roomId, matchState);
    }

    private static FighterState StepFighter(
        ReducerContext ctx,
        uint roomId,
        MatchState matchState,
        in StageDef stage,
        FighterState fighter,
        uint inputMask)
    {
        if (fighter.AnimState == FighterAnimState.Dead)
        {
            return TickRespawn(fighter);
        }

        if (fighter.RespawnFrames > 0)
        {
            fighter.RespawnFrames -= 1;
            if (fighter.RespawnFrames == 0)
            {
                fighter.Invulnerable = false;
                fighter.AnimState = FighterAnimState.Idle;
            }
            return fighter;
        }

        if (fighter.HitstunFrames > 0)
        {
            fighter.HitstunFrames -= 1;
            fighter.VelY += GameConstants.Gravity;
            fighter.VelY = MathF.Max(GameConstants.MaxFallSpeed, fighter.VelY);
            fighter.PosX += fighter.VelX;
            fighter.PosY += fighter.VelY;
            fighter.Grounded = PhysicsSim.TryLandOnPlatforms(stage, ref fighter.PosX, ref fighter.PosY, ref fighter.VelY, ref fighter.Grounded);
            if (fighter.HitstunFrames == 0)
            {
                fighter.AnimState = fighter.Grounded ? FighterAnimState.Idle : FighterAnimState.Fall;
            }
            return fighter;
        }

        if (fighter.AttackPhase != AttackPhase.None)
        {
            return AdvanceAttack(fighter, inputMask);
        }

        var character = CharacterData.Get(fighter.CharacterId);
        var left = (inputMask & GameConstants.InputLeft) != 0;
        var right = (inputMask & GameConstants.InputRight) != 0;
        var up = (inputMask & GameConstants.InputUp) != 0;
        var down = (inputMask & GameConstants.InputDown) != 0;
        var jump = (inputMask & GameConstants.InputJump) != 0;
        var attack = (inputMask & GameConstants.InputAttack) != 0;
        var special = (inputMask & GameConstants.InputSpecial) != 0;
        var shield = (inputMask & GameConstants.InputShield) != 0;

        if (attack || special)
        {
            var moveId = ResolveMoveId(left, right, up, down, special);
            return BeginAttack(fighter, character.GetMove(moveId), moveId);
        }

        fighter.Shielding = shield && fighter.Grounded;
        if (fighter.Shielding)
        {
            fighter.VelX *= 0.75f;
            fighter.AnimState = FighterAnimState.Shield;
        }
        else
        {
            var speed = fighter.Grounded ? character.RunSpeed : character.AirSpeed;
            if (left && !right)
            {
                fighter.VelX = -speed;
                fighter.FacingLeft = true;
                fighter.AnimState = fighter.Grounded ? FighterAnimState.Run : FighterAnimState.Fall;
            }
            else if (right && !left)
            {
                fighter.VelX = speed;
                fighter.FacingLeft = false;
                fighter.AnimState = fighter.Grounded ? FighterAnimState.Run : FighterAnimState.Fall;
            }
            else
            {
                fighter.VelX *= fighter.Grounded ? GameConstants.GroundFriction : GameConstants.AirFriction;
                if (MathF.Abs(fighter.VelX) < 0.005f)
                {
                    fighter.VelX = 0f;
                }
                fighter.AnimState = fighter.Grounded ? FighterAnimState.Idle : FighterAnimState.Fall;
            }

            if (jump && fighter.Grounded)
            {
                fighter.VelY = GameConstants.JumpVelocity;
                fighter.Grounded = false;
                fighter.AnimState = FighterAnimState.Jump;
            }
            else if (jump && !fighter.Grounded && fighter.AnimState != FighterAnimState.Jump)
            {
                fighter.VelY = GameConstants.DoubleJumpVelocity;
                fighter.AnimState = FighterAnimState.Jump;
            }

            if (down && !fighter.Grounded)
            {
                fighter.VelY = MathF.Max(GameConstants.MaxFallSpeed, fighter.VelY * GameConstants.FastFallMultiplier);
            }
        }

        if (!fighter.Grounded)
        {
            fighter.VelY += GameConstants.Gravity;
            fighter.VelY = MathF.Max(GameConstants.MaxFallSpeed, fighter.VelY);
        }

        fighter.PosX += fighter.VelX;
        fighter.PosY += fighter.VelY;
        fighter.Grounded = PhysicsSim.TryLandOnPlatforms(stage, ref fighter.PosX, ref fighter.PosY, ref fighter.VelY, ref fighter.Grounded);
        if (fighter.Grounded && fighter.AnimState == FighterAnimState.Fall)
        {
            fighter.AnimState = FighterAnimState.Idle;
        }

        return fighter;
    }

    private static byte ResolveMoveId(bool left, bool right, bool up, bool down, bool special)
    {
        if (special)
        {
            return 4;
        }
        if (up)
        {
            return 2;
        }
        if (down)
        {
            return 3;
        }
        if (left || right)
        {
            return 1;
        }
        return 0;
    }

    private static FighterState BeginAttack(FighterState fighter, in MoveDef move, byte moveId)
    {
        fighter.MoveId = moveId;
        fighter.AttackFrame = 0;
        fighter.AttackPhase = AttackPhase.Startup;
        fighter.AnimState = moveId switch
        {
            1 => FighterAnimState.AttackSide,
            2 => FighterAnimState.AttackUp,
            3 => FighterAnimState.AttackDown,
            4 => FighterAnimState.Special,
            _ => FighterAnimState.AttackNeutral,
        };
        fighter.VelX *= 0.5f;
        return fighter;
    }

    private static FighterState AdvanceAttack(FighterState fighter, uint inputMask)
    {
        var character = CharacterData.Get(fighter.CharacterId);
        var move = character.GetMove(fighter.MoveId);
        fighter.AttackFrame += 1;

        if (fighter.AttackPhase == AttackPhase.Startup && fighter.AttackFrame >= move.StartupFrames)
        {
            fighter.AttackPhase = AttackPhase.Active;
            fighter.AttackFrame = 0;
        }
        else if (fighter.AttackPhase == AttackPhase.Active && fighter.AttackFrame >= move.ActiveFrames)
        {
            fighter.AttackPhase = AttackPhase.Recovery;
            fighter.AttackFrame = 0;
        }
        else if (fighter.AttackPhase == AttackPhase.Recovery && fighter.AttackFrame >= move.RecoveryFrames)
        {
            fighter.AttackPhase = AttackPhase.None;
            fighter.AttackFrame = 0;
            fighter.AnimState = fighter.Grounded ? FighterAnimState.Idle : FighterAnimState.Fall;
        }

        return fighter;
    }

    private static void ResolveHits(
        ReducerContext ctx,
        uint roomId,
        uint simFrame,
        in StageDef stage,
        List<FighterState> fighters)
    {
        var live = ctx.Db.FighterState.RoomId.Filter(roomId).OrderBy(f => f.PlayerId).ToList();
        foreach (var attacker in live)
        {
            if (attacker.AttackPhase != AttackPhase.Active || attacker.Invulnerable)
            {
                continue;
            }

            var character = CharacterData.Get(attacker.CharacterId);
            var move = character.GetMove(attacker.MoveId);
            var dir = attacker.FacingLeft ? -1f : 1f;
            var hitX = attacker.PosX + move.HitboxOffsetX * dir;
            var hitY = attacker.PosY + move.HitboxOffsetY;

            foreach (var target in live)
            {
                if (target.PlayerId == attacker.PlayerId || target.Invulnerable || target.Stocks == 0)
                {
                    continue;
                }

                var targetChar = CharacterData.Get(target.CharacterId);
                if (!PhysicsSim.BoxesOverlap(
                        hitX,
                        hitY,
                        move.HitboxWidth,
                        move.HitboxHeight,
                        target.PosX,
                        target.PosY,
                        targetChar.HurtboxWidth,
                        targetChar.HurtboxHeight))
                {
                    continue;
                }

                var updatedTarget = target;
                updatedTarget.Damage = MathF.Min(999f, updatedTarget.Damage + move.Damage);
                var kb = PhysicsSim.ComputeKnockback(updatedTarget.Damage, move);
                var (kbX, kbY) = PhysicsSim.KnockbackVector(move.KnockbackAngleDeg, kb, targetChar.Weight);
                if (attacker.FacingLeft)
                {
                    kbX = -MathF.Abs(kbX);
                }
                else
                {
                    kbX = MathF.Abs(kbX);
                }

                updatedTarget.VelX = kbX;
                updatedTarget.VelY = kbY;
                updatedTarget.HitstunFrames = move.HitstunFrames;
                updatedTarget.AnimState = FighterAnimState.Hitstun;
                updatedTarget.AttackPhase = AttackPhase.None;
                updatedTarget.Grounded = false;
                updatedTarget.Shielding = false;
                ctx.Db.FighterState.FighterId.Update(updatedTarget);

                ctx.Db.MatchEvent.Insert(new MatchEvent
                {
                    EventId = 0,
                    RoomId = roomId,
                    SimFrame = simFrame,
                    Kind = MatchEventKind.Hit,
                    PlayerId = attacker.PlayerId,
                    TargetId = target.PlayerId,
                    Value = move.Damage,
                    Message = $"{character.Name} hit {targetChar.Name} for {move.Damage:0}",
                });
            }
        }
    }

    private static void CheckBlastZones(ReducerContext ctx, uint roomId, uint simFrame, in StageDef stage)
    {
        foreach (var fighter in ctx.Db.FighterState.RoomId.Filter(roomId).ToList())
        {
            if (fighter.Stocks == 0 || fighter.Invulnerable || fighter.AnimState == FighterAnimState.Dead)
            {
                continue;
            }

            if (!PhysicsSim.IsOutsideBlastZone(stage, fighter.PosX, fighter.PosY))
            {
                continue;
            }

            var updated = fighter;
            updated.Stocks -= 1;
            updated.Damage = 0f;
            updated.VelX = 0f;
            updated.VelY = 0f;
            updated.HitstunFrames = 0;
            updated.AttackPhase = AttackPhase.None;
            updated.Shielding = false;

            if (updated.Stocks == 0)
            {
                updated.AnimState = FighterAnimState.Dead;
                ctx.Db.MatchEvent.Insert(new MatchEvent
                {
                    EventId = 0,
                    RoomId = roomId,
                    SimFrame = simFrame,
                    Kind = MatchEventKind.Ko,
                    PlayerId = updated.PlayerId,
                    TargetId = updated.PlayerId,
                    Value = 0,
                    Message = $"Player {updated.PlayerId} eliminated",
                });
            }
            else
            {
                RoomMember? memberRow = null;
                foreach (var member in ctx.Db.RoomMember.RoomId.Filter(roomId))
                {
                    if (member.PlayerId == updated.PlayerId)
                    {
                        memberRow = member;
                        break;
                    }
                }

                var slot = memberRow?.Slot ?? (byte)0;
                var spawn = stage.Spawns[Math.Min(slot, (byte)(stage.Spawns.Length - 1))];
                updated.PosX = spawn.X;
                updated.PosY = spawn.Y;
                updated.RespawnFrames = GameConstants.RespawnDelayFrames;
                updated.Invulnerable = true;
                updated.AnimState = FighterAnimState.Respawn;
                ctx.Db.MatchEvent.Insert(new MatchEvent
                {
                    EventId = 0,
                    RoomId = roomId,
                    SimFrame = simFrame,
                    Kind = MatchEventKind.Respawn,
                    PlayerId = updated.PlayerId,
                    TargetId = updated.PlayerId,
                    Value = updated.Stocks,
                    Message = $"Player {updated.PlayerId} respawned ({updated.Stocks} stocks)",
                });
            }

            ctx.Db.FighterState.FighterId.Update(updated);
        }
    }

    private static void CheckDisconnectForfeit(ReducerContext ctx, uint roomId, uint simFrame)
    {
        var nowMs = ctx.Timestamp.MicrosecondsSinceUnixEpoch / 1000;
        foreach (var member in ctx.Db.RoomMember.RoomId.Filter(roomId).ToList())
        {
            if (member.DisconnectAtMs == 0)
            {
                continue;
            }

            if (nowMs - member.DisconnectAtMs < GameConstants.DisconnectForfeitMs)
            {
                continue;
            }

            var player = ctx.Db.Player.Id.Find(member.PlayerId);
            if (player is not null && player.Value.Connected)
            {
                continue;
            }

            foreach (var fighter in ctx.Db.FighterState.RoomId.Filter(roomId).ToList())
            {
                if (fighter.PlayerId != member.PlayerId || fighter.Stocks == 0)
                {
                    continue;
                }

                var updated = fighter;
                updated.Stocks = 0;
                updated.AnimState = FighterAnimState.Dead;
                ctx.Db.FighterState.FighterId.Update(updated);
                ctx.Db.MatchEvent.Insert(new MatchEvent
                {
                    EventId = 0,
                    RoomId = roomId,
                    SimFrame = simFrame,
                    Kind = MatchEventKind.Disconnect,
                    PlayerId = member.PlayerId,
                    TargetId = member.PlayerId,
                    Value = 0,
                    Message = $"Player {member.PlayerId} forfeited (disconnect)",
                });
            }
        }
    }

    private static void CheckWinCondition(ReducerContext ctx, uint roomId, MatchState matchState)
    {
        var alive = ctx.Db.FighterState.RoomId.Filter(roomId).Where(f => f.Stocks > 0).ToList();
        if (alive.Count > 1 && matchState.TimerMs > 0)
        {
            return;
        }

        uint winnerId = 0;
        if (alive.Count == 1)
        {
            winnerId = alive[0].PlayerId;
        }
        else if (alive.Count > 1)
        {
            winnerId = alive.OrderByDescending(f => f.Stocks).ThenBy(f => f.Damage).First().PlayerId;
        }

        Module.EndMatchInternal(ctx, roomId, winnerId);
    }

    private static FighterState TickRespawn(FighterState fighter) => fighter;
}
