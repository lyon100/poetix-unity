using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using PoetixSDK.Core;
using PoetixSDK.Core.Diagnostics;

namespace PoetixSDK.UI
{
    /// <summary>
    /// The in-game Debug Menu: edit story variables, take and restore snapshots, jump between beats, and read a log of
    /// what the story did and why. Opens with its Open Key (F1 by default) or the on-screen Dev Tools button, in the
    /// Editor and Development builds (and in release builds with <see cref="AlsoInReleaseBuilds"/>). On a Dialogue Box,
    /// its settings are shown in the box's Debugging section.
    /// </summary>
    [HelpURL(PoetixDocsUrls.Debugging)]
    [AddComponentMenu("Poetix/Debug Menu")]
    public class PoetixDebugMenu : MonoBehaviour
    {
        /// <summary>The keys that can open and close the debug menu.</summary>
        public enum OpenKey
        {
            [InspectorName("None (button only)")] None,
            F1,
            F2,
            F3,
            F4,
            F12,
            [InspectorName("` / ~")] BackQuote,
        }

        [UnityEngine.Serialization.FormerlySerializedAs("dialogueRunner")]
        [Tooltip("The Dialogue Manager the menu shows. Empty: the scene's Dialogue Manager.")]
        [SerializeField] private DialogueManager? dialogueManager;

        [Tooltip("The key that opens and closes the menu. The on-screen Dev Tools button always works.")]
        [SerializeField] private OpenKey openKey = OpenKey.F1;

        [Tooltip("Makes the menu larger or smaller. It already grows with screens taller than 1080p.")]
        [Range(0.5f, 3f)]
        [SerializeField] private float uiScale = 1f;

        [Tooltip("Also allow the menu in release builds, e.g. for testers. Players of such a build can open it and change variables.")]
        [SerializeField] private bool alsoInReleaseBuilds;

        // The former Debug Mode dropdown (Always On became Also in Release Builds). -1 once read.
        [SerializeField, HideInInspector] private int debugMode = -1;

        private bool isOpen;

        private const float ReferenceHeight = 1080f;
        private const float BaseScale = 1.25f; // IMGUI's default font is small; this is the size at 1080p.
        private const float ToggleBtnW = 210f;
        private const float ToggleBtnH = 34f;
        private const float PanelW = 480f;
        private const float PanelMaxH = 740f;
        private const float Margin = 16f;

        /// <summary>The active Debug Menu in the scene.</summary>
        public static PoetixDebugMenu? Instance { get; private set; }

        /// <summary>Fired when the Debug Menu is opened.</summary>
        public static event Action? Opened;

        /// <summary>Fired when the Debug Menu is closed.</summary>
        public static event Action? Closed;

        /// <summary>True while a Debug Menu is open.</summary>
        public static bool IsAnyOpen => Instance != null && Instance.isActiveAndEnabled && Instance.isOpen && Instance.IsAllowed;

        /// <summary>True while a text field in the Debug Menu has keyboard focus. Game code reads <see cref="DialogueInput.IsTypingInTextField"/>, which includes this.</summary>
        internal static bool IsEditingTextField => Instance != null && Instance.isActiveAndEnabled && Instance.isOpen && GUIUtility.keyboardControl != 0;

        // The Editor and Development builds always allow the menu; release builds only with Also in Release Builds.
        private bool IsAllowed => alsoInReleaseBuilds || Application.isEditor || UnityEngine.Debug.isDebugBuild;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomainReload()
        {
            Instance = null;
            Opened = null;
            Closed = null;
        }

        private void Awake()
        {
            Instance = this;
            ReadOldDebugMode();

            if (dialogueManager == null)
            {
#if UNITY_2023_1_OR_NEWER
                dialogueManager = UnityEngine.Object.FindAnyObjectByType<DialogueManager>();
#else
                dialogueManager = UnityEngine.Object.FindObjectOfType<DialogueManager>();
#endif
            }
        }

        private void ReadOldDebugMode()
        {
            if (debugMode < 0) return;
            if (debugMode == (int)DialogueDebugMode.AlwaysOn) alsoInReleaseBuilds = true;
            debugMode = -1;
        }

        private void OnEnable()
        {
            Instance = this;
            // Typing in the menu or clicking on it must not advance the dialogue.
            DialogueInput.AddOverlay(HasKeyboardFocus, IsPointerOverMenu);
        }

        private static bool HasKeyboardFocus() => IsEditingTextField;

        private void OnDisable()
        {
            if (isOpen)
            {
                isOpen = false;
                Closed?.Invoke();
            }

            if (Instance == this)
            {
                Instance = null;
                DialogueInput.RemoveOverlay(HasKeyboardFocus, IsPointerOverMenu);
            }
        }

        /// <summary>Gets or sets whether this menu is open.</summary>
        public bool IsOpen
        {
            get => isOpen;
            set
            {
                if (isOpen != value)
                {
                    isOpen = value;
                    if (isOpen) Opened?.Invoke();
                    else Closed?.Invoke();
                }
            }
        }

        /// <summary>The key that opens and closes the menu (<see cref="OpenKey.None"/>: only the on-screen button).</summary>
        public OpenKey MenuKey { get => openKey; set => openKey = value; }

        /// <summary>Extra size of the menu (1 = normal). It already grows with screens taller than 1080p.</summary>
        public float Size { get => uiScale; set => uiScale = Mathf.Clamp(value, 0.5f, 3f); }

        /// <summary>Also allow the menu in release builds. Off: only in the Editor and Development builds.</summary>
        public bool AlsoInReleaseBuilds { get => alsoInReleaseBuilds; set => alsoInReleaseBuilds = value; }

#if UNITY_EDITOR
        // On a Dialogue Box, the box's Inspector shows these settings, so this component is hidden to avoid showing them twice.
        private void OnValidate()
        {
            ReadOldDebugMode();
            bool hide = GetComponent<DialogueBox>() != null;
            var flags = hide ? hideFlags | HideFlags.HideInInspector : hideFlags & ~HideFlags.HideInInspector;
            if (flags != hideFlags) hideFlags = flags;
        }
#endif

        /// <summary>
        /// Returns true if the pointer is currently positioned over any part of the active Debug Menu.
        /// </summary>
        public static bool IsPointerOverMenu()
        {
            if (Instance == null || !Instance.isActiveAndEnabled) return false;
            if (!Instance.IsAllowed) return false;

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

        private float GetScale() => Mathf.Max(1f, Screen.height / ReferenceHeight * BaseScale) * uiScale;

        // Rects are in scaled GUI units, matching the GUI.matrix applied in OnGUI.
        private static void GetLayout(float scale, out Rect toggleRect, out Rect panelRect)
        {
            float w = Screen.width / scale;
            float h = Screen.height / scale;
            toggleRect = new Rect(w - ToggleBtnW - Margin, 14, ToggleBtnW, ToggleBtnH);
            panelRect = new Rect(w - PanelW - Margin, 56, PanelW, Mathf.Min(h - 70, PanelMaxH));
        }

        private enum LogEntryKind { Trace, ConversationStarted, ConversationEnded, Marker }

        // One row of the Log tab: an engine event, a conversation's start or end, or a marker such as "Snapshot restored".
        private sealed class LogEntry
        {
            public LogEntryKind Kind;
            public SimulatorTraceEvent? Trace;
            public string? Separator;
        }

        private const int MaxLogEntries = 150;
        private readonly List<LogEntry> _log = new();
        private string _notification = "";
        private float _notificationTimer = 0f;
        private Texture2D? _logo;
        private Vector2 _scrollPos;
        private Vector2 _traceScrollPos;
        private Vector2 _beatsScrollPos;
        private int _selectedTab = 0; // 0: Blackboard, 1: Story Beat Explorer, 2: Log

        // Tab 1: Blackboard search & snapshot (kept in memory for this play session only)
        private string _varSearchFilter = "";
        private string? _snapshotJson;
        private string _snapshotLabel = "";
        private readonly Dictionary<string, string> _stringEditBuffers = new();
        private readonly Dictionary<string, string> _numberEditBuffers = new();

        // Tab 2: Beat Explorer search
        private string _beatSearchFilter = "";
        private Story? _cachedStory;
        private string? _cachedStoryPayload = "";

        // Tab 3: Log filter
        private int _logFilter = 0; // 0: All, 1: Lines, 2: Choices, 3: Variables

        private void Start()
        {
            // Follows the Dialogue Manager kept between scenes when this scene's own copy is being replaced.
            dialogueManager = DialogueManager.Resolve(dialogueManager);
#if UNITY_2023_1_OR_NEWER
            if (dialogueManager == null) dialogueManager = UnityEngine.Object.FindAnyObjectByType<DialogueManager>();
#else
            if (dialogueManager == null) dialogueManager = UnityEngine.Object.FindObjectOfType<DialogueManager>();
#endif

            if (dialogueManager != null)
            {
                foreach (var t in dialogueManager.TraceHistory)
                {
                    HandleTraceReceived(t);
                }
                dialogueManager.OnTrace += HandleTraceReceived;
                dialogueManager.OnDialogueStarted += HandleDialogueStarted;
                dialogueManager.OnDialogueEnded += HandleDialogueEnded;
            }
        }

        private void OnDestroy()
        {
            if (isOpen) isOpen = false;
            if (dialogueManager != null)
            {
                dialogueManager.OnTrace -= HandleTraceReceived;
                dialogueManager.OnDialogueStarted -= HandleDialogueStarted;
                dialogueManager.OnDialogueEnded -= HandleDialogueEnded;
            }
        }

        private void Update()
        {
            if (!IsAllowed)
            {
                if (isOpen)
                {
                    isOpen = false;
                }
                return;
            }

            if (WasOpenKeyPressed())
            {
                IsOpen = !IsOpen;
            }

            if (_notificationTimer > 0)
            {
                _notificationTimer -= Time.deltaTime;
            }
        }

        private bool WasOpenKeyPressed()
        {
            // ` types a character, so it must not close the menu while one of its text fields is being typed in.
            if (openKey == OpenKey.None || (openKey == OpenKey.BackQuote && IsEditingTextField)) return false;
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard == null) return false;
            var key = openKey switch
            {
                OpenKey.F2 => keyboard.f2Key,
                OpenKey.F3 => keyboard.f3Key,
                OpenKey.F4 => keyboard.f4Key,
                OpenKey.F12 => keyboard.f12Key,
                OpenKey.BackQuote => keyboard.backquoteKey,
                _ => keyboard.f1Key,
            };
            return key.wasPressedThisFrame;
#else
            var code = openKey switch
            {
                OpenKey.F2 => KeyCode.F2,
                OpenKey.F3 => KeyCode.F3,
                OpenKey.F4 => KeyCode.F4,
                OpenKey.F12 => KeyCode.F12,
                OpenKey.BackQuote => KeyCode.BackQuote,
                _ => KeyCode.F1,
            };
            return Input.GetKeyDown(code);
#endif
        }

        // The key shown on the on-screen button, e.g. " [F1]"; empty with no key.
        private string OpenKeyHint => openKey switch
        {
            OpenKey.None => string.Empty,
            OpenKey.BackQuote => " [`]",
            _ => $" [{openKey}]",
        };

        private void HandleTraceReceived(SimulatorTraceEvent trace)
        {
            // Lines with no text are passed over silently; any variable they change is logged on its own.
            if (trace == null || trace.Type == SimulatorTraceType.LineFastForwarded) return;
            AddLogEntry(new LogEntry { Kind = LogEntryKind.Trace, Trace = trace });
        }

        private void HandleDialogueStarted() =>
            AddLogEntry(new LogEntry { Kind = LogEntryKind.ConversationStarted, Separator = WithCurrentBeat("Conversation started") });

        private void HandleDialogueEnded() =>
            AddLogEntry(new LogEntry { Kind = LogEntryKind.ConversationEnded, Separator = WithCurrentBeat("Conversation ended") });

        // "Conversation started at Tavern": the beat the conversation is in right now.
        private string WithCurrentBeat(string text)
        {
            var beat = dialogueManager != null ? dialogueManager.Simulator?.CurrentBeat : null;
            string name = beat == null ? "" : (string.IsNullOrEmpty(beat.Name) ? beat.Id : beat.Name);
            return string.IsNullOrEmpty(name) ? text : $"{text} at {name}";
        }

        private void AddMarker(string text) => AddLogEntry(new LogEntry { Kind = LogEntryKind.Marker, Separator = text });

        private void AddLogEntry(LogEntry entry)
        {
            _log.Add(entry);
            if (_log.Count > MaxLogEntries) _log.RemoveAt(0);
        }

        /// <summary>Remembers the variables and the place in the conversation, so <see cref="RestoreSnapshot"/> can return to them.</summary>
        public void TakeSnapshot()
        {
            if (dialogueManager == null) return;
            _snapshotJson = dialogueManager.ExportStateJson();
            _snapshotLabel = $"Snapshot from {DateTime.Now:HH:mm:ss} · {DescribePosition()}";
            ShowNotification("<color=#88FF88>✔ Snapshot taken</color>");
        }

        /// <summary>Returns the variables and the place in the conversation to the last snapshot.</summary>
        public void RestoreSnapshot()
        {
            if (dialogueManager == null || _snapshotJson == null) return;
            GUIUtility.keyboardControl = 0;
            AddMarker("Snapshot restored");
            dialogueManager.ImportStateJson(_snapshotJson);
            ClearEditBuffers();
            ShowNotification("<color=#00FFFF>✔ Snapshot restored</color>");
        }

        private void ResetVariables()
        {
            if (dialogueManager == null) return;
            GUIUtility.keyboardControl = 0;
            AddMarker("Variables reset");
            dialogueManager.ResetBlackboard();
            ClearEditBuffers();
            ShowNotification("<color=#FF8888>Variables reset to their starting values</color>");
        }

        // The variable cards keep typed text between frames; drop it so they show the new values.
        private void ClearEditBuffers()
        {
            _numberEditBuffers.Clear();
            _stringEditBuffers.Clear();
        }

        private string DescribePosition()
        {
            var sim = dialogueManager != null && dialogueManager.IsDialogueActive ? dialogueManager.Simulator : null;
            var beat = sim?.CurrentBeat;
            if (sim == null || beat == null) return "between conversations";

            string name = string.IsNullOrEmpty(beat.Name) ? beat.Id : beat.Name;
            int lineCount = beat.Lines?.Count ?? 0;
            int line = Mathf.Clamp(sim.ExportState().NextLineIndex, 1, Mathf.Max(1, lineCount));
            return lineCount > 0 ? $"Beat \"{name}\", line {line} of {lineCount}" : $"Beat \"{name}\"";
        }

        private void ShowNotification(string msg)
        {
            _notification = msg;
            _notificationTimer = 2.5f;
        }

        private Story? GetOrParseStory()
        {
            if (dialogueManager == null || dialogueManager.StoryAsset == null) return null;
            string payload = dialogueManager.StoryAsset.JsonPayload;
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
            if (!IsAllowed)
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
            if (_notificationTimer > 0)
            {
                GUI.Box(new Rect(screenW / 2 - 160, 20, 320, 38), "");
                GUI.Label(new Rect(screenW / 2 - 150, 26, 300, 26), _notification);
            }

            if (GUI.skin != null && GUI.skin.label != null)
            {
                GUI.skin.label.richText = true;
            }

            // Top-right Toggle Button
            if (GUI.Button(toggleRect, (isOpen ? "✕ Close Dev Tools" : "Dev Tools") + OpenKeyHint))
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
            _selectedTab = GUILayout.Toolbar(_selectedTab, new[] { "Blackboard", "Story Beats", "Log" });
            GUILayout.Space(6);

            switch (_selectedTab)
            {
                case 0: DrawGenericBlackboardTab(); break;
                case 1: DrawGenericStoryBeatsTab(); break;
                case 2: DrawGenericTracesTab(); break;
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

            // Snapshot: try changes, then come back to this moment
            GUILayout.BeginVertical("box");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Take Snapshot")) TakeSnapshot();
            bool prevEnabled = GUI.enabled;
            GUI.enabled = _snapshotJson != null;
            if (GUILayout.Button("Restore Snapshot")) RestoreSnapshot();
            GUI.enabled = prevEnabled;
            if (GUILayout.Button("Reset Variables")) ResetVariables();
            GUILayout.EndHorizontal();
            GUILayout.Label(_snapshotJson != null
                ? $"<size=11><color=#CCCCCC>{_snapshotLabel}</color></size>"
                : "<size=11><color=#888888>No snapshot yet.</color></size>");
            GUILayout.Label("<size=11><color=#888888>Take a snapshot, try changes, then restore it to undo them. Restoring also returns to that point in the conversation.</color></size>");
            GUILayout.EndVertical();
            GUILayout.Space(4);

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
                bool isCurrent = dialogueManager != null && dialogueManager.IsDialogueActive && dialogueManager.Simulator != null &&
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
            if (dialogueManager != null && dialogueManager.StoryAsset != null)
            {
                dialogueManager.StartDialogue(beatNameOrId, restart: true);
            }
        }

        private void DrawGenericTracesTab()
        {
            GUILayout.Label("<b>Live Event Log:</b>");

            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(_logFilter == 0, "All", "Button")) _logFilter = 0;
            if (GUILayout.Toggle(_logFilter == 1, "Lines", "Button")) _logFilter = 1;
            if (GUILayout.Toggle(_logFilter == 2, "Choices", "Button")) _logFilter = 2;
            if (GUILayout.Toggle(_logFilter == 3, "Variables", "Button")) _logFilter = 3;
            GUILayout.EndHorizontal();

            _traceScrollPos = GUILayout.BeginScrollView(_traceScrollPos, "box");

            var shown = VisibleLogEntries();
            if (!shown.Any(e => e.Kind == LogEntryKind.Trace))
            {
                GUILayout.Label("<color=#888888>No events yet. Start a conversation to see what the story does and why.</color>");
            }

            // Newest first
            for (int i = shown.Count - 1; i >= 0; i--)
            {
                var entry = shown[i];
                if (entry.Trace == null)
                {
                    GUILayout.Label($"<color=#888888>── {entry.Separator} ──</color>");
                    continue;
                }

                var trace = entry.Trace;
                string color = trace.Type switch
                {
                    SimulatorTraceType.LineSkipped => "#FF6666",
                    SimulatorTraceType.AutoChoiceSelected => "#00FFFF",
                    SimulatorTraceType.ChoiceSelected => "#88FF88",
                    SimulatorTraceType.VariableMutated => "#FFD700",
                    _ => "#FFFFFF"
                };
                string beat = string.IsNullOrEmpty(trace.BeatName) ? "" : $"<color=#888888>{trace.BeatName} ·</color> ";

                GUILayout.BeginVertical("box");
                GUILayout.Label($"<size=10><color=#888888>{trace.Timestamp:HH:mm:ss}</color></size>  {beat}<color={color}>{trace.Message}</color>");
                if (!string.IsNullOrEmpty(trace.Reason))
                {
                    GUILayout.Label($"<color=#AAAAAA>  ↳ {trace.Reason}</color>");
                }
                GUILayout.EndVertical();
            }

            GUILayout.EndScrollView();

            if (GUILayout.Button("Clear Log"))
            {
                _log.Clear();
            }
        }

        // Entries that match the filter, plus the start and end of each conversation that has any of them, so a
        // filter does not fill the log with empty "started / ended" pairs. Markers always show.
        private List<LogEntry> VisibleLogEntries()
        {
            var visible = new List<LogEntry>();
            LogEntry? pendingStart = null;
            bool hasContent = false;

            foreach (var entry in _log)
            {
                switch (entry.Kind)
                {
                    case LogEntryKind.ConversationStarted:
                        pendingStart = entry;
                        hasContent = false;
                        break;
                    case LogEntryKind.ConversationEnded:
                        if (hasContent) visible.Add(entry);
                        pendingStart = null;
                        hasContent = false;
                        break;
                    default:
                        if (entry.Kind == LogEntryKind.Trace && !MatchesFilter(entry.Trace!)) break;
                        if (pendingStart != null)
                        {
                            visible.Add(pendingStart);
                            pendingStart = null;
                        }
                        visible.Add(entry);
                        hasContent = true;
                        break;
                }
            }
            return visible;
        }

        private bool MatchesFilter(SimulatorTraceEvent trace) => _logFilter switch
        {
            1 => trace.Type == SimulatorTraceType.LineExecuted || trace.Type == SimulatorTraceType.LineSkipped,
            2 => trace.Type == SimulatorTraceType.ChoiceSelected || trace.Type == SimulatorTraceType.AutoChoiceSelected,
            3 => trace.Type == SimulatorTraceType.VariableMutated,
            _ => true
        };
    }
}
