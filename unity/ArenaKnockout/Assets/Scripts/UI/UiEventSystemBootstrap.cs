using UnityEngine;
using UnityEngine.EventSystems;

namespace ArenaKnockout.UI;

/// <summary>
/// Ensures UI clicks work even if the scene is missing an EventSystem.
/// </summary>
public static class UiEventSystemBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null)
        {
            return;
        }

        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<StandaloneInputModule>();
    }
}
