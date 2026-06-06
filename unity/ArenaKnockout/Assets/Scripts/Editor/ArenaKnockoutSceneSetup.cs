#if UNITY_EDITOR
using System.IO;
using System.Reflection;
using ArenaKnockout.Data;
using ArenaKnockout.Gameplay;
using ArenaKnockout.Networking;
using ArenaKnockout.UI;
using SpacetimeDB;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ArenaKnockout.Editor;

public static class ArenaKnockoutSceneSetup
{
    private const string ScenePath = "Assets/Scenes/Main.unity";
    private const string FighterPrefabPath = "Assets/Prefabs/FighterPrefab.prefab";

    [MenuItem("Arena Knockout/Setup Main Scene")]
    public static void SetupMainScene() => SetupMainSceneInternal(saveScene: false);

    [MenuItem("Arena Knockout/Setup Main Scene", true)]
    private static bool SetupMainSceneValidate() => !EditorApplication.isPlaying;

    [MenuItem("Arena Knockout/Setup Main Scene And Save")]
    public static void SetupMainSceneAndSave() => SetupMainSceneInternal(saveScene: true);

    [MenuItem("Arena Knockout/Setup Main Scene And Save", true)]
    private static bool SetupMainSceneAndSaveValidate() => !EditorApplication.isPlaying;

    [MenuItem("Arena Knockout/Fix Scene Script References")]
    public static void FixSceneScriptReferencesMenu()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "Arena Knockout",
                "Stop Play mode first, then run Fix Scene Script References.",
                "OK");
            return;
        }

        SceneScriptReferenceFixer.FixSceneFile(ScenePath);
    }

    [MenuItem("Arena Knockout/Fix Scene Script References", true)]
    private static bool FixSceneScriptReferencesValidate() => !EditorApplication.isPlaying;

    /// <summary>Entry point for Unity batch mode: -executeMethod ArenaKnockout.Editor.ArenaKnockoutSceneSetup.BatchFixSceneReferences</summary>
    public static void BatchFixSceneReferences() => SceneScriptReferenceFixer.FixSceneFile(ScenePath);

    /// <summary>Entry point for Unity batch mode: -executeMethod ArenaKnockout.Editor.ArenaKnockoutSceneSetup.BatchSetup</summary>
    public static void BatchSetup() => SetupMainSceneInternal(saveScene: true);

    private static void SetupMainSceneInternal(bool saveScene)
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "Arena Knockout",
                "Stop Play mode first (click the Play button so it is grey), then run Setup Main Scene And Save again.",
                "OK");
            return;
        }

        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        var root = new GameObject("GameManager");
        root.AddComponent<SpacetimeDBNetworkManager>();
        var network = root.AddComponent<SpacetimeGameManager>();
        var flow = root.AddComponent<GameFlowController>();
        root.AddComponent<MatchReplayRecorder>();

        var matchRoot = new GameObject("Match");
        var arena = matchRoot.AddComponent<MatchArenaController>();
        var interpolator = matchRoot.AddComponent<FighterInterpolator>();
        var inputCapture = matchRoot.AddComponent<InputCapture>();
        inputCapture.enabled = false;

        var stageGo = new GameObject("Stage");
        stageGo.transform.SetParent(matchRoot.transform);
        var stageView = stageGo.AddComponent<StageView>();

        var fighterPrefab = CreateFighterPrefabAsset();

        var canvasGo = CreateCanvasRoot(out var eventSystemGo);

        var mainMenuPanel = BuildMainMenuPanel(canvasGo.transform, flow);
        var lobbyPanelGo = BuildLobbyPanel(canvasGo.transform, network, out var lobbyPanel);
        var charPanelGo = BuildCharacterSelectPanel(canvasGo.transform, network, out var charPanel);
        var matchPanelGo = BuildMatchPanel(canvasGo.transform, network, out var matchHud);
        var resultsPanelGo = BuildResultsPanel(canvasGo.transform, network, out var resultsPanel);
        var optionsPanelGo = BuildOptionsPanel(canvasGo.transform, network, flow, out var optionsMenu);
        var bannerGo = BuildConnectionBanner(canvasGo.transform, network, out var banner);

        SetRef(flow, "network", network);
        SetRef(flow, "mainMenuPanel", mainMenuPanel);
        SetRef(flow, "lobbyPanel", lobbyPanelGo);
        SetRef(flow, "charSelectPanel", charPanelGo);
        SetRef(flow, "matchPanel", matchPanelGo);
        SetRef(flow, "resultsPanel", resultsPanelGo);
        SetRef(flow, "optionsPanel", optionsPanelGo);
        SetRef(flow, "inputCapture", inputCapture);

        SetRef(arena, "network", network);
        SetRef(arena, "interpolator", interpolator);
        SetRef(arena, "fighterPrefab", fighterPrefab);
        SetRef(arena, "stageView", stageView);

        SetRef(inputCapture, "network", network);

        var cam = Camera.main;
        if (cam != null)
        {
            cam.gameObject.AddComponent<MatchCamera>();
        }

        if (eventSystemGo == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        HideAllPanels(mainMenuPanel, lobbyPanelGo, charPanelGo, matchPanelGo, resultsPanelGo, optionsPanelGo);
        mainMenuPanel.SetActive(true);

        Selection.activeGameObject = root;

        if (saveScene)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
            SceneScriptReferenceFixer.FixSceneFile(ScenePath);
            var scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorBuildSettings.scenes = scenes;
            AssetDatabase.SaveAssets();
            Debug.Log($"Arena Knockout scene saved to {ScenePath}");
        }
        else
        {
            Debug.Log("Arena Knockout scene hierarchy created. Use 'Setup Main Scene And Save' to persist.");
        }
    }

    private static GameObject CreateFighterPrefabAsset()
    {
        Directory.CreateDirectory("Assets/Prefabs");
        var path = FighterPrefabPath;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            AssetDatabase.DeleteAsset(path);
        }

        var temp = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        temp.name = "FighterPrefab";
        var view = temp.AddComponent<FighterView>();
        SetRef(view, "bodyRenderer", temp.GetComponent<MeshRenderer>());
        SetRef(view, "modelRoot", temp.transform);

        PrefabUtility.SaveAsPrefabAsset(temp, path);
        Object.DestroyImmediate(temp);

        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    private static GameObject CreateCanvasRoot(out GameObject eventSystem)
    {
        eventSystem = Object.FindFirstObjectByType<EventSystem>()?.gameObject;
        var canvasGo = new GameObject("Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        canvasGo.AddComponent<GraphicRaycaster>();
        return canvasGo;
    }

    private static GameObject BuildMainMenuPanel(Transform parent, GameFlowController flow)
    {
        var panel = CreatePanel(parent, "MainMenuPanel");
        var menu = panel.AddComponent<MainMenuPanel>();
        CreateLabel(panel.transform, "Title", "Arena Knockout", 48, new Vector2(0, 120));
        var lobbyButton = CreateButton(panel.transform, "LobbyButton", "Multiplayer", new Vector2(0, 0));
        var optionsButton = CreateButton(panel.transform, "OptionsButton", "Options", new Vector2(0, -60));
        SetRef(menu, "flow", flow);
        SetRef(menu, "lobbyButton", lobbyButton);
        SetRef(menu, "optionsButton", optionsButton);
        return panel;
    }

    private static GameObject BuildLobbyPanel(Transform parent, SpacetimeGameManager network, out LobbyPanel lobbyPanel)
    {
        var panel = CreatePanel(parent, "LobbyPanel");
        panel.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.15f, 0.55f);
        lobbyPanel = panel.AddComponent<LobbyPanel>();
        var chat = panel.AddComponent<LobbyChatPanel>();
        CreateLabel(panel.transform, "LobbyTitle", "LOBBY", 36, new Vector2(0, 280));

        var nameInput = CreateInput(panel.transform, "NameInput", "Display name", new Vector2(-120, 140), new Vector2(240, 36));
        var joinInput = CreateInput(panel.transform, "JoinCodeInput", "Room code", new Vector2(-120, 90), new Vector2(240, 36));
        var roomCode = CreateLabel(panel.transform, "RoomCodeText", "Room: —", 22, new Vector2(-120, 40));
        var status = CreateLabel(panel.transform, "StatusText", "Lobby", 20, new Vector2(-120, 10));
        var members = CreateLabel(panel.transform, "MembersText", "", 18, new Vector2(-120, -80), TextAlignmentOptions.TopLeft);
        members.rectTransform.sizeDelta = new Vector2(400, 160);

        var chatLog = CreateScrollableLog(panel.transform, "ChatLog", new Vector2(220, 40), new Vector2(320, 200), out var chatScroll);
        var chatInput = CreateInput(panel.transform, "ChatInput", "Chat message", new Vector2(220, -120), new Vector2(240, 36));

        SetRef(lobbyPanel, "network", network);
        SetRef(lobbyPanel, "nameInput", nameInput);
        SetRef(lobbyPanel, "joinCodeInput", joinInput);
        SetRef(lobbyPanel, "roomCodeText", roomCode);
        SetRef(lobbyPanel, "statusText", status);
        SetRef(lobbyPanel, "membersText", members);

        SetRef(chat, "network", network);
        SetRef(chat, "inputField", chatInput);
        SetRef(chat, "logText", chatLog);
        SetRef(chat, "scrollRect", chatScroll);

        WireButton(CreateButton(panel.transform, "CreateRoomButton", "Create Room", new Vector2(-120, -260)), lobbyPanel, nameof(LobbyPanel.OnCreateRoom));
        WireButton(CreateButton(panel.transform, "JoinRoomButton", "Join Room", new Vector2(40, -260)), lobbyPanel, nameof(LobbyPanel.OnJoinRoom));
        WireButton(CreateButton(panel.transform, "LeaveRoomButton", "Leave", new Vector2(-120, -310)), lobbyPanel, nameof(LobbyPanel.OnLeaveRoom));
        WireButton(CreateButton(panel.transform, "CharSelectButton", "Character Select", new Vector2(40, -310)), lobbyPanel, nameof(LobbyPanel.OnGoToCharSelect));
        WireButton(CreateButton(panel.transform, "SendChatButton", "Send", new Vector2(480, -120)), chat, nameof(LobbyChatPanel.OnSendChatClicked));

        return panel;
    }

    private static GameObject BuildCharacterSelectPanel(Transform parent, SpacetimeGameManager network, out CharacterSelectPanel charPanel)
    {
        var panel = CreatePanel(parent, "CharSelectPanel");
        charPanel = panel.AddComponent<CharacterSelectPanel>();
        var chat = panel.AddComponent<LobbyChatPanel>();

        var info = CreateLabel(panel.transform, "InfoText", "Pick a character", 20, new Vector2(-200, 140), TextAlignmentOptions.TopLeft);
        info.rectTransform.sizeDelta = new Vector2(400, 120);

        var stageDropdownGo = new GameObject("StageDropdown");
        stageDropdownGo.transform.SetParent(panel.transform, false);
        var stageRect = stageDropdownGo.AddComponent<RectTransform>();
        stageRect.anchoredPosition = new Vector2(-200, 20);
        stageRect.sizeDelta = new Vector2(260, 36);
        var stageDropdown = stageDropdownGo.AddComponent<TMP_Dropdown>();
        stageDropdownGo.AddComponent<Image>().color = new Color(0.15f, 0.15f, 0.15f, 0.9f);

        var chatLog = CreateScrollableLog(panel.transform, "ChatLog", new Vector2(220, 40), new Vector2(320, 200), out var chatScroll);
        var chatInput = CreateInput(panel.transform, "ChatInput", "Chat message", new Vector2(220, -120), new Vector2(240, 36));

        SetRef(charPanel, "network", network);
        SetRef(charPanel, "infoText", info);
        SetRef(charPanel, "stageDropdown", stageDropdown);

        SetRef(chat, "network", network);
        SetRef(chat, "inputField", chatInput);
        SetRef(chat, "logText", chatLog);
        SetRef(chat, "scrollRect", chatScroll);

        for (var i = 0; i < ClientConstants.CharacterNames.Length; i++)
        {
            var idx = i;
            var btn = CreateButton(panel.transform, $"Char{i}Button", ClientConstants.CharacterNames[i], new Vector2(-200 + i * 110, -80));
            UnityEventTools.AddIntPersistentListener(btn.onClick, charPanel.SelectCharacter, idx);
        }

        WireButton(CreateButton(panel.transform, "ReadyButton", "Ready", new Vector2(-200, -150)), charPanel, nameof(CharacterSelectPanel.MarkReady));
        WireButton(CreateButton(panel.transform, "StartMatchButton", "Start Match", new Vector2(-60, -150)), charPanel, nameof(CharacterSelectPanel.StartMatch));
        WireButton(CreateButton(panel.transform, "SendChatButton", "Send", new Vector2(480, -120)), chat, nameof(LobbyChatPanel.OnSendChatClicked));

        return panel;
    }

    private static GameObject BuildMatchPanel(Transform parent, SpacetimeGameManager network, out MatchHud hud)
    {
        var panel = CreatePanel(parent, "MatchPanel");
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.1f);
        hud = panel.AddComponent<MatchHud>();

        var timer = CreateLabel(panel.transform, "TimerText", "0s", 28, new Vector2(0, 320));
        var stats = CreateLabel(panel.transform, "StatsText", "", 18, new Vector2(-500, 280), TextAlignmentOptions.TopLeft);
        stats.rectTransform.sizeDelta = new Vector2(300, 200);
        var events = CreateLabel(panel.transform, "EventFeedText", "", 16, new Vector2(0, -280));

        SetRef(hud, "network", network);
        SetRef(hud, "timerText", timer);
        SetRef(hud, "fighterStatsText", stats);
        SetRef(hud, "eventFeedText", events);

        return panel;
    }

    private static GameObject BuildResultsPanel(Transform parent, SpacetimeGameManager network, out ResultsPanel results)
    {
        var panel = CreatePanel(parent, "ResultsPanel");
        results = panel.AddComponent<ResultsPanel>();

        var winner = CreateLabel(panel.transform, "WinnerText", "Results", 32, new Vector2(0, 80));
        SetRef(results, "network", network);
        SetRef(results, "winnerText", winner);

        WireButton(CreateButton(panel.transform, "RematchButton", "Rematch", new Vector2(-80, -40)), results, nameof(ResultsPanel.Rematch));
        WireButton(CreateButton(panel.transform, "LeaveButton", "Leave Room", new Vector2(100, -40)), results, nameof(ResultsPanel.Leave));

        return panel;
    }

    private static GameObject BuildOptionsPanel(Transform parent, SpacetimeGameManager network, GameFlowController flow, out OptionsMenu options)
    {
        var panel = CreatePanel(parent, "OptionsPanel");
        options = panel.AddComponent<OptionsMenu>();

        var hostInput = CreateInput(panel.transform, "HostInput", "Host URI", new Vector2(0, 80), new Vector2(360, 36));
        hostInput.text = ClientConstants.DefaultHost;
        var moduleInput = CreateInput(panel.transform, "ModuleInput", "Module name", new Vector2(0, 20), new Vector2(360, 36));
        moduleInput.text = ClientConstants.DefaultModule;

        var sliderGo = new GameObject("VolumeSlider");
        sliderGo.transform.SetParent(panel.transform, false);
        var sliderRect = sliderGo.AddComponent<RectTransform>();
        sliderRect.anchoredPosition = new Vector2(0, -40);
        sliderRect.sizeDelta = new Vector2(300, 24);
        sliderGo.AddComponent<Image>().color = new Color(0.2f, 0.2f, 0.2f, 1f);
        var slider = sliderGo.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.8f;

        var status = CreateLabel(panel.transform, "StatusText", "", 16, new Vector2(0, -90));

        SetRef(options, "network", network);
        SetRef(options, "hostInput", hostInput);
        SetRef(options, "moduleInput", moduleInput);
        SetRef(options, "volumeSlider", slider);
        SetRef(options, "statusText", status);

        WireButton(CreateButton(panel.transform, "SaveButton", "Save", new Vector2(-60, -150)), options, nameof(OptionsMenu.SaveSettings));
        WireButton(CreateButton(panel.transform, "BackButton", "Back", new Vector2(80, -150)), flow, nameof(GameFlowController.OnOptionsBackClicked));

        return panel;
    }

    private static GameObject BuildConnectionBanner(Transform parent, SpacetimeGameManager network, out ConnectionStatusBanner banner)
    {
        var panel = CreatePanel(parent, "ConnectionBanner");
        panel.GetComponent<Image>().color = new Color(0.5f, 0.1f, 0.1f, 0.85f);
        banner = panel.AddComponent<ConnectionStatusBanner>();

        var status = CreateLabel(panel.transform, "StatusText", "", 22, new Vector2(0, 10));
        var error = CreateLabel(panel.transform, "ErrorText", "", 16, new Vector2(0, -20));

        SetRef(banner, "network", network);
        SetRef(banner, "bannerRoot", panel);
        SetRef(banner, "statusText", status);
        SetRef(banner, "errorText", error);

        panel.SetActive(false);
        return panel;
    }

    private static void HideAllPanels(params GameObject[] panels)
    {
        foreach (var panel in panels)
        {
            panel.SetActive(false);
        }
    }

    private static GameObject CreatePanel(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        var image = go.AddComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0.35f);
        image.raycastTarget = false;
        return go;
    }

    private static TMP_Text CreateLabel(Transform parent, string name, string text, float fontSize, Vector2 pos, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(600, 40);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = align;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static TMP_InputField CreateInput(Transform parent, string name, string placeholder, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
        go.AddComponent<Image>().color = new Color(0.12f, 0.12f, 0.12f, 0.95f);

        var textGo = new GameObject("Text");
        textGo.transform.SetParent(go.transform, false);
        var textRect = textGo.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(8, 4);
        textRect.offsetMax = new Vector2(-8, -4);
        var text = textGo.AddComponent<TextMeshProUGUI>();
        text.fontSize = 18;
        text.color = Color.white;
        text.raycastTarget = false;

        var placeholderGo = new GameObject("Placeholder");
        placeholderGo.transform.SetParent(go.transform, false);
        var phRect = placeholderGo.AddComponent<RectTransform>();
        phRect.anchorMin = Vector2.zero;
        phRect.anchorMax = Vector2.one;
        phRect.offsetMin = new Vector2(8, 4);
        phRect.offsetMax = new Vector2(-8, -4);
        var ph = placeholderGo.AddComponent<TextMeshProUGUI>();
        ph.text = placeholder;
        ph.fontSize = 18;
        ph.color = new Color(1f, 1f, 1f, 0.35f);
        ph.raycastTarget = false;

        var input = go.AddComponent<TMP_InputField>();
        input.textComponent = text;
        input.placeholder = ph;
        return input;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(160, 36);
        go.AddComponent<Image>().color = new Color(0.2f, 0.45f, 0.85f, 1f);
        var btn = go.AddComponent<Button>();

        var textGo = new GameObject("Text");
        textGo.transform.SetParent(go.transform, false);
        var textRect = textGo.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 18;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;

        return btn;
    }

    private static TMP_Text CreateScrollableLog(Transform parent, string name, Vector2 pos, Vector2 size, out ScrollRect scroll)
    {
        var viewportGo = new GameObject(name);
        viewportGo.transform.SetParent(parent, false);
        var viewportRect = viewportGo.AddComponent<RectTransform>();
        viewportRect.anchoredPosition = pos;
        viewportRect.sizeDelta = size;
        viewportGo.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.25f);
        scroll = viewportGo.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;

        var contentGo = new GameObject("Content");
        contentGo.transform.SetParent(viewportGo.transform, false);
        var contentRect = contentGo.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.sizeDelta = new Vector2(0f, size.y);

        var log = contentGo.AddComponent<TextMeshProUGUI>();
        log.text = string.Empty;
        log.fontSize = 16;
        log.alignment = TextAlignmentOptions.TopLeft;
        log.color = Color.white;

        scroll.content = contentRect;
        scroll.viewport = viewportRect;
        return log;
    }

    private static void WireButton(Button button, Object target, string methodName)
    {
        var method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.Public,
            binder: null,
            types: System.Type.EmptyTypes,
            modifiers: null);
        if (method == null)
        {
            Debug.LogWarning($"Could not wire button to {target.GetType().Name}.{methodName}");
            return;
        }

        var action = (UnityAction)System.Delegate.CreateDelegate(typeof(UnityAction), target, method);
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    private static void SetRef(Object target, string fieldName, Object value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(fieldName);
        if (prop == null)
        {
            Debug.LogWarning($"Missing serialized field '{fieldName}' on {target.name}");
            return;
        }

        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
