using ArenaKnockout.Data;
using ArenaKnockout.Networking;
using SpacetimeDB.Types;
using TMPro;
using UnityEngine;

namespace ArenaKnockout.UI;

public sealed class ResultsPanel : MonoBehaviour
{
    [SerializeField] private SpacetimeGameManager network;
    [SerializeField] private TMP_Text winnerText;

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

    public void Rematch() => network.Rematch();
    public void Leave() => network.LeaveRoom();

    private void Refresh(MatchRenderSnapshot snapshot)
    {
        if (winnerText == null || (RoomState)snapshot.RoomState != RoomState.Results)
        {
            return;
        }

        winnerText.text = snapshot.WinnerPlayerId == 0
            ? "Match ended"
            : $"Player {snapshot.WinnerPlayerId} wins!";
    }
}
