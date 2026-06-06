using ArenaKnockout.Data;
using ArenaKnockout.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArenaKnockout.UI;

public sealed class OptionsMenu : MonoBehaviour
{
    private const string HostKey = "ak_host";
    private const string ModuleKey = "ak_module";
    private const string VolumeKey = "ak_volume";

    [SerializeField] private SpacetimeGameManager network;
    [SerializeField] private TMP_InputField hostInput;
    [SerializeField] private TMP_InputField moduleInput;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private TMP_Text statusText;

    private void Awake()
    {
        network ??= SpacetimeGameManager.Instance;
        LoadSettings();
    }

    public void LoadSettings()
    {
        if (hostInput != null)
        {
            hostInput.text = PlayerPrefs.GetString(HostKey, ClientConstants.DefaultHost);
        }
        if (moduleInput != null)
        {
            moduleInput.text = PlayerPrefs.GetString(ModuleKey, ClientConstants.DefaultModule);
        }
        if (volumeSlider != null)
        {
            volumeSlider.value = PlayerPrefs.GetFloat(VolumeKey, 0.8f);
            AudioListener.volume = volumeSlider.value;
        }
    }

    public void SaveSettings()
    {
        if (hostInput != null)
        {
            PlayerPrefs.SetString(HostKey, hostInput.text.Trim());
        }
        if (moduleInput != null)
        {
            PlayerPrefs.SetString(ModuleKey, moduleInput.text.Trim());
        }
        if (volumeSlider != null)
        {
            PlayerPrefs.SetFloat(VolumeKey, volumeSlider.value);
            AudioListener.volume = volumeSlider.value;
        }
        PlayerPrefs.Save();
        if (statusText != null)
        {
            statusText.text = "Saved. Restart to apply host/module changes.";
        }
    }

    public void OnVolumeChanged(float value)
    {
        AudioListener.volume = value;
    }
}
