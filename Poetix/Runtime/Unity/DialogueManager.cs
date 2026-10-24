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
    [AddComponentMenu("Poetix/Dialogue Manager")]
    [DisallowMultipleComponent]
    public class DialogueManager : MonoBehaviour
    {
        [Header("Story Configuration")]
        /// <summary>The story this runner plays. A Dialogue Starter can name a different story, which takes priority.</summary>
        [Tooltip("The story this Dialogue Manager plays. A Dialogue Starter can name a different story, which takes priority.")]
        public StoryAsset? storyAsset;

        /// <summary>The beat that Play When Scene Starts begins from. Leave empty to use the story's root beat.</summary>
        [BeatPicker("storyAsset")]
        [UnityEngine.Serialization.FormerlySerializedAs("startingBeatId")]
        [Tooltip("The beat that Play When Scene Starts begins from. Leave empty to use the story's root beat.")]
        public string startingBeatName = "";

        /// <summary>If true, the story starts playing as soon as the scene loads, e.g. for an intro cutscene.</summary>
        [Tooltip("Start the story as soon as the scene loads, e.g. for an intro cutscene. Leave off when conversations are started by Dialogue Starters.")]
        public bool playOnStart = false;

        /// <summary>
        /// If true (the default), story variables carry over between conversations and scenes. To start a new game,
        /// call <see cref="ResetBlackboard"/> instead of turning this off.
        /// </summary>
        [Tooltip("Story variables carry over between conversations and scenes. Use ResetBlackboard() to start a new game.")]
        public bool persistBlackboardState = true;

        [Header("Cross-Scene Persistence")]
        [Tooltip("Keep this object (and, on a Dialogue Box, the dialogue box itself) when a new scene loads. The new scene's " +
                 "own Dialogue Box is removed and its triggers use this one. Story variables carry over between scenes either way.")]
        [SerializeField] private bool dontDestroyOnLoad = false;

        // True when this runner is a copy in a newly loaded scene that is being replaced by a runner kept between scenes.
        private bool _isReplaced;

        private static List<StoryVarSnapshot>? s_globalBlackboardCache;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomainReload()
        {
            Instance = null;
            s_globalBlackboardCache = null;
        }

        /// <summary>Singleton instance of the active DialogueManager in the scene.</summary>
        public static DialogueManager? Instance { get; private set; }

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

        // Incremented each time a line or a set of choices is sent to the views. The callbacks handed to views
        // capture the value, so when several views (or repeated input) answer the same line, only the first
        // answer advances the story and the rest are ignored.
        private int _lineVersion;
        private int _choiceVersion;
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
        [Tooltip("Invoked when a conversation begins.")]
        [SerializeField] private UnityEvent onDialogueStarted = new();

        [Tooltip("Invoked when a conversation ends.")]
        [SerializeField] private UnityEvent onDialogueEnded = new();

        [Tooltip("Invoked for every line shown, with the line's text. Methods that take no value (e.g. AudioSource.Play) work too.")]
        [SerializeField] private UnityEvent<string> onLineShown = new();

        [Tooltip("Invoked when the player picks a choice, with the choice's text as shown. Methods that take no value work too.")]
        [SerializeField] private UnityEvent<string> onChoicePicked = new();

        /// <summary>Inspector UnityEvent fired when dialogue starts.</summary>
        public UnityEvent OnDialogueStartedEvent => onDialogueStarted;

        /// <summary>Inspector UnityEvent fired when dialogue ends.</summary>
        public UnityEvent OnDialogueEndedEvent => onDialogueEnded;

        /// <summary>Inspector UnityEvent fired for every line shown, with the line's text. Code can use <see cref="OnLineReady"/> for the full line.</summary>
        public UnityEvent<string> OnLineShownEvent => onLineShown;

        /// <summary>Inspector UnityEvent fired when a choice is picked, with the choice's text. Code can use <see cref="OnChoiceSelected"/> for its ID.</summary>
        public UnityEvent<string> OnChoicePickedEvent => onChoicePicked;

        [Header("Diagnostics & Quality Gates")]
        /// <summary>
        /// When true, story errors (missing variables, missing target beats) stop the game with an exception, so they are
        /// caught while testing. Only applies in the Unity Editor: builds always log the error and close the dialogue.
        /// </summary>
        [Tooltip("Stop the game with an exception when the story has an error (missing variable, missing target beat), so it is caught while testing.\n" +
                 "Editor only: builds always log the error and close the dialogue, so players never crash.\n" +
                 "Valid path endings (a choice with no target beat, no matching auto choice, every choice disabled) are never errors.")]
        public bool strictMode = false;

        /// <summary>No longer used: story errors and warnings are always logged. Subscribe to <see cref="OnDiagnostic"/> for custom handling.</summary>
        [Obsolete("Story errors and warnings are always logged. Subscribe to OnDiagnostic for custom handling.")]
        [HideInInspector]
        public bool logDiagnosticsToConsole = true;

        [Header("History & Backlog")]
        /// <summary>Maximum number of dialogue turns retained in the rolling history backlog.</summary>
        [Tooltip("How many past lines are kept for history and backlog screens (and the debug menu).")]
        public int maxHistoryCapacity = 100;

        /// <summary>
        /// Whether story errors throw. <see cref="strictMode"/> only takes effect in the Unity Editor.
        /// </summary>
        public bool IsStrict => strictMode && Application.isEditor;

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
        [Tooltip("Dialogue boxes that show this story's lines. Dialogue boxes connect themselves, so this is normally left empty.")]
        [SerializeField] private List<DialogueViewBase> dialogueViews = new();

        /// <summary>Gets the list of registered dialogue views.</summary>
        public List<DialogueViewBase> DialogueViews => dialogueViews;

        /// <summary>
        /// Returns the runner a component should talk to: <paramref name="preferred"/> while it is usable, otherwise
        /// <see cref="Instance"/>. A preferred runner is unusable once destroyed, or when it is the new scene's copy that is
        /// being replaced by a runner kept between scenes.
        /// </summary>
        public static DialogueManager? Resolve(DialogueManager? preferred)
        {
            if (preferred != null && !preferred._isReplaced) return preferred;
            return Instance != null ? Instance : null;
        }

        /// <summary>
        /// Registers a dialogue view for receiving line, choice, and lifecycle presentation events. A view added while a
        /// conversation is playing (e.g. a dialogue box in a newly loaded scene) is shown the current line and choices.
        /// </summary>
        public void AddDialogueView(DialogueViewBase view)
        {
            if (view != null && !dialogueViews.Contains(view))
            {
                dialogueViews.Add(view);
                if (_isDialogueActive && Application.isPlaying)
                {
                    CatchUpView(view);
                }
            }
        }

        private void CatchUpView(DialogueViewBase view)
        {
            view.OnDialogueStarted();
            if (_currentLine == null) return;

            bool isSyntheticTransitionLine = string.IsNullOrEmpty(_currentLine.LineId) && string.IsNullOrWhiteSpace(_currentLine.Text);
            if (!isSyntheticTransitionLine)
            {
                // Share the current line's callback so whichever view answers first advances the story.
                view.PresentLine(_currentLine, LineContinueCallback(_lineVersion));
            }

            if (_currentLine.IsLastLine && _currentLine.Choices != null && _currentLine.Choices.Count > 0)
            {
                view.PresentChoices(_currentLine.Choices, ChoiceCallback(_choiceVersion));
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
                    // Destroy is deferred to the end of the frame, so components in this scene could still pick this copy
                    // up in Start; Resolve() redirects them to the runner that is kept.
                    _isReplaced = true;
                    Destroy(gameObject);
                    return;
                }
                Instance = this;
            }

            DialogueState.Register(this);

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
#if UNITY_6000_6_OR_NEWER
                    var foundInScene = FindObjectsByType<DialogueViewBase>();
#elif UNITY_2023_1_OR_NEWER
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
                            StrictMode = IsStrict
                        });
                        _persistedBlackboard = bb.GetSnapshots();
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[DialogueManager] Failed to initialize blackboard from story asset: {ex.Message}");
                    }
                }
            }
        }

        private void Start()
        {
            if (_isReplaced) return;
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

            // Game code that paused itself on DialogueState.Started must not wait forever for a conversation that is gone.
            DialogueState.Unregister(this);
            if (_isDialogueActive)
            {
                _isDialogueActive = false;
                DialogueState.RaiseEnded();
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
        /// Sets the active story asset and starts dialogue. Does nothing while a conversation is playing, unless
        /// <paramref name="restart"/> is true.
        /// </summary>
        /// <param name="story">The compiled story asset containing dialogue graphs.</param>
        /// <param name="startingBeatName">Optional starting beat name. If null or empty, uses the story's root beat.</param>
        /// <param name="restart">True replaces a conversation that is already playing.</param>
        /// <returns>True when the conversation started; false when one was already playing.</returns>
        public bool StartDialogue(StoryAsset story, string? startingBeatName = null, bool restart = false)
        {
            if (story == null) throw new ArgumentNullException(nameof(story));
            if (_isDialogueActive && !restart) return false;
            storyAsset = story;
            InvalidateStoryCache();
            return StartDialogue(startingBeatName, restart);
        }

        /// <summary>
        /// Starts dialogue using the beat name resolved by the specified starting beat provider. Does nothing while a
        /// conversation is playing, unless <paramref name="restart"/> is true.
        /// </summary>
        /// <param name="beatProvider">The provider resolving the starting beat name.</param>
        /// <param name="restart">True replaces a conversation that is already playing.</param>
        /// <returns>True when the conversation started; false when one was already playing.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="beatProvider"/> is null.</exception>
        public bool StartDialogue(IStartingBeatProvider beatProvider, bool restart = false)
        {
            if (beatProvider == null) throw new ArgumentNullException(nameof(beatProvider));
            return StartDialogue(beatProvider.GetStartingBeatName(), restart);
        }

        /// <summary>
        /// Starts dialogue from the specified beat name, or from the story's root beat when none is given.
        /// (<see cref="startingBeatName"/> is only used by Play When Scene Starts.)
        /// Preserves persisted blackboard variable state across conversations.
        /// Does nothing while a conversation is playing, so a second interact press cannot restart it; pass
        /// <paramref name="restart"/> = true to replace the current conversation on purpose.
        /// </summary>
        /// <returns>True when the conversation started; false when one was already playing.</returns>
        public bool StartDialogue(string? beatName = null, bool restart = false)
        {
            if (_isDialogueActive && !restart) return false;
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
                var roots = SceneSimulatorManager.FindRootBeats(story.Beats);
                if (roots.Count > 0)
                {
                    beatName = !string.IsNullOrWhiteSpace(roots[0].Id) ? roots[0].Id : roots[0].Name;
                }
            }

            if (string.IsNullOrWhiteSpace(beatName))
            {
                string assetName = storyAsset != null ? storyAsset.name : "unassigned";
                throw new InvalidOperationException($"Cannot start dialogue: no starting beat was specified, and story '{assetName}' has no root beat (every beat is reached by a choice, so the story has no clear beginning). Choose a starting beat on the Dialogue Starter or Dialogue Manager.");
            }

            var options = new SimulatorOptions
            {
                StrictMode = IsStrict,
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
            DialogueState.RaiseStarted();

            RunGuarded(Advance);
            return true;
        }

        /// <summary>
        /// Selects a branching choice by its unique choice ID and advances to the next beat.
        /// </summary>
        public void SelectChoice(string choiceId)
        {
            if (!_isDialogueActive || _simulator == null || _pendingAutoChoiceTransition || _pendingDialogueEnd) return;

            OnChoiceSelected?.Invoke(choiceId);
            onChoicePicked?.Invoke(FindChoiceText(choiceId));

            SceneSimulatorManager simulator = _simulator;
            RunGuarded(() =>
            {
                // A choice with no target beat ends the path after applying its results.
                simulator.GoToNextBeatAndApplyResults(choiceId);
                if (simulator.HasEnded)
                {
                    NotifyDialogueEnded();
                    return;
                }

                Advance();
            }, choiceId);
        }

        private string FindChoiceText(string choiceId)
        {
            var choices = _currentLine?.Choices;
            if (choices == null) return string.Empty;
            foreach (var choice in choices)
            {
                if (choice != null && string.Equals(choice.Id, choiceId, StringComparison.Ordinal)) return choice.Text;
            }
            return string.Empty;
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

            // Waiting for the player to pick one of the presented choices.
            if (!_pendingAutoChoiceTransition && _currentLine != null && _currentLine.IsLastLine && _currentLine.HasValidChoices)
            {
                return;
            }

            RunGuarded(() =>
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
            });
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
            var onChoiceSelected = CreateChoiceCallback();
            for (int i = 0; i < dialogueViews.Count; i++)
            {
                if (dialogueViews[i] != null)
                {
                    dialogueViews[i].PresentChoices(choices, onChoiceSelected);
                }
            }
        }

        /// <summary>Creates a continue callback that only works once, and only while its line is still current.</summary>
        private Action CreateLineContinueCallback() => LineContinueCallback(++_lineVersion);

        private Action LineContinueCallback(int version)
        {
            return () =>
            {
                if (version != _lineVersion) return;
                // Invalidate before continuing so a second view answering the same line is ignored.
                _lineVersion++;
                var lineBefore = _currentLine;
                Continue();
                // Nothing happened (e.g. still waiting for a choice): keep this callback usable.
                if (_isDialogueActive && ReferenceEquals(_currentLine, lineBefore) && _lineVersion == version + 1)
                {
                    _lineVersion = version;
                }
            };
        }

        /// <summary>Creates a choice callback that only works once, and only while its choices are still current.</summary>
        private Action<string> CreateChoiceCallback() => ChoiceCallback(++_choiceVersion);

        private Action<string> ChoiceCallback(int version)
        {
            return choiceId =>
            {
                if (version != _choiceVersion) return;
                _choiceVersion++;
                var lineBefore = _currentLine;
                SelectChoice(choiceId);
                if (_isDialogueActive && ReferenceEquals(_currentLine, lineBefore) && _choiceVersion == version + 1)
                {
                    _choiceVersion = version;
                }
            };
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
            DialogueState.RaiseEnded();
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

            Debug.LogWarning($"[DialogueManager] SetVar failed: Variable '{varName}' was not found in the blackboard.");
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
                    Debug.LogWarning($"[DialogueManager] Failed to read variables from story blackboard: {ex.Message}");
                }
            }
            return new List<StoryVarSnapshot>();
        }

        /// <summary>
        /// Resolves a character ID to their configured display Name in the story asset.
        /// Returns an empty string for lines with no speaker.
        /// </summary>
        public string GetCharacterName(string charId)
        {
            if (string.IsNullOrEmpty(charId)) return string.Empty;
            if (TryGetCharacterName(charId, out var name)) return name;
            return charId;
        }

        /// <summary>
        /// Tries to resolve a character ID to their configured display Name.
        /// Returns false for lines with no speaker.
        /// </summary>
        public bool TryGetCharacterName(string charId, out string displayName)
        {
            if (string.IsNullOrEmpty(charId))
            {
                displayName = string.Empty;
                return false;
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
                Debug.LogWarning($"[DialogueManager] Failed to parse story JSON payload: {ex.Message}");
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
                        var roots = SceneSimulatorManager.FindRootBeats(story.Beats);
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
                        var roots = SceneSimulatorManager.FindRootBeats(story.Beats);
                        if (roots.Count > 0) beatName = !string.IsNullOrWhiteSpace(roots[0].Id) ? roots[0].Id : roots[0].Name;
                    }

                    var options = new SimulatorOptions
                    {
                        StrictMode = IsStrict,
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
                        DialogueState.RaiseStarted();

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
                                onLineShown?.Invoke(restoredLine.Text);

                                var onRestoredContinue = CreateLineContinueCallback();
                                for (int i = 0; i < dialogueViews.Count; i++)
                                {
                                    if (dialogueViews[i] != null)
                                    {
                                        dialogueViews[i].PresentLine(restoredLine, onRestoredContinue);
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
                        DialogueState.RaiseStarted();
                        RunGuarded(Advance);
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
                StartDialogue(string.IsNullOrEmpty(startingBeatName) ? null : startingBeatName, restart: true);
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
                        throw new InvalidOperationException($"AUTO_CHOICE_CYCLE_DETECTED: Exceeded {maxAutoChoiceHops} automatic transitions in a single step.");
                    }

                    // An auto choice with no target, or no matching auto choice, ends the path.
                    _simulator.GoToNextBeatAndApplyResults(null);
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
                        onLineShown?.Invoke(_currentLine.Text);

                        var onContinue = CreateLineContinueCallback();
                        for (int i = 0; i < dialogueViews.Count; i++)
                        {
                            if (dialogueViews[i] != null)
                            {
                                dialogueViews[i].PresentLine(_currentLine, onContinue);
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

        /// <summary>
        /// Runs a playback step, closing the dialogue instead of crashing the game when the story data is broken
        /// (matching the Poetix Web App player). Rethrows when <see cref="IsStrict"/>.
        /// </summary>
        private void RunGuarded(Action step, string? choiceId = null)
        {
            try
            {
                step();
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is KeyNotFoundException || ex is ArgumentException || ex is FormatException)
            {
                HandleDiagnostic(new SimulatorDiagnostic(
                    DiagnosticLevel.Error,
                    $"Dialogue stopped because of an error: {ex.Message}",
                    beatName: _simulator?.CurrentBeat?.Name,
                    choiceId: choiceId,
                    beatId: _simulator?.CurrentBeat?.Id));
                NotifyDialogueEnded();
                if (IsStrict) throw;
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

        // Story diagnostics are always logged: they are bugs in the story, and hiding them makes broken paths fail silently.
        private void HandleDiagnostic(SimulatorDiagnostic diagnostic)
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

            OnDiagnostic?.Invoke(diagnostic);
        }

        private T ConvertStoryValue<T>(StoryValue sv, T defaultValue)
        {
            return StoryValue.ConvertStoryValue<T>(sv, defaultValue);
        }

#if UNITY_EDITOR
        // Called when the component is added in the Editor: a project with a single story gets it assigned automatically.
        private void Reset()
        {
            if (storyAsset != null) return;
            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:StoryAsset");
            if (guids.Length == 1)
            {
                storyAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<StoryAsset>(UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]));
            }
        }

        // On a Dialogue Box, the box's Inspector shows these settings, so this component is hidden to avoid showing them twice.
        private void OnValidate()
        {
            bool hide = GetComponent<DialogueBox>() != null;
            var flags = hide ? hideFlags | HideFlags.HideInInspector : hideFlags & ~HideFlags.HideInInspector;
            if (flags != hideFlags) hideFlags = flags;
        }
#endif
    }
}
