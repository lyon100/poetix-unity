using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Poetix.Core;
using Poetix.UI;

namespace Poetix
{
    /// <summary>
    /// Unity MonoBehaviour wrapper orchestrating dialogue simulation, event routing,
    /// type-safe blackboard variable access, and 1-line save/load persistence.
    /// </summary>
    [AddComponentMenu("Poetix/Dialogue Runner")]
    [DisallowMultipleComponent]
    public class DialogueRunner : MonoBehaviour
    {
        [Header("Story Configuration")]
        /// <summary>The compiled story asset containing dialogue graphs and blackboard variables.</summary>
        [Tooltip("The compiled story asset containing dialogue graphs and blackboard variables.")]
        public DialogueAsset? storyAsset;

        /// <summary>The human-readable name of the starting beat. Leave empty to use the story's root beat.</summary>
        [BeatPicker("storyAsset")]
        [UnityEngine.Serialization.FormerlySerializedAs("startingBeatId")]
        [Tooltip("The human-readable name of the starting beat. Leave empty to use the story's root beat.")]
        public string startingBeatName = "";

        /// <summary>If true, automatically begins conversation playback when the GameObject starts.</summary>
        [Tooltip("If true, automatically begins conversation playback when the GameObject starts.")]
        public bool playOnStart = true;

        /// <summary>If true, preserves blackboard variable state across multiple conversations.</summary>
        [Tooltip("If true, preserves blackboard variable state across multiple conversations.")]
        public bool persistBlackboardState = true;

        [Header("Cross-Scene Persistence")]
        [Tooltip("If true, this DialogueRunner persists across scene loads using DontDestroyOnLoad.")]
        [SerializeField] private bool dontDestroyOnLoad = false;

        private static List<StoryVarSnapshot>? s_globalBlackboardCache;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomainReload()
        {
            Instance = null;
            s_globalBlackboardCache = null;
        }

        /// <summary>Singleton instance of the active DialogueRunner in the scene.</summary>
        public static DialogueRunner? Instance { get; private set; }

        /// <summary>Gets the static global blackboard variable snapshot cache preserved across scene changes.</summary>
        public static IReadOnlyList<StoryVarSnapshot>? GlobalBlackboardCache => s_globalBlackboardCache;

        /// <summary>Clears the static cross-scene blackboard variable cache.</summary>
        public static void ClearGlobalBlackboardCache() => s_globalBlackboardCache = null;

        /// <summary>Gets or sets whether this GameObject persists across scene loads.</summary>
        public bool DontDestroyOnLoadEnabled { get => dontDestroyOnLoad; set => dontDestroyOnLoad = value; }

        private SceneSimulatorManager? _simulator;
        private List<StoryVarSnapshot>? _persistedBlackboard;
        private bool _pendingDialogueEnd;
        private bool _pendingAutoChoiceTransition;
        private SimLine? _currentLine;
        private bool _isDialogueActive;
        private Story? _cachedStory;
        private string? _cachedStoryPayload;

        // Core Dialogue Events
        /// <summary>Fired when dialogue conversation begins.</summary>
        public event Action? OnDialogueStarted;

        /// <summary>Fired when a new dialogue line has been prepared and evaluated for presentation.</summary>
        public event Action<SimLine>? OnLineReady;

        /// <summary>Fired when a dialogue choice is selected by its choice ID.</summary>
        public event Action<string>? OnChoiceSelected;

        /// <summary>Fired when any story variable changes value on the blackboard.</summary>
        public event Action<OnVarChangedDetails>? OnVarChanged;

        /// <summary>Fired when a line or choice condition is evaluated.</summary>
        public event Action<ConditionEval>? OnConditionEvaluated;

        /// <summary>Fired when a simulation trace event occurs (line presented, skipped, mutated).</summary>
        public event Action<SimulatorTraceEvent>? OnTrace;

        /// <summary>Fired when a diagnostic warning or error is emitted by the story engine.</summary>
        public event Action<SimulatorDiagnostic>? OnDiagnostic;

        /// <summary>Fired when the current conversation tree reaches a terminal beat or end condition.</summary>
        public event Action? OnDialogueEnded;

        /// <summary>Fired when a spoken dialogue turn is added to the conversation history backlog.</summary>
        public event Action<DialogueHistoryEntry>? OnHistoryEntryAdded;

        /// <summary>Raised after dialogue state or blackboard variables are restored or reset from a save state.</summary>
        public event Action? OnStateRestored;

        [Header("Inspector Events")]
        [Tooltip("Invoked when a dialogue conversation begins.")]
        [SerializeField] private UnityEvent onDialogueStarted = new();

        [Tooltip("Invoked when a dialogue conversation concludes.")]
        [SerializeField] private UnityEvent onDialogueEnded = new();

        [Tooltip("Invoked when a new dialogue line is prepared for presentation.")]
        [SerializeField] private UnityEvent<SimLine> onLineReady = new();

        [Tooltip("Invoked when a dialogue choice is selected by ID.")]
        [SerializeField] private UnityEvent<string> onChoiceSelected = new();

        /// <summary>Inspector UnityEvent fired when dialogue starts.</summary>
        public UnityEvent OnDialogueStartedEvent => onDialogueStarted;

        /// <summary>Inspector UnityEvent fired when dialogue ends.</summary>
        public UnityEvent OnDialogueEndedEvent => onDialogueEnded;

        /// <summary>Inspector UnityEvent fired when a line is ready.</summary>
        public UnityEvent<SimLine> OnLineReadyEvent => onLineReady;

        /// <summary>Inspector UnityEvent fired when a choice is selected.</summary>
        public UnityEvent<string> OnChoiceSelectedEvent => onChoiceSelected;

        [Header("Diagnostics & Quality Gates")]
        /// <summary>When true, narrative errors throw exceptions immediately. When false, errors log and use safe fallbacks.</summary>
        [Tooltip("When true, narrative errors (missing variables, choice starvation) throw exceptions immediately to catch bugs in development.\nWhen false, errors log to the Unity Console and use safe fallbacks so the game doesn't crash for players.")]
        public bool strictMode = false;

        /// <summary>When true, selecting a choice with an empty nextBeatId ends dialogue gracefully. Recommended for Unity game dialogue.</summary>
        [Tooltip("When true, selecting a choice with an empty nextBeatId ends dialogue gracefully.\nRecommended for Unity game dialogue where exit choices ('Goodbye', 'Leave') have no destination beat.")]
        public bool allowEmptyNextBeatIdToEndStory = true;

        /// <summary>When true, logs all diagnostic warnings and errors emitted by the story simulator to the Unity Console.</summary>
        [Tooltip("When true, logs all diagnostic warnings and errors emitted by the story simulator to the Unity Console.")]
        public bool logDiagnosticsToConsole = true;

        [Header("History & Backlog")]
        /// <summary>Maximum number of dialogue turns retained in the rolling history backlog.</summary>
        [Tooltip("Maximum number of dialogue turns retained in the rolling history backlog.")]
        public int maxHistoryCapacity = 100;

        private readonly List<DialogueHistoryEntry> _history = new();

        // Public Properties for Live Diagnostics & Inspection
        /// <summary>Gets a value indicating whether a dialogue conversation is currently playing.</summary>
        public bool IsDialogueActive => _isDialogueActive;

        /// <summary>Gets the currently active spoken line and choices.</summary>
        public SimLine? CurrentLine => _currentLine;

        /// <summary>Gets the underlying pure C# simulation engine instance.</summary>
        public SceneSimulatorManager? Simulator => _simulator;

        /// <summary>Gets the most recently evaluated condition evaluation details.</summary>
        public ConditionEval? LastConditionEval { get; private set; }

        /// <summary>Gets the rolling history of simulation trace events for developer diagnostics.</summary>
        public List<SimulatorTraceEvent> TraceHistory { get; } = new List<SimulatorTraceEvent>();

        [Header("Dialogue Presentation Views")]
        [Tooltip("Registered dialogue presentation views (e.g. StandardDialogueUI, speech bubbles, VN overlay).")]
        [SerializeField] private List<DialogueViewBase> dialogueViews = new();

        /// <summary>Gets the list of registered dialogue views.</summary>
        public List<DialogueViewBase> DialogueViews => dialogueViews;

        /// <summary>Registers a dialogue view for receiving line, choice, and lifecycle presentation events.</summary>
        public void AddDialogueView(DialogueViewBase view)
        {
            if (view != null && !dialogueViews.Contains(view))
            {
                dialogueViews.Add(view);
            }
        }

        /// <summary>Unregisters a dialogue view from receiving presentation events.</summary>
        public void RemoveDialogueView(DialogueViewBase view)
        {
            if (view != null)
            {
                dialogueViews.Remove(view);
            }
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                if (dontDestroyOnLoad)
                {
                    DontDestroyOnLoad(gameObject);
                }
            }
            else if (Instance != this)
            {
                if (dontDestroyOnLoad || Instance.dontDestroyOnLoad)
                {
                    Destroy(gameObject);
                    return;
                }
                Instance = this;
            }

            if (_persistedBlackboard == null && s_globalBlackboardCache != null)
            {
                _persistedBlackboard = new List<StoryVarSnapshot>(s_globalBlackboardCache);
            }

            InitializeBlackboardIfNeeded();
            DiscoverDialogueViewsIfNeeded();
        }

        private void DiscoverDialogueViewsIfNeeded()
        {
            if (dialogueViews == null) dialogueViews = new List<DialogueViewBase>();
            if (dialogueViews.Count == 0)
            {
                dialogueViews.AddRange(GetComponentsInChildren<DialogueViewBase>(true));
                if (dialogueViews.Count == 0)
                {
#if UNITY_2023_1_OR_NEWER
                    var foundInScene = FindObjectsByType<DialogueViewBase>(FindObjectsSortMode.None);
#else
                    var foundInScene = FindObjectsOfType<DialogueViewBase>();
#endif
                    if (foundInScene != null && foundInScene.Length > 0)
                    {
                        dialogueViews.AddRange(foundInScene);
                    }
                }
            }
        }

        private void InitializeBlackboardIfNeeded()
        {
            if (_persistedBlackboard == null && s_globalBlackboardCache != null)
            {
                _persistedBlackboard = new List<StoryVarSnapshot>(s_globalBlackboardCache);
            }

            if (_persistedBlackboard == null && storyAsset != null)
            {
                var story = GetOrParseStory();
                if (story?.Blackboard != null)
                {
                    try
                    {
                        var bb = new RuntimeBlackboard(story.Blackboard, new SimulatorOptions
                        {
                            StrictMode = strictMode,
                            AllowEmptyNextBeatIdToEndStory = allowEmptyNextBeatIdToEndStory
                        });
                        _persistedBlackboard = bb.GetSnapshots();
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[DialogueRunner] Failed to initialize blackboard from story asset: {ex.Message}");
                    }
                }
            }
        }

        private void Start()
        {
            DiscoverDialogueViewsIfNeeded();
            if (playOnStart && storyAsset != null)
            {
                StartDialogue(string.IsNullOrEmpty(startingBeatName) ? null : startingBeatName);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            if (persistBlackboardState)
            {
                if (_simulator != null)
                {
                    _persistedBlackboard = _simulator.GetCopyOfStateVars();
                }
                if (_persistedBlackboard != null)
                {
                    s_globalBlackboardCache = _persistedBlackboard;
                }
            }

            if (_simulator != null)
            {
                _simulator.OnConditionEvaluated -= HandleConditionEvaluated;
                _simulator.OnTrace -= HandleTrace;
            }
        }

        /// <summary>
        /// Sets the active story asset and starts or restarts dialogue cleanly.
        /// </summary>
        /// <param name="story">The compiled story asset containing dialogue graphs.</param>
        /// <param name="startingBeatName">Optional starting beat name. If null or empty, uses the story's root beat.</param>
        public void StartDialogue(DialogueAsset story, string? startingBeatName = null)
        {
            if (story == null) throw new ArgumentNullException(nameof(story));
            storyAsset = story;
            InvalidateStoryCache();
            StartDialogue(startingBeatName);
        }

        /// <summary>
        /// Starts or restarts dialogue using the beat name resolved by the specified starting beat provider.
        /// </summary>
        /// <param name="beatProvider">The provider resolving the starting beat name.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="beatProvider"/> is null.</exception>
        public void StartDialogue(IStartingBeatProvider beatProvider)
        {
            if (beatProvider == null) throw new ArgumentNullException(nameof(beatProvider));
            StartDialogue(beatProvider.GetStartingBeatName());
        }

        /// <summary>
        /// Starts or restarts dialogue from the specified beat name, or from the story's root beat.
        /// Preserves persisted blackboard variable state across conversations.
        /// </summary>
        public void StartDialogue(string? beatName = null)
        {
            if (storyAsset == null) throw new InvalidOperationException("StoryAsset is not assigned.");

            // Save previous state and unhook events if available
            if (_simulator != null)
            {
                if (persistBlackboardState)
                {
                    _persistedBlackboard = _simulator.GetCopyOfStateVars();
                    s_globalBlackboardCache = _persistedBlackboard;
                }
                _simulator.OnConditionEvaluated -= HandleConditionEvaluated;
                _simulator.OnTrace -= HandleTrace;
            }

            var story = GetOrParseStory();
            if (story == null) throw new InvalidOperationException("Story could not be parsed from asset payload.");

            if (string.IsNullOrEmpty(beatName))
            {
                beatName = startingBeatName;
            }

            if (string.IsNullOrEmpty(beatName))
            {
                var roots = FindRootBeats(story.Beats);
                if (roots.Count > 0)
                {
                    beatName = !string.IsNullOrWhiteSpace(roots[0].Id) ? roots[0].Id : roots[0].Name;
                }
            }

            if (string.IsNullOrWhiteSpace(beatName))
            {
                string assetName = storyAsset != null ? storyAsset.name : "unassigned";
                throw new InvalidOperationException($"Cannot start dialogue: No starting beat name was specified, and no root beat with a valid name could be found in story asset '{assetName}'. Please specify 'startingBeatName' in the DialogueRunner inspector or ensure the story has a root beat with a name.");
            }

            var options = new SimulatorOptions
            {
                StrictMode = strictMode,
                AllowEmptyNextBeatIdToEndStory = allowEmptyNextBeatIdToEndStory,
                DiagnosticLogger = HandleDiagnostic
            };

            _simulator = new SceneSimulatorManager(story, beatName, HandleVarChanged, options);
            _simulator.OnConditionEvaluated += HandleConditionEvaluated;
            _simulator.OnTrace += HandleTrace;

            // Restore persisted blackboard state so variables stay persistent across conversations!
            if (persistBlackboardState)
            {
                var bbToRestore = _persistedBlackboard ?? s_globalBlackboardCache;
                if (bbToRestore != null)
                {
                    _simulator.RestoreBlackboard(bbToRestore);
                    _persistedBlackboard = bbToRestore;
                    s_globalBlackboardCache = bbToRestore;
                }
            }

            _pendingDialogueEnd = false;
            _pendingAutoChoiceTransition = false;
            _isDialogueActive = true;

            for (int i = 0; i < dialogueViews.Count; i++)
            {
                if (dialogueViews[i] != null)
                {
                    dialogueViews[i].OnDialogueStarted();
                }
            }

            onDialogueStarted?.Invoke();
            OnDialogueStarted?.Invoke();

            try
            {
                Advance();
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("CHOICE_STARVATION") || ex.Message.Contains("No more lines in the current beat"))
            {
                var diag = new SimulatorDiagnostic(
                    DiagnosticLevel.Error,
                    $"CHOICE_STARVATION encountered in beat '{_simulator?.CurrentBeat?.Name}'.",
                    beatName: _simulator?.CurrentBeat?.Name,
                    beatId: _simulator?.CurrentBeat?.Id);
                HandleDiagnostic(diag);
                NotifyDialogueEnded();
            }
        }

        /// <summary>
        /// Selects a branching choice by its unique choice ID and advances to the next beat.
        /// </summary>
        public void SelectChoice(string choiceId)
        {
            if (!_isDialogueActive || _simulator == null || _pendingAutoChoiceTransition || _pendingDialogueEnd) return;

            OnChoiceSelected?.Invoke(choiceId);
            onChoiceSelected?.Invoke(choiceId);

            try
            {
                _simulator.GoToNextBeatAndApplyResults(choiceId);

                if (_simulator.HasEnded)
                {
                    NotifyDialogueEnded();
                    return;
                }

                Advance();
            }
            catch (KeyNotFoundException ex)
            {
                var diag = new SimulatorDiagnostic(
                    DiagnosticLevel.Error,
                    $"DESTINATION_NOT_FOUND: {ex.Message}",
                    beatName: _simulator?.CurrentBeat?.Name,
                    choiceId: choiceId,
                    beatId: _simulator?.CurrentBeat?.Id);
                HandleDiagnostic(diag);
                NotifyDialogueEnded();
                if (strictMode) throw;
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("CHOICE_STARVATION") || ex.Message.Contains("No more lines in the current beat"))
            {
                var diag = new SimulatorDiagnostic(
                    DiagnosticLevel.Error,
                    $"CHOICE_STARVATION: Beat '{_simulator?.CurrentBeat?.Name}' encountered choice starvation on choice '{choiceId}'.",
                    beatName: _simulator?.CurrentBeat?.Name,
                    choiceId: choiceId,
                    beatId: _simulator?.CurrentBeat?.Id);
                HandleDiagnostic(diag);
                NotifyDialogueEnded();
            }
        }

        /// <summary>
        /// Advances to the next line in the current beat or finishes dialogue when reaching the end.
        /// </summary>
        public void Continue()
        {
            if (!_isDialogueActive) return;

            if (_pendingDialogueEnd || (_simulator != null && _simulator.HasEnded))
            {
                NotifyDialogueEnded();
                return;
            }

            try
            {
                if (_pendingAutoChoiceTransition)
                {
                    _pendingAutoChoiceTransition = false;
                    _simulator?.GoToNextBeatAndApplyResults(null);
                    if (_simulator != null && _simulator.HasEnded)
                    {
                        NotifyDialogueEnded();
                        return;
                    }
                }

                Advance();
            }
            catch (KeyNotFoundException ex)
            {
                var diag = new SimulatorDiagnostic(
                    DiagnosticLevel.Error,
                    $"DESTINATION_NOT_FOUND: {ex.Message}",
                    beatName: _simulator?.CurrentBeat?.Name,
                    beatId: _simulator?.CurrentBeat?.Id);
                HandleDiagnostic(diag);
                NotifyDialogueEnded();
                if (strictMode) throw;
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("CHOICE_STARVATION") || ex.Message.Contains("No more lines in the current beat"))
            {
                var diag = new SimulatorDiagnostic(
                    DiagnosticLevel.Error,
                    $"Dialogue ended prematurely because choice requirements were not met or no further lines exist in beat '{_simulator?.CurrentBeat?.Name}'.",
                    beatName: _simulator?.CurrentBeat?.Name,
                    beatId: _simulator?.CurrentBeat?.Id);
                HandleDiagnostic(diag);
                NotifyDialogueEnded();
            }
        }

        /// <summary>
        /// Immediately halts active dialogue simulation, closes presentation views, and fires OnDialogueEnded.
        /// </summary>
        public void StopDialogue()
        {
            if (!_isDialogueActive && _currentLine == null) return;
            NotifyDialogueEnded();
        }

        /// <summary>
        /// Dispatches branching choices to all registered dialogue presentation views.
        /// </summary>
        public void PresentChoices(IReadOnlyList<SimChoice> choices)
        {
            for (int i = 0; i < dialogueViews.Count; i++)
            {
                if (dialogueViews[i] != null)
                {
                    dialogueViews[i].PresentChoices(choices, SelectChoice);
                }
            }
        }

        private void NotifyDialogueEnded()
        {
            if (persistBlackboardState && _simulator != null)
            {
                _persistedBlackboard = _simulator.GetCopyOfStateVars();
                s_globalBlackboardCache = _persistedBlackboard;
            }
            _pendingDialogueEnd = false;
            _pendingAutoChoiceTransition = false;
            _isDialogueActive = false;
            _currentLine = null;

            for (int i = 0; i < dialogueViews.Count; i++)
            {
                if (dialogueViews[i] != null)
                {
                    dialogueViews[i].OnDialogueEnded();
                }
            }

            onDialogueEnded?.Invoke();
            OnDialogueEnded?.Invoke();
        }


        // =========================================================================
        // DIALOGUE HISTORY & BACKLOG API
        // =========================================================================

        /// <summary>
        /// Gets a read-only snapshot of all dialogue lines recorded in the backlog.
        /// </summary>
        public IReadOnlyList<DialogueHistoryEntry> GetHistory() => _history.AsReadOnly();

        /// <summary>
        /// Clears all recorded dialogue history backlog entries.
        /// </summary>
        public void ClearHistory() => _history.Clear();

        /// <summary>
        /// Records a spoken line into the conversation history buffer, respecting maxHistoryCapacity.
        /// </summary>
        public void RecordHistoryEntry(SimLine line)
        {
            if (line == null || string.IsNullOrWhiteSpace(line.Text)) return;

            string speaker = GetCharacterName(line.CharId);
            var entry = new DialogueHistoryEntry(line.CharId, speaker, line.Text);
            _history.Add(entry);

            while (_history.Count > maxHistoryCapacity && _history.Count > 0)
            {
                _history.RemoveAt(0);
            }

            OnHistoryEntryAdded?.Invoke(entry);
        }

        // =========================================================================
        // TYPE-SAFE BLACKBOARD ACCESS API
        // =========================================================================

        /// <summary>
        /// Gets the current typed value of a blackboard variable by name or ID (e.g. "Gold", "Karma", "Sword Upgraded").
        /// </summary>
        public T GetVar<T>(string varName, T defaultValue = default!)
        {
            if (_simulator != null)
            {
                string resolvedId = _simulator.Blackboard.ResolveVarId(varName);
                if (_simulator.Blackboard.TryGetValue(resolvedId, out var sv))
                {
                    return ConvertStoryValue<T>(sv, defaultValue);
                }
            }

            if (_persistedBlackboard == null)
            {
                InitializeBlackboardIfNeeded();
            }

            if (_persistedBlackboard != null)
            {
                var match = _persistedBlackboard.Find(s => string.Equals(s.Name, varName, StringComparison.OrdinalIgnoreCase) ||
                                                           string.Equals(s.Id, varName, StringComparison.OrdinalIgnoreCase));
                if (match != null) return ConvertStoryValue<T>(match.Value, defaultValue);
            }

            if (storyAsset != null && !string.IsNullOrEmpty(storyAsset.JsonPayload))
            {
                var snapshots = GetAllVariables();
                var match = snapshots.Find(s => string.Equals(s.Name, varName, StringComparison.OrdinalIgnoreCase) ||
                                                string.Equals(s.Id, varName, StringComparison.OrdinalIgnoreCase));
                if (match != null) return ConvertStoryValue<T>(match.Value, defaultValue);
            }

            return defaultValue;
        }

        /// <summary>
        /// Sets a blackboard variable by name or ID from gameplay code. Coerces the value to the variable's declared type.
        /// </summary>
        public void SetVar(string varName, object value)
        {
            if (_simulator != null)
            {
                string resolvedId = _simulator.Blackboard.ResolveVarId(varName);
                if (_simulator.Blackboard.TryGetValue(resolvedId, out _))
                {
                    _simulator.Blackboard.SetValueRaw(resolvedId, value);
                    if (persistBlackboardState)
                    {
                        _persistedBlackboard = _simulator.GetCopyOfStateVars();
                        s_globalBlackboardCache = _persistedBlackboard;
                    }
                    return;
                }
            }

            if (_persistedBlackboard == null)
            {
                InitializeBlackboardIfNeeded();
            }

            if (_persistedBlackboard != null)
            {
                var match = _persistedBlackboard.Find(s => string.Equals(s.Name, varName, StringComparison.OrdinalIgnoreCase) ||
                                                           string.Equals(s.Id, varName, StringComparison.OrdinalIgnoreCase));
                if (match != null)
                {
                    var prev = match.Value;
                    match.Value = StoryValue.FromRaw(value, match.Type);
                    if (persistBlackboardState)
                    {
                        s_globalBlackboardCache = _persistedBlackboard;
                    }
                    OnVarChanged?.Invoke(new OnVarChangedDetails
                    {
                        Id = match.Id,
                        Name = match.Name,
                        NewValue = match.Value,
                        PrevValue = prev
                    });
                    HandleTrace(new SimulatorTraceEvent
                    {
                        Type = SimulatorTraceType.VariableMutated,
                        Message = $"Variable '{match.Name}' changed: {prev} ➔ {match.Value}",
                        Reason = "Direct SetVar / Developer tool modification"
                    });
                    return;
                }
            }

            Debug.LogWarning($"[DialogueRunner] SetVar failed: Variable '{varName}' was not found in the blackboard.");
        }

        /// <summary>
        /// Returns all current blackboard variable snapshots for inspector/debug UI display.
        /// </summary>
        public List<StoryVarSnapshot> GetAllVariables()
        {
            if (_simulator != null) return _simulator.Blackboard.GetSnapshots();
            if (_persistedBlackboard != null) return new List<StoryVarSnapshot>(_persistedBlackboard);

            var story = GetOrParseStory();
            if (story?.Blackboard != null)
            {
                try
                {
                    var bb = new RuntimeBlackboard(story.Blackboard);
                    return bb.GetSnapshots();
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[DialogueRunner] Failed to read variables from story blackboard: {ex.Message}");
                }
            }
            return new List<StoryVarSnapshot>();
        }

        /// <summary>
        /// Resolves a character ID to their configured display Name in the story asset.
        /// </summary>
        public string GetCharacterName(string charId)
        {
            if (string.IsNullOrEmpty(charId)) return "Narrator";
            if (TryGetCharacterName(charId, out var name)) return name;
            return charId;
        }

        /// <summary>
        /// Tries to resolve a character ID to their configured display Name.
        /// </summary>
        public bool TryGetCharacterName(string charId, out string displayName)
        {
            if (string.IsNullOrEmpty(charId))
            {
                displayName = "Narrator";
                return true;
            }

            var story = GetOrParseStory();
            if (story?.Characters != null)
            {
                var ch = story.Characters.Find(c => string.Equals(c.Id, charId, StringComparison.OrdinalIgnoreCase));
                if (ch != null && !string.IsNullOrEmpty(ch.Name))
                {
                    displayName = ch.Name;
                    return true;
                }
            }

            displayName = charId;
            return false;
        }

        /// <summary>
        /// Retrieves the parsed Story graph, caching it to prevent redundant JSON parsing across queries.
        /// </summary>
        public Story? GetOrParseStory()
        {
            if (storyAsset == null || string.IsNullOrEmpty(storyAsset.JsonPayload))
            {
                _cachedStory = null;
                _cachedStoryPayload = null;
                return null;
            }

            if (_cachedStory != null && string.Equals(_cachedStoryPayload, storyAsset.JsonPayload, StringComparison.Ordinal))
            {
                return _cachedStory;
            }

            try
            {
                _cachedStory = JsonParser.ParseStory(storyAsset.JsonPayload);
                _cachedStoryPayload = storyAsset.JsonPayload;
                return _cachedStory;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[DialogueRunner] Failed to parse story JSON payload: {ex.Message}");
                _cachedStory = null;
                _cachedStoryPayload = null;
                return null;
            }
        }

        /// <summary>
        /// Clears the cached parsed story graph so it will be reloaded on next access.
        /// </summary>
        public void InvalidateStoryCache()
        {
            _cachedStory = null;
            _cachedStoryPayload = null;
        }

        // =========================================================================
        // 1-LINE SAVE / LOAD STATE SERIALIZATION API
        // =========================================================================

        /// <summary>
        /// Exports the current dialogue simulation state and all blackboard variables as a JSON string for save games.
        /// </summary>
        public string ExportStateJson()
        {
            if (_simulator != null)
            {
                var dto = _simulator.ExportState();
                return JsonParser.SerializeState(dto);
            }

            var bbToExport = _persistedBlackboard ?? s_globalBlackboardCache;
            if (persistBlackboardState && bbToExport != null)
            {
                string beatId = "";
                var story = GetOrParseStory();
                if (story?.Beats != null)
                {
                    var match = story.Beats.Find(b => string.Equals(b.Name, startingBeatName, StringComparison.OrdinalIgnoreCase) ||
                                                      string.Equals(b.Id, startingBeatName, StringComparison.Ordinal));
                    if (match != null)
                    {
                        beatId = match.Id;
                    }
                    else if (string.IsNullOrEmpty(startingBeatName))
                    {
                        var roots = FindRootBeats(story.Beats);
                        if (roots.Count > 0) beatId = roots[0].Id;
                    }
                }

                var dto = new SimulatorStateDTO
                {
                    CurrentBeatId = beatId,
                    NextLineIndex = 0,
                    BlackboardState = new List<StoryVarSnapshot>(bbToExport)
                };
                return JsonParser.SerializeState(dto);
            }

            return "{}";
        }

        /// <summary>
        /// Imports and restores a previously exported save state JSON string.
        /// Restores blackboard variables, active beat position, and dispatches the restored line to dialogue views.
        /// </summary>
        public void ImportStateJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return;

            var dto = JsonParser.DeserializeState(json);
            if (dto == null) return;

            if (dto.BlackboardState != null)
            {
                _persistedBlackboard = dto.BlackboardState;
                s_globalBlackboardCache = _persistedBlackboard;
            }

            if (_simulator == null && storyAsset != null)
            {
                var story = GetOrParseStory();
                if (story != null)
                {
                    string beatName = !string.IsNullOrEmpty(dto.CurrentBeatId) ? dto.CurrentBeatId : startingBeatName;
                    if (string.IsNullOrEmpty(beatName))
                    {
                        var roots = FindRootBeats(story.Beats ?? new List<Beat>());
                        if (roots.Count > 0) beatName = !string.IsNullOrWhiteSpace(roots[0].Id) ? roots[0].Id : roots[0].Name;
                    }

                    var options = new SimulatorOptions
                    {
                        StrictMode = strictMode,
                        AllowEmptyNextBeatIdToEndStory = allowEmptyNextBeatIdToEndStory,
                        DiagnosticLogger = HandleDiagnostic
                    };
                    _simulator = new SceneSimulatorManager(story, beatName, HandleVarChanged, options);
                    _simulator.OnConditionEvaluated += HandleConditionEvaluated;
                    _simulator.OnTrace += HandleTrace;
                }
            }

            if (_simulator != null)
            {
                if (!string.IsNullOrEmpty(dto.CurrentBeatId))
                {
                    _simulator.ImportState(dto);

                    if (dto.NextLineIndex > 0)
                    {
                        var restoredLine = _simulator.ConsumeRestoredLine();
                        _currentLine = restoredLine;
                        _isDialogueActive = true;
                        _pendingDialogueEnd = false;
                        _pendingAutoChoiceTransition = false;

                        for (int i = 0; i < dialogueViews.Count; i++)
                        {
                            if (dialogueViews[i] != null) dialogueViews[i].OnDialogueStarted();
                        }
                        onDialogueStarted?.Invoke();
                        OnDialogueStarted?.Invoke();

                        if (restoredLine != null)
                        {
                            bool isSyntheticTransitionLine = string.IsNullOrEmpty(restoredLine.LineId)
                                && string.IsNullOrWhiteSpace(restoredLine.Text);

                            if (!isSyntheticTransitionLine)
                            {
                                if (!string.IsNullOrWhiteSpace(restoredLine.Text))
                                {
                                    RecordHistoryEntry(restoredLine);
                                }

                                OnLineReady?.Invoke(restoredLine);
                                onLineReady?.Invoke(restoredLine);

                                for (int i = 0; i < dialogueViews.Count; i++)
                                {
                                    if (dialogueViews[i] != null)
                                    {
                                        dialogueViews[i].PresentLine(restoredLine, Continue);
                                    }
                                }
                            }

                            if (restoredLine.IsLastLine && restoredLine.Choices != null && restoredLine.Choices.Count > 0)
                            {
                                PresentChoices(restoredLine.Choices);
                            }

                            if (restoredLine.IsLastLine)
                            {
                                if (!restoredLine.HasValidChoices && !_simulator.CurrentBeatHasAutoChoice)
                                {
                                    if (isSyntheticTransitionLine)
                                    {
                                        NotifyDialogueEnded();
                                        OnStateRestored?.Invoke();
                                        return;
                                    }
                                    _pendingDialogueEnd = true;
                                }
                                else if (_simulator.CurrentBeatHasAutoChoice)
                                {
                                    _pendingAutoChoiceTransition = true;
                                }
                            }
                        }
                    }
                    else
                    {
                        _isDialogueActive = true;
                        _pendingDialogueEnd = false;
                        _pendingAutoChoiceTransition = false;
                        for (int i = 0; i < dialogueViews.Count; i++)
                        {
                            if (dialogueViews[i] != null) dialogueViews[i].OnDialogueStarted();
                        }
                        onDialogueStarted?.Invoke();
                        OnDialogueStarted?.Invoke();
                        Advance();
                    }
                }
                else if (dto.BlackboardState != null)
                {
                    _simulator.RestoreBlackboard(dto.BlackboardState);
                }
            }

            OnStateRestored?.Invoke();
        }

        /// <summary>
        /// Resets the blackboard and clears any persisted session state.
        /// </summary>
        public void ResetState()
        {
            _persistedBlackboard = null;
            s_globalBlackboardCache = null;
            if (storyAsset != null)
            {
                StartDialogue(string.IsNullOrEmpty(startingBeatName) ? null : startingBeatName);
                OnStateRestored?.Invoke();
            }
        }

        /// <summary>
        /// Clears persisted blackboard variable state in memory without restarting active dialogue playback.
        /// </summary>
        public void ResetBlackboard()
        {
            _persistedBlackboard = null;
            s_globalBlackboardCache = null;
        }

        // =========================================================================
        // INTERNAL HELPERS
        // =========================================================================

        private void Advance()
        {
            if (_simulator == null) return;
            int autoChoiceHops = 0;
            const int maxAutoChoiceHops = 50;

            while (_isDialogueActive)
            {
                _currentLine = _simulator.GetNextLineAndApplyResults();

                if (_simulator.CurrentBeatHasAutoChoice && (_currentLine == null || string.IsNullOrWhiteSpace(_currentLine.Text)))
                {
                    autoChoiceHops++;
                    if (autoChoiceHops > maxAutoChoiceHops)
                    {
                        var diag = new SimulatorDiagnostic(
                            DiagnosticLevel.Error,
                            "AUTO_CHOICE_CYCLE_DETECTED: Exceeded 50 automatic transitions in a single step.",
                            beatName: _simulator.CurrentBeat?.Name,
                            beatId: _simulator.CurrentBeat?.Id);
                        HandleDiagnostic(diag);
                        if (strictMode)
                        {
                            throw new InvalidOperationException("AUTO_CHOICE_CYCLE_DETECTED");
                        }
                        NotifyDialogueEnded();
                        return;
                    }

                    try
                    {
                        _simulator.GoToNextBeatAndApplyResults(null);
                    }
                    catch (KeyNotFoundException ex)
                    {
                        var diag = new SimulatorDiagnostic(
                            DiagnosticLevel.Error,
                            $"Destination beat not found during auto-choice transition in beat '{_simulator?.CurrentBeat?.Name}': {ex.Message}",
                            beatName: _simulator?.CurrentBeat?.Name,
                            beatId: _simulator?.CurrentBeat?.Id);
                        HandleDiagnostic(diag);
                        NotifyDialogueEnded();
                        return;
                    }
                    catch (InvalidOperationException ex) when (ex.Message.Contains("CHOICE_STARVATION") || ex.Message.Contains("No more lines in the current beat"))
                    {
                        var diag = new SimulatorDiagnostic(
                            DiagnosticLevel.Error,
                            $"Dialogue ended in auto-choice beat '{_simulator?.CurrentBeat?.Name}': {ex.Message}",
                            beatName: _simulator?.CurrentBeat?.Name,
                            beatId: _simulator?.CurrentBeat?.Id);
                        HandleDiagnostic(diag);
                        NotifyDialogueEnded();
                        return;
                    }

                    if (_simulator.HasEnded)
                    {
                        NotifyDialogueEnded();
                        return;
                    }
                    continue;
                }

                if (_currentLine != null)
                {
                    bool isSyntheticTransitionLine = string.IsNullOrEmpty(_currentLine.LineId)
                        && string.IsNullOrWhiteSpace(_currentLine.Text);

                    if (!isSyntheticTransitionLine)
                    {
                        if (!string.IsNullOrWhiteSpace(_currentLine.Text))
                        {
                            RecordHistoryEntry(_currentLine);
                        }

                        OnLineReady?.Invoke(_currentLine);
                        onLineReady?.Invoke(_currentLine);

                        for (int i = 0; i < dialogueViews.Count; i++)
                        {
                            if (dialogueViews[i] != null)
                            {
                                dialogueViews[i].PresentLine(_currentLine, Continue);
                            }
                        }
                    }

                    if (_currentLine.IsLastLine && _currentLine.Choices != null && _currentLine.Choices.Count > 0)
                    {
                        PresentChoices(_currentLine.Choices);
                    }

                    if (_currentLine.IsLastLine)
                    {
                        if (!_currentLine.HasValidChoices && _simulator != null && !_simulator.CurrentBeatHasAutoChoice)
                        {
                            if (isSyntheticTransitionLine)
                            {
                                NotifyDialogueEnded();
                                return;
                            }
                            _pendingDialogueEnd = true;
                        }
                        else if (_simulator != null && _simulator.CurrentBeatHasAutoChoice)
                        {
                            _pendingAutoChoiceTransition = true;
                        }
                    }
                }
                break;
            }
        }

        private void HandleVarChanged(OnVarChangedDetails details)
        {
            if (persistBlackboardState && _simulator != null)
            {
                _persistedBlackboard = _simulator.GetCopyOfStateVars();
                s_globalBlackboardCache = _persistedBlackboard;
            }
            OnVarChanged?.Invoke(details);
        }

        private void HandleConditionEvaluated(ConditionEval eval)
        {
            LastConditionEval = eval;
            OnConditionEvaluated?.Invoke(eval);
        }

        private void HandleTrace(SimulatorTraceEvent trace)
        {
            if (trace == null) return;
            TraceHistory.Add(trace);
            if (TraceHistory.Count > 100) TraceHistory.RemoveAt(0);
            OnTrace?.Invoke(trace);
        }

        private void HandleDiagnostic(SimulatorDiagnostic diagnostic)
        {
            if (logDiagnosticsToConsole)
            {
                if (diagnostic.Level == DiagnosticLevel.Error)
                {
                    Debug.LogError($"[Poetix] {diagnostic}");
                }
                else if (diagnostic.Level == DiagnosticLevel.Warning)
                {
                    Debug.LogWarning($"[Poetix] {diagnostic}");
                }
                else
                {
                    Debug.Log($"[Poetix] {diagnostic}");
                }
            }

            OnDiagnostic?.Invoke(diagnostic);
        }

        private T ConvertStoryValue<T>(StoryValue sv, T defaultValue)
        {
            return StoryValue.ConvertStoryValue<T>(sv, defaultValue);
        }

        private List<Beat> FindRootBeats(List<Beat> beats)
        {
            if (beats == null) return new List<Beat>();
            var nonRootBeatIds = new HashSet<string>();
            var activeBeats = beats.FindAll(b => b != null && b.DeletedAt == null);
            foreach (var beat in activeBeats)
            {
                if (beat.Choices == null) continue;
                foreach (var choice in beat.Choices)
                {
                    if (choice != null && !string.IsNullOrEmpty(choice.NextBeatId)) nonRootBeatIds.Add(choice.NextBeatId);
                }
            }
            var rootBeats = new List<Beat>();
            foreach (var beat in activeBeats)
            {
                if (!nonRootBeatIds.Contains(beat.Id)) rootBeats.Add(beat);
            }
            return rootBeats;
        }
    }
}
