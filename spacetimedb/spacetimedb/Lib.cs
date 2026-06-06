using SpacetimeDB;
using ArenaKnockout;

public static partial class Module
{
    private static long NowMs(ReducerContext ctx) =>
        (long)(ctx.Timestamp.MicrosecondsSinceUnixEpoch / 1000);

    private static Player RequirePlayer(ReducerContext ctx)
    {
        var player = ctx.Db.Player.Identity.Find(ctx.Sender);
        if (player is null)
        {
            throw new Exception("Caller is not registered");
        }
        return player.Value;
    }

    private static string GenerateRoomCode(ReducerContext ctx)
    {
        for (var attempt = 0; attempt < 32; attempt++)
        {
            var chars = new char[GameConstants.CodeLength];
            for (var i = 0; i < GameConstants.CodeLength; i++)
            {
                var idx = ctx.Rng.Next(0, GameConstants.CodeAlphabet.Length);
                chars[i] = GameConstants.CodeAlphabet[idx];
            }
            var code = new string(chars);
            if (ctx.Db.Room.Code.Find(code) is null)
            {
                return code;
            }
        }
        throw new Exception("Could not generate unique room code");
    }

    [SpacetimeDB.Reducer(ReducerKind.Init)]
    public static void Init(ReducerContext ctx)
    {
        Log.Info("Arena Knockout module initialized");
    }

    [SpacetimeDB.Reducer(ReducerKind.ClientConnected)]
    public static void ClientConnected(ReducerContext ctx)
    {
        var existing = ctx.Db.Player.Identity.Find(ctx.Sender);
        if (existing is null)
        {
            ctx.Db.Player.Insert(new Player
            {
                Id = 0,
                Identity = ctx.Sender,
                DisplayName = $"Player_{ctx.Sender.ToString()[..6]}",
                RoomId = 0,
                Connected = true,
                JoinedAtMs = NowMs(ctx),
            });
            return;
        }

        ctx.Db.Player.Id.Update(existing.Value with
        {
            Connected = true,
            JoinedAtMs = NowMs(ctx),
        });

        if (existing.Value.RoomId != 0)
        {
            foreach (var member in ctx.Db.RoomMember.RoomId.Filter(existing.Value.RoomId))
            {
                if (member.PlayerId == existing.Value.Id)
                {
                    ctx.Db.RoomMember.MemberId.Update(member with { DisconnectAtMs = 0 });
                }
            }
        }
    }

    [SpacetimeDB.Reducer(ReducerKind.ClientDisconnected)]
    public static void ClientDisconnected(ReducerContext ctx)
    {
        var existing = ctx.Db.Player.Identity.Find(ctx.Sender);
        if (existing is null)
        {
            return;
        }

        ctx.Db.Player.Id.Update(existing.Value with { Connected = false });

        if (existing.Value.RoomId != 0)
        {
            foreach (var member in ctx.Db.RoomMember.RoomId.Filter(existing.Value.RoomId))
            {
                if (member.PlayerId == existing.Value.Id)
                {
                    ctx.Db.RoomMember.MemberId.Update(member with { DisconnectAtMs = NowMs(ctx) });
                }
            }
        }
    }

    [SpacetimeDB.Reducer]
    public static void RegisterPlayer(ReducerContext ctx, string displayName)
    {
        var existing = ctx.Db.Player.Identity.Find(ctx.Sender);
        var name = string.IsNullOrWhiteSpace(displayName)
            ? $"Player_{ctx.Sender.ToString()[..6]}"
            : displayName.Trim()[..Math.Min(20, displayName.Trim().Length)];

        if (existing is null)
        {
            ctx.Db.Player.Insert(new Player
            {
                Id = 0,
                Identity = ctx.Sender,
                DisplayName = name,
                RoomId = 0,
                Connected = true,
                JoinedAtMs = NowMs(ctx),
            });
            return;
        }

        ctx.Db.Player.Id.Update(existing.Value with { DisplayName = name, Connected = true });
    }

    [SpacetimeDB.Reducer]
    public static void CreateRoom(ReducerContext ctx)
    {
        var caller = RequirePlayer(ctx);
        if (caller.RoomId != 0)
        {
            throw new Exception("Already in a room");
        }

        var code = GenerateRoomCode(ctx);
        var room = ctx.Db.Room.Insert(new Room
        {
            Id = 0,
            Code = code,
            State = RoomState.Lobby,
            HostIdentity = ctx.Sender,
            StageId = 0,
            MaxPlayers = GameConstants.MaxPlayers,
            WinnerPlayerId = 0,
            MatchTimerMs = GameConstants.MatchDurationMs,
            CreatedAtMs = NowMs(ctx),
        });

        ctx.Db.Player.Id.Update(caller with { RoomId = room.Id });
        ctx.Db.RoomMember.Insert(new RoomMember
        {
            MemberId = 0,
            RoomId = room.Id,
            PlayerId = caller.Id,
            Slot = 0,
            CharacterId = 0,
            Ready = false,
            LastInputAtMs = 0,
            DisconnectAtMs = 0,
        });
    }

    [SpacetimeDB.Reducer]
    public static void JoinRoom(ReducerContext ctx, string roomCode)
    {
        var code = roomCode.Trim().ToUpperInvariant();
        var room = ctx.Db.Room.Code.Find(code);
        if (room is null)
        {
            throw new Exception("Room not found");
        }

        if (room.Value.State == RoomState.Live)
        {
            throw new Exception("Match already in progress");
        }

        var caller = RequirePlayer(ctx);
        if (caller.RoomId != 0)
        {
            throw new Exception("Already in a room");
        }

        var members = ctx.Db.RoomMember.RoomId.Filter(room.Value.Id).ToList();
        if (members.Count >= room.Value.MaxPlayers)
        {
            throw new Exception("Room is full");
        }

        var usedSlots = members.Select(m => m.Slot).ToHashSet();
        byte slot = 0;
        while (usedSlots.Contains(slot) && slot < GameConstants.MaxPlayers)
        {
            slot++;
        }

        ctx.Db.Player.Id.Update(caller with { RoomId = room.Value.Id });
        ctx.Db.RoomMember.Insert(new RoomMember
        {
            MemberId = 0,
            RoomId = room.Value.Id,
            PlayerId = caller.Id,
            Slot = slot,
            CharacterId = 0,
            Ready = false,
            LastInputAtMs = 0,
            DisconnectAtMs = 0,
        });
    }

    [SpacetimeDB.Reducer]
    public static void LeaveRoom(ReducerContext ctx)
    {
        var caller = RequirePlayer(ctx);
        if (caller.RoomId == 0)
        {
            return;
        }

        var roomId = caller.RoomId;
        var room = ctx.Db.Room.Id.Find(roomId);
        RemoveMember(ctx, roomId, caller);

        if (room is not null && room.Value.HostIdentity.Equals(ctx.Sender))
        {
            var remaining = ctx.Db.RoomMember.RoomId.Filter(roomId).ToList();
            if (remaining.Count == 0)
            {
                MatchSim.ClearMatchRows(ctx, roomId);
                ctx.Db.Room.Id.Delete(roomId);
                return;
            }

            var nextHostMember = remaining.OrderBy(m => m.Slot).First();
            var nextHost = ctx.Db.Player.Id.Find(nextHostMember.PlayerId);
            if (nextHost is not null)
            {
                ctx.Db.Room.Id.Update(room.Value with { HostIdentity = nextHost.Value.Identity });
            }
        }
    }

    [SpacetimeDB.Reducer]
    public static void GoToCharSelect(ReducerContext ctx)
    {
        var caller = RequirePlayer(ctx);
        var room = ctx.Db.Room.Id.Find(caller.RoomId);
        if (room is null || !room.Value.HostIdentity.Equals(ctx.Sender))
        {
            throw new Exception("Only host can start character select");
        }
        if (room.Value.State != RoomState.Lobby && room.Value.State != RoomState.Results)
        {
            throw new Exception("Invalid room state");
        }

        foreach (var member in ctx.Db.RoomMember.RoomId.Filter(room.Value.Id))
        {
            ctx.Db.RoomMember.MemberId.Update(member with { Ready = false });
        }

        ctx.Db.Room.Id.Update(room.Value with { State = RoomState.CharSelect, WinnerPlayerId = 0 });
    }

    [SpacetimeDB.Reducer]
    public static void SelectCharacter(ReducerContext ctx, byte characterId)
    {
        if (characterId >= CharacterData.All.Length)
        {
            throw new Exception("Invalid character");
        }

        var caller = RequirePlayer(ctx);
        var room = ctx.Db.Room.Id.Find(caller.RoomId);
        if (room is null || room.Value.State != RoomState.CharSelect)
        {
            throw new Exception("Not in character select");
        }

        foreach (var member in ctx.Db.RoomMember.RoomId.Filter(room.Value.Id))
        {
            if (member.PlayerId != caller.Id)
            {
                continue;
            }

            var taken = ctx.Db.RoomMember.RoomId.Filter(room.Value.Id)
                .Any(m => m.PlayerId != caller.Id && m.CharacterId == characterId);
            if (taken)
            {
                throw new Exception("Character already taken");
            }

            ctx.Db.RoomMember.MemberId.Update(member with
            {
                CharacterId = characterId,
                Ready = false,
            });
        }
    }

    [SpacetimeDB.Reducer]
    public static void SelectStage(ReducerContext ctx, byte stageId)
    {
        var caller = RequirePlayer(ctx);
        var room = ctx.Db.Room.Id.Find(caller.RoomId);
        if (room is null || !room.Value.HostIdentity.Equals(ctx.Sender))
        {
            throw new Exception("Only host can select stage");
        }
        if (stageId >= StageData.All.Length)
        {
            throw new Exception("Invalid stage");
        }

        ctx.Db.Room.Id.Update(room.Value with { StageId = stageId });
    }

    [SpacetimeDB.Reducer]
    public static void SetReady(ReducerContext ctx, bool ready)
    {
        var caller = RequirePlayer(ctx);
        var room = ctx.Db.Room.Id.Find(caller.RoomId);
        if (room is null || room.Value.State != RoomState.CharSelect)
        {
            throw new Exception("Not in character select");
        }

        foreach (var member in ctx.Db.RoomMember.RoomId.Filter(room.Value.Id))
        {
            if (member.PlayerId == caller.Id)
            {
                ctx.Db.RoomMember.MemberId.Update(member with { Ready = ready });
            }
        }
    }

    [SpacetimeDB.Reducer]
    public static void StartMatch(ReducerContext ctx)
    {
        var caller = RequirePlayer(ctx);
        var room = ctx.Db.Room.Id.Find(caller.RoomId);
        if (room is null || !room.Value.HostIdentity.Equals(ctx.Sender))
        {
            throw new Exception("Only host can start match");
        }
        if (room.Value.State != RoomState.CharSelect && room.Value.State != RoomState.Lobby)
        {
            throw new Exception("Invalid room state for start");
        }

        var members = ctx.Db.RoomMember.RoomId.Filter(room.Value.Id).OrderBy(m => m.Slot).ToList();
        if (members.Count < 1)
        {
            throw new Exception("Need at least one player");
        }

        foreach (var member in members)
        {
            if (!member.Ready && room.Value.State == RoomState.CharSelect)
            {
                throw new Exception("All players must be ready");
            }
        }

        MatchSim.ClearMatchRows(ctx, room.Value.Id);
        var stage = StageData.Get(room.Value.StageId);

        ctx.Db.MatchState.Insert(new MatchState
        {
            RoomId = room.Value.Id,
            SimFrame = 0,
            TimerMs = GameConstants.MatchDurationMs,
            Phase = 0,
        });

        foreach (var member in members)
        {
            var spawn = stage.Spawns[Math.Min(member.Slot, (byte)(stage.Spawns.Length - 1))];
            ctx.Db.FighterState.Insert(new FighterState
            {
                FighterId = 0,
                RoomId = room.Value.Id,
                PlayerId = member.PlayerId,
                CharacterId = member.CharacterId,
                PosX = spawn.X,
                PosY = spawn.Y,
                VelX = 0,
                VelY = 0,
                Damage = 0,
                Stocks = GameConstants.DefaultStocks,
                AnimState = FighterAnimState.Idle,
                AttackPhase = AttackPhase.None,
                AttackFrame = 0,
                MoveId = 0,
                HitstunFrames = 0,
                RespawnFrames = 0,
                FacingLeft = member.Slot % 2 == 1,
                Grounded = true,
                Invulnerable = false,
                Shielding = false,
            });
        }

        ctx.Db.Room.Id.Update(room.Value with
        {
            State = RoomState.Live,
            WinnerPlayerId = 0,
            MatchTimerMs = GameConstants.MatchDurationMs,
        });

        MatchSim.ScheduleTick(ctx, room.Value.Id);
    }

    [SpacetimeDB.Reducer]
    public static void SubmitInput(ReducerContext ctx, uint frame, uint inputMask)
    {
        var caller = RequirePlayer(ctx);
        var room = ctx.Db.Room.Id.Find(caller.RoomId);
        if (room is null || room.Value.State != RoomState.Live)
        {
            return;
        }

        foreach (var member in ctx.Db.RoomMember.RoomId.Filter(room.Value.Id))
        {
            if (member.PlayerId != caller.Id)
            {
                continue;
            }

            ctx.Db.RoomMember.MemberId.Update(member with { LastInputAtMs = NowMs(ctx) });
        }

        foreach (var existing in ctx.Db.InputBuffer.RoomId.Filter(room.Value.Id).ToList())
        {
            if (existing.PlayerId == caller.Id && existing.Frame == frame)
            {
                ctx.Db.InputBuffer.InputId.Delete(existing.InputId);
            }
        }

        ctx.Db.InputBuffer.Insert(new InputBuffer
        {
            InputId = 0,
            RoomId = room.Value.Id,
            PlayerId = caller.Id,
            Frame = frame,
            InputMask = inputMask,
        });

        if (frame % 120 == 0)
        {
            foreach (var old in ctx.Db.InputBuffer.RoomId.Filter(room.Value.Id)
                         .Where(i => i.Frame + 300 < frame)
                         .ToList())
            {
                ctx.Db.InputBuffer.InputId.Delete(old.InputId);
            }
        }
    }

    [SpacetimeDB.Reducer]
    public static void SimTick(ReducerContext ctx, MatchTick tick)
    {
        if (ctx.Sender != ctx.DatabaseIdentity)
        {
            throw new Exception("sim_tick may only run via scheduler");
        }

        MatchSim.RunSimTick(ctx, tick.RoomId);

        var room = ctx.Db.Room.Id.Find(tick.RoomId);
        if (room is not null && room.Value.State == RoomState.Live)
        {
            MatchSim.ScheduleTick(ctx, tick.RoomId);
        }
    }

    [SpacetimeDB.Reducer]
    public static void EndMatch(ReducerContext ctx)
    {
        var caller = RequirePlayer(ctx);
        var room = ctx.Db.Room.Id.Find(caller.RoomId);
        if (room is null || !room.Value.HostIdentity.Equals(ctx.Sender))
        {
            throw new Exception("Only host can force end");
        }

        EndMatchInternal(ctx, room.Value.Id, 0);
    }

    internal static void EndMatchInternal(ReducerContext ctx, uint roomId, uint winnerPlayerId)
    {
        var room = ctx.Db.Room.Id.Find(roomId);
        if (room is null || room.Value.State != RoomState.Live)
        {
            return;
        }

        foreach (var tick in ctx.Db.MatchTick.RoomId.Filter(roomId).ToList())
        {
            ctx.Db.MatchTick.ScheduledId.Delete(tick.ScheduledId);
        }

        ctx.Db.Room.Id.Update(room.Value with
        {
            State = RoomState.Results,
            WinnerPlayerId = winnerPlayerId,
        });

        ctx.Db.MatchEvent.Insert(new MatchEvent
        {
            EventId = 0,
            RoomId = roomId,
            SimFrame = ctx.Db.MatchState.RoomId.Find(roomId)?.SimFrame ?? 0,
            Kind = MatchEventKind.MatchEnd,
            PlayerId = winnerPlayerId,
            TargetId = 0,
            Value = 0,
            Message = winnerPlayerId == 0 ? "Match ended" : $"Player {winnerPlayerId} wins",
        });
    }

    [SpacetimeDB.Reducer]
    public static void Rematch(ReducerContext ctx)
    {
        var caller = RequirePlayer(ctx);
        var room = ctx.Db.Room.Id.Find(caller.RoomId);
        if (room is null || !room.Value.HostIdentity.Equals(ctx.Sender))
        {
            throw new Exception("Only host can rematch");
        }
        if (room.Value.State != RoomState.Results)
        {
            throw new Exception("Can only rematch from results");
        }

        MatchSim.ClearMatchRows(ctx, room.Value.Id);
        foreach (var member in ctx.Db.RoomMember.RoomId.Filter(room.Value.Id))
        {
            ctx.Db.RoomMember.MemberId.Update(member with { Ready = false });
        }

        ctx.Db.Room.Id.Update(room.Value with
        {
            State = RoomState.CharSelect,
            WinnerPlayerId = 0,
        });
    }

    [SpacetimeDB.Reducer]
    public static void SendChat(ReducerContext ctx, string text)
    {
        var caller = RequirePlayer(ctx);
        if (caller.RoomId == 0)
        {
            throw new Exception("Not in a room");
        }

        var room = ctx.Db.Room.Id.Find(caller.RoomId);
        if (room is null)
        {
            throw new Exception("Room not found");
        }

        if (room.Value.State == RoomState.Live)
        {
            throw new Exception("Chat disabled during live match");
        }

        var message = text.Trim();
        if (message.Length == 0)
        {
            return;
        }
        if (message.Length > GameConstants.MaxChatLength)
        {
            message = message[..GameConstants.MaxChatLength];
        }

        var nowMs = NowMs(ctx);
        foreach (var prior in ctx.Db.ChatMessage.RoomId.Filter(room.Value.Id))
        {
            if (prior.PlayerId == caller.Id && nowMs - prior.SentAtMs < GameConstants.ChatCooldownMs)
            {
                throw new Exception("Chat cooldown active");
            }
        }

        ctx.Db.ChatMessage.Insert(new ChatMessage
        {
            MessageId = 0,
            RoomId = room.Value.Id,
            PlayerId = caller.Id,
            Text = message,
            SentAtMs = nowMs,
        });
    }

    private static void RemoveMember(ReducerContext ctx, uint roomId, Player player)
    {
        ctx.Db.Player.Id.Update(player with { RoomId = 0 });
        foreach (var member in ctx.Db.RoomMember.RoomId.Filter(roomId).ToList())
        {
            if (member.PlayerId == player.Id)
            {
                ctx.Db.RoomMember.MemberId.Delete(member.MemberId);
            }
        }
    }
}
