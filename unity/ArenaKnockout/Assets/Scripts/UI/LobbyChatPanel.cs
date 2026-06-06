using System.Text;
using ArenaKnockout.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArenaKnockout.UI;

public sealed class LobbyChatPanel : MonoBehaviour
{
    [SerializeField] private SpacetimeGameManager network;
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private TMP_Text logText;
    [SerializeField] private ScrollRect scrollRect;

    private void Awake()
    {
        network ??= SpacetimeGameManager.Instance;
        ResolveRefs();
    }

    private void OnEnable()
    {
        network ??= SpacetimeGameManager.Instance;
        WireSendButton();

        if (network != null)
        {
            network.OnChatUpdated += Refresh;
        }
    }

    private void OnDisable()
    {
        if (network != null)
        {
            network.OnChatUpdated -= Refresh;
        }
    }

    private void ResolveRefs()
    {
        inputField ??= transform.Find("ChatInput")?.GetComponent<TMP_InputField>();
        logText ??= transform.Find("ChatLog")?.GetComponentInChildren<TMP_Text>(true);
        scrollRect ??= transform.Find("ChatLog")?.GetComponent<ScrollRect>();
    }

    private void WireSendButton()
    {
        var button = transform.Find("SendChatButton")?.GetComponent<Button>();
        if (button == null)
        {
            return;
        }

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(OnSendChatClicked);
    }

    /// <summary>Do not name this SendMessage — conflicts with UnityEngine.Object.SendMessage.</summary>
    public void OnSendChatClicked()
    {
        Debug.Log("LobbyChatPanel: Send clicked.");
        network ??= SpacetimeGameManager.Instance;
        if (network == null)
        {
            Debug.LogWarning("LobbyChatPanel: SpacetimeGameManager not found.");
            return;
        }

        if (!network.IsConnected)
        {
            Debug.LogWarning("LobbyChatPanel: cannot send chat — not connected to SpacetimeDB.");
            return;
        }

        if (inputField == null || string.IsNullOrWhiteSpace(inputField.text))
        {
            return;
        }

        network.SendChat(inputField.text);
        inputField.text = string.Empty;
    }

    private void Refresh(System.Collections.Generic.IReadOnlyList<ChatLine> lines)
    {
        if (logText == null)
        {
            return;
        }

        var sb = new StringBuilder();
        foreach (var line in lines)
        {
            sb.AppendLine($"[{line.DisplayName}] {line.Text}");
        }
        logText.text = sb.ToString();
        Canvas.ForceUpdateCanvases();
        if (scrollRect != null)
        {
            scrollRect.verticalNormalizedPosition = 0f;
        }
    }
}
