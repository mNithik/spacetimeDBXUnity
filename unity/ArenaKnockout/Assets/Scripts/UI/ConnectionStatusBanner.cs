using ArenaKnockout.Networking;
using TMPro;
using UnityEngine;

namespace ArenaKnockout.UI;

public sealed class ConnectionStatusBanner : MonoBehaviour
{
    [SerializeField] private SpacetimeGameManager network;
    [SerializeField] private GameObject bannerRoot;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text errorText;

    private void Awake() => network ??= SpacetimeGameManager.Instance;

    private void OnEnable()
    {
        if (network == null)
        {
            return;
        }

        network.OnConnectionStateChanged += HandleConnectionState;
        network.OnConnectionError += HandleError;
        network.OnReducerError += HandleError;

        if (network.IsConnected)
        {
            SetBanner(false, string.Empty);
        }
        else
        {
            SetBanner(true, network.IsReconnecting ? "Reconnecting..." : "Connecting...");
        }
    }

    private void OnDisable()
    {
        if (network == null)
        {
            return;
        }

        network.OnConnectionStateChanged -= HandleConnectionState;
        network.OnConnectionError -= HandleError;
        network.OnReducerError -= HandleError;
    }

    private void HandleConnectionState(bool connected)
    {
        if (connected)
        {
            SetBanner(false, string.Empty);
            return;
        }

        SetBanner(true, network.IsReconnecting ? "Reconnecting..." : "Disconnected");
    }

    private void HandleError(string message)
    {
        SetBanner(true, message);
    }

    private void SetBanner(bool visible, string message)
    {
        if (bannerRoot != null)
        {
            bannerRoot.SetActive(visible);
        }
        if (statusText != null)
        {
            statusText.text = message;
        }
        if (errorText != null && !string.IsNullOrEmpty(message))
        {
            errorText.text = message;
        }
    }
}
