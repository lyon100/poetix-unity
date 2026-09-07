using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Poetix.Core
{

    public class SceneSimulatorManager
    {
        private readonly Story _story;
        private readonly Dictionary<string, Beat> _beatsById;
        private readonly List<Beat> _beats;
        private readonly RuntimeBlackboard _blackboard;
        private readonly SimulatorOptions _options;

        private Beat _currentBeat;
        private int _nextLine;
        private const double NumberTolerance = 1e-9;
        private bool _isRestoringState;
        private string? _activeResultDescription;
        private string? _activeLineId;
        private string? _activeChoiceId;
        private Action<OnVarChangedDetails>? _onVarChanged;

        public event Action<OnVarChangedDetails>? OnVarChanged
        {
            add => _onVarChanged += value;
            remove => _onVarChanged -= value;
        }

        public event Action<ConditionEval>? OnConditionEvaluated;
        public event Action<SimulatorTraceEvent>? OnTrace;
        public event Action<SimulatorDiagnostic>? OnDiagnostic;

        public RuntimeBlackboard Blackboard => _blackboard;
        public Story Story => _story;
        public Beat CurrentBeat => _currentBeat;

        public SceneSimulatorManager(
            Story story,
            List<Beat> beats,
            string startingBeatId,
            Action<OnVarChangedDetails>? onVarChanged = null,
            SimulatorOptions? options = null)
        {
            _story = story ?? throw new ArgumentNullException(nameof(story));
            _beats = beats ?? throw new ArgumentNullException(nameof(beats));
            _options = options ?? new SimulatorOptions();

            if (_options.DiagnosticLogger != null)
            {
                OnDiagnostic += _options.DiagnosticLogger;
            }

            _beatsById = IndexBeats(_beats);

            Beat? startingBeat = null;
            if (string.IsNullOrEmpty(startingBeatId))
            {
                var roots = FindRootBeats();
                startingBeat = roots.Count > 0 ? roots[0] : _beats.FirstOrDefault();
            }
            else
            {
                // 1. Primary: Search by human-readable Beat Name (case-insensitive)
                startingBeat = _beats.FirstOrDefault(b => string.Equals(b.Name, startingBeatId, StringComparison.OrdinalIgnoreCase));

                // 2. Fallback: Search by Beat ID (internal / test backward compatibility)
                if (startingBeat == null)
                {
                    _beatsById.TryGetValue(startingBeatId, out startingBeat);
                }
            }

            if (startingBeat == null)
            {
                LogDiagnostic(DiagnosticLevel.Error, $"Couldn't find starting beat with name or id '{startingBeatId}'.", beatId: startingBeatId);
                throw new KeyNotFoundException($"Couldn't find a beat with name or id '{startingBeatId}'");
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

            string beatName = GetBeatName(_currentBeat?.Id);
            string locationDesc = !string.IsNullOrEmpty(beatName) ? $" in '{beatName}'" : string.Empty;
            string reason = _activeResultDescription ?? "Variable value modified";

            OnTrace?.Invoke(new SimulatorTraceEvent
            {
                Type = SimulatorTraceType.VariableMutated,
                BeatName = !string.IsNullOrEmpty(_currentBeat?.Name) ? _currentBeat.Name : _currentBeat?.Id ?? string.Empty,
                BeatId = _currentBeat?.Id ?? string.Empty,
                LineId = _activeLineId,
                ChoiceId = _activeChoiceId,
                Message = $"Variable '{details.Name}' changed{locationDesc}: {details.PrevValue} ➔ {details.NewValue}",
                Reason = reason
            });

            _onVarChanged?.Invoke(details);
        }

        public SimulatorStateDTO ExportState()
        {
            return new SimulatorStateDTO
            {
                CurrentBeatId = _currentBeat.Id,
                NextLineIndex = _nextLine,
                BlackboardState = _blackboard.GetSnapshots()
            };
        }

        public void ImportState(SimulatorStateDTO state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));

            if (!_beatsById.TryGetValue(state.CurrentBeatId, out var beat))
            {
                throw new KeyNotFoundException($"Cannot import state: Beat '{state.CurrentBeatId}' does not exist.");
            }

            _currentBeat = beat;
            _nextLine = state.NextLineIndex;

            _isRestoringState = true;
            try
            {
                foreach (var snapshot in state.BlackboardState)
                {
                    _blackboard.SetValue(snapshot.Id, snapshot.Value, notify: false);
                }
            }
            finally
            {
                _isRestoringState = false;
            }
        }

        public void RestoreBlackboard(IEnumerable<StoryVarSnapshot> snapshots)
        {
            if (snapshots == null) return;
            _isRestoringState = true;
            try
            {
                foreach (var snapshot in snapshots)
                {
                    if (_blackboard.Contains(snapshot.Id))
                    {
                        _blackboard.SetValue(snapshot.Id, snapshot.Value, notify: false);
                    }
                }
            }
            finally
            {
                _isRestoringState = false;
            }
        }

        public SimLine ConsumeRestoredLine()
        {
            if (_nextLine == 0) throw new InvalidOperationException("Cannot consume restored line when NextLineIndex is 0.");

            int restoredIndex = _nextLine - 1;
            Line line = _currentBeat.Lines[restoredIndex];

            // Build SimLine, but crucially DO NOT apply results again.
            var choices = (IsAtLastLine() && !_currentBeat.AutoChoice) ? CollectSimChoices() : new List<SimChoice>();

            return new SimLine
            {
                CharId = line.CharacterId,
                Text = line.Txt,
                IsLastLine = IsAtLastLine(),
                Choices = choices,
                ConditionEval = null, // Already evaluated previously
                ResultsExpressions = new List<string>()
            };
        }

        public SimLine GetNextLineAndApplyResults()
        {
            if (_nextLine >= _currentBeat.Lines.Count)
            {
                LogDiagnostic(DiagnosticLevel.Warning, "Attempted to get next line but no more lines exist.", beatId: _currentBeat.Id);
                throw new InvalidOperationException("No more lines in the current beat.");
            }

            Line nextLine = null!;
            ConditionEval? conditionEval = null;
            bool foundValidLine = false;

            // Empty-Line Fast-Forward Loop
            while (_nextLine < _currentBeat.Lines.Count)
            {
                nextLine = _currentBeat.Lines[_nextLine];
                _nextLine++;

                conditionEval = IsConditionalMet(nextLine, nextLine.Id);

                if (conditionEval?.Result ?? true)
                {
                    // Mutation occurs immediately
                    string lineDesc = string.IsNullOrEmpty(nextLine.Txt) ? "dialogue line" : $"line '{nextLine.Txt}'";
                    ApplyResults(nextLine.Results, nextLine.Id, null, lineDesc);
                    foundValidLine = true;
                }
                else
                {
                    OnTrace?.Invoke(new SimulatorTraceEvent
                    {
                        Type = SimulatorTraceType.LineSkipped,
                        BeatName = !string.IsNullOrEmpty(_currentBeat.Name) ? _currentBeat.Name : _currentBeat.Id,
                        BeatId = _currentBeat.Id,
                        LineId = nextLine.Id,
                        Message = $"Line skipped in '{GetBeatName(_currentBeat.Id)}' (Speaker: '{GetSpeakerName(nextLine.CharacterId)}', Text: '{nextLine.Txt}')",
                        Reason = $"Condition [{conditionEval?.Expression}] evaluated to FALSE"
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
                    BeatName = !string.IsNullOrEmpty(_currentBeat.Name) ? _currentBeat.Name : _currentBeat.Id,
                    BeatId = _currentBeat.Id,
                    LineId = nextLine.Id,
                    Message = $"Fast-forwarded empty line in '{GetBeatName(_currentBeat.Id)}'",
                    Reason = "Line has no display text"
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
                nextLine = new Line { Id = nextLine?.Id ?? string.Empty, Txt = string.Empty, CharacterId = nextLine?.CharacterId ?? string.Empty };
            }

            var choices = (IsAtLastLine() && !_currentBeat.AutoChoice) ? CollectSimChoices() : new List<SimChoice>();

            OnTrace?.Invoke(new SimulatorTraceEvent
            {
                Type = SimulatorTraceType.LineExecuted,
                BeatName = !string.IsNullOrEmpty(_currentBeat.Name) ? _currentBeat.Name : _currentBeat.Id,
                BeatId = _currentBeat.Id,
                LineId = nextLine.Id,
                Message = $"Line presented in '{GetBeatName(_currentBeat.Id)}' (Speaker: '{GetSpeakerName(nextLine.CharacterId)}', Text: '{nextLine.Txt}')"
            });

            return new SimLine
            {
                CharId = nextLine.CharacterId,
                Text = _blackboard.FormatTemplateText(nextLine.Txt),
                IsLastLine = IsAtLastLine(),
                Choices = choices,
                ConditionEval = conditionEval,
                ResultsExpressions = nextLine.Results.Select(r => StringifyResult(r)).ToList()
            };
        }

        public bool IsLastBeat() => _currentBeat == null || _currentBeat.Choices.Count == 0;
        public bool HasEnded { get; private set; }

        public void GoToNextBeatAndApplyResults(string? choiceId = null)
        {
            ValidateCanAdvanceBeat(choiceId);

            Choice choice = ResolveNextChoice(choiceId);
            string choiceText = string.IsNullOrEmpty(choice.Txt) ? choice.Id : choice.Txt;
            ApplyResults(choice.Results, null, choice.Id, $"choice '{choiceText}'");

            if (string.IsNullOrEmpty(choice.NextBeatId))
            {
                HasEnded = true;
                return;
            }

            if (!_beatsById.TryGetValue(choice.NextBeatId, out var nextBeat))
            {
                LogDiagnostic(DiagnosticLevel.Error, $"Couldn't find destination beat with ID '{choice.NextBeatId}'.", beatId: _currentBeat.Id, choiceId: choice.Id);
                throw new KeyNotFoundException($"Couldn't find the next beat with id '{choice.NextBeatId}'");
            }

            _currentBeat = nextBeat;
            _nextLine = 0;
        }

        public List<Beat> FindRootBeats()
        {
            var nonRootBeatIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var beat in _beats)
            {
                foreach (var choice in beat.Choices)
                {
                    if (!string.IsNullOrEmpty(choice.NextBeatId))
                    {
                        nonRootBeatIds.Add(choice.NextBeatId);
                    }
                }
            }

            return _beats.Where(beat => !nonRootBeatIds.Contains(beat.Id)).ToList();
        }

        public List<StoryVarSnapshot> GetCopyOfStateVars() => _blackboard.GetSnapshots();

        public bool CurrentBeatHasAutoChoice => _currentBeat.AutoChoice;

        private Dictionary<string, Beat> IndexBeats(List<Beat> beats)
        {
            var map = new Dictionary<string, Beat>(beats.Count, StringComparer.Ordinal);
            foreach (var beat in beats)
            {
                if (string.IsNullOrWhiteSpace(beat.Id))
                {
                    LogDiagnostic(DiagnosticLevel.Warning, "Found a beat with a missing or empty ID.");
                    continue;
                }
                map[beat.Id] = beat;
            }
            return map;
        }

        private List<SimChoice> CollectSimChoices()
        {
            var choices = new List<SimChoice>(_currentBeat.Choices.Count);
            foreach (var choice in _currentBeat.Choices)
            {
                choices.Add(new SimChoice
                {
                    Id = choice.Id,
                    Text = _blackboard.FormatTemplateText(choice.Txt),
                    ConditionEval = IsConditionalMet(choice, null, choice.Id),
                    ResultsExpressions = choice.Results.Select(r => StringifyResult(r)).ToList()
                });
            }
            return choices;
        }

        private void ValidateCanAdvanceBeat(string? choiceId)
        {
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

        private Choice ResolveNextChoice(string? choiceId)
        {
            if (_currentBeat.AutoChoice)
            {
                var validChoices = _currentBeat.Choices
                    .Where(c => IsConditionalMet(c, null, c.Id)?.Result ?? true)
                    .ToList();

                if (validChoices.Count == 0)
                {
                    LogDiagnostic(DiagnosticLevel.Error, $"Auto-choice beat '{_currentBeat.Name}' has no valid choices.", beatId: _currentBeat.Id);
                    throw new InvalidOperationException("CHOICE_STARVATION"); // Trigger fallback/starvation gracefully
                }
                if (validChoices.Count > 1)
                {
                    LogDiagnostic(DiagnosticLevel.Warning, $"Auto-choice beat '{_currentBeat.Name}' has {validChoices.Count} valid choices. Transitioning to first valid choice.", beatId: _currentBeat.Id);
                    if (_options.StrictMode)
                    {
                        throw new InvalidOperationException($"Beat '{_currentBeat.Name}' has more than 1 valid auto choice.");
                    }
                }
                var selectedAuto = validChoices[0];
                var autoEval = IsConditionalMet(selectedAuto, null, selectedAuto.Id);
                string targetBeatName = GetBeatName(selectedAuto.NextBeatId);
                string choiceLabel = string.IsNullOrEmpty(selectedAuto.Txt) ? string.Empty : $" '{selectedAuto.Txt}'";
                string currentBeatName = GetBeatName(_currentBeat.Id);
                string reasonStr = autoEval != null
                    ? $"Condition [{autoEval.Expression}] evaluated to TRUE"
                    : "Default unconditional choice / fallback";

                OnTrace?.Invoke(new SimulatorTraceEvent
                {
                    Type = SimulatorTraceType.AutoChoiceSelected,
                    BeatName = !string.IsNullOrEmpty(_currentBeat.Name) ? _currentBeat.Name : _currentBeat.Id,
                    BeatId = _currentBeat.Id,
                    ChoiceId = selectedAuto.Id,
                    Message = $"Auto-Choice{choiceLabel} in '{currentBeatName}' ➔ '{targetBeatName}'",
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
                LogDiagnostic(DiagnosticLevel.Error, $"Beat '{_currentBeat.Name}' has no valid choice matching ID '{choiceId}'.", beatId: _currentBeat.Id, choiceId: choiceId);
                if (_options.StrictMode)
                {
                    throw new InvalidOperationException("CHOICE_STARVATION");
                }
                var fallback = _currentBeat.Choices.FirstOrDefault(c => c.Id == choiceId) ?? _currentBeat.Choices.FirstOrDefault();
                if (fallback != null) return fallback;
                throw new InvalidOperationException("CHOICE_STARVATION");
            }

            if (matchingChoices.Count > 1)
            {
                LogDiagnostic(DiagnosticLevel.Warning, $"Beat '{_currentBeat.Name}' has multiple choices matching ID '{choiceId}'.", beatId: _currentBeat.Id, choiceId: choiceId);
            }

            var chosen = matchingChoices[0];
            string manualTargetBeatName = GetBeatName(chosen.NextBeatId);
            string currentBeat = GetBeatName(_currentBeat.Id);
            string choiceText = string.IsNullOrEmpty(chosen.Txt) ? "(Continue)" : chosen.Txt;

            OnTrace?.Invoke(new SimulatorTraceEvent
            {
                Type = SimulatorTraceType.ChoiceSelected,
                BeatName = !string.IsNullOrEmpty(_currentBeat.Name) ? _currentBeat.Name : _currentBeat.Id,
                BeatId = _currentBeat.Id,
                ChoiceId = chosen.Id,
                Message = $"Player selected '{choiceText}' in '{currentBeat}' ➔ '{manualTargetBeatName}'",
                Reason = choiceText
            });

            return chosen;
        }

        private ConditionEval IsConditionMet(Condition condition, string? lineId = null, string? choiceId = null)
        {
            string varName = _blackboard.GetVarName(condition.StoryVarId);
            StoryValue stateVal = _blackboard.GetValue(condition.StoryVarId);
            ConditionOperator op = ParseOperator(condition.Operator, lineId, choiceId, condition.StoryVarId);

            bool result = stateVal.Type switch
            {
                StoryVarType.Number => EvaluateNumberCondition(stateVal.NumberValue, op, condition.Value, varName, lineId, choiceId, condition.StoryVarId),
                StoryVarType.Boolean => EvaluateBooleanCondition(stateVal.BoolValue, op, condition.Value),
                _ => EvaluateStringCondition(stateVal.StringValue ?? string.Empty, op, condition.Value ?? string.Empty)
            };

            return new ConditionEval
            {
                Result = result,
                Expression = $"{varName} ({stateVal}) {op.Symbol()} {condition.Value}"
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

        private bool EvaluateNumberCondition(double actual, ConditionOperator op, string targetStr, string varName, string? lineId, string? choiceId, string? varId)
        {
            if (!double.TryParse(targetStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double targetNum))
            {
                targetNum = FailWithFallback(
                    DiagnosticLevel.Error,
                    $"Condition value '{targetStr}' cannot be parsed as a number for variable '{varName}'.",
                    0.0,
                    () => new InvalidOperationException($"Condition value '{targetStr}' cannot be parsed as a number for variable '{varName}'."),
                    beatId: _currentBeat.Id,
                    lineId: lineId,
                    choiceId: choiceId,
                    storyVarId: varId);
            }

            return op switch
            {
                ConditionOperator.Equals => Math.Abs(actual - targetNum) < NumberTolerance,
                ConditionOperator.NotEquals => Math.Abs(actual - targetNum) >= 1e-9,
                ConditionOperator.GreaterThan => actual > targetNum,
                ConditionOperator.GreaterThanOrEquals => actual >= targetNum,
                ConditionOperator.LessThan => actual < targetNum,
                ConditionOperator.LessThanOrEquals => actual <= targetNum,
                _ => false
            };
        }

        private static bool EvaluateBooleanCondition(bool actual, ConditionOperator op, string targetStr)
        {
            bool targetBool = bool.TryParse(targetStr, out bool b) && b;
            return op == ConditionOperator.Equals ? (actual == targetBool) : (actual != targetBool);
        }

        private static bool EvaluateStringCondition(string actual, ConditionOperator op, string targetStr)
        {
            bool isEqual = string.Equals(actual, targetStr, StringComparison.Ordinal);
            return op == ConditionOperator.Equals ? isEqual : !isEqual;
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
                Expression = string.Join($" {logicSymbol} ", conditionsEval.Select(r => $"[{r.Expression}]"))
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
                    _blackboard.SetValueRaw(varId, result.Value);
                    break;

                case ResultAction.Add:
                case ResultAction.Subtract:
                    ApplyArithmeticMutation(action, varId, varName, currentVal, result.Value, lineId, choiceId);
                    break;
            }
        }

        private void ApplyArithmeticMutation(ResultAction action, string varId, string varName, StoryValue currentVal, string stepStr, string? lineId, string? choiceId)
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

            if (!double.TryParse(stepStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double stepVal))
            {
                ReportError(
                    $"Result value '{stepStr}' cannot be parsed as a number step for variable '{varName}'.",
                    () => new InvalidOperationException($"Unsupported action: {action} for non-numeric value '{stepStr}'."),
                    beatId: _currentBeat.Id,
                    lineId: lineId,
                    choiceId: choiceId,
                    storyVarId: varId);
                return;
            }

            double sign = action == ResultAction.Add ? 1.0 : -1.0;
            double updated = currentVal.NumberValue + (sign * stepVal);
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
                    string actionDesc = StringifyResult(result);
                    _activeResultDescription = sourceDesc != null
                        ? $"Result '{actionDesc}' applied from {sourceDesc}"
                        : $"Result '{actionDesc}' applied";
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

        private bool IsAtLastLine() => _nextLine >= _currentBeat.Lines.Count;

        private string StringifyResult(Result result)
        {
            string varName = _blackboard.GetVarName(result.StoryVarId);
            string conjunction = result.Action == "set" ? "to" : "by";
            return $"{result.Action} {varName} {conjunction} {result.Value}";
        }

        private string GetBeatName(string? beatId)
        {
            if (string.IsNullOrEmpty(beatId)) return "(End of Story)";
            return _beatsById.TryGetValue(beatId, out var b) && !string.IsNullOrEmpty(b.Name) ? b.Name : beatId;
        }

        private string GetSpeakerName(string? charId)
        {
            if (string.IsNullOrEmpty(charId)) return "Narrator";
            var ch = _story.Characters?.Find(c => string.Equals(c.Id, charId, StringComparison.OrdinalIgnoreCase));
            return ch != null && !string.IsNullOrEmpty(ch.Name) ? ch.Name : charId;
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
                beatName = !string.IsNullOrEmpty(_currentBeat.Name) ? _currentBeat.Name : _currentBeat.Id;
            }

            OnDiagnostic?.Invoke(new SimulatorDiagnostic(level, message, beatName: beatName, lineId: lineId, choiceId: choiceId, storyVarId: storyVarId, beatId: beatId ?? _currentBeat?.Id));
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
