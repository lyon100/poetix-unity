using System;
using System.Collections.Generic;
using UnityEngine;
using DialogueSystem.Core;

namespace DialogueSystem
{
    /// <summary>
    /// Unity MonoBehaviour wrapper orchestrating dialogue simulation, event routing,
    /// type-safe blackboard variable access, and 1-line save/load persistence.
    /// </summary>
    public class DialogueRunner : MonoBehaviour
    {
        [Header("Story Configuration")]
        public DialogueAsset storyAsset;
        [BeatPicker("storyAsset")]
        public string startingBeatId = "";
        public bool playOnStart = true;
        public bool persistBlackboardState = true;

        [Header("Debug UI")]
        public bool showDebugUI = false;

        private SceneSimulatorManager _simulator;
        private List<StoryVarSnapshot> _persistedBlackboard;
        private bool _pendingDialogueEnd;
        private bool _pendingAutoChoiceTransition;
        private SimLine _currentLine;
        private bool _isDialogueActive;
        private Story _cachedStory;
        private string _cachedStoryPayload;

        // Core Dialogue Events
        public event Action<SimLine> OnLineReady;
        public event Action<OnVarChangedDetails> OnVarChanged;
        public event Action<ConditionEval> OnConditionEvaluated;
        public event Action<SimulatorTraceEvent> OnTrace;
        public event Action OnDialogueEnded;
        public event Action<string, string[]> OnCommandExecuted;
        public event Action<DialogueHistoryEntry> OnHistoryEntryAdded;

        [Header("History & Backlog")]
        [Tooltip("Maximum number of dialogue turns retained in the rolling history backlog.")]
        public int maxHistoryCapacity = 100;

        private readonly List<DialogueHistoryEntry> _history = new();
        private readonly Dictionary<string, Action<string[]>> _commandHandlers = new(StringComparer.OrdinalIgnoreCase);

        // Public Properties for Live Diagnostics & Inspection
        public bool IsDialogueActive => _isDialogueActive;
        public SimLine CurrentLine => _currentLine;
        public SceneSimulatorManager Simulator => _simulator;
        public ConditionEval LastConditionEval { get; private set; }
        public List<SimulatorTraceEvent> TraceHistory { get; } = new List<SimulatorTraceEvent>();

        private void Start()
        {
            if (playOnStart && storyAsset != null)
            {
                StartDialogue(string.IsNullOrEmpty(startingBeatId) ? null : startingBeatId);
            }
        }

        /// <summary>
        /// Starts or restarts dialogue from the specified beat ID, or from the story's root beat.
        /// Preserves persisted blackboard variable state across conversations.
        /// </summary>
        public void StartDialogue(string beatId = null)
        {
            if (storyAsset == null) throw new InvalidOperationException("StoryAsset is not assigned.");

            // Save previous state if available
            if (_simulator != null && persistBlackboardState)
            {
                _persistedBlackboard = _simulator.GetCopyOfStateVars();
            }

            var story = GetOrParseStory();
            if (story == null) throw new InvalidOperationException("Story could not be parsed from asset payload.");
            
            if (string.IsNullOrEmpty(beatId))
            {
                var roots = FindRootBeats(story.Beats);
                if (roots.Count > 0) beatId = roots[0].Id;
            }

            _simulator = new SceneSimulatorManager(story, story.Beats, beatId, HandleVarChanged);
            _simulator.OnConditionEvaluated += HandleConditionEvaluated;
            _simulator.OnTrace += HandleTrace;
            
            // Restore persisted blackboard state so variables stay persistent across conversations!
            if (persistBlackboardState && _persistedBlackboard != null)
            {
                _simulator.RestoreBlackboard(_persistedBlackboard);
            }

            _pendingDialogueEnd = false;
            _pendingAutoChoiceTransition = false;
            _isDialogueActive = true;
            
            Advance();
        }

        /// <summary>
        /// Selects a branching choice by its unique choice ID and advances to the next beat.
        /// </summary>
        public void SelectChoice(string choiceId)
        {
            if (!_isDialogueActive || _pendingAutoChoiceTransition || _pendingDialogueEnd) return;
            
            _simulator.GoToNextBeatAndApplyResults(choiceId);

            if (_simulator.HasEnded)
            {
                if (persistBlackboardState && _simulator != null)
                {
                    _persistedBlackboard = _simulator.GetCopyOfStateVars();
                }
                _isDialogueActive = false;
                _currentLine = null;
                OnDialogueEnded?.Invoke();
                return;
            }

            Advance();
        }

        /// <summary>
        /// Advances to the next line in the current beat or finishes dialogue when reaching the end.
        /// </summary>
        public void Continue()
        {
            if (!_isDialogueActive) return;

            if (_pendingDialogueEnd || (_simulator != null && _simulator.HasEnded))
            {
                if (persistBlackboardState && _simulator != null)
                {
                    _persistedBlackboard = _simulator.GetCopyOfStateVars();
                }
                _pendingDialogueEnd = false;
                _isDialogueActive = false;
                _currentLine = null;
                OnDialogueEnded?.Invoke();
                return;
            }

            if (_pendingAutoChoiceTransition)
            {
                _pendingAutoChoiceTransition = false;
                _simulator.GoToNextBeatAndApplyResults(null);
                Advance();
                return;
            }

            Advance();
        }

        // =========================================================================
        // NARRATIVE COMMAND DISPATCH API
        // =========================================================================

        /// <summary>
        /// Registers a callback handler for a narrative command (e.g. &lt;&lt;give_gold 50&gt;&gt;).
        /// Command names are case-insensitive.
        /// </summary>
        public void RegisterCommandHandler(string commandName, Action<string[]> handler)
        {
            if (string.IsNullOrWhiteSpace(commandName)) throw new ArgumentException("Command name cannot be null or empty.", nameof(commandName));
            _commandHandlers[commandName] = handler ?? throw new ArgumentNullException(nameof(handler));
        }

        /// <summary>
        /// Unregisters a previously registered narrative command handler.
        /// </summary>
        public bool UnregisterCommandHandler(string commandName)
        {
            if (string.IsNullOrWhiteSpace(commandName)) return false;
            return _commandHandlers.Remove(commandName);
        }

        /// <summary>
        /// Executes a command by name and arguments directly, invoking registered handlers and OnCommandExecuted.
        /// </summary>
        public void ExecuteCommand(string commandName, params string[] args)
        {
            if (string.IsNullOrWhiteSpace(commandName)) return;
            args ??= Array.Empty<string>();

            if (_commandHandlers.TryGetValue(commandName, out var handler))
            {
                try
                {
                    handler.Invoke(args);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[DialogueRunner] Error executing command '{commandName}': {ex.Message}");
                }
            }

            OnCommandExecuted?.Invoke(commandName, args);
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
        /// Gets the current typed value of a blackboard variable by name (e.g. "Gold", "Karma", "Sword Upgraded").
        /// </summary>
        public T GetVar<T>(string varName, T defaultValue = default)
        {
            if (_simulator != null && _simulator.Blackboard.TryGetValueByName(varName, out var sv))
            {
                return ConvertStoryValue<T>(sv, defaultValue);
            }

            if (_persistedBlackboard != null)
            {
                var match = _persistedBlackboard.Find(s => string.Equals(s.Name, varName, StringComparison.OrdinalIgnoreCase));
                if (match != null) return ConvertStoryValue<T>(match.Value, defaultValue);
            }

            if (storyAsset != null && !string.IsNullOrEmpty(storyAsset.JsonPayload))
            {
                var snapshots = GetAllVariables();
                var match = snapshots.Find(s => string.Equals(s.Name, varName, StringComparison.OrdinalIgnoreCase));
                if (match != null) return ConvertStoryValue<T>(match.Value, defaultValue);
            }

            return defaultValue;
        }

        /// <summary>
        /// Sets a blackboard variable by name from gameplay code. Coerces the value to the variable's declared type.
        /// </summary>
        public void SetVar(string varName, object value)
        {
            if (_simulator != null)
            {
                var snapshots = _simulator.Blackboard.GetSnapshots();
                var match = snapshots.Find(s => string.Equals(s.Name, varName, StringComparison.OrdinalIgnoreCase));
                if (match != null)
                {
                    _simulator.Blackboard.SetValueRaw(match.Id, value);
                    if (persistBlackboardState) _persistedBlackboard = _simulator.GetCopyOfStateVars();
                    return;
                }
            }

            if (_persistedBlackboard != null)
            {
                var match = _persistedBlackboard.Find(s => string.Equals(s.Name, varName, StringComparison.OrdinalIgnoreCase));
                if (match != null)
                {
                    var prev = match.Value;
                    match.Value = StoryValue.FromRaw(value, match.Type);
                    OnVarChanged?.Invoke(new OnVarChangedDetails
                    {
                        Id = match.Id,
                        Name = match.Name,
                        NewValue = match.Value,
                        PrevValue = prev
                    });
                    return;
                }
            }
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
        public Story GetOrParseStory()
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

            if (_persistedBlackboard != null)
            {
                var dto = new SimulatorStateDTO
                {
                    CurrentBeatId = startingBeatId,
                    NextLineIndex = 0,
                    BlackboardState = new List<StoryVarSnapshot>(_persistedBlackboard)
                };
                return JsonParser.SerializeState(dto);
            }

            return "{}";
        }

        /// <summary>
        /// Imports and restores a previously exported save state JSON string.
        /// </summary>
        public void ImportStateJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return;

            var dto = JsonParser.DeserializeState(json);
            if (dto != null && dto.BlackboardState != null)
            {
                _persistedBlackboard = dto.BlackboardState;
                if (_simulator != null)
                {
                    _simulator.RestoreBlackboard(dto.BlackboardState);
                }
                foreach (var snapshot in dto.BlackboardState)
                {
                    OnVarChanged?.Invoke(new OnVarChangedDetails
                    {
                        Id = snapshot.Id,
                        Name = snapshot.Name,
                        NewValue = snapshot.Value
                    });
                }
            }
        }

        /// <summary>
        /// Resets the blackboard and clears any persisted session state.
        /// </summary>
        public void ResetState()
        {
            _persistedBlackboard = null;
            if (storyAsset != null)
            {
                StartDialogue(string.IsNullOrEmpty(startingBeatId) ? null : startingBeatId);
                var vars = GetAllVariables();
                foreach (var v in vars)
                {
                    OnVarChanged?.Invoke(new OnVarChangedDetails
                    {
                        Id = v.Id,
                        Name = v.Name,
                        NewValue = v.Value
                    });
                }
            }
        }

        public void ResetBlackboard()
        {
            _persistedBlackboard = null;
        }

        // =========================================================================
        // INTERNAL HELPERS
        // =========================================================================

        private void Advance()
        {
            _currentLine = _simulator.GetNextLineAndApplyResults();
            if (_currentLine != null)
            {
                string cleanText = CommandParser.ExtractCommands(_currentLine.Text, out var commands);
                _currentLine.Text = cleanText;
                _currentLine.Commands = commands;

                foreach (var cmd in commands)
                {
                    ExecuteCommand(cmd.Name, cmd.Args);
                }

                // If line had ONLY commands and no display text, auto-advance to next line
                if (string.IsNullOrWhiteSpace(cleanText) && _currentLine.Choices.Count == 0 && !_currentLine.IsLastLine)
                {
                    Advance();
                    return;
                }

                if (!string.IsNullOrWhiteSpace(cleanText))
                {
                    RecordHistoryEntry(_currentLine);
                }
            }

            OnLineReady?.Invoke(_currentLine);

            if (_currentLine.IsLastLine)
            {
                if (_currentLine.Choices.Count == 0 && !_simulator.CurrentBeatHasAutoChoice)
                {
                    _pendingDialogueEnd = true;
                }
                else if (_simulator.CurrentBeatHasAutoChoice)
                {
                    _pendingAutoChoiceTransition = true;
                }
            }
        }

        private void HandleVarChanged(OnVarChangedDetails details)
        {
            if (persistBlackboardState && _simulator != null)
            {
                _persistedBlackboard = _simulator.GetCopyOfStateVars();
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

        private T ConvertStoryValue<T>(StoryValue sv, T defaultValue)
        {
            try
            {
                Type targetType = typeof(T);
                if (targetType == typeof(int)) return (T)(object)(int)sv.NumberValue;
                if (targetType == typeof(float)) return (T)(object)(float)sv.NumberValue;
                if (targetType == typeof(double)) return (T)(object)sv.NumberValue;
                if (targetType == typeof(bool)) return (T)(object)sv.BoolValue;
                if (targetType == typeof(string)) return (T)(object)sv.StringValue;
                return (T)Convert.ChangeType(sv.ToString(), targetType);
            }
            catch
            {
                return defaultValue;
            }
        }

        private List<Beat> FindRootBeats(List<Beat> beats)
        {
            var nonRootBeatIds = new HashSet<string>();
            foreach (var beat in beats)
            {
                foreach (var choice in beat.Choices)
                {
                    if (!string.IsNullOrEmpty(choice.NextBeatId)) nonRootBeatIds.Add(choice.NextBeatId);
                }
            }
            var rootBeats = new List<Beat>();
            foreach (var beat in beats)
            {
                if (!nonRootBeatIds.Contains(beat.Id)) rootBeats.Add(beat);
            }
            return rootBeats;
        }
    }
}
