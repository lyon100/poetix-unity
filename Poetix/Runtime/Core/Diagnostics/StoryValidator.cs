using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace PoetixSDK.Core
{
    /// <summary>
    /// Validates story graph topology, referencing integrity, and semantic rules,
    /// producing an aggregated <see cref="ValidationReport"/>.
    /// </summary>
    /// <remarks>
    /// Messages name things the way the Poetix app shows them (beat names, line and choice positions, variable names)
    /// and never include IDs. The IDs stay available on each <see cref="SimulatorDiagnostic"/>.
    /// </remarks>
    public static class StoryValidator
    {
        private static readonly Regex TemplateRegex = new(@"\{\{([^{}]*)\}\}", RegexOptions.Compiled);

        /// <summary>
        /// Validates a story for referential integrity across characters, beats, blackboard variables, and choices.
        /// </summary>
        /// <param name="story">The story graph to validate.</param>
        /// <param name="allowEmptyNextBeatId">When <see langword="false"/>, choices with an empty <see cref="Choice.NextBeatId"/> are reported as errors.</param>
        public static ValidationReport Validate(Story? story, bool allowEmptyNextBeatId = true)
        {
            var report = new ValidationReport();
            if (story == null)
            {
                report.AddError("Story graph is null or empty.");
                return report;
            }

            var charIds = new HashSet<string>(StringComparer.Ordinal);
            if (story.Characters != null)
            {
                foreach (var ch in story.Characters)
                {
                    if (ch != null && !string.IsNullOrEmpty(ch.Id))
                    {
                        if (!charIds.Add(ch.Id))
                        {
                            report.AddWarning($"Character '{CharacterLabel(ch)}' has the same ID as another character.");
                        }
                    }
                }
            }

            var sceneIds = new HashSet<string>(StringComparer.Ordinal);
            if (story.Scenes != null)
            {
                foreach (var sc in story.Scenes)
                {
                    if (sc != null && !string.IsNullOrEmpty(sc.Id))
                    {
                        if (!sceneIds.Add(sc.Id))
                        {
                            report.AddWarning($"Scene '{SceneLabel(sc)}' has the same ID as another scene.");
                        }
                    }
                }
            }

            var beatIds = new HashSet<string>(StringComparer.Ordinal);
            var beatNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (story.Beats != null)
            {
                foreach (var beat in story.Beats)
                {
                    if (beat == null || beat.DeletedAt != null)
                    {
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(beat.Id))
                    {
                        string beatName = !string.IsNullOrWhiteSpace(beat.Name) ? beat.Name : "<unnamed>";
                        report.AddError($"Beat '{BeatLabel(beat)}' has no ID.", beatName: beatName);
                        continue;
                    }

                    string resolvedBeatName = !string.IsNullOrEmpty(beat.Name) ? beat.Name : beat.Id;
                    if (!beatIds.Add(beat.Id))
                    {
                        report.AddError($"Beat '{BeatLabel(beat)}' has the same ID as another beat.", beatName: resolvedBeatName, beatId: beat.Id);
                    }

                    if (!string.IsNullOrWhiteSpace(beat.Name))
                    {
                        if (!beatNames.Add(beat.Name))
                        {
                            report.AddWarning(
                                $"Two beats are named '{beat.Name}'. Dialogues are started by beat name, so it's unclear which one starts.",
                                beatName: beat.Name,
                                beatId: beat.Id);
                        }
                    }
                }
            }

            var varIds = new HashSet<string>(StringComparer.Ordinal);
            var varTypesById = new Dictionary<string, StoryVarType>(StringComparer.Ordinal);
            var varNamesById = new Dictionary<string, string>(StringComparer.Ordinal);
            var varNamesIgnoreCase = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var varTrimmedNameCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            if (story.Blackboard != null)
            {
                foreach (var v in story.Blackboard)
                {
                    if (v != null && !string.IsNullOrEmpty(v.Id))
                    {
                        string varLabel = VariableLabel(v);
                        if (!varIds.Add(v.Id))
                        {
                            report.AddError($"Variable '{varLabel}' has the same ID as another variable.", storyVarId: v.Id);
                        }
                        varNamesById[v.Id] = varLabel;

                        if (EnumHelpers.TryParseStoryVarType(v.Type, out var expectedType))
                        {
                            varTypesById[v.Id] = expectedType;
                            if (v.HasExplicitValue && v.Value.Type != expectedType)
                            {
                                report.AddError($"Variable '{varLabel}' has a starting value that doesn't match its type ({v.Type}).", storyVarId: v.Id);
                            }
                        }
                        else
                        {
                            report.AddError($"Variable '{varLabel}' has an unknown type '{v.Type}'.", storyVarId: v.Id);
                        }

                        if (!string.IsNullOrWhiteSpace(v.Name))
                        {
                            if (!varNamesIgnoreCase.Add(v.Name))
                            {
                                report.AddWarning($"Two variables are named '{v.Name}'.", storyVarId: v.Id);
                            }

                            string trimmedName = v.Name.Trim();
                            varTrimmedNameCounts.TryGetValue(trimmedName, out int existingCount);
                            varTrimmedNameCounts[trimmedName] = existingCount + 1;
                        }
                    }
                }
            }

            var vars = new VarLookup(varIds, varTypesById, varNamesById);

            if (story.Beats != null)
            {
                foreach (var beat in story.Beats)
                {
                    if (beat == null || beat.DeletedAt != null) continue;
                    string beatName = !string.IsNullOrEmpty(beat.Name) ? beat.Name : beat.Id;
                    string beatLabel = BeatLabel(beat);

                    if (story.Scenes != null && story.Scenes.Count > 0 && !string.IsNullOrEmpty(beat.SceneId))
                    {
                        if (!sceneIds.Contains(beat.SceneId))
                        {
                            report.AddError($"Beat '{beatLabel}' belongs to a scene that doesn't exist.", beatName: beatName, beatId: beat.Id);
                        }
                    }

                    if (beat.Lines != null)
                    {
                        for (int i = 0; i < beat.Lines.Count; i++)
                        {
                            var line = beat.Lines[i];
                            if (line == null) continue;
                            var owner = new Owner($"line {i + 1} in '{beatLabel}'", $"line {i + 1} of '{beatLabel}'", beatName, beat.Id, line.Id, null);

                            if (!string.IsNullOrEmpty(line.CharacterId) && !charIds.Contains(line.CharacterId))
                            {
                                report.AddError($"{Capitalize(owner.In)} is spoken by a character that doesn't exist.", beatName: beatName, lineId: line.Id, beatId: beat.Id);
                            }

                            ValidateTemplateTokens(line.Txt, owner, varTrimmedNameCounts, report);

                            if (line.Results != null)
                            {
                                foreach (var res in line.Results)
                                {
                                    if (res == null) continue;
                                    ValidateResult(res, owner, vars, report);
                                }
                            }

                            if (line.Conditions != null)
                            {
                                foreach (var cond in line.Conditions)
                                {
                                    if (cond == null) continue;
                                    ValidateCondition(cond, owner, vars, report);
                                }
                            }
                        }
                    }

                    if (beat.Choices != null)
                    {
                        int unconditionalAutoChoices = 0;
                        for (int i = 0; i < beat.Choices.Count; i++)
                        {
                            var choice = beat.Choices[i];
                            if (choice == null) continue;
                            var owner = new Owner($"choice {i + 1} in '{beatLabel}'", $"choice {i + 1} of '{beatLabel}'", beatName, beat.Id, null, choice.Id);

                            if (string.IsNullOrWhiteSpace(choice.NextBeatId))
                            {
                                if (!allowEmptyNextBeatId)
                                {
                                    report.AddError($"{Capitalize(owner.In)} has no target beat.", beatName: beatName, choiceId: choice.Id, beatId: beat.Id);
                                }
                            }
                            else if (!beatIds.Contains(choice.NextBeatId))
                            {
                                report.AddError($"{Capitalize(owner.In)} leads to a beat that doesn't exist.", beatName: beatName, choiceId: choice.Id, beatId: beat.Id);
                            }

                            if (beat.AutoChoice)
                            {
                                if (choice.Conditions == null || choice.Conditions.Count == 0) unconditionalAutoChoices++;
                            }
                            else if (string.IsNullOrWhiteSpace(choice.Txt))
                            {
                                report.AddWarning($"{Capitalize(owner.In)} has no text.", beatName: beatName, choiceId: choice.Id, beatId: beat.Id);
                            }

                            ValidateTemplateTokens(choice.Txt, owner, varTrimmedNameCounts, report);

                            if (choice.Results != null)
                            {
                                foreach (var res in choice.Results)
                                {
                                    if (res == null) continue;
                                    ValidateResult(res, owner, vars, report);
                                }
                            }

                            if (choice.Conditions != null)
                            {
                                foreach (var cond in choice.Conditions)
                                {
                                    if (cond == null) continue;
                                    ValidateCondition(cond, owner, vars, report);
                                }
                            }
                        }

                        // The runtime stops the dialogue when more than one auto choice passes.
                        if (unconditionalAutoChoices > 1)
                        {
                            report.AddWarning(
                                $"Beat '{beatLabel}' is set to Auto, but {unconditionalAutoChoices} of its choices have no conditions. Only one choice can pass in an Auto beat, so reaching it stops the dialogue with an error.",
                                beatName: beatName,
                                beatId: beat.Id);
                        }
                    }
                }
            }

            return report;
        }

        /// <summary>
        /// Finds content that is harmless at runtime but worth tidying up: variables that no line or choice uses,
        /// characters with no lines, and empty lines that change no variables.
        /// </summary>
        /// <remarks>
        /// Kept separate from <see cref="Validate"/> so these hints are not logged on every import. Empty lines that
        /// change variables are not reported, since they are a common way to apply results without showing text.
        /// </remarks>
        /// <param name="story">The story to check.</param>
        /// <returns>Warning-level diagnostics, one per finding.</returns>
        public static List<SimulatorDiagnostic> FindCleanup(Story? story)
        {
            var hints = new List<SimulatorDiagnostic>();
            if (story == null) return hints;

            var usedVarIds = new HashSet<string>(StringComparer.Ordinal);
            var usedTemplateNames = new HashSet<string>(StringComparer.Ordinal);
            var speakingCharIds = new HashSet<string>(StringComparer.Ordinal);

            CollectTemplateNames(story.Logline, usedTemplateNames);
            CollectTemplateNames(story.Synopsis, usedTemplateNames);

            if (story.Beats != null)
            {
                foreach (var beat in story.Beats)
                {
                    if (beat == null || beat.DeletedAt != null) continue;
                    string beatName = !string.IsNullOrEmpty(beat.Name) ? beat.Name : beat.Id;

                    if (beat.Lines != null)
                    {
                        for (int i = 0; i < beat.Lines.Count; i++)
                        {
                            var line = beat.Lines[i];
                            if (line == null) continue;

                            if (!string.IsNullOrEmpty(line.CharacterId)) speakingCharIds.Add(line.CharacterId);
                            CollectTemplateNames(line.Txt, usedTemplateNames);
                            CollectVarIds(line, usedVarIds);
                            CollectVarIds(line.Results, usedVarIds);

                            if (string.IsNullOrWhiteSpace(line.Txt) && (line.Results == null || line.Results.Count == 0))
                            {
                                hints.Add(new SimulatorDiagnostic(
                                    DiagnosticLevel.Warning,
                                    $"Line {i + 1} in '{BeatLabel(beat)}' is empty and changes no variables.",
                                    beatName: beatName,
                                    lineId: line.Id,
                                    beatId: beat.Id));
                            }
                        }
                    }

                    if (beat.Choices != null)
                    {
                        foreach (var choice in beat.Choices)
                        {
                            if (choice == null) continue;
                            CollectTemplateNames(choice.Txt, usedTemplateNames);
                            CollectVarIds(choice, usedVarIds);
                            CollectVarIds(choice.Results, usedVarIds);
                        }
                    }
                }
            }

            if (story.Blackboard != null)
            {
                foreach (var v in story.Blackboard)
                {
                    if (v == null || string.IsNullOrEmpty(v.Id)) continue;
                    if (usedVarIds.Contains(v.Id)) continue;
                    if (!string.IsNullOrWhiteSpace(v.Name) && usedTemplateNames.Contains(v.Name.Trim())) continue;

                    hints.Add(new SimulatorDiagnostic(
                        DiagnosticLevel.Warning,
                        $"Variable '{VariableLabel(v)}' isn't used by any line or choice. Your game code may still use it.",
                        storyVarId: v.Id));
                }
            }

            if (story.Characters != null)
            {
                foreach (var ch in story.Characters)
                {
                    if (ch == null || string.IsNullOrEmpty(ch.Id) || speakingCharIds.Contains(ch.Id)) continue;
                    hints.Add(new SimulatorDiagnostic(DiagnosticLevel.Warning, $"Character '{CharacterLabel(ch)}' has no lines."));
                }
            }

            return hints;
        }

        private readonly struct Owner
        {
            /// <summary>"line 2 in 'Tavern'", used when the owner is the subject.</summary>
            public readonly string In;
            /// <summary>"line 2 of 'Tavern'", used after "used in".</summary>
            public readonly string Of;
            public readonly string BeatName;
            public readonly string BeatId;
            public readonly string? LineId;
            public readonly string? ChoiceId;

            public Owner(string @in, string of, string beatName, string beatId, string? lineId, string? choiceId)
            {
                In = @in;
                Of = of;
                BeatName = beatName;
                BeatId = beatId;
                LineId = lineId;
                ChoiceId = choiceId;
            }
        }

        private readonly struct VarLookup
        {
            public readonly HashSet<string> Ids;
            public readonly Dictionary<string, StoryVarType> TypesById;
            public readonly Dictionary<string, string> NamesById;

            public VarLookup(HashSet<string> ids, Dictionary<string, StoryVarType> typesById, Dictionary<string, string> namesById)
            {
                Ids = ids;
                TypesById = typesById;
                NamesById = namesById;
            }

            public string NameOf(string id) => NamesById.TryGetValue(id, out var name) ? name : id;
        }

        private static void ValidateTemplateTokens(
            string? text,
            Owner owner,
            Dictionary<string, int> varTrimmedNameCounts,
            ValidationReport report)
        {
            if (string.IsNullOrEmpty(text)) return;

            var seenIssues = new HashSet<(string, string)>();
            foreach (Match match in TemplateRegex.Matches(text))
            {
                string varName = match.Groups[1].Value.Trim();
                if (string.IsNullOrEmpty(varName)) continue;

                if (!varTrimmedNameCounts.TryGetValue(varName, out int count) || count == 0)
                {
                    if (seenIssues.Add((InterpolationIssue.MissingVariable, varName)))
                    {
                        report.AddWarning(
                            $"Variable '{varName}' used in {owner.Of} does not exist.",
                            beatName: owner.BeatName,
                            lineId: owner.LineId,
                            choiceId: owner.ChoiceId,
                            beatId: owner.BeatId);
                    }
                }
                else if (count > 1)
                {
                    if (seenIssues.Add((InterpolationIssue.AmbiguousVariable, varName)))
                    {
                        report.AddWarning(
                            $"Variable '{varName}' used in {owner.Of} matches multiple variables.",
                            beatName: owner.BeatName,
                            lineId: owner.LineId,
                            choiceId: owner.ChoiceId,
                            beatId: owner.BeatId);
                    }
                }
            }
        }

        private static void ValidateCondition(Condition cond, Owner owner, VarLookup vars, ValidationReport report)
        {
            string subject = $"A condition on {owner.In}";
            if (string.IsNullOrWhiteSpace(cond.StoryVarId))
            {
                report.AddError($"{subject} has no variable selected.", beatName: owner.BeatName, lineId: owner.LineId, choiceId: owner.ChoiceId, beatId: owner.BeatId);
                return;
            }

            if (!vars.Ids.Contains(cond.StoryVarId))
            {
                report.AddError($"{subject} uses a variable that doesn't exist.", beatName: owner.BeatName, lineId: owner.LineId, choiceId: owner.ChoiceId, storyVarId: cond.StoryVarId, beatId: owner.BeatId);
                return;
            }

            string varName = vars.NameOf(cond.StoryVarId);
            if (!EnumHelpers.TryParseConditionOperator(cond.Operator, out var op))
            {
                report.AddError($"{subject} has an unknown comparison '{cond.Operator}'.", beatName: owner.BeatName, lineId: owner.LineId, choiceId: owner.ChoiceId, storyVarId: cond.StoryVarId, beatId: owner.BeatId);
                return;
            }

            if (vars.TypesById.TryGetValue(cond.StoryVarId, out var varType))
            {
                if (op != ConditionOperator.Equals && op != ConditionOperator.NotEquals)
                {
                    if (varType != StoryVarType.Number || cond.Value.Type != StoryVarType.Number)
                    {
                        string message = varType != StoryVarType.Number
                            ? $"{subject} uses '{cond.Operator}' on '{varName}', which isn't a number."
                            : $"{subject} compares '{varName}' using '{cond.Operator}' with a value that isn't a number.";
                        report.AddError(message, beatName: owner.BeatName, lineId: owner.LineId, choiceId: owner.ChoiceId, storyVarId: cond.StoryVarId, beatId: owner.BeatId);
                    }
                }
                else if (cond.Value.Type != varType)
                {
                    report.AddWarning(
                        $"{subject} compares '{varName}' ({TypeName(varType)}) with a {TypeName(cond.Value.Type)} value.",
                        beatName: owner.BeatName,
                        lineId: owner.LineId,
                        choiceId: owner.ChoiceId,
                        storyVarId: cond.StoryVarId,
                        beatId: owner.BeatId);
                }
            }
        }

        private static void ValidateResult(Result res, Owner owner, VarLookup vars, ValidationReport report)
        {
            string subject = $"A result on {owner.In}";
            if (string.IsNullOrWhiteSpace(res.StoryVarId))
            {
                report.AddError($"{subject} has no variable selected.", beatName: owner.BeatName, lineId: owner.LineId, choiceId: owner.ChoiceId, beatId: owner.BeatId);
                return;
            }

            if (!vars.Ids.Contains(res.StoryVarId))
            {
                report.AddError($"{subject} changes a variable that doesn't exist.", beatName: owner.BeatName, lineId: owner.LineId, choiceId: owner.ChoiceId, storyVarId: res.StoryVarId, beatId: owner.BeatId);
                return;
            }

            string varName = vars.NameOf(res.StoryVarId);
            if (!EnumHelpers.TryParseResultAction(res.Action, out var action))
            {
                report.AddError($"{subject} has an unknown action '{res.Action}'.", beatName: owner.BeatName, lineId: owner.LineId, choiceId: owner.ChoiceId, storyVarId: res.StoryVarId, beatId: owner.BeatId);
                return;
            }

            if (vars.TypesById.TryGetValue(res.StoryVarId, out var varType))
            {
                if (action == ResultAction.Set)
                {
                    if (res.Value.Type != varType)
                    {
                        if (res.Value.Type == StoryVarType.String && string.IsNullOrEmpty(res.Value.StringValue))
                        {
                            report.AddWarning(
                                $"{subject} sets '{varName}' ({TypeName(varType)}) to an empty value.",
                                beatName: owner.BeatName,
                                lineId: owner.LineId,
                                choiceId: owner.ChoiceId,
                                storyVarId: res.StoryVarId,
                                beatId: owner.BeatId);
                        }
                        else
                        {
                            report.AddError(
                                $"{subject} sets '{varName}' ({TypeName(varType)}) to a {TypeName(res.Value.Type)} value.",
                                beatName: owner.BeatName,
                                lineId: owner.LineId,
                                choiceId: owner.ChoiceId,
                                storyVarId: res.StoryVarId,
                                beatId: owner.BeatId);
                        }
                    }
                }
                else if (varType != StoryVarType.Number || res.Value.Type != StoryVarType.Number)
                {
                    string verb = action == ResultAction.Increment ? "increment" : "decrement";
                    string message = varType != StoryVarType.Number
                        ? $"{subject} uses {verb} on '{varName}', which isn't a number."
                        : $"{subject} uses {verb} on '{varName}' with a value that isn't a number.";
                    report.AddError(message, beatName: owner.BeatName, lineId: owner.LineId, choiceId: owner.ChoiceId, storyVarId: res.StoryVarId, beatId: owner.BeatId);
                }
            }
        }

        private static void CollectTemplateNames(string? text, HashSet<string> names)
        {
            if (string.IsNullOrEmpty(text)) return;
            foreach (Match match in TemplateRegex.Matches(text))
            {
                string name = match.Groups[1].Value.Trim();
                if (name.Length > 0) names.Add(name);
            }
        }

        private static void CollectVarIds(Conditional conditional, HashSet<string> ids)
        {
            if (conditional.Conditions == null) return;
            foreach (var cond in conditional.Conditions)
            {
                if (cond != null && !string.IsNullOrEmpty(cond.StoryVarId)) ids.Add(cond.StoryVarId);
            }
        }

        private static void CollectVarIds(List<Result>? results, HashSet<string> ids)
        {
            if (results == null) return;
            foreach (var res in results)
            {
                if (res != null && !string.IsNullOrEmpty(res.StoryVarId)) ids.Add(res.StoryVarId);
            }
        }

        private static string BeatLabel(Beat beat) => !string.IsNullOrWhiteSpace(beat.Name) ? beat.Name : "(unnamed beat)";

        private static string SceneLabel(Scene scene) => !string.IsNullOrWhiteSpace(scene.Name) ? scene.Name : "(unnamed scene)";

        private static string CharacterLabel(Character ch) => !string.IsNullOrWhiteSpace(ch.Name) ? ch.Name : "(unnamed character)";

        private static string VariableLabel(StoryVar v) => !string.IsNullOrWhiteSpace(v.Name) ? v.Name : "(unnamed variable)";

        private static string TypeName(StoryVarType type) => type switch
        {
            StoryVarType.Number => "number",
            StoryVarType.Boolean => "boolean",
            _ => "string"
        };

        private static string Capitalize(string text) =>
            string.IsNullOrEmpty(text) ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
    }
}
