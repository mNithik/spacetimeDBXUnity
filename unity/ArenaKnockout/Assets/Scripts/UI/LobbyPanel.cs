using ArenaKnockout.Data;
using ArenaKnockout.Networking;
using SpacetimeDB.Types;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArenaKnockout.UI;

public sealed class LobbyPanel : MonoBehaviour
{
    private const string NotConnectedMessage = "Not connected — run spacetime start and publish-local.ps1";

    [SerializeField] private SpacetimeGameManager network;
    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private TMP_InputField joinCodeInput;
    [SerializeField] private TMP_Text roomCodeText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text membersText;

    private void Awake()
    {
        network ??= SpacetimeGameManager.Instance;
        ResolveInputRefs();
    }

    private void OnEnable()
    {
        network ??= SpacetimeGameManager.Instance;
        WireButtons();

        if (network != null)
        {
            network.OnRoomUiUpdated += Refresh;
            network.OnConnectionStateChanged += HandleConnectionState;
        }

        UpdateConnectionStatus();
    }

    private void OnDisable()
    {
        if (network != null)
        {
            network.OnRoomUiUpdated -= Refresh;
            network.OnConnectionStateChanged -= HandleConnectionState;
        }
    }

    private void ResolveInputRefs()
    {
        nameInput ??= transform.Find("NameInput")?.GetComponent<TMP_InputField>();
        joinCodeInput ??= transform.Find("JoinCodeInput")?.GetComponent<TMP_InputField>();
        roomCodeText ??= transform.Find("RoomCodeText")?.GetComponent<TMP_Text>();
        statusText ??= transform.Find("StatusText")?.GetComponent<TMP_Text>();
        membersText ??= transform.Find("MembersText")?.GetComponent<TMP_Text>();
    }

    private void WireButtons()
    {
        WireButton("CreateRoomButton", OnCreateRoom);
        WireButton("JoinRoomButton", OnJoinRoom);
        WireButton("LeaveRoomButton", OnLeaveRoom);
        WireButton("CharSelectButton", OnGoToCharSelect);
    }

    private void WireButton(string buttonName, UnityEngine.Events.UnityAction handler)
    {
        var button = transform.Find(buttonName)?.GetComponent<Button>();
        if (button == null)
        {
            return;
        }

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(handler);
    }

    public void OnCreateRoom()
    {
        Debug.Log("LobbyPanel: Create Room clicked.");
        if (!EnsureConnected())
        {
            return;
        }

        if (nameInput != null && !string.IsNullOrWhiteSpace(nameInput.text))
        {
            network.SetDisplayName(nameInput.text);
        }

        network.CreateRoom();
    }

    public void OnJoinRoom()
    {
        Debug.Log("LobbyPanel: Join Room clicked.");
        if (!EnsureConnected())
        {
            return;
        }

        if (nameInput != null && !string.IsNullOrWhiteSpace(nameInput.text))
        {
            network.SetDisplayName(nameInput.text);
        }

        network.JoinRoom(joinCodeInput != null ? joinCodeInput.text : string.Empty);
    }

    public void OnLeaveRoom()
    {
        Debug.Log("LobbyPanel: Leave clicked.");
        if (!EnsureConnected())
        {
            return;
        }

        network.LeaveRoom();
    }

    public void OnGoToCharSelect()
    {
        Debug.Log("LobbyPanel: Character Select clicked.");
        if (!EnsureConnected())
        {
            return;
        }

        network.GoToCharSelect();
    }

    private bool EnsureConnected()
    {
        network ??= SpacetimeGameManager.Instance;
        if (network == null)
        {
            SetStatus(NotConnectedMessage);
            Debug.LogWarning("LobbyPanel: SpacetimeGameManager not found.");
            return false;
        }

        if (!network.IsConnected)
        {
            SetStatus(NotConnectedMessage);
            Debug.LogWarning("LobbyPanel: SpacetimeDB not connected yet.");
            return false;
        }

        return true;
    }

    private void HandleConnectionState(bool connected)
    {
        if (connected)
        {
            SetStatus("Lobby");
            return;
        }

        UpdateConnectionStatus();
    }

    private void UpdateConnectionStatus()
    {
        if (network == null)
        {
            SetStatus(NotConnectedMessage);
            return;
        }

        if (network.IsConnected)
        {
            SetStatus("Lobby");
            return;
        }

        SetStatus(network.IsReconnecting ? "Reconnecting..." : NotConnectedMessage);
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
    }

    private void Refresh(RoomUiState ui)
    {
        if (roomCodeText != null)
        {
            roomCodeText.text = string.IsNullOrEmpty(ui.Code) ? "—" : ui.Code;
        }

        if (statusText != null)
        {
            statusText.text = ((RoomState)ui.State).ToString();
        }

        if (membersText != null)
        {
            membersText.text = string.Join("\n", System.Array.ConvertAll(ui.Members, m =>
                $"{m.DisplayName} [{ClientConstants.CharacterNames[Mathf.Clamp(m.CharacterId, 0, 3)]}] {(m.Ready ? "READY" : "")}"));
        }
    }
}
