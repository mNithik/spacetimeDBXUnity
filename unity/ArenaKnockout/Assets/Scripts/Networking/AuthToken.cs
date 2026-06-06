using UnityEngine;

namespace ArenaKnockout.Networking;

/// <summary>
/// Persists SpacetimeDB auth token so reconnects keep the same Identity (Blackhol.io pattern).
/// </summary>
public static class AuthToken
{
    private const string PrefKey = "arena_knockout_spacetimedb_token";

    public static string Load() => PlayerPrefs.GetString(PrefKey, string.Empty);

    public static void Save(string token)
    {
        if (string.IsNullOrEmpty(token))
        {
            return;
        }
        PlayerPrefs.SetString(PrefKey, token);
        PlayerPrefs.Save();
    }

    public static void Clear()
    {
        PlayerPrefs.DeleteKey(PrefKey);
        PlayerPrefs.Save();
    }
}
