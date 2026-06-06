using ArenaKnockout.Data;
using ArenaKnockout.Gameplay;
using ArenaKnockout.Networking;
using SpacetimeDB.Types;
using UnityEngine;
using UnityEngine.UI;

namespace ArenaKnockout.UI;

public sealed class GameFlowController : MonoBehaviour
{
    [SerializeField] private SpacetimeGameManager network;
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject lobbyPanel;
    [SerializeField] private GameObject charSelectPanel;
    [SerializeField] private GameObject matchPanel;
    [SerializeField] private GameObject resultsPanel;
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private InputCapture inputCapture;

    private GameScreen _screen = GameScreen.Boot;

    private void Awake()
    {
        network ??= SpacetimeGameManager.Instance;
        ResolvePanelRefs();
    }

    private void Start()
    {
        ResolvePanelRefs();
        WireMainMenuButtons();
        if (_screen == GameScreen.Boot)
        {
            ShowScreen(GameScreen.MainMenu);
        }
    }

    private void WireMainMenuButtons()
    {
        if (mainMenuPanel == null)
        {
            return;
        }

        var lobby = mainMenuPanel.transform.Find("LobbyButton")?.GetComponent<Button>();
        var options = mainMenuPanel.transform.Find("OptionsButton")?.GetComponent<Button>();
        if (lobby != null)
        {
            lobby.onClick.RemoveAllListeners();
            lobby.onClick.AddListener(OnLobbyClicked);
        }

        if (options != null)
        {
            options.onClick.RemoveAllListeners();
            options.onClick.AddListener(OnOptionsClicked);
        }

        var back = optionsPanel != null
            ? optionsPanel.transform.Find("BackButton")?.GetComponent<Button>()
            : null;
        if (back != null)
        {
            back.onClick.RemoveAllListeners();
            back.onClick.AddListener(OnOptionsBackClicked);
        }
    }

    private void ResolvePanelRefs()
    {
        mainMenuPanel ??= GameObject.Find("MainMenuPanel");
        lobbyPanel ??= GameObject.Find("LobbyPanel");
        charSelectPanel ??= GameObject.Find("CharSelectPanel");
        matchPanel ??= GameObject.Find("MatchPanel");
        resultsPanel ??= GameObject.Find("ResultsPanel");
        optionsPanel ??= GameObject.Find("OptionsPanel");
        inputCapture ??= FindFirstObjectByType<InputCapture>();

        DisablePanelRaycast(mainMenuPanel);
        DisablePanelRaycast(lobbyPanel);
        DisablePanelRaycast(charSelectPanel);
        DisablePanelRaycast(matchPanel);
        DisablePanelRaycast(resultsPanel);
        DisablePanelRaycast(optionsPanel);
    }

    private static void DisablePanelRaycast(GameObject panel)
    {
        if (panel == null)
        {
            return;
        }

        var image = panel.GetComponent<Image>();
        if (image != null)
        {
            image.raycastTarget = false;
        }
    }

    private void OnEnable()
    {
        if (network != null)
        {
            network.OnDatabaseReady += HandleDatabaseReady;
            network.OnRoomUiUpdated += HandleRoomUi;
            network.OnMatchRenderUpdated += HandleMatchRender;
            network.OnLeftRoom += HandleLeftRoom;
        }
    }

    private void OnDisable()
    {
        if (network != null)
        {
            network.OnDatabaseReady -= HandleDatabaseReady;
            network.OnRoomUiUpdated -= HandleRoomUi;
            network.OnMatchRenderUpdated -= HandleMatchRender;
            network.OnLeftRoom -= HandleLeftRoom;
        }
    }

    private void HandleDatabaseReady()
    {
        // Don't yank the player back to main menu if they already navigated (e.g. clicked Multiplayer).
        if (_screen == GameScreen.Boot)
        {
            ShowScreen(GameScreen.MainMenu);
        }
    }

    private void HandleRoomUi(RoomUiState ui)
    {
        switch ((RoomState)ui.State)
        {
            case RoomState.Lobby:
                ShowScreen(GameScreen.Lobby);
                break;
            case RoomState.CharSelect:
                ShowScreen(GameScreen.CharacterSelect);
                break;
            case RoomState.Live:
                ShowScreen(GameScreen.Match);
                if (inputCapture != null)
                {
                    inputCapture.enabled = true;
                }
                if (network != null && network.LocalPlayerId != 0)
                {
                    FindFirstObjectByType<FighterInterpolator>()?.SetLocalPlayer(network.LocalPlayerId);
                }
                break;
            case RoomState.Results:
                ShowScreen(GameScreen.Results);
                if (inputCapture != null)
                {
                    inputCapture.enabled = false;
                }
                break;
        }
    }

    private void HandleMatchRender(MatchRenderSnapshot snapshot)
    {
        if ((RoomState)snapshot.RoomState == RoomState.Results)
        {
            ShowScreen(GameScreen.Results);
        }
    }

    public void ShowScreen(GameScreen screen)
    {
        _screen = screen;
        SetActive(mainMenuPanel, screen == GameScreen.MainMenu);
        SetActive(lobbyPanel, screen == GameScreen.Lobby);
        SetActive(charSelectPanel, screen == GameScreen.CharacterSelect);
        SetActive(matchPanel, screen == GameScreen.Match);
        SetActive(resultsPanel, screen == GameScreen.Results);
        SetActive(optionsPanel, screen == GameScreen.Options);
    }

    public void OnLobbyClicked()
    {
        Debug.Log("Opening lobby screen.");
        ShowScreen(GameScreen.Lobby);
    }
    public void OnOptionsClicked() => ShowScreen(GameScreen.Options);
    public void OnOptionsBackClicked() => ShowScreen(GameScreen.MainMenu);

    private void HandleLeftRoom()
    {
        if (inputCapture != null)
        {
            inputCapture.enabled = false;
        }

        Gameplay.MatchArenaController.Instance?.ClearFighters();
        ShowScreen(GameScreen.MainMenu);
    }

    private static void SetActive(GameObject go, bool active)
    {
        if (go != null)
        {
            go.SetActive(active);
        }
    }
}
