using System;
using System.Collections.Generic;
using System.Linq;
using ArenaKnockout.Data;
using ArenaKnockout.Gameplay;
using SpacetimeDB;
using SpacetimeDB.Types;
using UnityEngine;

namespace ArenaKnockout.Networking;

public sealed class SpacetimeGameManager : MonoBehaviour
{
    public static SpacetimeGameManager Instance { get; private set; }

    [Header("Connection")]
    [SerializeField] private string hostUri = ClientConstants.DefaultHost;
    [SerializeField] private string moduleName = ClientConstants.DefaultModule;
    [SerializeField] private string displayName = "Fighter";
    [SerializeField] private int maxReconnectAttempts = 3;
    [SerializeField] private float reconnectDelaySeconds = 2f;

    public DbConnection Conn { get; private set; }
    public bool IsConnected { get; private set; }
    public bool IsReconnecting { get; private set; }
    public uint LocalPlayerId { get; private set; }
    public uint CurrentRoomId { get; private set; }
    public Identity? LocalIdentity => Conn?.Identity;

    public event Action OnDatabaseReady;
    public event Action<MatchRenderSnapshot> OnMatchRenderUpdated;
    public event Action<RoomUiState> OnRoomUiUpdated;
    public event Action<IReadOnlyList<ChatLine>> OnChatUpdated;
    public event Action<string> OnConnectionError;
    public event Action<string> OnReducerError;
    public event Action<bool> OnConnectionStateChanged;
    public event Action OnLeftRoom;

    private bool _baseSubscribed;
    private SubscriptionHandle _baseSubscription;
    private SubscriptionHandle _roomSubscription;
    private uint _subscribedRoomId;
    private int _reconnectAttempts;
    private float _reconnectAt;
    private bool _handlersRegistered;
    private bool _manualFrameTick;
    private SpacetimeDBNetworkManager _tickManager;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        Connect();
    }

    private void Update()
    {
        if (Conn != null && _manualFrameTick)
        {
            Conn.FrameTick();
        }

        if (IsReconnecting && Time.unscaledTime >= _reconnectAt)
        {
            IsReconnecting = false;
            Connect();
        }
    }

    private void OnDestroy()
    {
        TeardownConnection();
    }

    public void Connect()
    {
        if (Conn != null || IsReconnecting)
        {
            return;
        }

        var builder = DbConnection.Builder()
            .WithUri(hostUri)
            .WithDatabaseName(moduleName)
            .OnConnect(OnConnected)
            .OnConnectError(OnConnectError)
            .OnDisconnect(OnDisconnected);

        var savedToken = AuthToken.Load();
        if (!string.IsNullOrEmpty(savedToken))
        {
            builder = builder.WithToken(savedToken);
        }

        Conn = builder.Build();
        RegisterForFrameTick();

        Debug.Log($"SpacetimeDB connecting to {hostUri} / {moduleName}...");
    }

    private void RegisterForFrameTick()
    {
        _tickManager ??= FindFirstObjectByType<SpacetimeDBNetworkManager>();
        if (_tickManager != null && Conn != null)
        {
            _tickManager.AddConnection(Conn);
            _manualFrameTick = false;
            return;
        }

        _manualFrameTick = true;
        Debug.LogWarning(
            "SpacetimeDBNetworkManager missing — using manual FrameTick on SpacetimeGameManager until one is added.");
    }

    private void UnregisterFromFrameTick()
    {
        if (Conn != null && _tickManager != null)
        {
            _tickManager.RemoveConnection(Conn);
        }

        _manualFrameTick = false;
    }

    private void ReleaseConnection()
    {
        UnregisterFromFrameTick();
        if (Conn == null)
        {
            return;
        }

        Conn.OnUnhandledReducerError -= HandleReducerError;
        Conn.Disconnect();
        Conn = null;
    }

    private bool TryInvokeReducer(Action<DbConnection> action, string actionName)
    {
        if (Conn == null)
        {
            Debug.LogWarning($"SpacetimeDB {actionName} skipped — not connected yet.");
            return false;
        }

        if (!IsConnected)
        {
            Debug.LogWarning($"SpacetimeDB {actionName} skipped — connection still establishing.");
            return false;
        }

        action(Conn);
        return true;
    }

    public void SetDisplayName(string name)
    {
        displayName = string.IsNullOrWhiteSpace(name) ? displayName : name.Trim();
        if (IsConnected && Conn != null)
        {
            Conn.Reducers.RegisterPlayer(displayName);
        }
    }

    public void SendChat(string text) => TryInvokeReducer(c => c.Reducers.SendChat(text), nameof(SendChat));

    public void CreateRoom()
    {
        TryInvokeReducer(c => c.Reducers.CreateRoom(), nameof(CreateRoom));
    }

    public void JoinRoom(string code)
    {
        TryInvokeReducer(c => c.Reducers.JoinRoom(code.Trim().ToUpperInvariant()), nameof(JoinRoom));
    }

    public void LeaveRoom()
    {
        TryInvokeReducer(c => c.Reducers.LeaveRoom(), nameof(LeaveRoom));
    }

    public void GoToCharSelect()
    {
        TryInvokeReducer(c => c.Reducers.GoToCharSelect(), nameof(GoToCharSelect));
    }

    public void SelectCharacter(byte id)
    {
        TryInvokeReducer(c => c.Reducers.SelectCharacter(id), nameof(SelectCharacter));
    }

    public void SelectStage(byte id)
    {
        TryInvokeReducer(c => c.Reducers.SelectStage(id), nameof(SelectStage));
    }

    public void SetReady(bool ready)
    {
        TryInvokeReducer(c => c.Reducers.SetReady(ready), nameof(SetReady));
    }

    public void StartMatch()
    {
        TryInvokeReducer(c => c.Reducers.StartMatch(), nameof(StartMatch));
    }

    public void Rematch()
    {
        TryInvokeReducer(c => c.Reducers.Rematch(), nameof(Rematch));
    }

    public void SubmitInput(uint frame, uint mask)
    {
        TryInvokeReducer(c => c.Reducers.SubmitInput(frame, mask), nameof(SubmitInput));
    }

    private void OnConnected(DbConnection conn, Identity identity, string token)
    {
        IsConnected = true;
        _reconnectAttempts = 0;
        AuthToken.Save(token);
        conn.Reducers.RegisterPlayer(displayName);
        conn.OnUnhandledReducerError += HandleReducerError;
        RegisterTableHandlers(conn);
        EnsureBaseSubscription(conn);
        OnConnectionStateChanged?.Invoke(true);
        Debug.Log($"SpacetimeDB connected as {identity}.");
    }

    private void OnConnectError(Exception ex)
    {
        OnConnectionError?.Invoke(ex.Message);
        Debug.LogError($"SpacetimeDB connect error: {ex}");
        ScheduleReconnect();
    }

    private void OnDisconnected(DbConnection conn, Exception ex)
    {
        IsConnected = false;
        OnConnectionStateChanged?.Invoke(false);
        if (ex != null)
        {
            Debug.LogWarning($"SpacetimeDB disconnected: {ex.Message}");
        }

        TeardownConnection(clearConn: false);
        ScheduleReconnect();
    }

    private void ScheduleReconnect()
    {
        if (_reconnectAttempts >= maxReconnectAttempts)
        {
            OnConnectionError?.Invoke("Disconnected. Return to menu and retry.");
            ReleaseConnection();
            return;
        }

        _reconnectAttempts++;
        IsReconnecting = true;
        _reconnectAt = Time.unscaledTime + reconnectDelaySeconds * _reconnectAttempts;
        ReleaseConnection();
        _baseSubscribed = false;
        _handlersRegistered = false;
        _subscribedRoomId = 0;
    }

    private void TeardownConnection(bool clearConn = true)
    {
        UnsubscribeRoom();
        _baseSubscription = null;
        _baseSubscribed = false;

        if (Conn != null)
        {
            Conn.OnUnhandledReducerError -= HandleReducerError;
            if (clearConn)
            {
                ReleaseConnection();
            }
        }

        IsConnected = false;
        CurrentRoomId = 0;
        MatchArenaController.Instance?.ClearFighters();
    }

    private void HandleReducerError(ReducerEventContext ctx, Exception ex)
    {
        var message = ex.Message;
        OnReducerError?.Invoke(message);
        Debug.LogError($"Reducer error: {message}");
    }

    private void RegisterTableHandlers(DbConnection conn)
    {
        if (_handlersRegistered)
        {
            return;
        }

        _handlersRegistered = true;
        conn.Db.Player.OnInsert += (_, _) => OnPlayerChanged(conn);
        conn.Db.Player.OnUpdate += (_, _, _) => OnPlayerChanged(conn);
        conn.Db.Room.OnInsert += (_, _) => PushUiState();
        conn.Db.Room.OnUpdate += (_, _, _) => PushUiState();
        conn.Db.RoomMember.OnInsert += (_, _) => PushUiState();
        conn.Db.RoomMember.OnUpdate += (_, _, _) => PushUiState();
        conn.Db.FighterState.OnInsert += (_, _) => PushMatchState();
        conn.Db.FighterState.OnUpdate += (_, _, _) => PushMatchState();
        conn.Db.MatchState.OnInsert += (_, _) => PushMatchState();
        conn.Db.MatchState.OnUpdate += (_, _, _) => PushMatchState();
        conn.Db.MatchEvent.OnInsert += (_, _) => PushMatchState();
        conn.Db.ChatMessage.OnInsert += (_, _) => PushChatState();
    }

    private void OnPlayerChanged(DbConnection conn)
    {
        var previousRoom = CurrentRoomId;
        ResolveLocalPlayer(conn);
        if (CurrentRoomId != previousRoom)
        {
            RefreshRoomSubscription(conn);
            if (CurrentRoomId == 0 && previousRoom != 0)
            {
                MatchArenaController.Instance?.ClearFighters();
                OnLeftRoom?.Invoke();
            }
        }
        PushUiState();
    }

    private void EnsureBaseSubscription(DbConnection conn)
    {
        if (_baseSubscribed)
        {
            return;
        }

        _baseSubscribed = true;
        _baseSubscription = conn.SubscriptionBuilder()
            .OnApplied(ctx =>
            {
                ResolveLocalPlayer(conn);
                RefreshRoomSubscription(conn);
                PushUiState();
                PushChatState();
                OnDatabaseReady?.Invoke();
            })
            .OnError((_, ex) => OnConnectionError?.Invoke(ex.Message))
            .AddQuery(q => q.From.Player())
            .Subscribe();
    }

    private void RefreshRoomSubscription(DbConnection conn)
    {
        if (CurrentRoomId == 0)
        {
            UnsubscribeRoom();
            return;
        }

        if (_subscribedRoomId == CurrentRoomId && _roomSubscription != null)
        {
            return;
        }

        UnsubscribeRoom();
        _subscribedRoomId = CurrentRoomId;
        var roomId = CurrentRoomId;

        _roomSubscription = conn.SubscriptionBuilder()
            .OnApplied(_ =>
            {
                PushUiState();
                PushChatState();
            })
            .OnError((_, ex) => OnConnectionError?.Invoke(ex.Message))
            .AddQuery(q => q.From.Room().Where(r => r.Id.Eq(roomId)))
            .AddQuery(q => q.From.RoomMember().Where(m => m.RoomId.Eq(roomId)))
            .AddQuery(q => q.From.FighterState().Where(f => f.RoomId.Eq(roomId)))
            .AddQuery(q => q.From.MatchState().Where(m => m.RoomId.Eq(roomId)))
            .AddQuery(q => q.From.MatchEvent().Where(e => e.RoomId.Eq(roomId)))
            .AddQuery(q => q.From.InputBuffer().Where(i => i.RoomId.Eq(roomId)))
            .AddQuery(q => q.From.ChatMessage().Where(c => c.RoomId.Eq(roomId)))
            .Subscribe();
    }

    private void UnsubscribeRoom()
    {
        if (_roomSubscription != null)
        {
            _roomSubscription.Unsubscribe();
            _roomSubscription = null;
        }
        _subscribedRoomId = 0;
    }

    private void ResolveLocalPlayer(DbConnection conn)
    {
        if (conn.Identity == null)
        {
            return;
        }

        var local = conn.Db.Player.Identity.Find(conn.Identity.Value);
        if (local != null)
        {
            LocalPlayerId = local.Id;
            CurrentRoomId = local.RoomId;
        }
    }

    private void PushUiState()
    {
        if (Conn == null || CurrentRoomId == 0)
        {
            return;
        }

        var room = Conn.Db.Room.Id.Find(CurrentRoomId);
        var ui = MatchRenderStateAdapter.ProjectRoom(
            CurrentRoomId,
            Conn.Db.Room.Iter(),
            Conn.Db.Player.Iter(),
            Conn.Db.RoomMember.Iter(),
            LocalPlayerId,
            Conn.Identity,
            room?.HostIdentity);

        OnRoomUiUpdated?.Invoke(ui);
        PushMatchState();
    }

    private void PushMatchState()
    {
        if (Conn == null || CurrentRoomId == 0)
        {
            return;
        }

        var snapshot = MatchRenderStateAdapter.Project(
            CurrentRoomId,
            Conn.Db.Room.Iter(),
            Conn.Db.MatchState.Iter(),
            Conn.Db.FighterState.Iter(),
            Conn.Db.MatchEvent.Iter(),
            LocalPlayerId);

        OnMatchRenderUpdated?.Invoke(snapshot);
        MatchReplayRecorder.Instance?.RecordSnapshot(snapshot, Conn.Db.InputBuffer.Iter());
    }

    private void PushChatState()
    {
        if (Conn == null || CurrentRoomId == 0)
        {
            return;
        }

        var players = Conn.Db.Player.Iter().ToDictionary(p => p.Id);
        var allMessages = Conn.Db.ChatMessage.RoomId.Filter(CurrentRoomId)
            .OrderBy(m => m.MessageId)
            .ToList();
        var recent = allMessages.Count > 50
            ? allMessages.Skip(allMessages.Count - 50)
            : allMessages;

        var lines = recent
            .Select(m => new ChatLine
            {
                PlayerId = m.PlayerId,
                DisplayName = players.TryGetValue(m.PlayerId, out var p) ? p.DisplayName : $"P{m.PlayerId}",
                Text = m.Text,
            })
            .ToList();

        OnChatUpdated?.Invoke(lines);
    }
}

public struct ChatLine
{
    public uint PlayerId;
    public string DisplayName;
    public string Text;
}
