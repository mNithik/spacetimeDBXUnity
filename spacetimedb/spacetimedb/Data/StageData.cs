namespace ArenaKnockout;

public readonly struct PlatformRect
{
    public readonly float X;
    public readonly float Y;
    public readonly float Width;
    public readonly float Height;

    public PlatformRect(float x, float y, float width, float height)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    public bool ContainsPoint(float px, float py) =>
        px >= X && px <= X + Width && py >= Y && py <= Y + Height;

    public float Top => Y + Height;
}

public readonly struct StageDef
{
    public readonly byte Id;
    public readonly string Slug;
    public readonly string Name;
    public readonly float BlastLeft;
    public readonly float BlastRight;
    public readonly float BlastBottom;
    public readonly float BlastTop;
    public readonly PlatformRect[] Platforms;
    public readonly Vec2[] Spawns;
    public readonly VisualLayerRect[] VisualLayers;

    public StageDef(
        byte id,
        string slug,
        string name,
        float blastLeft,
        float blastRight,
        float blastBottom,
        float blastTop,
        PlatformRect[] platforms,
        Vec2[] spawns,
        VisualLayerRect[] visualLayers)
    {
        Id = id;
        Slug = slug;
        Name = name;
        BlastLeft = blastLeft;
        BlastRight = blastRight;
        BlastBottom = blastBottom;
        BlastTop = blastTop;
        Platforms = platforms;
        Spawns = spawns;
        VisualLayers = visualLayers;
    }
}

public static class StageData
{
    public static StageDef Get(byte stageId) => StageJsonLoader.Get(stageId);

    public static StageDef[] All => StageJsonLoader.All;
}
