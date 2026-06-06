using System.Collections.Generic;
using ArenaKnockout.Data;
using ArenaKnockout.Networking;
using UnityEngine;

namespace ArenaKnockout.Gameplay;

public sealed class MatchArenaController : MonoBehaviour
{
    public static MatchArenaController Instance { get; private set; }

    [SerializeField] private SpacetimeGameManager network;
    [SerializeField] private FighterInterpolator interpolator;
    [SerializeField] private GameObject fighterPrefab;
    [SerializeField] private StageView stageView;

    private readonly Dictionary<uint, FighterView> _fighters = new();
    private MatchRenderSnapshot _snapshot;

    private void Awake()
    {
        Instance = this;
        network ??= SpacetimeGameManager.Instance;
        interpolator ??= GetComponent<FighterInterpolator>();
    }

    public void ClearFighters()
    {
        foreach (var kv in _fighters)
        {
            if (kv.Value != null)
            {
                Destroy(kv.Value.gameObject);
            }
        }
        _fighters.Clear();
    }

    private void OnEnable()
    {
        if (network != null)
        {
            network.OnMatchRenderUpdated += HandleSnapshot;
        }
    }

    private void OnDisable()
    {
        if (network != null)
        {
            network.OnMatchRenderUpdated -= HandleSnapshot;
        }
    }

    private void HandleSnapshot(MatchRenderSnapshot snapshot)
    {
        _snapshot = snapshot;
        stageView?.BuildStage(snapshot.StageId);

        var seen = new HashSet<uint>();
        foreach (var fighter in snapshot.Fighters)
        {
            seen.Add(fighter.PlayerId);
            if (!_fighters.TryGetValue(fighter.PlayerId, out var view))
            {
                var go = Instantiate(fighterPrefab, transform);
                go.name = $"Fighter_{fighter.PlayerId}";
                view = go.GetComponent<FighterView>();
                _fighters[fighter.PlayerId] = view;
            }

            view.Bind(fighter);
            var pos = interpolator.GetRenderPosition(fighter);
            view.transform.position = pos;
        }

        var toRemove = new List<uint>();
        foreach (var kv in _fighters)
        {
            if (!seen.Contains(kv.Key))
            {
                toRemove.Add(kv.Key);
            }
        }

        foreach (var id in toRemove)
        {
            Destroy(_fighters[id].gameObject);
            _fighters.Remove(id);
        }
    }
}
