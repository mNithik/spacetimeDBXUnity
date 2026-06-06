namespace ArenaKnockout.Data;

public enum GameScreen
{
    Boot,
    MainMenu,
    Lobby,
    CharacterSelect,
    Match,
    Results,
    Options,
}

public struct FighterRenderState
{
    public uint PlayerId;
    public uint FighterId;
    public byte CharacterId;
    public float X;
    public float Y;
    public float Damage;
    public byte Stocks;
    public byte AnimState;
    public bool FacingLeft;
    public bool Invulnerable;
}

public struct MatchRenderSnapshot
{
    public uint RoomId;
    public uint SimFrame;
    public long TimerMs;
    public byte StageId;
    public byte RoomState;
    public uint WinnerPlayerId;
    public FighterRenderState[] Fighters;
    public MatchEventRenderState[] Events;
}

public struct MatchEventRenderState
{
    public uint SimFrame;
    public byte Kind;
    public uint PlayerId;
    public uint TargetId;
    public float Value;
    public string Message;
}

public struct RoomUiState
{
    public uint RoomId;
    public string Code;
    public byte State;
    public byte StageId;
    public uint LocalPlayerId;
    public bool IsHost;
    public RoomMemberUiState[] Members;
}

public struct RoomMemberUiState
{
    public uint PlayerId;
    public string DisplayName;
    public byte Slot;
    public byte CharacterId;
    public bool Ready;
}

public static class ClientConstants
{
    public const string DefaultHost = "http://127.0.0.1:3000";
    public const string DefaultModule = "arena-knockout";
    public const int InputDelayFrames = 3;
    public const float WorldScale = 1f;
    public const float StageDepthZ = 0f;

    public const uint InputLeft = 1 << 0;
    public const uint InputRight = 1 << 1;
    public const uint InputUp = 1 << 2;
    public const uint InputDown = 1 << 3;
    public const uint InputJump = 1 << 4;
    public const uint InputAttack = 1 << 5;
    public const uint InputSpecial = 1 << 6;
    public const uint InputShield = 1 << 7;

    public static readonly string[] CharacterNames = { "Astra", "Blitz", "Granite", "Echo" };
    public static readonly string[] StageNames = { "Flat Battlefield", "Sky Platforms", "Drift Arena" };
}
