using System.Collections.Generic;
using System.Linq;
using SpacetimeDB.Types;

namespace ArenaKnockout.Data;

public static class MatchRenderStateAdapter
{
    public static MatchRenderSnapshot Project(
        uint roomId,
        IEnumerable<Room> rooms,
        IEnumerable<MatchState> matchStates,
        IEnumerable<FighterState> fighters,
        IEnumerable<MatchEvent> events,
        uint localPlayerId)
    {
        var room = rooms.FirstOrDefault(r => r.Id == roomId);
        var match = matchStates.FirstOrDefault(m => m.RoomId == roomId);
        var roomFighters = fighters.Where(f => f.RoomId == roomId).OrderBy(f => f.PlayerId).ToArray();
        var roomEvents = events.Where(e => e.RoomId == roomId).OrderByDescending(e => e.EventId).Take(8).ToArray();

        return new MatchRenderSnapshot
        {
            RoomId = roomId,
            SimFrame = match?.SimFrame ?? 0,
            TimerMs = match?.TimerMs ?? room?.MatchTimerMs ?? 0,
            StageId = room?.StageId ?? 0,
            RoomState = (byte)(room?.State ?? RoomState.Lobby),
            WinnerPlayerId = room?.WinnerPlayerId ?? 0,
            Fighters = roomFighters.Select(ProjectFighter).ToArray(),
            Events = roomEvents.Select(ProjectEvent).ToArray(),
        };
    }

    public static RoomUiState ProjectRoom(
        uint roomId,
        IEnumerable<Room> rooms,
        IEnumerable<Player> players,
        IEnumerable<RoomMember> members,
        uint localPlayerId,
        SpacetimeDB.Identity? localIdentity,
        SpacetimeDB.Identity? hostIdentity)
    {
        var room = rooms.FirstOrDefault(r => r.Id == roomId);
        var roomMembers = members.Where(m => m.RoomId == roomId).OrderBy(m => m.Slot).ToArray();
        var playerById = players.ToDictionary(p => p.Id);

        return new RoomUiState
        {
            RoomId = roomId,
            Code = room?.Code ?? string.Empty,
            State = (byte)(room?.State ?? RoomState.Lobby),
            StageId = room?.StageId ?? 0,
            LocalPlayerId = localPlayerId,
            IsHost = localIdentity.HasValue && hostIdentity.HasValue && localIdentity.Value.Equals(hostIdentity.Value),
            Members = roomMembers.Select(m => new RoomMemberUiState
            {
                PlayerId = m.PlayerId,
                DisplayName = playerById.TryGetValue(m.PlayerId, out var p) ? p.DisplayName : $"P{m.PlayerId}",
                Slot = m.Slot,
                CharacterId = m.CharacterId,
                Ready = m.Ready,
            }).ToArray(),
        };
    }

    private static FighterRenderState ProjectFighter(FighterState f) => new()
    {
        PlayerId = f.PlayerId,
        FighterId = (uint)f.FighterId,
        CharacterId = f.CharacterId,
        X = f.PosX,
        Y = f.PosY,
        Damage = f.Damage,
        Stocks = f.Stocks,
        AnimState = (byte)f.AnimState,
        FacingLeft = f.FacingLeft,
        Invulnerable = f.Invulnerable,
    };

    private static MatchEventRenderState ProjectEvent(MatchEvent e) => new()
    {
        SimFrame = e.SimFrame,
        Kind = (byte)e.Kind,
        PlayerId = e.PlayerId,
        TargetId = e.TargetId,
        Value = e.Value,
        Message = e.Message,
    };
}
