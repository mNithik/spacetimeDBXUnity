using ArenaKnockout.Data;
using UnityEngine;

namespace ArenaKnockout.Gameplay;

public sealed class StageView : MonoBehaviour
{
    [SerializeField] private Transform platformRoot;
    [SerializeField] private Transform backdropRoot;
    [SerializeField] private Material platformMaterial;
    [SerializeField] private Material backdropMaterial;

    private byte _builtStageId = 255;

    public void BuildStage(byte stageId)
    {
        if (_builtStageId == stageId)
        {
            return;
        }

        _builtStageId = stageId;
        ClearChildren(platformRoot);
        ClearChildren(backdropRoot);

        var stage = StageCatalog.Get(stageId);
        if (stage.platforms != null)
        {
            foreach (var platform in stage.platforms)
            {
                SpawnBox(platformRoot, platform.x, platform.y, platform.w, platform.h, 0f, platformMaterial, 1.5f);
            }
        }

        if (stage.visual_layers != null)
        {
            foreach (var layer in stage.visual_layers)
            {
                SpawnBox(backdropRoot, layer.x, layer.y, layer.w, layer.h, layer.z, backdropMaterial, 0.4f);
            }
        }
    }

    private static void SpawnBox(Transform parent, float x, float y, float w, float h, float z, Material mat, float depth)
    {
        var root = parent != null ? parent : null;
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.transform.SetParent(root, false);
        cube.transform.position = new Vector3(x + w * 0.5f, y + h * 0.5f, z);
        cube.transform.localScale = new Vector3(w, h, depth);
        if (mat != null)
        {
            cube.GetComponent<Renderer>().material = mat;
        }
    }

    private static void ClearChildren(Transform root)
    {
        if (root == null)
        {
            return;
        }

        for (var i = root.childCount - 1; i >= 0; i--)
        {
            Destroy(root.GetChild(i).gameObject);
        }
    }
}
