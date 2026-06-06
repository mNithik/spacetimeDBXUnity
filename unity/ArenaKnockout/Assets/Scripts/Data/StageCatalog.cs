using System;
using System.Linq;

namespace ArenaKnockout.Data;

[Serializable]
public class StagePlatformJson
{
    public float x;
    public float y;
    public float w;
    public float h;
}

[Serializable]
public class StageBlastJson
{
    public float left;
    public float right;
    public float bottom;
    public float top;
}

[Serializable]
public class StageSpawnJson
{
    public float x;
    public float y;
}

[Serializable]
public class StageVisualLayerJson
{
    public float x;
    public float y;
    public float w;
    public float h;
    public float z;
}

[Serializable]
public class StageDefinitionJson
{
    public string id;
    public string name;
    public StagePlatformJson[] platforms;
    public StageBlastJson blast;
    public StageSpawnJson[] spawns;
    public StageVisualLayerJson[] visual_layers;
}

public static class StageCatalog
{
    private static readonly StageDefinitionJson[] BuiltInStages =
    {
        new()
        {
            id = "flat_battlefield",
            name = "Flat Battlefield",
            platforms = new[] { new StagePlatformJson { x = -8, y = -1, w = 16, h = 1 } },
            blast = new StageBlastJson { left = -14, right = 14, bottom = -8, top = 12 },
            spawns = new[]
            {
                new StageSpawnJson { x = -5, y = 0 },
                new StageSpawnJson { x = -1.5f, y = 0 },
                new StageSpawnJson { x = 1.5f, y = 0 },
                new StageSpawnJson { x = 5, y = 0 },
            },
            visual_layers = new[] { new StageVisualLayerJson { x = -10, y = -3, w = 20, h = 0.3f, z = -1 } },
        },
        new()
        {
            id = "sky_platforms",
            name = "Sky Platforms",
            platforms = new[]
            {
                new StagePlatformJson { x = -9, y = -1, w = 18, h = 1 },
                new StagePlatformJson { x = -6, y = 2.5f, w = 5, h = 0.6f },
                new StagePlatformJson { x = 1, y = 2.5f, w = 5, h = 0.6f },
                new StagePlatformJson { x = -2.5f, y = 5.5f, w = 5, h = 0.6f },
            },
            blast = new StageBlastJson { left = -16, right = 16, bottom = -10, top = 14 },
            spawns = new[]
            {
                new StageSpawnJson { x = -6, y = 0 },
                new StageSpawnJson { x = -2, y = 0 },
                new StageSpawnJson { x = 2, y = 0 },
                new StageSpawnJson { x = 6, y = 0 },
            },
            visual_layers = new[]
            {
                new StageVisualLayerJson { x = -12, y = -4, w = 24, h = 0.2f, z = -2 },
                new StageVisualLayerJson { x = -8, y = 8, w = 16, h = 0.15f, z = -1 },
            },
        },
        new()
        {
            id = "drift_arena",
            name = "Drift Arena",
            platforms = new[]
            {
                new StagePlatformJson { x = -7, y = -1, w = 14, h = 1 },
                new StagePlatformJson { x = -1.5f, y = 3, w = 3, h = 0.6f },
            },
            blast = new StageBlastJson { left = -15, right = 15, bottom = -9, top = 13 },
            spawns = new[]
            {
                new StageSpawnJson { x = -4, y = 0 },
                new StageSpawnJson { x = -1, y = 0 },
                new StageSpawnJson { x = 1, y = 0 },
                new StageSpawnJson { x = 4, y = 0 },
            },
            visual_layers = new[] { new StageVisualLayerJson { x = -9, y = -3, w = 18, h = 0.25f, z = -1 } },
        },
    };

    private static StageDefinitionJson[] _stages;

    public static void LoadFromResources()
    {
        if (_stages != null)
        {
            return;
        }

        _stages = BuiltInStages;
    }

    public static StageDefinitionJson Get(byte stageId)
    {
        LoadFromResources();
        if (stageId >= _stages.Length)
        {
            return _stages[0];
        }
        return _stages[stageId];
    }

    public static string[] Names
    {
        get
        {
            LoadFromResources();
            return _stages.Select(s => s.name).ToArray();
        }
    }
}
