using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Poetix.Core;
using Poetix.Core.Diagnostics;

namespace Poetix.UI
{
    /// <summary>
    /// Generic, story-agnostic Developer Debug Suite for any Unity project using Poetix SDK.
    /// Provides dynamic blackboard variable inspection & editing, story beat graph explorer & jumping,
    /// live simulation trace logging with condition evaluation reasons, and save-state persistence.
    /// Toggle via [F1], [~], or the on-screen [Dev Tools] button.
    /// </summary>
    [AddComponentMenu("Poetix/Developer Debug HUD")]
    public class DeveloperDebugHUD : MonoBehaviour
    {
        [Header("References")]
        [UnityEngine.Serialization.FormerlySerializedAs("dialogueRunner")]
        [SerializeField] private DialogueManager? dialogueManager;
        [SerializeField] private DialogueBox? dialogueUI;

        [Header("Production Safety & Debug Mode")]
        [Tooltip("Governs whether the developer debug HUD and cheat hotkeys are active or suppressed.")]
        [SerializeField] private DialogueDebugMode debugMode = DialogueDebugMode.AutoDetect;

        [Header("Settings")]
        [SerializeField] private bool isOpen = false;

        [Tooltip("Extra size multiplier. The HUD already grows with screens taller than 1080p; raise this to make it larger still.")]
        [Range(0.5f, 3f)]
        [SerializeField] private float uiScale = 1f;

        private const float ReferenceHeight = 1080f;
        private const float ToggleBtnW = 210f;
        private const float ToggleBtnH = 34f;
        private const float PanelW = 480f;
        private const float PanelMaxH = 740f;
        private const float Margin = 16f;

        /// <summary>Singleton instance of the active DeveloperDebugHUD in the scene.</summary>
        public static DeveloperDebugHUD? Instance { get; private set; }

        /// <summary>Fired when the Developer Debug HUD is opened.</summary>
        public static event Action? OnHUDOpened;

        /// <summary>Fired when the Developer Debug HUD is closed.</summary>
        public static event Action? OnHUDClosed;

        /// <summary>Returns true if any DeveloperDebugHUD instance is currently open and active.</summary>
        public static bool IsAnyDebugHUDOpen => Instance != null && Instance.isActiveAndEnabled && Instance.isOpen &&
            DebugModeResolver.ShouldEnableDebugHUD(Instance.debugMode, Application.isEditor || UnityEngine.Debug.isDebugBuild);

        /// <summary>Returns true if any text field in the Developer Debug HUD currently has active keyboard focus.</summary>
        public static bool IsEditingTextField => Instance != null && Instance.isActiveAndEnabled && Instance.isOpen && GUIUtility.keyboardControl != 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomainReload()
        {
            Instance = null;
            OnHUDOpened = null;
            OnHUDClosed = null;
        }

        private void Awake()
        {
            Instance = this;

            if (dialogueManager == null)
            {
#if UNITY_2023_1_OR_NEWER
                dialogueManager = UnityEngine.Object.FindAnyObjectByType<DialogueManager>();
#else
                dialogueManager = UnityEngine.Object.FindObjectOfType<DialogueManager>();
#endif
            }

            if (dialogueUI == null)
            {
#if UNITY_2023_1_OR_NEWER
                dialogueUI = UnityEngine.Object.FindAnyObjectByType<DialogueBox>();
#else
                dialogueUI = UnityEngine.Object.FindObjectOfType<DialogueBox>();
#endif
            }
        }

        private void OnEnable()
        {
            Instance = this;
            // Typing in the menu or clicking on it must not advance the dialogue.
            DialogueInput.AddOverlay(HasKeyboardFocus, IsPointerOverDebugHUD);
        }

        private static bool HasKeyboardFocus() => IsEditingTextField;

        private void OnDisable()
        {
            if (isOpen)
            {
                isOpen = false;
                OnHUDClosed?.Invoke();
            }

            if (Instance == this)
            {
                Instance = null;
                DialogueInput.RemoveOverlay(HasKeyboardFocus, IsPointerOverDebugHUD);
            }
        }

        /// <summary>Gets or sets whether this developer debug HUD is currently open and visible.</summary>
        public bool IsOpen
        {
            get => isOpen;
            set
            {
                if (isOpen != value)
                {
                    isOpen = value;
                    if (isOpen) OnHUDOpened?.Invoke();
                    else OnHUDClosed?.Invoke();
                }
            }
        }

        /// <summary>Gets or sets the debug mode governing HUD activation and hotkey access.</summary>
        public DialogueDebugMode DebugMode
        {
            get => debugMode;
            set => debugMode = value;
        }

        /// <summary>
        /// Returns true if the pointer is currently positioned over any part of the active Developer Debug HUD.
        /// </summary>
        public static bool IsPointerOverDebugHUD()
        {
            if (Instance == null || !Instance.isActiveAndEnabled) return false;
            if (!DebugModeResolver.ShouldEnableDebugHUD(Instance.debugMode, Application.isEditor || UnityEngine.Debug.isDebugBuild)) return false;

#if ENABLE_INPUT_SYSTEM
            Vector2 mousePos = Vector2.zero;
            if (Mouse.current != null)
            {
                mousePos = Mouse.current.position.ReadValue();
            }
            else
            {
                try
                {
                    mousePos = Input.mousePosition;
                }
                catch
                {
                    mousePos = Vector2.zero;
                }
            }
#else
            Vector2 mousePos = Input.mousePosition;
#endif
            float scale = Instance.GetScale();
            Vector2 guiPos = new Vector2(mousePos.x, Screen.height - mousePos.y) / scale;

            GetLayout(scale, out var toggleRect, out var panelRect);
            if (toggleRect.Contains(guiPos)) return true;

            return Instance.isOpen && panelRect.Contains(guiPos);
        }

        private float GetScale() => Mathf.Max(1f, Screen.height / ReferenceHeight) * uiScale;

        // Rects are in scaled GUI units, matching the GUI.matrix applied in OnGUI.
        private static void GetLayout(float scale, out Rect toggleRect, out Rect panelRect)
        {
            float w = Screen.width / scale;
            float h = Screen.height / scale;
            toggleRect = new Rect(w - ToggleBtnW - Margin, 14, ToggleBtnW, ToggleBtnH);
            panelRect = new Rect(w - PanelW - Margin, 56, PanelW, Mathf.Min(h - 70, PanelMaxH));
        }

        private readonly List<SimulatorTraceEvent> _liveTraces = new();
        private string _saveNotification = "";
        private float _saveNotificationTimer = 0f;
        private Texture2D? _logo;
        private Vector2 _scrollPos;
        private Vector2 _traceScrollPos;
        private Vector2 _beatsScrollPos;
        private int _selectedTab = 0; // 0: Blackboard, 1: Story Beat Explorer, 2: Log, 3: Settings & Save/Load

        // Tab 1: Blackboard search
        private string _varSearchFilter = "";
        private readonly Dictionary<string, string> _stringEditBuffers = new();
        private readonly Dictionary<string, string> _numberEditBuffers = new();

        // Tab 2: Beat Explorer search
        private string _beatSearchFilter = "";
        private Story? _cachedStory;
        private string? _cachedStoryPayload = "";

        // Tab 3: Log filter
        private int _traceFilter = 0; // 0: All, 1: Conditions & Skips, 2: Auto-Choices, 3: Variables

        private void Start()
        {
            // Follows the Dialogue Manager kept between scenes when this scene's own copy is being replaced.
            dialogueManager = DialogueManager.Resolve(dialogueManager);
#if UNITY_2023_1_OR_NEWER
            if (dialogueManager == null) dialogueManager = UnityEngine.Object.FindAnyObjectByType<DialogueManager>();
            if (dialogueUI == null) dialogueUI = UnityEngine.Object.FindAnyObjectByType<DialogueBox>();
#else
            if (dialogueManager == null) dialogueManager = UnityEngine.Object.FindObjectOfType<DialogueManager>();
            if (dialogueUI == null) dialogueUI = UnityEngine.Object.FindObjectOfType<DialogueBox>();
#endif

            if (dialogueManager != null)
            {
                dialogueManager.OnTrace += HandleTraceReceived;
                foreach (var t in dialogueManager.TraceHistory)
                {
                    _liveTraces.Add(t);
                }
            }
        }

        private void OnDestroy()
        {
            if (isOpen) isOpen = false;
            if (dialogueManager != null)
            {
                dialogueManager.OnTrace -= HandleTraceReceived;
            }
        }

        private void Update()
        {
            bool isDebugActive = DebugModeResolver.ShouldEnableDebugHUD(debugMode, Application.isEditor || UnityEngine.Debug.isDebugBuild);
            if (!isDebugActive)
            {
                if (isOpen)
                {
                    isOpen = false;
                }
                return;
            }

            bool togglePressed = false;
            bool savePressed = false;
            bool loadPressed = false;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f1Key.wasPressedThisFrame || kb.backquoteKey.wasPressedThisFrame)
                {
                    togglePressed = true;
                }
                if (kb.f5Key.wasPressedThisFrame)
                {
                    savePressed = true;
                }
                if (kb.f9Key.wasPressedThisFrame)
                {
                    loadPressed = true;
                }
            }
#else
            if (Input.GetKeyDown(KeyCode.F1) || Input.GetKeyDown(KeyCode.BackQuote))
            {
                togglePressed = true;
            }
            if (Input.GetKeyDown(KeyCode.F5))
            {
                savePressed = true;
            }
            if (Input.GetKeyDown(KeyCode.F9))
            {
                loadPressed = true;
            }
#endif

            if (togglePressed)
            {
                IsOpen = !IsOpen;
            }

            if (savePressed)
            {
                QuickSave();
            }

            if (loadPressed)
            {
                QuickLoad();
            }

            if (_saveNotificationTimer > 0)
            {
                _saveNotificationTimer -= Time.deltaTime;
            }
        }

        private void HandleTraceReceived(SimulatorTraceEvent trace)
        {
            if (trace == null) return;
            _liveTraces.Add(trace);
            if (_liveTraces.Count > 150) _liveTraces.RemoveAt(0);
        }

        public void QuickSave()
        {
            if (dialogueManager != null)
            {
                string json = dialogueManager.ExportStateJson();
                PlayerPrefs.SetString("Poetix_Generic_SaveState", json);
                PlayerPrefs.Save();
                ShowNotification("<color=#88FF88>✔ State QuickSaved (F5)</color>");
            }
        }

        public void QuickLoad()
        {
            if (dialogueManager != null && PlayerPrefs.HasKey("Poetix_Generic_SaveState"))
            {
                string json = PlayerPrefs.GetString("Poetix_Generic_SaveState");
                dialogueManager.ImportStateJson(json);
                ShowNotification("<color=#00FFFF>✔ State QuickLoaded (F9)</color>");
            }
            else
            {
                ShowNotification("<color=#FF8888>⚠ No QuickSave data found</color>");
            }
        }

        private void ShowNotification(string msg)
        {
            _saveNotification = msg;
            _saveNotificationTimer = 2.5f;
        }

        private Story? GetOrParseStory()
        {
            if (dialogueManager == null || dialogueManager.storyAsset == null) return null;
            string payload = dialogueManager.storyAsset.JsonPayload;
            if (_cachedStory == null || !string.Equals(_cachedStoryPayload, payload, StringComparison.Ordinal))
            {
                try
                {
                    _cachedStory = JsonParser.ParseStory(payload);
                    _cachedStoryPayload = payload;
                }
                catch
                {
                    _cachedStory = null;
                }
            }
            return _cachedStory;
        }

        private void OnGUI()
        {
            if (!DebugModeResolver.ShouldEnableDebugHUD(debugMode, Application.isEditor || UnityEngine.Debug.isDebugBuild))
            {
                return;
            }

            // IMGUI draws in raw pixels, so scale it up on high-resolution screens.
            float scale = GetScale();
            var prevMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            GetLayout(scale, out var toggleRect, out var panelRect);
            float screenW = Screen.width / scale;

            // Notification Box
            if (_saveNotificationTimer > 0)
            {
                GUI.Box(new Rect(screenW / 2 - 160, 20, 320, 38), "");
                GUI.Label(new Rect(screenW / 2 - 150, 26, 300, 26), _saveNotification);
            }

            if (GUI.skin != null && GUI.skin.label != null)
            {
                GUI.skin.label.richText = true;
            }

            // Top-right Toggle Button
            if (GUI.Button(toggleRect, isOpen ? "✕ Close Dev Tools [F1 / ~]" : "Dev Tools [F1 / ~]"))
            {
                IsOpen = !IsOpen;
            }

            if (!isOpen)
            {
                GUI.matrix = prevMatrix;
                return;
            }

            // Main Window Panel
            GUI.Box(panelRect, "");
            GUILayout.BeginArea(new Rect(panelRect.x + 14, panelRect.y + 12, panelRect.width - 28, panelRect.height - 24));

            GUILayout.BeginHorizontal();
            if (_logo == null) _logo = Resources.Load<Texture2D>("PoetixDebugLogo");
            if (_logo != null) GUILayout.Label(_logo, GUILayout.Width(40), GUILayout.Height(40));
            var titleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft };
            GUILayout.Label("<size=18><b>Dialogue Developer Suite</b></size>", titleStyle, GUILayout.Height(40));
            GUILayout.EndHorizontal();
            GUILayout.Space(6);

            // Tab Bar
            _selectedTab = GUILayout.Toolbar(_selectedTab, new[] { "Blackboard", "Story Beats", "Log", "Save/Settings" });
            GUILayout.Space(6);

            switch (_selectedTab)
            {
                case 0: DrawGenericBlackboardTab(); break;
                case 1: DrawGenericStoryBeatsTab(); break;
                case 2: DrawGenericTracesTab(); break;
                case 3: DrawGenericSettingsTab(); break;
            }

            GUILayout.EndArea();
            GUI.matrix = prevMatrix;
        }

        private void DrawGenericBlackboardTab()
        {
            GUILayout.Label("<b>Live Blackboard Variables:</b>");

            if (dialogueManager == null)
            {
                GUILayout.Label("<color=#FF8888>DialogueManager not found in scene.</color>");
                return;
            }

            // Search Bar
            GUILayout.BeginHorizontal();
            GUILayout.Label("Search:", GUILayout.Width(50));
            _varSearchFilter = GUILayout.TextField(_varSearchFilter);
            if (GUILayout.Button("Clear", GUILayout.Width(50))) _varSearchFilter = "";
            GUILayout.EndHorizontal();
            GUILayout.Space(6);

            // Scrollable list of variables, sorted alphabetically (A-Z) and filtered
            _scrollPos = GUILayout.BeginScrollView(_scrollPos);

            var vars = dialogueManager.GetAllVariables();
            var filteredVars = vars
                .OrderBy(v => v.Name, StringComparer.OrdinalIgnoreCase)
                .Where(v => string.IsNullOrEmpty(_varSearchFilter) ||
                            (v.Name != null && v.Name.IndexOf(_varSearchFilter, StringComparison.OrdinalIgnoreCase) >= 0))
                .ToList();

            if (filteredVars.Count == 0)
            {
                GUILayout.Label(string.IsNullOrEmpty(_varSearchFilter)
                    ? "<color=#888888>No variables declared in the story blackboard.</color>"
                    : $"<color=#888888>No variables matching \"{_varSearchFilter}\".</color>");
            }

            foreach (var v in filteredVars)
            {
                GUILayout.BeginVertical("box");
                GUILayout.BeginHorizontal();
                GUILayout.Label($"<b>{v.Name}</b> <color=#888888>({v.Type})</color>:", GUILayout.Width(170));

                if (v.Type == StoryVarType.Number)
                {
                    double numVal = v.Value.NumberValue;
                    GUILayout.Label($"<color=#FFD700><b>{numVal:0.##}</b></color>");
                    GUILayout.EndHorizontal();

                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("-10", GUILayout.Width(45))) dialogueManager.SetVar(v.Name, numVal - 10);
                    if (GUILayout.Button("-1", GUILayout.Width(40))) dialogueManager.SetVar(v.Name, numVal - 1);
                    if (GUILayout.Button("+1", GUILayout.Width(40))) dialogueManager.SetVar(v.Name, numVal + 1);
                    if (GUILayout.Button("+10", GUILayout.Width(45))) dialogueManager.SetVar(v.Name, numVal + 10);

                    if (!_numberEditBuffers.ContainsKey(v.Name)) _numberEditBuffers[v.Name] = numVal.ToString();
                    _numberEditBuffers[v.Name] = GUILayout.TextField(_numberEditBuffers[v.Name], GUILayout.Width(60));
                    if (GUILayout.Button("Set", GUILayout.Width(45)))
                    {
                        if (double.TryParse(_numberEditBuffers[v.Name], out double parsed))
                        {
                            dialogueManager.SetVar(v.Name, parsed);
                        }
                    }
                    GUILayout.EndHorizontal();
                }
                else if (v.Type == StoryVarType.Boolean)
                {
                    bool bVal = v.Value.BoolValue;
                    string colTag = bVal ? "<color=#00FFFF>TRUE</color>" : "<color=#FF8888>FALSE</color>";
                    GUILayout.Label($"<b>{colTag}</b>");
                    GUILayout.EndHorizontal();

                    if (GUILayout.Button(bVal ? "Toggle to FALSE" : "Toggle to TRUE"))
                    {
                        dialogueManager.SetVar(v.Name, !bVal);
                    }
                }
                else
                {
                    string strVal = v.Value.StringValue ?? "";
                    GUILayout.Label($"<color=#FFFFFF>\"{strVal}\"</color>");
                    GUILayout.EndHorizontal();

                    GUILayout.BeginHorizontal();
                    if (!_stringEditBuffers.ContainsKey(v.Name)) _stringEditBuffers[v.Name] = strVal;
                    _stringEditBuffers[v.Name] = GUILayout.TextField(_stringEditBuffers[v.Name]);
                    if (GUILayout.Button("Apply", GUILayout.Width(55)))
                    {
                        dialogueManager.SetVar(v.Name, _stringEditBuffers[v.Name]);
                    }
                    GUILayout.EndHorizontal();
                }

                GUILayout.EndVertical();
                GUILayout.Space(2);
            }

            GUILayout.EndScrollView();
        }

        private void DrawGenericStoryBeatsTab()
        {
            var story = GetOrParseStory();
            if (story == null || story.Beats == null || story.Beats.Count == 0)
            {
                GUILayout.Label("<color=#FF8888>No story loaded or parsed.</color>");
                return;
            }

            GUILayout.Label($"<b>Story Beat Explorer ({story.Beats.Count} Beats):</b>");

            GUILayout.BeginHorizontal();
            GUILayout.Label("Search:", GUILayout.Width(50));
            _beatSearchFilter = GUILayout.TextField(_beatSearchFilter);
            if (GUILayout.Button("Clear", GUILayout.Width(50))) _beatSearchFilter = "";
            GUILayout.EndHorizontal();
            GUILayout.Space(4);

            _beatsScrollPos = GUILayout.BeginScrollView(_beatsScrollPos);

            var filteredBeats = story.Beats.Where(b =>
                string.IsNullOrEmpty(_beatSearchFilter) ||
                (b.Name != null && b.Name.IndexOf(_beatSearchFilter, StringComparison.OrdinalIgnoreCase) >= 0)
            ).ToList();

            // IDs are internal; show one only to tell apart beats that share a name.
            var duplicateNames = new HashSet<string>(story.Beats
                .Where(b => !string.IsNullOrEmpty(b.Name))
                .GroupBy(b => b.Name, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key), StringComparer.OrdinalIgnoreCase);

            foreach (var beat in filteredBeats)
            {
                bool isCurrent = dialogueManager != null && dialogueManager.Simulator != null &&
                                 string.Equals(dialogueManager.Simulator.CurrentBeat?.Id, beat.Id, StringComparison.OrdinalIgnoreCase);

                var prevBg = GUI.backgroundColor;
                if (isCurrent) GUI.backgroundColor = new Color(0.2f, 0.85f, 0.45f, 1f);
                GUILayout.BeginVertical("box");
                GUI.backgroundColor = prevBg;

                GUILayout.BeginHorizontal();
                string beatTitle = string.IsNullOrEmpty(beat.Name) ? beat.Id : beat.Name;
                if (isCurrent) beatTitle = $"<color=#00FF88>▶ [CURRENT] {beatTitle}</color>";
                GUILayout.Label($"<b>{beatTitle}</b>", GUILayout.Width(240));

                string targetBeat = !string.IsNullOrEmpty(beat.Id) ? beat.Id : beat.Name;
                if (GUILayout.Button("▶ Play Beat", GUILayout.Width(90)))
                {
                    JumpToBeat(targetBeat);
                }
                GUILayout.EndHorizontal();

                int lineCount = beat.Lines?.Count ?? 0;
                int choiceCount = beat.Choices?.Count ?? 0;
                string autoTag = beat.AutoChoice ? " <color=#00FFFF>[Auto-Choice]</color>" : "";
                string idTag = beat.Name != null && duplicateNames.Contains(beat.Name) ? $"ID: {beat.Id} | " : "";
                GUILayout.Label($"<size=11><color=#AAAAAA>{idTag}Lines: {lineCount} | Choices: {choiceCount}{autoTag}</color></size>");

                if (lineCount > 0 && beat.Lines != null && !string.IsNullOrEmpty(beat.Lines[0].Txt))
                {
                    string preview = beat.Lines[0].Txt.Length > 60 ? beat.Lines[0].Txt.Substring(0, 57) + "..." : beat.Lines[0].Txt;
                    GUILayout.Label($"<size=11><color=#CCCCCC>\"{preview}\"</color></size>");
                }

                GUILayout.EndVertical();
                GUILayout.Space(2);
            }

            GUILayout.EndScrollView();
        }

        private void JumpToBeat(string beatNameOrId)
        {
            GUIUtility.keyboardControl = 0;
            if (dialogueUI != null && dialogueManager != null && dialogueManager.storyAsset != null)
            {
                dialogueUI.StartConversation(dialogueManager.storyAsset, beatNameOrId, restart: true);
            }
            else if (dialogueManager != null)
            {
                dialogueManager.StartDialogue(beatNameOrId, restart: true);
            }
        }

        private void DrawGenericTracesTab()
        {
            GUILayout.Label("<b>Live Event Log:</b>");

            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(_traceFilter == 0, "All", "Button")) _traceFilter = 0;
            if (GUILayout.Toggle(_traceFilter == 1, "Skips & Lines", "Button")) _traceFilter = 1;
            if (GUILayout.Toggle(_traceFilter == 2, "Auto-Choices", "Button")) _traceFilter = 2;
            if (GUILayout.Toggle(_traceFilter == 3, "Vars", "Button")) _traceFilter = 3;
            GUILayout.EndHorizontal();

            _traceScrollPos = GUILayout.BeginScrollView(_traceScrollPos, "box");

            var filteredTraces = _liveTraces.Where(t =>
            {
                if (_traceFilter == 1) return t.Type == SimulatorTraceType.LineSkipped || t.Type == SimulatorTraceType.LineFastForwarded || t.Type == SimulatorTraceType.LineExecuted;
                if (_traceFilter == 2) return t.Type == SimulatorTraceType.AutoChoiceSelected;
                if (_traceFilter == 3) return t.Type == SimulatorTraceType.VariableMutated;
                return true;
            }).ToList();

            if (filteredTraces.Count == 0)
            {
                GUILayout.Label("<color=#888888>No events matching filter. Start a conversation to view execution logs.</color>");
            }
            else
            {
                for (int i = filteredTraces.Count - 1; i >= 0; i--)
                {
                    var trace = filteredTraces[i];
                    string colorTag = trace.Type switch
                    {
                        SimulatorTraceType.LineSkipped => "<color=#FF6666>",
                        SimulatorTraceType.LineFastForwarded => "<color=#FFAA00>",
                        SimulatorTraceType.AutoChoiceSelected => "<color=#00FFFF>",
                        SimulatorTraceType.ChoiceSelected => "<color=#88FF88>",
                        SimulatorTraceType.VariableMutated => "<color=#FFD700>",
                        _ => "<color=#FFFFFF>"
                    };

                    GUILayout.BeginVertical("box");
                    GUILayout.Label($"{colorTag}<b>[{trace.Timestamp:HH:mm:ss}] [{trace.Type}]</b></color> {trace.Message}");
                    if (!string.IsNullOrEmpty(trace.Reason))
                    {
                        GUILayout.Label($"  <color=#CCCCCC>↳ <b>Reason:</b> {trace.Reason}</color>");
                    }
                    GUILayout.EndVertical();
                }
            }

            GUILayout.EndScrollView();

            if (GUILayout.Button("Clear Log"))
            {
                _liveTraces.Clear();
            }
        }

        private void DrawGenericSettingsTab()
        {
            _scrollPos = GUILayout.BeginScrollView(_scrollPos);

            GUILayout.Label("<b>Dialogue Engine Settings:</b>");

            if (dialogueUI != null)
            {
                GUILayout.BeginVertical("box");
                dialogueUI.ShowDebugInfo = GUILayout.Toggle(dialogueUI.ShowDebugInfo, "<b>Show Locked Choices with Unmet Conditions</b>");
                GUILayout.Label("<size=11><color=#AAAAAA>Displays unavailable choices in gray with their unmet condition expression.</color></size>");
                GUILayout.EndVertical();
            }

            GUILayout.Space(10);

            GUILayout.Label("<b>State Persistence:</b>");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("QuickSave State (F5)")) QuickSave();
            if (GUILayout.Button("QuickLoad State (F9)")) QuickLoad();
            GUILayout.EndHorizontal();

            if (GUILayout.Button("Reset State to Initial Defaults"))
            {
                if (dialogueManager != null)
                {
                    dialogueManager.ResetState();
                    PlayerPrefs.DeleteKey("Poetix_Generic_SaveState");
                    ShowNotification("<color=#FF8888>State Reset to Defaults</color>");
                }
            }

            GUILayout.Space(10);

            GUILayout.Label("<b>Raw Save State JSON:</b>");
            if (dialogueManager != null)
            {
                string json = dialogueManager.ExportStateJson();
                GUILayout.TextArea(json, GUILayout.Height(120));
                if (GUILayout.Button("Copy JSON to Clipboard"))
                {
                    GUIUtility.systemCopyBuffer = json;
                    ShowNotification("<color=#88FF88>State JSON copied to clipboard!</color>");
                }
            }

            GUILayout.EndScrollView();
        }
    }
}
