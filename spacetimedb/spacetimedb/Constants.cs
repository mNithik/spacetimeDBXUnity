namespace ArenaKnockout;

public static class GameConstants
{
    public const int MaxPlayers = 4;
    public const int DefaultStocks = 3;
    public const int InputDelayFrames = 3;
    public const long TickIntervalMicros = 16_666;
    public const long MatchDurationMs = 480_000;
    public const int RespawnInvulnFrames = 120;
    public const int RespawnDelayFrames = 90;
    public const int DisconnectForfeitMs = 30_000;

    public const uint InputLeft = 1 << 0;
    public const uint InputRight = 1 << 1;
    public const uint InputUp = 1 << 2;
    public const uint InputDown = 1 << 3;
    public const uint InputJump = 1 << 4;
    public const uint InputAttack = 1 << 5;
    public const uint InputSpecial = 1 << 6;
    public const uint InputShield = 1 << 7;

    public const float Gravity = -0.045f;
    public const float MaxFallSpeed = -1.2f;
    public const float FastFallMultiplier = 2.5f;
    public const float GroundFriction = 0.82f;
    public const float AirFriction = 0.98f;
    public const float JumpVelocity = 0.62f;
    public const float DoubleJumpVelocity = 0.52f;
    public const float ShieldDecayPerFrame = 0.002f;

    public const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    public const int CodeLength = 6;

    public const int MaxChatLength = 200;
    public const long ChatCooldownMs = 1_000;
}
