using ArenaKnockout.Data;
using ArenaKnockout.Networking;
using TMPro;
using UnityEngine;

namespace ArenaKnockout.UI;

public sealed class MatchHud : MonoBehaviour
{
    [SerializeField] private SpacetimeGameManager network;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text fighterStatsText;
    [SerializeField] private TMP_Text eventFeedText;

    private void Awake() => network ??= SpacetimeGameManager.Instance;

    private void OnEnable()
    {
        if (network != null)
        {
            network.OnMatchRenderUpdated += Refresh;
        }
    }

    private void OnDisable()
    {
        if (network != null)
        {
            network.OnMatchRenderUpdated -= Refresh;
        }
    }

    private void Refresh(MatchRenderSnapshot snapshot)
    {
        if (timerText != null)
        {
            var seconds = Mathf.Max(0, snapshot.TimerMs / 1000f);
            timerText.text = $"{seconds:0}s";
        }

        if (fighterStatsText != null)
        {
            fighterStatsText.text = string.Join("\n", System.Array.ConvertAll(snapshot.Fighters, f =>
                $"P{f.PlayerId} {ClientConstants.CharacterNames[Mathf.Clamp(f.CharacterId, 0, 3)]} {f.Damage:0}% x{f.Stocks}"));
        }

        if (eventFeedText != null && snapshot.Events.Length > 0)
        {
            eventFeedText.text = snapshot.Events[0].Message;
        }
    }
}
