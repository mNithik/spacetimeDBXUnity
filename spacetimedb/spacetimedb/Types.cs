using SpacetimeDB;

[SpacetimeDB.Type]
public enum RoomState
{
    Lobby,
    CharSelect,
    Live,
    Results,
}

[SpacetimeDB.Type]
public enum FighterAnimState
{
    Idle,
    Run,
    Jump,
    Fall,
    AttackNeutral,
    AttackSide,
    AttackUp,
    AttackDown,
    Special,
    Hitstun,
    Shield,
    Dead,
    Respawn,
}

[SpacetimeDB.Type]
public enum MatchEventKind
{
    Hit,
    Ko,
    MatchEnd,
    Respawn,
    Disconnect,
}

[SpacetimeDB.Type]
public enum AttackPhase
{
    None,
    Startup,
    Active,
    Recovery,
}

[SpacetimeDB.Type]
public partial struct Vec2
{
    public float X;
    public float Y;
}
