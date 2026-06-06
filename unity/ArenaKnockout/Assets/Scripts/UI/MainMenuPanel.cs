using UnityEngine;
using UnityEngine.UI;

namespace ArenaKnockout.UI;

/// <summary>
/// Handles main-menu button clicks on the panel that owns the buttons.
/// </summary>
public sealed class MainMenuPanel : MonoBehaviour
{
    [SerializeField] private GameFlowController flow;
    [SerializeField] private Button lobbyButton;
    [SerializeField] private Button optionsButton;

    private void Awake()
    {
        flow ??= FindFirstObjectByType<GameFlowController>();
        lobbyButton ??= transform.Find("LobbyButton")?.GetComponent<Button>();
        optionsButton ??= transform.Find("OptionsButton")?.GetComponent<Button>();

        if (lobbyButton != null)
        {
            lobbyButton.onClick.RemoveAllListeners();
            lobbyButton.onClick.AddListener(OnMultiplayerClicked);
        }

        if (optionsButton != null)
        {
            optionsButton.onClick.RemoveAllListeners();
            optionsButton.onClick.AddListener(OnOptionsClicked);
        }
    }

    private void OnMultiplayerClicked()
    {
        if (flow == null)
        {
            Debug.LogError("MainMenuPanel: GameFlowController not found.");
            return;
        }

        flow.OnLobbyClicked();
    }

    private void OnOptionsClicked()
    {
        flow?.OnOptionsClicked();
    }
}
