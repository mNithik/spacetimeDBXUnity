using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ArenaKnockout.Data;
using SpacetimeDB.Types;
using UnityEngine;

namespace ArenaKnockout.Networking;

/// <summary>
/// Client-side match input recorder inspired by Pushover .rec files.
/// </summary>
public sealed class MatchReplayRecorder : MonoBehaviour
{
    public static MatchReplayRecorder Instance { get; private set; }

    [SerializeField] private bool enabledRecording = true;
    [SerializeField] private string replayFolder = "replays";

    private readonly List<ReplayInputRow> _inputs = new();
    private uint _roomId;
    private uint _lastSimFrame;
    private ulong _lastInputId;
    private bool _recording;

    private void Awake()
    {
        Instance = this;
    }

    public void RecordSnapshot(MatchRenderSnapshot snapshot, IEnumerable<InputBuffer> inputRows)
    {
        if (!enabledRecording || snapshot.RoomId == 0)
        {
            return;
        }

        if (!_recording || _roomId != snapshot.RoomId)
        {
            if ((RoomState)snapshot.RoomState == RoomState.Live)
            {
                BeginRecording(snapshot.RoomId);
            }
            else
            {
                return;
            }
        }

        _lastSimFrame = snapshot.SimFrame;
        foreach (var row in inputRows.Where(i => i.RoomId == snapshot.RoomId && i.InputId > _lastInputId))
        {
            _lastInputId = row.InputId;
            _inputs.Add(new ReplayInputRow(row.Frame, row.PlayerId, row.InputMask));
        }

        if ((RoomState)snapshot.RoomState == RoomState.Results)
        {
            Flush(snapshot);
        }
    }

    private void BeginRecording(uint roomId)
    {
        _roomId = roomId;
        _lastSimFrame = 0;
        _lastInputId = 0;
        _inputs.Clear();
        _recording = true;
    }

    private void Flush(MatchRenderSnapshot snapshot)
    {
        if (!_recording || _inputs.Count == 0)
        {
            _recording = false;
            return;
        }

        var dir = Path.Combine(Application.persistentDataPath, replayFolder);
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, $"room_{_roomId}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.json");

        var sb = new StringBuilder();
        sb.AppendLine("{");
        sb.AppendLine($"  \"roomId\": {_roomId},");
        sb.AppendLine($"  \"finalSimFrame\": {snapshot.SimFrame},");
        sb.AppendLine($"  \"winnerPlayerId\": {snapshot.WinnerPlayerId},");
        sb.AppendLine("  \"inputs\": [");
        for (var i = 0; i < _inputs.Count; i++)
        {
            var row = _inputs[i];
            sb.Append($"    {{\"frame\":{row.Frame},\"playerId\":{row.PlayerId},\"mask\":{row.Mask}}}");
            sb.AppendLine(i < _inputs.Count - 1 ? "," : string.Empty);
        }
        sb.AppendLine("  ]");
        sb.AppendLine("}");

        File.WriteAllText(path, sb.ToString());
        Debug.Log($"Replay saved: {path}");
        _recording = false;
        _inputs.Clear();
    }

    private readonly struct ReplayInputRow
    {
        public readonly uint Frame;
        public readonly uint PlayerId;
        public readonly uint Mask;

        public ReplayInputRow(uint frame, uint playerId, uint mask)
        {
            Frame = frame;
            PlayerId = playerId;
            Mask = mask;
        }
    }
}
