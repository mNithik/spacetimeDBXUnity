using ArenaKnockout.Networking;
using SpacetimeDB;
using UnityEngine;

namespace ArenaKnockout.UI;

/// <summary>
/// Ensures SpacetimeDBNetworkManager exists before SpacetimeGameManager connects.
/// Required by the SDK so DbConnection.FrameTick runs every Unity frame.
/// </summary>
public static class SpacetimeNetworkBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureNetworkManager()
    {
        if (Object.FindFirstObjectByType<SpacetimeDBNetworkManager>() != null)
        {
            return;
        }

        var gameManager = Object.FindFirstObjectByType<SpacetimeGameManager>(FindObjectsInactive.Include);
        if (gameManager != null)
        {
            gameManager.gameObject.AddComponent<SpacetimeDBNetworkManager>();
            Debug.Log("SpacetimeNetworkBootstrap: added SpacetimeDBNetworkManager to GameManager.");
            return;
        }

        var go = new GameObject("SpacetimeDBNetworkManager");
        go.AddComponent<SpacetimeDBNetworkManager>();
        Debug.LogWarning("SpacetimeNetworkBootstrap: created standalone SpacetimeDBNetworkManager.");
    }
}
