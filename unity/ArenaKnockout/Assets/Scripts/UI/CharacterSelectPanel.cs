using ArenaKnockout.Data;
using ArenaKnockout.Networking;
using TMPro;
using UnityEngine;

namespace ArenaKnockout.UI;

public sealed class CharacterSelectPanel : MonoBehaviour
{
    [SerializeField] private SpacetimeGameManager network;
    [SerializeField] private TMP_Text infoText;
    [SerializeField] private TMP_Dropdown stageDropdown;

    private byte _selectedCharacter;

    private void Awake() => network ??= SpacetimeGameManager.Instance;

    private void OnEnable()
    {
        if (network != null)
        {
            network.OnRoomUiUpdated += Refresh;
        }

        if (stageDropdown != null)
        {
            stageDropdown.ClearOptions();
            StageCatalog.LoadFromResources();
            stageDropdown.AddOptions(new System.Collections.Generic.List<string>(StageCatalog.Names));
            stageDropdown.onValueChanged.AddListener(OnStageChanged);
        }
    }

    private void OnDisable()
    {
        if (network != null)
        {
            network.OnRoomUiUpdated -= Refresh;
        }
    }

    public void SelectCharacter(int id)
    {
        _selectedCharacter = (byte)Mathf.Clamp(id, 0, ClientConstants.CharacterNames.Length - 1);
        network.SelectCharacter(_selectedCharacter);
        if (infoText != null)
        {
            infoText.text = $"Selected: {ClientConstants.CharacterNames[_selectedCharacter]}";
        }
    }

    public void ToggleReady(bool ready) => network.SetReady(ready);

    public void MarkReady() => ToggleReady(true);

    public void StartMatch() => network.StartMatch();

    private void OnStageChanged(int index)
    {
        if (network == null)
        {
            return;
        }
        network.SelectStage((byte)Mathf.Clamp(index, 0, ClientConstants.StageNames.Length - 1));
    }

    private void Refresh(RoomUiState ui)
    {
        if (infoText == null)
        {
            return;
        }

        var local = System.Array.Find(ui.Members, m => m.PlayerId == ui.LocalPlayerId);
        infoText.text =
            $"Room {ui.Code}\nHost actions: {(ui.IsHost ? "yes" : "no")}\nYour pick: {ClientConstants.CharacterNames[Mathf.Clamp(local.CharacterId, 0, 3)]}";
    }
}
