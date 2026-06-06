namespace ArenaKnockout;

public readonly struct MoveDef
{
    public readonly byte Id;
    public readonly string Name;
    public readonly byte StartupFrames;
    public readonly byte ActiveFrames;
    public readonly byte RecoveryFrames;
    public readonly float HitboxOffsetX;
    public readonly float HitboxOffsetY;
    public readonly float HitboxWidth;
    public readonly float HitboxHeight;
    public readonly float Damage;
    public readonly float BaseKnockback;
    public readonly float KnockbackGrowth;
    public readonly float KnockbackAngleDeg;
    public readonly byte HitstunFrames;

    public MoveDef(
        byte id,
        string name,
        byte startup,
        byte active,
        byte recovery,
        float hbX,
        float hbY,
        float hbW,
        float hbH,
        float damage,
        float baseKb,
        float kbGrowth,
        float angleDeg,
        byte hitstun)
    {
        Id = id;
        Name = name;
        StartupFrames = startup;
        ActiveFrames = active;
        RecoveryFrames = recovery;
        HitboxOffsetX = hbX;
        HitboxOffsetY = hbY;
        HitboxWidth = hbW;
        HitboxHeight = hbH;
        Damage = damage;
        BaseKnockback = baseKb;
        KnockbackGrowth = kbGrowth;
        KnockbackAngleDeg = angleDeg;
        HitstunFrames = hitstun;
    }

    public byte TotalFrames => (byte)(StartupFrames + ActiveFrames + RecoveryFrames);
}

public readonly struct CharacterDef
{
    public readonly byte Id;
    public readonly string Name;
    public readonly string Archetype;
    public readonly float RunSpeed;
    public readonly float AirSpeed;
    public readonly float Weight;
    public readonly float HurtboxWidth;
    public readonly float HurtboxHeight;
    public readonly MoveDef NeutralAttack;
    public readonly MoveDef SideAttack;
    public readonly MoveDef UpAttack;
    public readonly MoveDef DownAttack;
    public readonly MoveDef Special;

    public CharacterDef(
        byte id,
        string name,
        string archetype,
        float runSpeed,
        float airSpeed,
        float weight,
        float hurtW,
        float hurtH,
        MoveDef neutral,
        MoveDef side,
        MoveDef up,
        MoveDef down,
        MoveDef special)
    {
        Id = id;
        Name = name;
        Archetype = archetype;
        RunSpeed = runSpeed;
        AirSpeed = airSpeed;
        Weight = weight;
        HurtboxWidth = hurtW;
        HurtboxHeight = hurtH;
        NeutralAttack = neutral;
        SideAttack = side;
        UpAttack = up;
        DownAttack = down;
        Special = special;
    }

    public MoveDef GetMove(byte moveId) => moveId switch
    {
        1 => SideAttack,
        2 => UpAttack,
        3 => DownAttack,
        4 => Special,
        _ => NeutralAttack,
    };
}

public static class CharacterData
{
    private static MoveDef MakeAttack(
        byte id,
        string name,
        float damage,
        float baseKb,
        float kbGrowth,
        float angle,
        byte hitstun,
        float hbX,
        float hbY,
        float hbW,
        float hbH,
        byte startup = 4,
        byte active = 3,
        byte recovery = 12) =>
        new(id, name, startup, active, recovery, hbX, hbY, hbW, hbH, damage, baseKb, kbGrowth, angle, hitstun);

    public static readonly CharacterDef AllRounder = new(
        id: 0,
        name: "Astra",
        archetype: "All-Rounder",
        runSpeed: 0.11f,
        airSpeed: 0.085f,
        weight: 1.0f,
        hurtW: 0.9f,
        hurtH: 1.6f,
        neutral: MakeAttack(0, "Jab", 6f, 0.35f, 0.04f, 45f, 12, 0.8f, 0.6f, 0.9f, 0.8f),
        side: MakeAttack(1, "Side Slash", 11f, 0.55f, 0.06f, 20f, 16, 1.1f, 0.5f, 1.2f, 0.9f),
        up: MakeAttack(2, "Uppercut", 9f, 0.5f, 0.05f, 80f, 14, 0.2f, 1.2f, 0.9f, 1.0f),
        down: MakeAttack(3, "Spike", 8f, 0.45f, 0.05f, -70f, 14, 0.5f, -0.4f, 1.0f, 0.7f),
        special: MakeAttack(4, "Dash Strike", 13f, 0.65f, 0.07f, 10f, 18, 1.4f, 0.4f, 1.0f, 0.8f, 6, 4, 18));

    public static readonly CharacterDef Rusher = new(
        id: 1,
        name: "Blitz",
        archetype: "Rusher",
        runSpeed: 0.145f,
        airSpeed: 0.1f,
        weight: 0.85f,
        hurtW: 0.85f,
        hurtH: 1.5f,
        neutral: MakeAttack(0, "Quick Jab", 4f, 0.28f, 0.03f, 40f, 10, 0.7f, 0.5f, 0.8f, 0.7f, 3, 2, 8),
        side: MakeAttack(1, "Rush Kick", 9f, 0.42f, 0.05f, 15f, 14, 1.0f, 0.4f, 1.0f, 0.8f),
        up: MakeAttack(2, "Flip Kick", 7f, 0.38f, 0.04f, 75f, 12, 0.1f, 1.0f, 0.8f, 0.9f),
        down: MakeAttack(3, "Slide", 6f, 0.35f, 0.04f, -60f, 12, 0.8f, -0.5f, 0.9f, 0.6f),
        special: MakeAttack(4, "Blink Strike", 10f, 0.48f, 0.06f, 5f, 16, 1.2f, 0.3f, 0.9f, 0.7f, 5, 3, 14));

    public static readonly CharacterDef Heavy = new(
        id: 2,
        name: "Granite",
        archetype: "Heavy",
        runSpeed: 0.085f,
        airSpeed: 0.065f,
        weight: 1.35f,
        hurtW: 1.1f,
        hurtH: 1.8f,
        neutral: MakeAttack(0, "Palm", 8f, 0.4f, 0.05f, 50f, 14, 0.9f, 0.5f, 1.0f, 0.9f, 5, 3, 14),
        side: MakeAttack(1, "Hammer Swing", 15f, 0.75f, 0.08f, 25f, 20, 1.3f, 0.4f, 1.4f, 1.1f, 7, 4, 20),
        up: MakeAttack(2, "Shoulder", 12f, 0.65f, 0.07f, 70f, 18, 0.3f, 1.0f, 1.1f, 1.0f, 6, 4, 18),
        down: MakeAttack(3, "Stomp", 10f, 0.55f, 0.06f, -80f, 16, 0.6f, -0.6f, 1.2f, 0.8f),
        special: MakeAttack(4, "Ground Pound", 14f, 0.8f, 0.09f, 55f, 22, 1.0f, 0.2f, 1.6f, 1.2f, 8, 5, 24));

    public static readonly CharacterDef Zoner = new(
        id: 3,
        name: "Echo",
        archetype: "Zoner",
        runSpeed: 0.095f,
        airSpeed: 0.09f,
        weight: 0.92f,
        hurtW: 0.88f,
        hurtH: 1.55f,
        neutral: MakeAttack(0, "Bolt", 5f, 0.3f, 0.035f, 35f, 11, 1.2f, 0.6f, 0.5f, 0.5f, 4, 8, 10),
        side: MakeAttack(1, "Arc", 8f, 0.38f, 0.045f, 10f, 13, 1.4f, 0.5f, 0.7f, 0.7f),
        up: MakeAttack(2, "Lift", 7f, 0.36f, 0.04f, 85f, 12, 0.0f, 1.3f, 0.8f, 0.8f),
        down: MakeAttack(3, "Trap", 6f, 0.32f, 0.04f, -65f, 12, 0.4f, -0.3f, 0.9f, 0.6f),
        special: MakeAttack(4, "Pulse", 11f, 0.52f, 0.055f, 0f, 15, 2.0f, 0.5f, 0.6f, 0.6f, 8, 10, 16));

    public static CharacterDef Get(byte characterId) => characterId switch
    {
        1 => Rusher,
        2 => Heavy,
        3 => Zoner,
        _ => AllRounder,
    };

    public static CharacterDef[] All => new[] { AllRounder, Rusher, Heavy, Zoner };
}
