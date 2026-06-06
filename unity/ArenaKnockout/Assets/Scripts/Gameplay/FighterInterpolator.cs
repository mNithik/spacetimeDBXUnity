using System.Collections.Generic;
using ArenaKnockout.Data;
using UnityEngine;

namespace ArenaKnockout.Gameplay;

public sealed class FighterInterpolator : MonoBehaviour
{
    [SerializeField] private float smoothTime = 0.05f;
    [SerializeField] private bool enableSoftPrediction = true;
    [SerializeField] private float predictionStrength = 0.35f;

    private readonly Dictionary<uint, Vector3> _velocities = new();
    private readonly Dictionary<uint, Vector3> _previous = new();
    private MatchRenderSnapshot _snapshot;
    private uint _localPlayerId;

    public void SetLocalPlayer(uint playerId) => _localPlayerId = playerId;

    public void ApplySnapshot(MatchRenderSnapshot snapshot)
    {
        _snapshot = snapshot;
    }

    public Vector3 GetRenderPosition(FighterRenderState fighter)
    {
        var target = new Vector3(fighter.X, fighter.Y, ClientConstants.StageDepthZ) * ClientConstants.WorldScale;
        if (!_previous.TryGetValue(fighter.PlayerId, out var prev))
        {
            _previous[fighter.PlayerId] = target;
            return target;
        }

        if (enableSoftPrediction && fighter.PlayerId == _localPlayerId)
        {
            var delta = target - prev;
            target += delta * predictionStrength;
        }

        if (!_velocities.TryGetValue(fighter.PlayerId, out var vel))
        {
            vel = Vector3.zero;
        }

        var smooth = Vector3.SmoothDamp(
            prev,
            target,
            ref vel,
            smoothTime);

        _velocities[fighter.PlayerId] = vel;
        _previous[fighter.PlayerId] = smooth;
        return smooth;
    }
}
