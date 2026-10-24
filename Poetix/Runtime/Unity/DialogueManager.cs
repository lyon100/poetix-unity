using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using PoetixSDK.Core;
using PoetixSDK.UI;

namespace PoetixSDK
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
        [SerializeField] private StoryAsset? storyAsset;

        /// <summary>The beat that Play When Scene Starts begins from. Leave empty to use the story's root beat.</summary>
        [BeatPicker("storyAsset")]
        [UnityEngine.Serialization.FormerlySerializedAs("startingBeatId")]
        [Tooltip("The beat that Play When Scene Starts begins from. Leave empty to use the story's root beat.")]
        [SerializeField] private string startingBeatName = "";

        /// <summary>If true, the story starts playing as soon as the scene loads, e.g. for an intro cutscene.</summary>
        [Tooltip("Start the story as soon as the scene loads, e.g. for an intro cutscene. Leave off when conversations are started by Dialogue Starters.")]
        [SerializeField] private bool playOnStart = false;

        [Header("Cross-Scene Persistence")]
        [Tooltip("Keep this object (and, on a Dialogue Box, the dialogue box itself) when a new scene loads. The new scene's " +
                 "own Dialogue Box is removed and its triggers use this one. Story variables carry over between scenes either way.")]
        [SerializeField] private bool dontDestroyOnLoad = false;

        // True when this runner is a copy in a newly loaded scene that is being replaced by a runner kept between scenes.
        private bool _isReplaced;

        // Each story's variables while the game runs, by story ID, so they carry over between conversations and scenes
        // and two stories never mix.
        private static readonly Dictionary<string, List<StoryVarSnapshot>> s_storyVariables = new(StringComparer.Ordinal);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomainReload()
        {
            Instance = null;
            s_storyVariables.Clear();
        }

        /// <summary>Singleton instance of the active DialogueManager in the scene.</summary>
        public static DialogueManager? Instance { get; private set; }

        /// <summary>
        /// Forgets every story's variables kept between conversations and scenes, so the next conversation starts from
        /// the stories' starting values. <see cref="ResetState"/> does this and also resets a conversation that is playing.
        /// </summary>
        public static void ClearGlobalBlackboardCache() => s_storyVariables.Clear();

        /// <summary>Gets or sets whether this GameObject persists across scene loads.</summary>
        public bool DontDestroyOnLoadEnabled { get => dontDestroyOnLoad; set => dontDestroyOnLoad = value; }

        private SceneSimulatorManager? _simulator;
        // The story the simulator plays, so its variables are stored under that story even after StoryAsset changes.
        private string _simulatorStoryKey = string.Empty;
        private bool _pendingDialogueEnd;
        private bool _pendingAutoChoiceTransition;
        private SimLine? _currentLine;
        private bool _isDialogueActive;

        private Story? _cachedStory;
        private string? _cachedStoryPayload;

        // Core Dialogue Events
        /// <summary>Fired when dialogue conversation begins.</summary>
        public event Action? OnDialogueStarted;

        /// <summary>
        /// Fired when the next line is ready to show: its condition passed, its results were applied and its
        /// <c>{{variables}}</c> are filled in. Lines that are skipped (empty, or their condition failed) never fire it.
        /// </summary>
        public event Action<SimLine>? OnLineReady;

        /// <summary>
        /// Fired after the last line of a beat with the beat's choices, each with its condition already checked
        /// (<see cref="SimChoice.ConditionEval"/>): hide the ones that failed, or show them locked.
        /// </summary>
        public event Action<IReadOnlyList<SimChoice>>? OnChoicesReady;

        /// <summary>Fired when the player picks a choice, before its results are applied.</summary>
        public event Action<SimChoice>? OnChoiceSelected;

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

        /// <summary>Inspector UnityEvent fired when a choice is picked, with the choice's text. Code can use <see cref="OnChoiceSelected"/> for the whole choice.</summary>
        public UnityEvent<string> OnChoicePickedEvent => onChoicePicked;

        [Header("Diagnostics & Quality Gates")]
        /// <summary>
        /// When true, story errors (missing variables, missing target beats) stop the game with an exception, so they are
        /// caught while testing. Only applies in the Unity Editor: builds always log the error and close the dialogue.
        /// </summary>
        [Tooltip("Stop the game with an exception when the story has an error (missing variable, missing target beat), so it is caught while testing.\n" +
                 "Editor only: builds always log the error and close the dialogue, so players never crash.\n" +
                 "Valid path endings (a choice with no target beat, no matching auto choice, every choice disabled) are never errors.")]
        [SerializeField] private bool strictMode = false;

        [Header("History & Backlog")]
        /// <summary>Maximum number of dialogue turns retained in the rolling history backlog.</summary>
        [Tooltip("How many past lines are kept for history and backlog screens (and the debug menu).")]
        [SerializeField] private int maxHistoryCapacity = 100;

        /// <summary>The story this Dialogue Manager plays. Changing it takes effect at the next conversation.</summary>
        public StoryAsset? StoryAsset
        {
            get => storyAsset;
            set
            {
                storyAsset = value;
                InvalidateStoryCache();
            }
        }

        /// <summary>The beat Play When Scene Starts begins from. Empty means the story's root beat.</summary>
        public string StartingBeatName { get => startingBeatName; set => startingBeatName = value ?? string.Empty; }

        /// <summary>Starts the story as soon as the scene loads, e.g. for an intro cutscene.</summary>
        public bool PlayOnStart { get => playOnStart; set => playOnStart = value; }

        /// <summary>Story errors stop the game with an exception while testing in the Editor. Builds always log the error and close the dialogue.</summary>
        public bool StrictMode { get => strictMode; set => strictMode = value; }

        /// <summary>How many past lines <see cref="GetHistory"/> keeps.</summary>
        public int MaxHistoryCapacity { get => maxHistoryCapacity; set => maxHistoryCapacity = Mathf.Max(0, value); }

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

        /// <summary>
        /// The choices waiting for the player, or an empty list while a line is showing. Useful for a dialogue UI that
        /// is turned on in the middle of a conversation.
        /// </summary>
        public IReadOnlyList<SimChoice> CurrentChoices =>
            _isDialogueActive && _currentLine != null && _currentLine.IsLastLine && _currentLine.Choices != null
                ? _currentLine.Choices
                : Array.Empty<SimChoice>();

        // The frame the current line and choices were shown in. Poetix.Continue/Choose ignore a call in that same frame,
        // so one key press handled by two scripts cannot also answer the line or choices it just brought up.
        internal int LineShownFrame { get; private set; } = -1;
        internal int ChoicesShownFrame { get; private set; } = -1;

        /// <summary>Gets the underlying pure C# simulation engine instance.</summary>
        public SceneSimulatorManager? Simulator => _simulator;

        /// <summary>Gets the most recently evaluated condition evaluation details.</summary>
        public ConditionEval? LastConditionEval { get; private set; }

        /// <summary>Gets the rolling history of simulation trace events for developer diagnostics.</summary>
        public IReadOnlyList<SimulatorTraceEvent> TraceHistory => _traceHistory;

        private readonly List<SimulatorTraceEvent> _traceHistory = new();

        /// <summary>
        /// Returns the runner a component should talk to: <paramref name="preferred"/> while it is usable, otherwise
        /// <see cref="Instance"/>. A preferred runner is unusable once destroyed, or when it is the new scene's copy that is
        /// being replaced by a runner kept between scenes.
        /// </summary>
        internal static DialogueManager? Resolve(DialogueManager? preferred)
        {
            if (preferred != null && !preferred._isReplaced) return preferred;
            return Instance != null ? Instance : null;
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

            // A manager in a newly loaded scene can start from different values than the one before it.
            if (Instance == this) Poetix.SyncWatchedVars(this);
        }

        private static string KeyOf(Story? story, StoryAsset? asset) =>
            story != null && !string.IsNullOrEmpty(story.Id) ? story.Id : asset != null ? asset.name : string.Empty;

        private string CurrentStoryKey => KeyOf(GetOrParseStory(), storyAsset);

        // The simulator, while it plays the current story as it is now: after StoryAsset changes, or the story file is
        // edited and re-imported, its values belong to the old story and are read from the store instead.
        private SceneSimulatorManager? CurrentSimulator =>
            _simulator != null && ReferenceEquals(_simulator.Story, GetOrParseStory()) ? _simulator : null;

        // The current story's variables between conversations, created from its starting values the first time.
        private List<StoryVarSnapshot>? StoredVariables()
        {
            string key = CurrentStoryKey;
            if (key.Length == 0) return null;
            if (s_storyVariables.TryGetValue(key, out var stored)) return stored;

            var story = GetOrParseStory();
            if (story?.Blackboard == null) return null;
            try
            {
                stored = new RuntimeBlackboard(story.Blackboard, new SimulatorOptions { StrictMode = IsStrict }).GetSnapshots();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Poetix] Could not read the variables of story '{StoryLabel}': {ex.Message}");
                return null;
            }
            s_storyVariables[key] = stored;
            return stored;
        }

        private void StoreSimulatorVariables()
        {
            if (_simulator == null || _simulatorStoryKey.Length == 0) return;
            s_storyVariables[_simulatorStoryKey] = _simulator.GetCopyOfStateVars();
        }

        // Gives the simulator the saved values that still fit its story (a story can change after a save or between
        // scenes): unknown variables and changed types are left out with one warning.
        private void RestoreKnownVariables(SceneSimulatorManager simulator, IEnumerable<StoryVarSnapshot>? saved)
        {
            if (saved == null) return;
            var dropped = new List<string>();
            var kept = SavedVariables.KeepKnown(simulator.GetCopyOfStateVars(), saved, dropped);
            simulator.RestoreBlackboard(kept);
            WarnDropped(dropped);
        }

        // The story's variables as it is now, with the saved values that still fit: new variables get their starting
        // values, and saved ones the story no longer has are left out with one warning.
        private List<StoryVarSnapshot>? FitToStory(IEnumerable<StoryVarSnapshot> saved)
        {
            var story = GetOrParseStory();
            if (story?.Blackboard == null) return null;
            var fitted = new RuntimeBlackboard(story.Blackboard).GetSnapshots();
            var dropped = new List<string>();
            foreach (var value in SavedVariables.KeepKnown(fitted, saved, dropped))
            {
                var target = fitted.Find(v => v.Id == value.Id);
                if (target != null) target.Value = value.Value;
            }
            WarnDropped(dropped);
            return fitted;
        }

        private void WarnDropped(List<string> dropped)
        {
            if (dropped.Count == 0) return;
            Debug.LogWarning($"[Poetix] Saved values for variables that story '{StoryLabel}' no longer has (or whose type changed) " +
                             $"were left out: {string.Join(", ", dropped)}.");
        }

        private string StoryLabel => storyAsset != null ? storyAsset.name : "(none)";

        private SceneSimulatorManager CreateSimulator(Story story, string beatName)
        {
            var options = new SimulatorOptions
            {
                StrictMode = IsStrict,
                DiagnosticLogger = HandleDiagnostic
            };
            var simulator = new SceneSimulatorManager(story, beatName, HandleVarChanged, options);
            simulator.OnConditionEvaluated += HandleConditionEvaluated;
            simulator.OnTrace += HandleTrace;
            return simulator;
        }

        private void ReleaseSimulator()
        {
            if (_simulator == null) return;
            StoreSimulatorVariables();
            _simulator.OnConditionEvaluated -= HandleConditionEvaluated;
            _simulator.OnTrace -= HandleTrace;
        }

        private void Start()
        {
            if (_isReplaced) return;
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

            ReleaseSimulator();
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

            ReleaseSimulator();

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

            _simulator = CreateSimulator(story, beatName!);
            _simulatorStoryKey = KeyOf(story, storyAsset);

            // Variables carry over from earlier conversations of this story, also in other scenes.
            if (s_storyVariables.TryGetValue(_simulatorStoryKey, out var stored)) RestoreKnownVariables(_simulator, stored);

            _pendingDialogueEnd = false;
            _pendingAutoChoiceTransition = false;
            _isDialogueActive = true;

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

            var picked = FindChoice(choiceId);
            if (picked != null)
            {
                RecordHistoryEntry(new DialogueHistoryEntry(string.Empty, string.Empty, picked.Text, null, CurrentBeatName, isChoice: true));
                OnChoiceSelected?.Invoke(picked);
                Poetix.RaiseChoicePicked(this, picked);
            }
            onChoicePicked?.Invoke(picked?.Text ?? string.Empty);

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

        private SimChoice? FindChoice(string choiceId)
        {
            var choices = _currentLine?.Choices;
            if (choices == null) return null;
            foreach (var choice in choices)
            {
                if (choice != null && string.Equals(choice.Id, choiceId, StringComparison.Ordinal)) return choice;
            }
            return null;
        }

        private string CurrentBeatName => _simulator?.CurrentBeat?.Name ?? string.Empty;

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

        private void ShowChoices(IReadOnlyList<SimChoice> choices)
        {
            ChoicesShownFrame = Time.frameCount;
            OnChoicesReady?.Invoke(choices);
            Poetix.RaiseChoicesReady(this, choices);
        }

        private void NotifyDialogueEnded()
        {
            StoreSimulatorVariables();
            _pendingDialogueEnd = false;
            _pendingAutoChoiceTransition = false;
            _isDialogueActive = false;
            _currentLine = null;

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

        // Adds a line shown to the player to the history, keeping at most maxHistoryCapacity entries.
        private void RecordHistoryEntry(SimLine line)
        {
            if (line == null || string.IsNullOrWhiteSpace(line.Text)) return;
            RecordHistoryEntry(new DialogueHistoryEntry(line.CharacterId, line.SpeakerName, line.Text, null, CurrentBeatName));
        }

        private void RecordHistoryEntry(DialogueHistoryEntry entry)
        {
            _history.Add(entry);

            while (_history.Count > maxHistoryCapacity && _history.Count > 0)
            {
                _history.RemoveAt(0);
            }

            OnHistoryEntryAdded?.Invoke(entry);
            Poetix.RaiseHistoryAdded(this, entry);
        }

        // =========================================================================
        // TYPE-SAFE BLACKBOARD ACCESS API
        // =========================================================================

        /// <summary>
        /// Gets the current typed value of a blackboard variable by name or ID (e.g. "Gold", "Karma", "Sword Upgraded"),
        /// or <paramref name="defaultValue"/> when the story has no such variable.
        /// </summary>
        public T GetVar<T>(string varName, T defaultValue = default!)
        {
            var simulator = CurrentSimulator;
            if (simulator != null)
            {
                string resolvedId = simulator.Blackboard.ResolveVarId(varName);
                return simulator.Blackboard.TryGetValue(resolvedId, out var live) ? ConvertStoryValue(live, defaultValue) : defaultValue;
            }

            var match = FindStored(varName);
            return match != null ? ConvertStoryValue(match.Value, defaultValue) : defaultValue;
        }

        /// <summary>
        /// Sets a blackboard variable by name or ID from gameplay code. Coerces the value to the variable's declared type.
        /// </summary>
        public void SetVar(string varName, object value)
        {
            var simulator = CurrentSimulator;
            if (simulator != null)
            {
                string resolvedId = simulator.Blackboard.ResolveVarId(varName);
                if (simulator.Blackboard.TryGetValue(resolvedId, out _))
                {
                    simulator.Blackboard.SetValueRaw(resolvedId, value); // stored and reported by HandleVarChanged
                    return;
                }
            }
            else
            {
                var match = FindStored(varName);
                if (match != null)
                {
                    var prev = match.Value;
                    match.Value = StoryValue.FromRaw(value, match.Type);
                    RaiseVarChanged(new OnVarChangedDetails
                    {
                        Id = match.Id,
                        Name = match.Name,
                        NewValue = match.Value,
                        PrevValue = prev
                    });
                    HandleTrace(new SimulatorTraceEvent
                    {
                        Type = SimulatorTraceType.VariableMutated,
                        Message = $"{match.Name}: {prev} → {match.Value}",
                        Reason = "Set from code or the Debug Menu"
                    });
                    return;
                }
            }

            Debug.LogWarning($"[DialogueManager] SetVar failed: Variable '{varName}' was not found in the blackboard.");
        }

        private StoryVarSnapshot? FindStored(string varName)
        {
            var stored = StoredVariables();
            return stored?.Find(s => string.Equals(s.Name, varName, StringComparison.OrdinalIgnoreCase) ||
                                     string.Equals(s.Id, varName, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Returns all current blackboard variable snapshots for inspector/debug UI display.
        /// </summary>
        public List<StoryVarSnapshot> GetAllVariables()
        {
            var simulator = CurrentSimulator;
            if (simulator != null) return simulator.Blackboard.GetSnapshots();
            return SavedVariables.Copy(StoredVariables());
        }

        /// <summary>
        /// The name of a story character, ready to show. Empty for no character and for a character the story does not
        /// have (IDs are never shown to players). A line already carries it as <see cref="SimLine.SpeakerName"/>.
        /// </summary>
        public string GetCharacterName(string characterId)
        {
            TryGetCharacterName(characterId, out var name);
            return name;
        }

        /// <summary>Gets the name of a story character. False, with an empty name, when the story has no such character.</summary>
        public bool TryGetCharacterName(string characterId, out string displayName)
        {
            string charId = characterId;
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

            displayName = string.Empty;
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
        /// Exports the story state as a JSON string for save games: every story's variables and, while a conversation
        /// is playing, its beat and line. A save made between conversations holds only the variables.
        /// </summary>
        public string ExportStateJson()
        {
            StoreSimulatorVariables();
            var state = new SavedGameState();
            foreach (var entry in s_storyVariables) state.Stories[entry.Key] = SavedVariables.Copy(entry.Value);

            if (_simulator != null && _isDialogueActive)
            {
                state.Conversation = _simulator.ExportState();
                state.Conversation.BlackboardState = new List<StoryVarSnapshot>(); // the variables are in Stories
                state.ConversationStoryId = _simulatorStoryKey;
            }
            return JsonParser.SerializeGameState(state);
        }

        /// <summary>
        /// Restores a save made with <see cref="ExportStateJson"/>: every story's variables and, when it was made during a
        /// conversation of this Dialogue Manager's story, that conversation at the saved line. Loading a save made between
        /// conversations ends any conversation that is playing. A save made before the story changed still loads: values
        /// of variables the story no longer has are left out, and a conversation whose beat is gone is not resumed.
        /// </summary>
        public void ImportStateJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return;

            SavedGameState state;
            try
            {
                state = JsonParser.DeserializeGameState(json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Poetix] LoadState: the text is not a Poetix save ({ex.Message}). Nothing was loaded.");
                return;
            }

            if (state.FormatVersion > SavedGameState.CurrentFormatVersion)
            {
                Debug.LogWarning($"[Poetix] LoadState: this save was made by a newer version of the Poetix SDK " +
                                 $"(format {state.FormatVersion}); loading what this version understands.");
            }

            if (_isDialogueActive) StopDialogue();
            s_storyVariables.Clear();
            foreach (var entry in state.Stories)
            {
                if (!string.IsNullOrEmpty(entry.Key)) s_storyVariables[entry.Key] = SavedVariables.Copy(entry.Value);
            }
            // This story may have changed since the save; other stories are fitted when they next play.
            string currentKey = CurrentStoryKey;
            if (s_storyVariables.TryGetValue(currentKey, out var savedHere))
            {
                var fitted = FitToStory(savedHere);
                if (fitted != null) s_storyVariables[currentKey] = fitted;
            }

            var simulator = CurrentSimulator;
            if (simulator != null) ResetToStored(simulator);

            var conversation = state.Conversation;
            if (conversation != null && !string.IsNullOrEmpty(conversation.CurrentBeatId))
            {
                if (state.ConversationStoryId != CurrentStoryKey)
                {
                    Debug.LogWarning("[Poetix] LoadState: the saved conversation belongs to another story than this Dialogue Manager's, " +
                                     "so only the variables were loaded.");
                }
                else
                {
                    ResumeConversation(conversation);
                }
            }

            RaiseStateRestored();
        }

        // The simulator's variables become the stored ones for its story (its starting values where nothing is stored).
        private void ResetToStored(SceneSimulatorManager simulator)
        {
            var story = simulator.Story;
            if (story?.Blackboard != null) simulator.RestoreBlackboard(new RuntimeBlackboard(story.Blackboard).GetSnapshots());
            if (s_storyVariables.TryGetValue(_simulatorStoryKey, out var stored)) RestoreKnownVariables(simulator, stored);
        }

        private void ResumeConversation(SimulatorStateDTO conversation)
        {
            var story = GetOrParseStory();
            var beat = story?.Beats?.Find(b => b != null && b.DeletedAt == null && b.Id == conversation.CurrentBeatId);
            int lineCount = beat?.Lines?.Count ?? 0;
            if (story == null || beat == null || conversation.NextLineIndex < 0 || conversation.NextLineIndex > Math.Max(1, lineCount))
            {
                Debug.LogWarning("[Poetix] LoadState: the saved point in the conversation is no longer in the story (its beat was " +
                                 "deleted or shortened), so the variables were loaded but the conversation was not resumed.");
                return;
            }

            ReleaseSimulator();
            _simulator = CreateSimulator(story, beat.Id);
            _simulatorStoryKey = CurrentStoryKey;
            ResetToStored(_simulator);
            conversation.BlackboardState = _simulator.GetCopyOfStateVars();
            _simulator.ImportState(conversation);

            if (conversation.NextLineIndex > 0)
            {
                var restoredLine = _simulator.ConsumeRestoredLine();
                _currentLine = restoredLine;
                _isDialogueActive = true;
                _pendingDialogueEnd = false;
                _pendingAutoChoiceTransition = false;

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

                        LineShownFrame = Time.frameCount;
                        OnLineReady?.Invoke(restoredLine);
                        Poetix.RaiseLineReady(this, restoredLine);
                        onLineShown?.Invoke(restoredLine.Text);
                    }

                    if (restoredLine.IsLastLine && restoredLine.Choices != null && restoredLine.Choices.Count > 0)
                    {
                        ShowChoices(restoredLine.Choices);
                    }

                    if (restoredLine.IsLastLine)
                    {
                        if (!restoredLine.HasValidChoices && !_simulator.CurrentBeatHasAutoChoice)
                        {
                            if (isSyntheticTransitionLine)
                            {
                                NotifyDialogueEnded();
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
                onDialogueStarted?.Invoke();
                OnDialogueStarted?.Invoke();
                DialogueState.RaiseStarted();
                RunGuarded(Advance);
            }
        }

        /// <summary>
        /// Starts a new game: ends any conversation and sets every variable of every story back to its starting value.
        /// Does not start a conversation.
        /// </summary>
        public void ResetState()
        {
            if (_isDialogueActive) StopDialogue();
            s_storyVariables.Clear();
            var simulator = CurrentSimulator;
            if (simulator != null) ResetToStored(simulator);
            Poetix.SyncWatchedVars(this);
            RaiseStateRestored();
        }

        /// <summary>
        /// Sets this story's variables back to their starting values. A conversation that is playing keeps playing with
        /// the reset values. Other stories keep theirs; <see cref="ResetState"/> resets every story for a new game.
        /// </summary>
        public void ResetBlackboard()
        {
            s_storyVariables.Remove(CurrentStoryKey);
            var simulator = CurrentSimulator;
            if (simulator != null) ResetToStored(simulator);
            Poetix.SyncWatchedVars(this);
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

                        LineShownFrame = Time.frameCount;
                        OnLineReady?.Invoke(_currentLine);
                        Poetix.RaiseLineReady(this, _currentLine);
                        onLineShown?.Invoke(_currentLine.Text);
                    }

                    if (_currentLine.IsLastLine && _currentLine.Choices != null && _currentLine.Choices.Count > 0)
                    {
                        ShowChoices(_currentLine.Choices);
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
            StoreSimulatorVariables();
            RaiseVarChanged(details);
        }

        private void RaiseVarChanged(OnVarChangedDetails details)
        {
            OnVarChanged?.Invoke(details);
            Poetix.RaiseVarChanged(this, details);
        }

        private void RaiseStateRestored()
        {
            OnStateRestored?.Invoke();
            Poetix.SyncWatchedVars(this);
        }

        private void HandleConditionEvaluated(ConditionEval eval)
        {
            LastConditionEval = eval;
            OnConditionEvaluated?.Invoke(eval);
        }

        private void HandleTrace(SimulatorTraceEvent trace)
        {
            if (trace == null) return;
            _traceHistory.Add(trace);
            if (_traceHistory.Count > 100) _traceHistory.RemoveAt(0);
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
