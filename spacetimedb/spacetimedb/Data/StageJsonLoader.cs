using System.Text.Json;

namespace ArenaKnockout;

public readonly struct VisualLayerRect
{
    public readonly float X;
    public readonly float Y;
    public readonly float Width;
    public readonly float Height;
    public readonly float Z;

    public VisualLayerRect(float x, float y, float w, float h, float z)
    {
        X = x;
        Y = y;
        Width = w;
        Height = h;
        Z = z;
    }
}

public static class StageJsonLoader
{
    private static readonly StageDef[] Stages = LoadAll();
    private static readonly Dictionary<string, byte> IdToIndex = BuildIndex();

    public static StageDef Get(byte stageId)
    {
        if (stageId >= Stages.Length)
        {
            return Stages[0];
        }
        return Stages[stageId];
    }

    public static StageDef GetBySlug(string slug)
    {
        if (IdToIndex.TryGetValue(slug, out var id))
        {
            return Get(id);
        }
        return Stages[0];
    }

    public static byte IndexForSlug(string slug) =>
        IdToIndex.TryGetValue(slug, out var id) ? id : (byte)0;

    public static StageDef[] All => Stages;

    public static string[] OrderedSlugs => new[] { "flat_battlefield", "sky_platforms", "drift_arena" };

    private static Dictionary<string, byte> BuildIndex()
    {
        var map = new Dictionary<string, byte>();
        for (byte i = 0; i < Stages.Length; i++)
        {
            map[Stages[i].Slug] = i;
        }
        return map;
    }

    private static StageDef[] LoadAll()
    {
        var jsonFiles = new[]
        {
            EmbeddedFlat,
            EmbeddedSky,
            EmbeddedDrift,
        };

        var stages = new StageDef[jsonFiles.Length];
        for (byte i = 0; i < jsonFiles.Length; i++)
        {
            stages[i] = ParseStage(jsonFiles[i], i);
        }
        return stages;
    }

    private static StageDef ParseStage(string json, byte id)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var name = root.GetProperty("name").GetString() ?? "Stage";
        var slug = root.GetProperty("id").GetString() ?? $"stage_{id}";

        var blast = root.GetProperty("blast");
        var platforms = ParsePlatforms(root.GetProperty("platforms"));
        var spawns = ParseSpawns(root.GetProperty("spawns"));
        ParseVisualLayers(root, out var visualLayers);

        return new StageDef(
            id,
            slug,
            name,
            blast.GetProperty("left").GetSingle(),
            blast.GetProperty("right").GetSingle(),
            blast.GetProperty("bottom").GetSingle(),
            blast.GetProperty("top").GetSingle(),
            platforms,
            spawns,
            visualLayers);
    }

    private static PlatformRect[] ParsePlatforms(JsonElement arr)
    {
        var list = new List<PlatformRect>();
        foreach (var item in arr.EnumerateArray())
        {
            list.Add(new PlatformRect(
                item.GetProperty("x").GetSingle(),
                item.GetProperty("y").GetSingle(),
                item.GetProperty("w").GetSingle(),
                item.GetProperty("h").GetSingle()));
        }
        return list.ToArray();
    }

    private static Vec2[] ParseSpawns(JsonElement arr)
    {
        var list = new List<Vec2>();
        foreach (var item in arr.EnumerateArray())
        {
            list.Add(new Vec2
            {
                X = item.GetProperty("x").GetSingle(),
                Y = item.GetProperty("y").GetSingle(),
            });
        }
        return list.ToArray();
    }

    private static void ParseVisualLayers(JsonElement root, out VisualLayerRect[] layers)
    {
        if (!root.TryGetProperty("visual_layers", out var arr))
        {
            layers = Array.Empty<VisualLayerRect>();
            return;
        }

        var list = new List<VisualLayerRect>();
        foreach (var item in arr.EnumerateArray())
        {
            list.Add(new VisualLayerRect(
                item.GetProperty("x").GetSingle(),
                item.GetProperty("y").GetSingle(),
                item.GetProperty("w").GetSingle(),
                item.GetProperty("h").GetSingle(),
                item.TryGetProperty("z", out var z) ? z.GetSingle() : 0f));
        }
        layers = list.ToArray();
    }

    private const string EmbeddedFlat = """
        {"id":"flat_battlefield","name":"Flat Battlefield","platforms":[{"x":-8,"y":-1,"w":16,"h":1}],"blast":{"left":-14,"right":14,"bottom":-8,"top":12},"spawns":[{"x":-5,"y":0},{"x":-1.5,"y":0},{"x":1.5,"y":0},{"x":5,"y":0}],"visual_layers":[{"x":-10,"y":-3,"w":20,"h":0.3,"z":-1}]}
        """;

    private const string EmbeddedSky = """
        {"id":"sky_platforms","name":"Sky Platforms","platforms":[{"x":-9,"y":-1,"w":18,"h":1},{"x":-6,"y":2.5,"w":5,"h":0.6},{"x":1,"y":2.5,"w":5,"h":0.6},{"x":-2.5,"y":5.5,"w":5,"h":0.6}],"blast":{"left":-16,"right":16,"bottom":-10,"top":14},"spawns":[{"x":-6,"y":0},{"x":-2,"y":0},{"x":2,"y":0},{"x":6,"y":0}],"visual_layers":[{"x":-12,"y":-4,"w":24,"h":0.2,"z":-2},{"x":-8,"y":8,"w":16,"h":0.15,"z":-1}]}
        """;

    private const string EmbeddedDrift = """
        {"id":"drift_arena","name":"Drift Arena","platforms":[{"x":-7,"y":-1,"w":14,"h":1},{"x":-1.5,"y":3,"w":3,"h":0.6}],"blast":{"left":-15,"right":15,"bottom":-9,"top":13},"spawns":[{"x":-4,"y":0},{"x":-1,"y":0},{"x":1,"y":0},{"x":4,"y":0}],"visual_layers":[{"x":-9,"y":-3,"w":18,"h":0.25,"z":-1}]}
        """;
}
