using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Poetix.Core
{

    /// <summary>
    /// Core simulation engine responsible for stepping through story beats, evaluating
    /// conditions, applying mutations/results to the blackboard, resolving branching choices,
    /// and emitting diagnostic and trace events.
    /// </summary>
    public class SceneSimulatorManager
    {
        private readonly Story _story;
        private readonly Dictionary<string, Beat> _beatsById;
        private readonly List<Beat> _beats;
        private readonly RuntimeBlackboard _blackboard;
        private readonly SimulatorOptions _options;

        private Beat _currentBeat;
        private int _nextLine;
        private bool _isRestoringState;
        private string? _activeResultDescription;
        private string? _activeLineId;
        private string? _activeChoiceId;
        private Action<OnVarChangedDetails>? _onVarChanged;

        /// <summary>Occurs when any story variable on the blackboard changes value.</summary>
        public event Action<OnVarChangedDetails>? OnVarChanged
        {
            add => _onVarChanged += value;
            remove => _onVarChanged -= value;
        }

        /// <summary>Occurs when a condition on a line or choice is evaluated.</summary>
        public event Action<ConditionEval>? OnConditionEvaluated;

        /// <summary>Occurs when a simulation trace step is executed (line presented, skipped, mutated).</summary>
        public event Action<SimulatorTraceEvent>? OnTrace;

        /// <summary>Occurs when a diagnostic warning, info, or error is emitted by the engine.</summary>
        public event Action<SimulatorDiagnostic>? OnDiagnostic;

        /// <summary>Gets the runtime blackboard holding all story variables and their current values.</summary>
        public RuntimeBlackboard Blackboard => _blackboard;

        /// <summary>Gets the underlying story metadata and configuration.</summary>
        public Story Story => _story;

        /// <summary>Gets the currently active story beat.</summary>
        public Beat CurrentBeat => _currentBeat;

        private string CurrentBeatName => !string.IsNullOrEmpty(_currentBeat?.Name) ? _currentBeat.Name : string.Empty;

        /// <summary>Gets the simulator configuration options active for this session.</summary>
        public SimulatorOptions Options => _options;

        /// <summary>
        /// Initializes a new instance of the <see cref="SceneSimulatorManager"/> class using a starting beat provider.
        /// </summary>
        /// <param name="story">The story definition containing blackboard definitions, beats, and metadata.</param>
        /// <param name="startingBeatProvider">The provider resolving the initial beat name.</param>
        /// <param name="onVarChanged">Optional initial callback for variable change events.</param>
        /// <param name="options">Optional simulator configuration settings.</param>
        public SceneSimulatorManager(
            Story story,
            IStartingBeatProvider startingBeatProvider,
            Action<OnVarChangedDetails>? onVarChanged = null,
            SimulatorOptions? options = null)
            : this(story, startingBeatProvider?.GetStartingBeatName()!, onVarChanged, options)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SceneSimulatorManager"/> class from a story and starting beat name.
        /// </summary>
        /// <param name="story">The story definition containing blackboard definitions, beats, and metadata.</param>
        /// <param name="startingBeatName">The name of the initial beat to begin playback from.</param>
        /// <param name="onVarChanged">Optional initial callback for variable change events.</param>
        /// <param name="options">Optional simulator configuration settings.</param>
        public SceneSimulatorManager(
            Story story,
            string startingBeatName,
            Action<OnVarChangedDetails>? onVarChanged = null,
            SimulatorOptions? options = null)
        {
            _options = options ?? new SimulatorOptions();

            if (_options.DiagnosticLogger != null)
            {
                OnDiagnostic += _options.DiagnosticLogger;
            }

            _story = EnsureNotNull(story, nameof(story), "Story cannot be null.");
            _beats = new List<Beat>(EnsureNotNull(story?.Beats, nameof(story.Beats), "Beats collection cannot be null."));
            EnsureNotNullOrWhiteSpace(startingBeatName, nameof(startingBeatName), "Starting beat name cannot be null, empty, or whitespace.");

            _beatsById = IndexBeats(_beats);

            Beat? startingBeat = null;
            if (_beatsById.TryGetValue(startingBeatName, out var beatById))
            {
                startingBeat = beatById;
            }
            else
            {
                var nameMatches = _beats
                    .Where(b => b != null && b.DeletedAt == null && string.Equals(b.Name, startingBeatName, StringComparison.Ordinal))
                    .ToList();
                if (nameMatches.Count == 1)
                {
                    startingBeat = nameMatches[0];
                }
                else if (nameMatches.Count > 1)
                {
                    string dupNameMessage = $"Multiple beats found with name '{startingBeatName}'. Specify the beat ID instead.";
                    LogDiagnostic(DiagnosticLevel.Error, dupNameMessage);
                    throw new InvalidOperationException(dupNameMessage);
                }
            }

            if (startingBeat == null)
            {
                LogDiagnostic(DiagnosticLevel.Error, $"Couldn't find starting beat with name or ID '{startingBeatName}'.");
                throw new KeyNotFoundException($"Couldn't find a beat with name '{startingBeatName}'");
            }

            _currentBeat = startingBeat;
            _nextLine = 0;
            _blackboard = new RuntimeBlackboard(_story.Blackboard, _options);

            if (onVarChanged != null)
            {
                _onVarChanged += onVarChanged;
            }
            _blackboard.OnVarChanged += HandleBlackboardVarChanged;
        }

        private void HandleBlackboardVarChanged(OnVarChangedDetails details)
        {
            if (_isRestoringState) return;

            string beatName = CurrentBeatName;
            string reason = _activeResultDescription ?? "Set from code or the Debug Menu";

            OnTrace?.Invoke(new SimulatorTraceEvent
            {
                Type = SimulatorTraceType.VariableMutated,
                BeatName = beatName,
                BeatId = _currentBeat?.Id ?? string.Empty,
                LineId = _activeLineId,
                ChoiceId = _activeChoiceId,
                Message = $"{details.Name}: {details.PrevValue} → {details.NewValue}",
                Reason = reason
            });

            _onVarChanged?.Invoke(details);
        }

        /// <summary>
        /// Exports the current simulation state including active beat, line cursor position, and variable values.
        /// </summary>
        /// <returns>A serializable <see cref="SimulatorStateDTO"/> snapshot.</returns>
        public SimulatorStateDTO ExportState()
        {
            return new SimulatorStateDTO
            {
                CurrentBeatId = _currentBeat.Id,
                NextLineIndex = _nextLine,
                BlackboardState = _blackboard.GetSnapshots()
            };
        }

        /// <summary>
        /// Imports and restores a previously exported simulation state.
        /// </summary>
        /// <param name="state">The state snapshot to restore.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="state"/> is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the beat in <paramref name="state"/> is not found.</exception>
        public void ImportState(SimulatorStateDTO state)
        {
            EnsureNotNull(state, nameof(state), "State cannot be null.");

            if (!_beatsById.TryGetValue(state.CurrentBeatId, out var beat))
            {
                throw new KeyNotFoundException($"Cannot import state: Beat '{state.CurrentBeatId}' does not exist.");
            }

            int maxAllowedIndex = (beat.Lines == null || beat.Lines.Count == 0) ? 1 : beat.Lines.Count;
            if (state.NextLineIndex < 0 || state.NextLineIndex > maxAllowedIndex)
            {
                int count = beat.Lines?.Count ?? 0;
                throw new ArgumentOutOfRangeException(nameof(state), $"Cannot import state: NextLineIndex {state.NextLineIndex} is out of bounds for beat '{beat.Name}' (line count: {count}).");
            }

            _currentBeat = beat;
            _nextLine = state.NextLineIndex;
            HasEnded = false;
            EndReason = null;

            if (state.BlackboardState != null)
            {
                RestoreBlackboard(state.BlackboardState);
            }
        }

        /// <summary>
        /// Restores blackboard variable values from a list of variable snapshots without altering the active beat position.
        /// </summary>
        /// <param name="snapshots">The collection of variable snapshots to apply.</param>
        public void RestoreBlackboard(IEnumerable<StoryVarSnapshot> snapshots)
        {
            EnsureNotNull(snapshots, nameof(snapshots), "Snapshots collection cannot be null.");
            _isRestoringState = true;
            try
            {
                foreach (var snapshot in snapshots)
                {
                    _blackboard.SetValue(snapshot.Id, snapshot.Value, notify: false);
                }
            }
            finally
            {
                _isRestoringState = false;
            }
        }

        /// <summary>
        /// Overrides initial blackboard variable values by variable ID.
        /// </summary>
        /// <param name="stateVars">The collection of variable ID/value overrides to apply.</param>
        /// <param name="notify">Whether to fire <see cref="OnVarChanged"/> for each initialized variable.</param>
        public void InitVars(IEnumerable<StoryVar> stateVars, bool notify = false)
        {
            EnsureNotNull(stateVars, nameof(stateVars), "stateVars collection cannot be null.");
            foreach (var stateVar in stateVars)
            {
                if (stateVar == null) continue;
                _blackboard.SetValue(stateVar.Id, stateVar.Value, notify: notify);
            }
        }

        /// <summary>
        /// Retrieves the current line corresponding to a restored state without re-executing results or mutations.
        /// </summary>
        /// <returns>The restored <see cref="SimLine"/> instance.</returns>
        /// <exception cref="InvalidOperationException">Thrown when NextLineIndex is 0.</exception>
        public SimLine ConsumeRestoredLine()
        {
            if (_nextLine == 0) throw new InvalidOperationException("Cannot consume restored line when NextLineIndex is 0.");

            if (_currentBeat.Lines == null || _currentBeat.Lines.Count == 0)
            {
                var routerChoices = !_currentBeat.AutoChoice ? CollectSimChoices() : new List<SimChoice>();
                return new SimLine
                {
                    LineId = string.Empty,
                    CharId = string.Empty,
                    Text = string.Empty,
                    IsLastLine = true,
                    Choices = routerChoices,
                    ConditionEval = null,
                    ResultsExpressions = new List<string>()
                };
            }

            int restoredIndex = _nextLine - 1;
            Line line = _currentBeat.Lines[restoredIndex];

            // Build SimLine, but crucially DO NOT apply results again.
            var choices = (IsAtLastLine() && !_currentBeat.AutoChoice) ? CollectSimChoices() : new List<SimChoice>();
            var interpolated = _blackboard.InterpolateText(line.Txt);

            return new SimLine
            {
                LineId = line.Id,
                CharId = line.CharacterId,
                Text = interpolated.Text,
                InterpolationIssues = interpolated.Issues,
                IsLastLine = IsAtLastLine(),
                Choices = choices,
                ConditionEval = null, // Already evaluated previously
                ResultsExpressions = new List<string>()
            };
        }

        /// <summary>
        /// Steps a single raw line in the current beat without skipping unmet-condition lines or fast-forwarding
        /// empty-text lines (matching the Poetix Web App's <c>manager.ts:getNextLineAndApplyResults()</c>).
        /// </summary>
        /// <returns>The raw <see cref="SimLine"/> at the current cursor position.</returns>
        /// <exception cref="InvalidOperationException">Thrown when no further lines exist in the current beat.</exception>
        public SimLine StepNextLineRaw()
        {
            if (HasEnded)
            {
                LogDiagnostic(DiagnosticLevel.Error, "Cannot get next line: The dialogue simulation has already ended.", beatId: _currentBeat.Id);
                throw new InvalidOperationException("The dialogue simulation has already ended.");
            }

            if (_currentBeat.Lines == null || _nextLine >= _currentBeat.Lines.Count)
            {
                LogDiagnostic(DiagnosticLevel.Warning, "Attempted to get next line but no more lines exist.", beatId: _currentBeat.Id);
                throw new InvalidOperationException("No more lines in the current beat.");
            }

            Line nextLine = _currentBeat.Lines[_nextLine];
            _nextLine++;

            ConditionEval? conditionEval = IsConditionalMet(nextLine, nextLine.Id);
            if (conditionEval?.Result ?? true)
            {
                string lineDesc = string.IsNullOrEmpty(nextLine.Txt) ? "a line with no text" : $"line \"{nextLine.Txt}\"";
                ApplyResults(nextLine.Results, nextLine.Id, null, lineDesc);
            }

            var interpolated = _blackboard.InterpolateText(nextLine.Txt);
            var choices = IsAtLastLine() ? CollectLastLineChoices() : new List<SimChoice>();
            bool shown = conditionEval?.Result ?? true;

            OnTrace?.Invoke(new SimulatorTraceEvent
            {
                Type = shown ? SimulatorTraceType.LineExecuted : SimulatorTraceType.LineSkipped,
                BeatName = CurrentBeatName,
                BeatId = _currentBeat.Id,
                LineId = nextLine.Id,
                Message = shown ? DescribeLine(nextLine.CharacterId, interpolated.Text) : $"Skipped: {DescribeLine(nextLine.CharacterId, nextLine.Txt)}",
                Reason = shown ? null : $"Condition [{conditionEval?.Expression}] was false"
            });

            return new SimLine
            {
                LineId = nextLine.Id,
                CharId = nextLine.CharacterId,
                Text = interpolated.Text,
                InterpolationIssues = interpolated.Issues,
                IsLastLine = IsAtLastLine(),
                Choices = choices,
                ConditionEval = conditionEval,
                ResultsExpressions = nextLine.Results != null ? nextLine.Results.Select(r => StringifyResult(r)).ToList() : new List<string>(),
                Results = nextLine.Results != null ? nextLine.Results.Select(r => DescribeResult(r)).ToList() : new List<SimResult>()
            };
        }

        /// <summary>
        /// Advances to the next eligible dialogue line in the current beat, evaluating conditions
        /// and applying any results/mutations declared on that line.
        /// </summary>
        /// <returns>The presented <see cref="SimLine"/>.</returns>
        /// <exception cref="InvalidOperationException">Thrown when no further lines exist in the current beat.</exception>
        public SimLine GetNextLineAndApplyResults()
        {
            if (_options.StepSingleLine)
            {
                return StepNextLineRaw();
            }

            if (HasEnded)
            {
                LogDiagnostic(DiagnosticLevel.Error, "Cannot get next line: The dialogue simulation has already ended.", beatId: _currentBeat.Id);
                throw new InvalidOperationException("The dialogue simulation has already ended.");
            }

            if (_currentBeat.Lines == null || _currentBeat.Lines.Count == 0)
            {
                if (_nextLine > 0)
                {
                    LogDiagnostic(DiagnosticLevel.Warning, "Attempted to get next line but no more lines exist.", beatId: _currentBeat.Id);
                    throw new InvalidOperationException("No more lines in the current beat.");
                }

                _nextLine++;
                var routerChoices = CollectLastLineChoices();

                OnTrace?.Invoke(new SimulatorTraceEvent
                {
                    Type = SimulatorTraceType.LineExecuted,
                    BeatName = CurrentBeatName,
                    BeatId = _currentBeat.Id,
                    LineId = string.Empty,
                    Message = "No lines, only choices"
                });

                return new SimLine
                {
                    LineId = string.Empty,
                    CharId = string.Empty,
                    Text = string.Empty,
                    IsLastLine = true,
                    Choices = routerChoices,
                    ConditionEval = null,
                    ResultsExpressions = new List<string>(),
                    Results = new List<SimResult>()
                };
            }

            if (_nextLine >= _currentBeat.Lines.Count)
            {
                LogDiagnostic(DiagnosticLevel.Warning, "Attempted to get next line but no more lines exist.", beatId: _currentBeat.Id);
                throw new InvalidOperationException("No more lines in the current beat.");
            }

            Line nextLine = null!;
            ConditionEval? conditionEval = null;
            bool foundValidLine = false;
            var accumulatedResultsExpressions = new List<string>();
            var accumulatedResults = new List<SimResult>();

            // Empty-Line Fast-Forward Loop
            while (_nextLine < _currentBeat.Lines.Count)
            {
                nextLine = _currentBeat.Lines[_nextLine];
                _nextLine++;

                conditionEval = IsConditionalMet(nextLine, nextLine.Id);

                if (conditionEval?.Result ?? true)
                {
                    // Mutation occurs immediately
                    string lineDesc = string.IsNullOrEmpty(nextLine.Txt) ? "a line with no text" : $"line \"{nextLine.Txt}\"";
                    ApplyResults(nextLine.Results, nextLine.Id, null, lineDesc);
                    if (nextLine.Results != null)
                    {
                        foreach (var r in nextLine.Results)
                        {
                            accumulatedResultsExpressions.Add(StringifyResult(r));
                            accumulatedResults.Add(DescribeResult(r));
                        }
                    }
                    foundValidLine = true;
                }
                else
                {
                    OnTrace?.Invoke(new SimulatorTraceEvent
                    {
                        Type = SimulatorTraceType.LineSkipped,
                        BeatName = CurrentBeatName,
                        BeatId = _currentBeat.Id,
                        LineId = nextLine.Id,
                        Message = $"Skipped: {DescribeLine(nextLine.CharacterId, nextLine.Txt)}",
                        Reason = $"Condition [{conditionEval?.Expression}] was false"
                    });
                    continue;
                }

                // Stop fast-forwarding if the line has actual display text, or if we just exhausted the beat.
                if (!string.IsNullOrWhiteSpace(nextLine.Txt))
                {
                    break;
                }

                OnTrace?.Invoke(new SimulatorTraceEvent
                {
                    Type = SimulatorTraceType.LineFastForwarded,
                    BeatName = CurrentBeatName,
                    BeatId = _currentBeat.Id,
                    LineId = nextLine.Id,
                    Message = "Passed a line with no text"
                });

                if (IsAtLastLine())
                {
                    // We reached the end of the beat via empty lines. We still must return the last empty line to trigger the choice UI.
                    break;
                }
            }

            if (!foundValidLine || nextLine == null)
            {
                // All remaining lines in the beat were skipped due to unmet conditions
                nextLine = new Line { Id = string.Empty, Txt = string.Empty, CharacterId = string.Empty };
                conditionEval = null;
            }

            var choices = IsAtLastLine() ? CollectLastLineChoices() : new List<SimChoice>();
            var interpolated = _blackboard.InterpolateText(nextLine.Txt);

            OnTrace?.Invoke(new SimulatorTraceEvent
            {
                Type = SimulatorTraceType.LineExecuted,
                BeatName = CurrentBeatName,
                BeatId = _currentBeat.Id,
                LineId = nextLine.Id,
                Message = DescribeLine(nextLine.CharacterId, interpolated.Text)
            });
            return new SimLine
            {
                LineId = nextLine.Id,
                CharId = nextLine.CharacterId,
                Text = interpolated.Text,
                InterpolationIssues = interpolated.Issues,
                IsLastLine = IsAtLastLine(),
                Choices = choices,
                ConditionEval = conditionEval,
                ResultsExpressions = accumulatedResultsExpressions,
                Results = accumulatedResults
            };
        }

        /// <summary>Determines whether the current beat has no outgoing choices, so the path ends after its lines.</summary>
        /// <returns>True if the beat is terminal; otherwise false.</returns>
        public bool IsLastBeat() => _currentBeat.Choices == null || _currentBeat.Choices.Count == 0;

        /// <summary>Gets a value indicating whether the current dialogue path has finished.</summary>
        public bool HasEnded { get; private set; }

        /// <summary>
        /// Gets why <see cref="GoToNextBeatAndApplyResults"/> ended the current path, or <see langword="null"/>
        /// if the path has not ended that way.
        /// </summary>
        public EndReason? EndReason { get; private set; }

        /// <summary>
        /// Advances the simulation to the next beat via the selected choice or automatic progression,
        /// applying the choice's results (matching the Poetix Web App's <c>manager.ts:goToNextBeatAndApplyResults()</c>).
        /// </summary>
        /// <param name="choiceId">The ID of the branch choice to follow, or null if following an automatic transition.</param>
        /// <returns>
        /// <see langword="null"/> when it moved to a new beat, or why the path ended instead:
        /// <see cref="Core.EndReason.ChoiceWithoutTarget"/> when the choice has no target beat (its results are still applied), or
        /// <see cref="Core.EndReason.NoValidAutoChoice"/> when no auto choice condition passed (nothing is applied).
        /// Both are valid endings and set <see cref="HasEnded"/>.
        /// </returns>
        /// <exception cref="InvalidOperationException">Thrown if beat cannot be advanced in current state.</exception>
        /// <exception cref="KeyNotFoundException">Thrown if destination beat does not exist.</exception>
        public EndReason? GoToNextBeatAndApplyResults(string? choiceId = null)
        {
            ValidateCanAdvanceBeat(choiceId);

            Choice? choice = ResolveNextChoice(choiceId);
            if (choice == null)
            {
                LogDiagnostic(DiagnosticLevel.Warning, $"No auto choice in '{CurrentBeatName}' matched, so this path ends here.", beatId: _currentBeat.Id);
                return EndPath(Core.EndReason.NoValidAutoChoice);
            }

            string choiceText = string.IsNullOrEmpty(choice.Txt) ? choice.Id : choice.Txt;
            string choiceDesc = string.IsNullOrEmpty(choice.Txt) ? "a choice with no text" : $"choice \"{choice.Txt}\"";
            ApplyResults(choice.Results, null, choice.Id, choiceDesc);

            if (string.IsNullOrEmpty(choice.NextBeatId))
            {
                string message = _currentBeat.AutoChoice
                    ? $"The auto choice in '{CurrentBeatName}' has no target beat, so this path ends here."
                    : $"The choice '{choiceText}' in '{CurrentBeatName}' has no target beat, so this path ends here.";
                LogDiagnostic(DiagnosticLevel.Warning, message, beatId: _currentBeat.Id, choiceId: choice.Id);
                return EndPath(Core.EndReason.ChoiceWithoutTarget);
            }

            string targetBeatId = choice.NextBeatId;
            if (!_beatsById.TryGetValue(targetBeatId, out var nextBeat))
            {
                LogDiagnostic(DiagnosticLevel.Error, $"Couldn't find destination beat with ID '{targetBeatId}'.", beatId: _currentBeat.Id, choiceId: choice.Id);
                if (!_options.StrictMode)
                {
                    HasEnded = true;
                    return null;
                }
                throw new KeyNotFoundException($"Couldn't find the next beat with id '{targetBeatId}'");
            }

            _currentBeat = nextBeat;
            _nextLine = 0;
            return null;
        }

        // The current beat stays where it is, so the ending can still be inspected.
        private EndReason EndPath(EndReason reason)
        {
            HasEnded = true;
            EndReason = reason;
            return reason;
        }

        /// <summary>
        /// Discovers all root beats within the story (beats that are not targeted by any choice's nextBeatId).
        /// </summary>
        /// <returns>A list of root beats.</returns>
        public List<Beat> FindRootBeats() => FindRootBeats(_beats);

        /// <summary>
        /// Discovers the root beats of a beat collection (beats that no choice leads to), in story order.
        /// Deleted beats are ignored. The first root is where playback starts when no beat is specified.
        /// </summary>
        /// <param name="beats">The story's beats; null entries are skipped.</param>
        /// <returns>A list of root beats, empty when every beat is part of a loop.</returns>
        public static List<Beat> FindRootBeats(IEnumerable<Beat?>? beats)
        {
            var nonRootBeatIds = new HashSet<string>(StringComparer.Ordinal);
            var activeBeats = (beats ?? Enumerable.Empty<Beat?>())
                .Where(beat => beat != null && beat.DeletedAt == null)
                .Select(beat => beat!)
                .ToList();
            foreach (var beat in activeBeats)
            {
                if (beat.Choices == null) continue;
                foreach (var choice in beat.Choices)
                {
                    if (choice != null && !string.IsNullOrEmpty(choice.NextBeatId))
                    {
                        nonRootBeatIds.Add(choice.NextBeatId);
                    }
                }
            }

            return activeBeats.Where(beat => !nonRootBeatIds.Contains(beat.Id)).ToList();
        }

        /// <summary>
        /// Captures and returns an independent snapshot list of all current blackboard variable values.
        /// </summary>
        /// <returns>A list of <see cref="StoryVarSnapshot"/> entries.</returns>
        public List<StoryVarSnapshot> GetCopyOfStateVars() => _blackboard.GetSnapshots();

        /// <summary>Gets a value indicating whether the current beat automatically transitions via autoChoice.</summary>
        public bool CurrentBeatHasAutoChoice => _currentBeat.AutoChoice;

        /// <summary>Determines whether the current beat has at least one dialogue line.</summary>
        /// <returns>True if the current beat contains one or more lines; otherwise false.</returns>
        public bool HasLines() => _currentBeat.Lines != null && _currentBeat.Lines.Count > 0;

        /// <summary>Determines whether the current beat automatically transitions via <c>autoChoice</c>.</summary>
        /// <returns>True if the current beat is an auto-choice beat; otherwise false.</returns>
        public bool IsAutoChoice() => _currentBeat.AutoChoice;

        /// <summary>
        /// Returns the current beat's choices without consuming a line.
        /// Used for transition beats (no lines) that go straight to presenting choices,
        /// or when the current beat is at its last line.
        /// </summary>
        /// <returns>The list of choices for the current beat (empty if <see cref="IsAutoChoice"/> is true).</returns>
        /// <exception cref="InvalidOperationException">Thrown if the beat still has unread lines.</exception>
        public List<SimChoice> GetChoicesForCurrentBeat()
        {
            if (!IsAtLastLine())
            {
                LogDiagnostic(DiagnosticLevel.Error, $"Beat '{_currentBeat.Name}' is not at its last line.", beatId: _currentBeat.Id);
                throw new InvalidOperationException($"Beat '{_currentBeat.Name}' is not at its last line.");
            }

            return CollectLastLineChoices();
        }

        private Dictionary<string, Beat> IndexBeats(List<Beat> beats)
        {
            JsonParser.SortBeatElementsByOrder(beats);
            var map = new Dictionary<string, Beat>(beats.Count, StringComparer.Ordinal);
            foreach (var beat in beats)
            {
                if (beat == null || beat.DeletedAt != null)
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(beat.Id))
                {
                    LogDiagnostic(DiagnosticLevel.Warning, "Found a beat with a missing or empty ID.");
                    continue;
                }

                if (map.ContainsKey(beat.Id))
                {
                    string dupBeatMessage = $"There are more than 1 beats with id '{beat.Id}'.";
                    LogDiagnostic(DiagnosticLevel.Error, dupBeatMessage, beatId: beat.Id);
                    throw new InvalidOperationException(dupBeatMessage);
                }

                map[beat.Id] = beat;
            }
            return map;
        }

        // Choices shown once the beat's lines are done. Every manual choice being disabled is a valid
        // ending (matching the Poetix Web App), but most likely a mistake, so it is reported.
        private List<SimChoice> CollectLastLineChoices()
        {
            if (_currentBeat.AutoChoice) return new List<SimChoice>();

            var choices = CollectSimChoices();
            if (choices.Count > 0 && !choices.Exists(c => c.ConditionEval?.Result ?? true))
            {
                LogDiagnostic(DiagnosticLevel.Warning, $"None of the choices in '{CurrentBeatName}' are available, so this path ends here.", beatId: _currentBeat.Id);
            }
            return choices;
        }

        private List<SimChoice> CollectSimChoices()
        {
            if (_currentBeat.Choices == null) return new List<SimChoice>();
            var choices = new List<SimChoice>(_currentBeat.Choices.Count);
            foreach (var choice in _currentBeat.Choices)
            {
                if (choice == null) continue;
                var interpolated = _blackboard.InterpolateText(choice.Txt);
                choices.Add(new SimChoice
                {
                    Id = choice.Id,
                    Text = interpolated.Text,
                    InterpolationIssues = interpolated.Issues,
                    ConditionEval = IsConditionalMet(choice, null, choice.Id),
                    ResultsExpressions = choice.Results != null ? choice.Results.Select(r => StringifyResult(r)).ToList() : new List<string>(),
                    Results = choice.Results != null ? choice.Results.Select(r => DescribeResult(r)).ToList() : new List<SimResult>(),
                    NextBeatId = choice.NextBeatId ?? string.Empty
                });
            }
            return choices;
        }

        private void ValidateCanAdvanceBeat(string? choiceId)
        {
            if (HasEnded)
            {
                LogDiagnostic(DiagnosticLevel.Error, "Cannot advance beat: The dialogue simulation has already ended.", beatId: _currentBeat.Id);
                throw new InvalidOperationException("The dialogue simulation has already ended.");
            }

            if (choiceId != null && _currentBeat.AutoChoice)
            {
                LogDiagnostic(DiagnosticLevel.Warning, $"Choice ID '{choiceId}' should not be passed to auto-choice beat '{_currentBeat.Name}'.", beatId: _currentBeat.Id, choiceId: choiceId);
                if (_options.StrictMode)
                {
                    throw new ArgumentException($"A choice id '{choiceId}' should not be provided for an auto choice beat '{_currentBeat.Name}'");
                }
            }
            if (IsLastBeat())
            {
                LogDiagnostic(DiagnosticLevel.Error, $"Beat '{_currentBeat.Name}' has no choices.", beatId: _currentBeat.Id);
                throw new InvalidOperationException($"Beat '{_currentBeat.Name}' has no choices.");
            }
            if (!IsAtLastLine())
            {
                LogDiagnostic(DiagnosticLevel.Error, $"Beat '{_currentBeat.Name}' is not at its last line.", beatId: _currentBeat.Id);
                throw new InvalidOperationException($"Beat '{_currentBeat.Name}' is not at its last line.");
            }
        }

        /// <summary>Returns the choice to follow, or <see langword="null"/> when no auto choice matched.</summary>
        private Choice? ResolveNextChoice(string? choiceId)
        {
            if (_currentBeat.AutoChoice)
            {
                var validChoices = _currentBeat.Choices
                    .Where(c => IsConditionalMet(c, null, c.Id)?.Result ?? true)
                    .ToList();

                if (validChoices.Count == 0)
                {
                    return null;
                }
                if (validChoices.Count > 1)
                {
                    string multipleAutoMsg = $"Beat '{_currentBeat.Name}' has more than 1 valid auto choice.";
                    LogDiagnostic(DiagnosticLevel.Error, multipleAutoMsg, beatId: _currentBeat.Id);
                    throw new InvalidOperationException(multipleAutoMsg);
                }
                var selectedAuto = validChoices[0];
                var autoEval = IsConditionalMet(selectedAuto, null, selectedAuto.Id);
                string targetBeatName = GetBeatName(selectedAuto.NextBeatId);
                string choiceLabel = string.IsNullOrEmpty(selectedAuto.Txt) ? string.Empty : $" \"{selectedAuto.Txt}\"";
                string currentBeatName = CurrentBeatName;
                string reasonStr = autoEval != null
                    ? $"Condition [{autoEval.Expression}] was true"
                    : "No condition (default branch)";

                OnTrace?.Invoke(new SimulatorTraceEvent
                {
                    Type = SimulatorTraceType.AutoChoiceSelected,
                    BeatName = currentBeatName,
                    BeatId = _currentBeat.Id,
                    ChoiceId = selectedAuto.Id,
                    Message = $"Auto{choiceLabel} → {targetBeatName}",
                    Reason = reasonStr
                });
                return selectedAuto;
            }

            if (string.IsNullOrEmpty(choiceId))
            {
                LogDiagnostic(DiagnosticLevel.Error, "Choice ID is required when transitioning from a manual choice beat.", beatId: _currentBeat.Id);
                throw new ArgumentNullException(nameof(choiceId), "Can't determine the next beat since choice id was not provided and the beat is not an auto choice beat.");
            }

            var matchingChoices = _currentBeat.Choices
                .Where(c => c.Id == choiceId && (IsConditionalMet(c, null, c.Id)?.Result ?? true))
                .ToList();

            if (matchingChoices.Count == 0)
            {
                string noMatchMessage = $"Beat '{_currentBeat.Name}' has no valid choice with id '{choiceId}'.";
                LogDiagnostic(DiagnosticLevel.Error, noMatchMessage, beatId: _currentBeat.Id, choiceId: choiceId);
                throw new InvalidOperationException(noMatchMessage);
            }

            if (matchingChoices.Count > 1)
            {
                ReportError(
                    $"Beat '{_currentBeat.Name}' has more than 1 valid choices with id '{choiceId}'.",
                    () => new InvalidOperationException($"Beat '{_currentBeat.Name}' has more than 1 valid choices with id '{choiceId}'."),
                    beatId: _currentBeat.Id,
                    choiceId: choiceId);
            }

            var chosen = matchingChoices[0];
            string manualTargetBeatName = GetBeatName(chosen.NextBeatId);
            string currentBeat = CurrentBeatName;
            string choiceText = string.IsNullOrEmpty(chosen.Txt) ? "(Continue)" : chosen.Txt;

            OnTrace?.Invoke(new SimulatorTraceEvent
            {
                Type = SimulatorTraceType.ChoiceSelected,
                BeatName = currentBeat,
                BeatId = _currentBeat.Id,
                ChoiceId = chosen.Id,
                Message = $"Chose \"{choiceText}\" → {manualTargetBeatName}"
            });

            return chosen;
        }

        private ConditionEval IsConditionMet(Condition condition, string? lineId = null, string? choiceId = null)
        {
            if (string.IsNullOrWhiteSpace(condition.StoryVarId))
            {
                ReportError(
                    "Condition has no variable selected.",
                    () => new InvalidOperationException("condition has no variable selected"),
                    beatId: _currentBeat.Id,
                    lineId: lineId,
                    choiceId: choiceId);
                return new ConditionEval
                {
                    Result = false,
                    Expression = "<missing variable>",
                    Clauses = new List<ConditionClause>
                    {
                        new ConditionClause
                        {
                            VarName = string.Empty,
                            CurrentValue = StoryValue.FromString(string.Empty),
                            Operator = condition.Operator ?? string.Empty,
                            Value = condition.Value,
                            Result = false
                        }
                    }
                };
            }

            string varName = _blackboard.GetVarName(condition.StoryVarId);
            StoryValue stateVal = _blackboard.GetValue(condition.StoryVarId);
            ConditionOperator op = ParseOperator(condition.Operator, lineId, choiceId, condition.StoryVarId);

            bool result;
            if (op == ConditionOperator.Equals)
            {
                result = stateVal == condition.Value;
            }
            else if (op == ConditionOperator.NotEquals)
            {
                result = stateVal != condition.Value;
            }
            else
            {
                result = EvaluateRelationalCondition(stateVal, op, condition.Value, varName, lineId, choiceId, condition.StoryVarId);
            }

            string opSymbol = op.Symbol();
            return new ConditionEval
            {
                Result = result,
                Expression = $"{varName} ({stateVal}) {opSymbol} {condition.Value}",
                Clauses = new List<ConditionClause>
                {
                    new ConditionClause
                    {
                        VarName = varName,
                        CurrentValue = stateVal,
                        Operator = opSymbol,
                        Value = condition.Value,
                        Result = result
                    }
                }
            };
        }

        private ConditionOperator ParseOperator(string? opStr, string? lineId, string? choiceId, string? varId)
        {
            if (!EnumHelpers.TryParseConditionOperator(opStr, out var op))
            {
                return FailWithFallback(
                    DiagnosticLevel.Error,
                    $"Error parsing condition operator '{opStr}'",
                    ConditionOperator.Equals,
                    () => new FormatException($"Invalid ConditionOperator: '{opStr}'"),
                    lineId: lineId,
                    choiceId: choiceId,
                    storyVarId: varId);
            }
            return op;
        }

        private bool EvaluateRelationalCondition(StoryValue stateVal, ConditionOperator op, StoryValue targetVal, string varName, string? lineId, string? choiceId, string? varId)
        {
            if (stateVal.Type != StoryVarType.Number)
            {
                string typeLabel = stateVal.Type.ToString().ToLowerInvariant();
                ReportError(
                    $"Operator '{op.Symbol()}' is invalid for {typeLabel} variable '{varName}'. Only '==' and '!=' are supported.",
                    () => new InvalidOperationException($"Operator '{op.Symbol()}' is invalid for {typeLabel} variable '{varName}'."),
                    beatId: _currentBeat.Id,
                    lineId: lineId,
                    choiceId: choiceId,
                    storyVarId: varId);
                return false;
            }

            if (targetVal.Type != StoryVarType.Number)
            {
                ReportError(
                    $"Condition value '{targetVal}' cannot be compared as a number for variable '{varName}'.",
                    () => new InvalidOperationException($"Condition value '{targetVal}' cannot be compared as a number for variable '{varName}'."),
                    beatId: _currentBeat.Id,
                    lineId: lineId,
                    choiceId: choiceId,
                    storyVarId: varId);
                return false;
            }

            double actual = stateVal.NumberValue;
            double targetNum = targetVal.NumberValue;

            return op switch
            {
                ConditionOperator.GreaterThan => actual > targetNum,
                ConditionOperator.GreaterThanOrEquals => actual >= targetNum,
                ConditionOperator.LessThan => actual < targetNum,
                ConditionOperator.LessThanOrEquals => actual <= targetNum,
                _ => actual == targetNum
            };
        }

        private ConditionEval? IsConditionalMet(Conditional conditional, string? lineId = null, string? choiceId = null)
        {
            if (conditional.Conditions == null || conditional.Conditions.Count == 0)
            {
                return null;
            }

            var conditionsEval = conditional.Conditions.Select(c => IsConditionMet(c, lineId, choiceId)).ToList();
            ConditionLogic logic = ParseLogic(conditional.Logic, lineId, choiceId);

            bool result = logic == ConditionLogic.Or
                ? conditionsEval.Any(ce => ce.Result)
                : conditionsEval.All(r => r.Result);

            string logicSymbol = logic == ConditionLogic.Or ? "||" : "&&";
            var eval = new ConditionEval
            {
                Result = result,
                Expression = string.Join($" {logicSymbol} ", conditionsEval.Select(r => $"[{r.Expression}]")),
                Logic = logicSymbol,
                Clauses = conditionsEval.SelectMany(ce => ce.Clauses).ToList()
            };
            OnConditionEvaluated?.Invoke(eval);
            return eval;
        }

        private ConditionLogic ParseLogic(string? logicStr, string? lineId, string? choiceId)
        {
            if (!EnumHelpers.TryParseConditionLogic(logicStr, out var logic))
            {
                return FailWithFallback(
                    DiagnosticLevel.Error,
                    $"Error parsing condition logic '{logicStr}'",
                    ConditionLogic.And,
                    () => new FormatException($"Invalid ConditionLogic: '{logicStr}'"),
                    lineId: lineId,
                    choiceId: choiceId);
            }
            return logic;
        }

        private void ApplyResult(Result result, string? lineId = null, string? choiceId = null)
        {
            if (string.IsNullOrWhiteSpace(result.StoryVarId))
            {
                ReportError(
                    "Result has no variable selected.",
                    () => new InvalidOperationException("result has no variable selected"),
                    beatId: _currentBeat.Id,
                    lineId: lineId,
                    choiceId: choiceId);
                return;
            }

            if (!EnumHelpers.TryParseResultAction(result.Action, out var action))
            {
                ReportError(
                    $"Error parsing result action '{result.Action}'",
                    () => new FormatException($"Invalid ResultAction: '{result.Action}'"),
                    lineId: lineId,
                    choiceId: choiceId,
                    storyVarId: result.StoryVarId);
                return;
            }

            string varId = result.StoryVarId;
            StoryValue currentVal = _blackboard.GetValue(varId);
            string varName = _blackboard.GetVarName(varId);

            switch (action)
            {
                case ResultAction.Set:
                    _blackboard.SetValue(varId, result.Value);
                    break;

                default: // ResultAction.Increment or ResultAction.Decrement
                    ApplyArithmeticMutation(action, varId, varName, currentVal, result.Value, lineId, choiceId);
                    break;
            }
        }

        private void ApplyArithmeticMutation(ResultAction action, string varId, string varName, StoryValue currentVal, StoryValue stepVal, string? lineId, string? choiceId)
        {
            if (currentVal.Type != StoryVarType.Number)
            {
                ReportError(
                    $"Cannot perform arithmetic on non-numeric variable '{varName}'.",
                    () => new InvalidOperationException($"Unsupported action '{action}' for non-numeric variable '{varName}'."),
                    beatId: _currentBeat.Id,
                    lineId: lineId,
                    choiceId: choiceId,
                    storyVarId: varId);
                return;
            }

            if (stepVal.Type != StoryVarType.Number)
            {
                ReportError(
                    $"Result value '{stepVal}' is not a number step for variable '{varName}'.",
                    () => new InvalidOperationException($"Unsupported action: {action} for non-numeric value '{stepVal}'."),
                    beatId: _currentBeat.Id,
                    lineId: lineId,
                    choiceId: choiceId,
                    storyVarId: varId);
                return;
            }

            double sign = action == ResultAction.Increment ? 1.0 : -1.0;
            double updated = currentVal.NumberValue + (sign * stepVal.NumberValue);
            _blackboard.SetValue(varId, StoryValue.FromNumber(updated));
        }

        private void ApplyResults(List<Result> results, string? lineId = null, string? choiceId = null, string? sourceDesc = null)
        {
            if (results == null || results.Count == 0) return;
            _activeLineId = lineId;
            _activeChoiceId = choiceId;
            try
            {
                foreach (var result in results)
                {
                    if (string.IsNullOrWhiteSpace(result.StoryVarId))
                    {
                        ApplyResult(result, lineId, choiceId);
                        continue;
                    }
                    if (!EnumHelpers.TryParseResultAction(result.Action, out _))
                    {
                        ApplyResult(result, lineId, choiceId);
                        continue;
                    }
                    string actionDesc = StringifyResult(result);
                    _activeResultDescription = sourceDesc != null ? $"{actionDesc}, from {sourceDesc}" : actionDesc;
                    ApplyResult(result, lineId, choiceId);
                }
            }
            finally
            {
                _activeResultDescription = null;
                _activeLineId = null;
                _activeChoiceId = null;
            }
        }

        private bool IsAtLastLine() => _nextLine >= (_currentBeat.Lines?.Count ?? 0);

        private string StringifyResult(Result result)
        {
            if (string.IsNullOrWhiteSpace(result.StoryVarId))
            {
                ReportError(
                    "Result has no variable selected.",
                    () => new InvalidOperationException("result has no variable selected"),
                    beatId: _currentBeat.Id);
                return string.Empty;
            }

            string varName = _blackboard.GetVarName(result.StoryVarId);
            if (!EnumHelpers.TryParseResultAction(result.Action, out var action))
            {
                ReportError(
                    $"Error parsing result action '{result.Action}'",
                    () => new FormatException($"Invalid ResultAction: '{result.Action}'"),
                    beatId: _currentBeat.Id,
                    storyVarId: result.StoryVarId);
                return string.Empty;
            }

            string conjunction = action == ResultAction.Set ? "to" : "by";
            return $"{result.Action} {varName} {conjunction} {result.Value}";
        }

        private SimResult DescribeResult(Result result)
        {
            if (string.IsNullOrWhiteSpace(result.StoryVarId))
            {
                return new SimResult
                {
                    VarId = string.Empty,
                    VarName = string.Empty,
                    Action = result.Action ?? string.Empty,
                    Value = result.Value
                };
            }

            string resolvedId = _blackboard.ResolveVarId(result.StoryVarId);
            string varName = _blackboard.Contains(resolvedId) ? _blackboard.GetVarName(resolvedId) : result.StoryVarId;
            return new SimResult
            {
                VarId = resolvedId,
                VarName = varName,
                Action = result.Action ?? string.Empty,
                Value = result.Value
            };
        }

        private string GetBeatName(string? beatId)
        {
            if (string.IsNullOrEmpty(beatId)) return "(End of Path)";
            if (_beatsById == null) return string.Empty;
            return _beatsById.TryGetValue(beatId, out var b) && !string.IsNullOrEmpty(b.Name) ? b.Name : string.Empty;
        }

        private string GetSpeakerName(string? charId)
        {
            if (string.IsNullOrEmpty(charId)) return "(no speaker)";
            var ch = _story.Characters?.Find(c => string.Equals(c.Id, charId, StringComparison.OrdinalIgnoreCase));
            return ch != null && !string.IsNullOrEmpty(ch.Name) ? ch.Name : charId;
        }

        // How a line reads in the trace log: Kael: "Hello." (no speaker prefix for narration).
        private string DescribeLine(string? charId, string? text)
        {
            string quoted = string.IsNullOrEmpty(text) ? "(no text)" : $"\"{text}\"";
            return string.IsNullOrEmpty(charId) ? quoted : $"{GetSpeakerName(charId)}: {quoted}";
        }

        private void LogDiagnostic(DiagnosticLevel level, string message, string? beatId = null, string? lineId = null, string? choiceId = null, string? storyVarId = null)
        {
            string? beatName = null;
            if (!string.IsNullOrEmpty(beatId))
            {
                beatName = GetBeatName(beatId);
            }
            else if (_currentBeat != null)
            {
                beatName = CurrentBeatName;
            }

            OnDiagnostic?.Invoke(new SimulatorDiagnostic(level, message, beatName: beatName, lineId: lineId, choiceId: choiceId, storyVarId: storyVarId, beatId: beatId ?? _currentBeat?.Id));
        }

        private T EnsureNotNull<T>(T? value, string paramName, string errorMessage, string? beatId = null) where T : class
        {
            if (value == null)
            {
                LogDiagnostic(DiagnosticLevel.Error, errorMessage, beatId: beatId);
                throw new ArgumentNullException(paramName, errorMessage);
            }
            return value;
        }

        private string EnsureNotNullOrWhiteSpace(string? value, string paramName, string errorMessage, string? beatId = null)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                LogDiagnostic(DiagnosticLevel.Error, errorMessage, beatId: beatId);
                throw new ArgumentException(errorMessage, paramName);
            }
            return value;
        }

        private T FailWithFallback<T>(
            DiagnosticLevel level,
            string message,
            T fallback,
            Func<Exception> exceptionFactory,
            string? beatId = null,
            string? lineId = null,
            string? choiceId = null,
            string? storyVarId = null)
        {
            LogDiagnostic(level, message, beatId: beatId, lineId: lineId, choiceId: choiceId, storyVarId: storyVarId);
            if (_options.StrictMode)
            {
                throw exceptionFactory();
            }
            return fallback;
        }

        private bool ReportError(
            string message,
            Func<Exception> exceptionFactory,
            string? beatId = null,
            string? lineId = null,
            string? choiceId = null,
            string? storyVarId = null)
        {
            LogDiagnostic(DiagnosticLevel.Error, message, beatId: beatId, lineId: lineId, choiceId: choiceId, storyVarId: storyVarId);
            if (_options.StrictMode)
            {
                throw exceptionFactory();
            }
            return false;
        }
    }
}
