using SpacetimeDB;

[SpacetimeDB.Table(Accessor = "Player", Public = true)]
public partial struct Player
{
    [PrimaryKey]
    [AutoInc]
    public uint Id;

    [Unique]
    public Identity Identity;

    public string DisplayName;
    public uint RoomId;

    [SpacetimeDB.Index.BTree]
    public bool Connected;

    public long JoinedAtMs;
}

[SpacetimeDB.Table(Accessor = "Room", Public = true)]
public partial struct Room
{
    [PrimaryKey]
    [AutoInc]
    public uint Id;

    [Unique]
    public string Code;

    public RoomState State;
    public Identity HostIdentity;
    public byte StageId;
    public byte MaxPlayers;
    public uint WinnerPlayerId;
    public long MatchTimerMs;
    public long CreatedAtMs;
}

[SpacetimeDB.Table(Accessor = "RoomMember", Public = true)]
public partial struct RoomMember
{
    [PrimaryKey]
    [AutoInc]
    public ulong MemberId;

    [SpacetimeDB.Index.BTree]
    public uint RoomId;

    [SpacetimeDB.Index.BTree]
    public uint PlayerId;

    public byte Slot;
    public byte CharacterId;
    public bool Ready;
    public long LastInputAtMs;
    public long DisconnectAtMs;
}

[SpacetimeDB.Table(Accessor = "MatchState", Public = true)]
public partial struct MatchState
{
    [PrimaryKey]
    public uint RoomId;

    public uint SimFrame;
    public long TimerMs;
    public byte Phase;
}

[SpacetimeDB.Table(Accessor = "FighterState", Public = true)]
public partial struct FighterState
{
    [PrimaryKey]
    [AutoInc]
    public ulong FighterId;

    [SpacetimeDB.Index.BTree]
    public uint RoomId;

    public uint PlayerId;
    public byte CharacterId;
    public float PosX;
    public float PosY;
    public float VelX;
    public float VelY;
    public float Damage;
    public byte Stocks;
    public FighterAnimState AnimState;
    public AttackPhase AttackPhase;
    public byte AttackFrame;
    public byte MoveId;
    public byte HitstunFrames;
    public byte RespawnFrames;
    public bool FacingLeft;
    public bool Grounded;
    public bool Invulnerable;
    public bool Shielding;
}

[SpacetimeDB.Table(Accessor = "InputBuffer", Public = true)]
public partial struct InputBuffer
{
    [PrimaryKey]
    [AutoInc]
    public ulong InputId;

    [SpacetimeDB.Index.BTree]
    public uint RoomId;

    public uint PlayerId;
    public uint Frame;
    public uint InputMask;
}

[SpacetimeDB.Table(
    Accessor = "MatchTick",
    Public = true,
    Scheduled = "SimTick",
    ScheduledAt = nameof(ScheduledAt)
)]
public partial struct MatchTick
{
    [PrimaryKey]
    [AutoInc]
    public ulong ScheduledId;

    public ScheduleAt ScheduledAt;

    [SpacetimeDB.Index.BTree]
    public uint RoomId;
}

[SpacetimeDB.Table(Accessor = "MatchEvent", Public = true)]
public partial struct MatchEvent
{
    [PrimaryKey]
    [AutoInc]
    public ulong EventId;

    [SpacetimeDB.Index.BTree]
    public uint RoomId;

    public uint SimFrame;
    public MatchEventKind Kind;
    public uint PlayerId;
    public uint TargetId;
    public float Value;
    public string Message;
}

[SpacetimeDB.Table(Accessor = "ChatMessage", Public = true)]
public partial struct ChatMessage
{
    [PrimaryKey]
    [AutoInc]
    public ulong MessageId;

    [SpacetimeDB.Index.BTree]
    public uint RoomId;

    public uint PlayerId;
    public string Text;
    public long SentAtMs;
}
