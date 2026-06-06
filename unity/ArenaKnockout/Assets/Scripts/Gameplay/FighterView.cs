using ArenaKnockout.Data;
using UnityEngine;

namespace ArenaKnockout.Gameplay;

public sealed class FighterView : MonoBehaviour
{
    [SerializeField] private Renderer bodyRenderer;
    [SerializeField] private Transform modelRoot;

    private static readonly Color[] CharacterColors =
    {
        new(0.35f, 0.65f, 1f),
        new(1f, 0.45f, 0.2f),
        new(0.55f, 0.55f, 0.6f),
        new(0.55f, 1f, 0.45f),
    };

    public uint PlayerId { get; private set; }

    public void Bind(FighterRenderState state)
    {
        PlayerId = state.PlayerId;
        var color = CharacterColors[Mathf.Clamp(state.CharacterId, 0, CharacterColors.Length - 1)];
        if (bodyRenderer != null)
        {
            bodyRenderer.material.color = state.Invulnerable
                ? Color.Lerp(color, Color.white, 0.65f)
                : color;
        }

        if (modelRoot != null)
        {
            modelRoot.localScale = new Vector3(state.FacingLeft ? -1f : 1f, 1f, 1f);
            ApplyAnimPose(state.AnimState);
        }
    }

    private void ApplyAnimPose(byte animState)
    {
        var yScale = animState switch
        {
            2 or 3 => 1.15f,
            4 or 5 or 6 or 7 or 8 => 1.05f,
            9 => 0.95f,
            11 => 0.2f,
            _ => 1f,
        };
        modelRoot.localScale = new Vector3(Mathf.Sign(modelRoot.localScale.x) * 1f, yScale, 1f);
    }
}
