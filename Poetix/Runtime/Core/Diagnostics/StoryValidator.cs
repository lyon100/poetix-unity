using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Poetix.Core
{
    /// <summary>
    /// Validates story graph topology, referencing integrity, and semantic rules,
    /// producing an aggregated <see cref="ValidationReport"/>.
    /// </summary>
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
                            report.AddWarning($"Duplicate character ID declared: '{ch.Id}'");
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
                            report.AddWarning($"Duplicate scene ID declared: '{sc.Id}'");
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
                        report.AddError($"Beat '{beatName}' is missing an ID.", beatName: beatName);
                        continue;
                    }

                    string resolvedBeatName = !string.IsNullOrEmpty(beat.Name) ? beat.Name : beat.Id;
                    if (!beatIds.Add(beat.Id))
                    {
                        report.AddError($"Duplicate beat ID found: '{beat.Id}'", beatName: resolvedBeatName, beatId: beat.Id);
                    }

                    if (!string.IsNullOrWhiteSpace(beat.Name))
                    {
                        if (!beatNames.Add(beat.Name))
                        {
                            report.AddWarning($"Duplicate beat name '{beat.Name}' found.", beatName: beat.Name, beatId: beat.Id);
                        }
                    }
                }
            }

            var varIds = new HashSet<string>(StringComparer.Ordinal);
            var varTypesById = new Dictionary<string, StoryVarType>(StringComparer.Ordinal);
            var varNamesIgnoreCase = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var varTrimmedNameCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            if (story.Blackboard != null)
            {
                foreach (var v in story.Blackboard)
                {
                    if (v != null && !string.IsNullOrEmpty(v.Id))
                    {
                        if (!varIds.Add(v.Id))
                        {
                            report.AddError($"Duplicate blackboard variable ID declared: '{v.Id}'", storyVarId: v.Id);
                        }

                        if (EnumHelpers.TryParseStoryVarType(v.Type, out var expectedType))
                        {
                            varTypesById[v.Id] = expectedType;
                            if (v.HasInvalidRawValue || (v.HasExplicitValue && v.Value.Type != expectedType))
                            {
                                report.AddError($"Blackboard variable '{v.Id}' default value does not match declared type '{v.Type}'.", storyVarId: v.Id);
                            }
                        }
                        else
                        {
                            report.AddError($"Blackboard variable '{v.Id}' has invalid type '{v.Type}'.", storyVarId: v.Id);
                        }

                        if (!string.IsNullOrWhiteSpace(v.Name))
                        {
                            if (!varNamesIgnoreCase.Add(v.Name))
                            {
                                report.AddWarning($"Duplicate blackboard variable name '{v.Name}' declared.", storyVarId: v.Id);
                            }

                            string trimmedName = v.Name.Trim();
                            varTrimmedNameCounts.TryGetValue(trimmedName, out int existingCount);
                            varTrimmedNameCounts[trimmedName] = existingCount + 1;
                        }
                    }
                }
            }

            if (story.Beats != null)
            {
                foreach (var beat in story.Beats)
                {
                    if (beat == null || beat.DeletedAt != null) continue;
                    string beatName = !string.IsNullOrEmpty(beat.Name) ? beat.Name : beat.Id;

                    if (story.Scenes != null && story.Scenes.Count > 0 && !string.IsNullOrEmpty(beat.SceneId))
                    {
                        if (!sceneIds.Contains(beat.SceneId))
                        {
                            report.AddError($"Beat '{beatName}' references undefined Scene '{beat.SceneId}'", beatName: beatName, beatId: beat.Id);
                        }
                    }

                    if (beat.Lines != null)
                    {
                        foreach (var line in beat.Lines)
                        {
                            if (line == null) continue;

                            if (!string.IsNullOrEmpty(line.CharacterId) && !charIds.Contains(line.CharacterId))
                            {
                                report.AddError($"Line '{line.Id}' references undefined Character '{line.CharacterId}'", beatName: beatName, lineId: line.Id, beatId: beat.Id);
                            }

                            ValidateTemplateTokens(line.Txt, $"Line '{line.Id}'", varTrimmedNameCounts, report, beatName, beat.Id, lineId: line.Id, choiceId: null);

                            if (line.Results != null)
                            {
                                foreach (var res in line.Results)
                                {
                                    if (res == null) continue;
                                    ValidateResult(res, $"Line '{line.Id}'", varIds, varTypesById, report, beatName, beat.Id, lineId: line.Id, choiceId: null);
                                }
                            }

                            if (line.Conditions != null)
                            {
                                foreach (var cond in line.Conditions)
                                {
                                    if (cond == null) continue;
                                    ValidateCondition(cond, $"Line '{line.Id}'", varIds, varTypesById, report, beatName, beat.Id, lineId: line.Id, choiceId: null);
                                }
                            }
                        }
                    }

                    if (beat.Choices != null)
                    {
                        foreach (var choice in beat.Choices)
                        {
                            if (choice == null) continue;

                            if (string.IsNullOrWhiteSpace(choice.NextBeatId))
                            {
                                if (!allowEmptyNextBeatId)
                                {
                                    report.AddError($"Choice '{choice.Id}' has no target beat (empty NextBeatId)", beatName: beatName, choiceId: choice.Id, beatId: beat.Id);
                                }
                            }
                            else if (!beatIds.Contains(choice.NextBeatId))
                            {
                                report.AddError($"Choice '{choice.Id}' transitions to undefined Beat '{choice.NextBeatId}'", beatName: beatName, choiceId: choice.Id, beatId: beat.Id);
                            }

                            ValidateTemplateTokens(choice.Txt, $"Choice '{choice.Id}'", varTrimmedNameCounts, report, beatName, beat.Id, lineId: null, choiceId: choice.Id);

                            if (choice.Results != null)
                            {
                                foreach (var res in choice.Results)
                                {
                                    if (res == null) continue;
                                    ValidateResult(res, $"Choice '{choice.Id}'", varIds, varTypesById, report, beatName, beat.Id, lineId: null, choiceId: choice.Id);
                                }
                            }

                            if (choice.Conditions != null)
                            {
                                foreach (var cond in choice.Conditions)
                                {
                                    if (cond == null) continue;
                                    ValidateCondition(cond, $"Choice '{choice.Id}'", varIds, varTypesById, report, beatName, beat.Id, lineId: null, choiceId: choice.Id);
                                }
                            }
                        }
                    }
                }
            }

            return report;
        }

        private static void ValidateTemplateTokens(
            string? text,
            string ownerLabel,
            Dictionary<string, int> varTrimmedNameCounts,
            ValidationReport report,
            string beatName,
            string beatId,
            string? lineId,
            string? choiceId)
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
                            $"{ownerLabel} references missing template variable '{{{{{varName}}}}}'",
                            beatName: beatName,
                            lineId: lineId,
                            choiceId: choiceId,
                            beatId: beatId);
                    }
                }
                else if (count > 1)
                {
                    if (seenIssues.Add((InterpolationIssue.AmbiguousVariable, varName)))
                    {
                        report.AddWarning(
                            $"{ownerLabel} references ambiguous template variable '{{{{{varName}}}}}'",
                            beatName: beatName,
                            lineId: lineId,
                            choiceId: choiceId,
                            beatId: beatId);
                    }
                }
            }
        }

        private static void ValidateCondition(
            Condition cond,
            string ownerLabel,
            HashSet<string> varIds,
            Dictionary<string, StoryVarType> varTypesById,
            ValidationReport report,
            string beatName,
            string beatId,
            string? lineId,
            string? choiceId)
        {
            if (string.IsNullOrWhiteSpace(cond.StoryVarId))
            {
                report.AddError($"{ownerLabel} Condition has no variable selected", beatName: beatName, lineId: lineId, choiceId: choiceId, beatId: beatId);
                return;
            }

            if (!varIds.Contains(cond.StoryVarId))
            {
                report.AddError($"{ownerLabel} Condition references undefined Variable '{cond.StoryVarId}'", beatName: beatName, lineId: lineId, choiceId: choiceId, storyVarId: cond.StoryVarId, beatId: beatId);
                return;
            }

            if (!EnumHelpers.TryParseConditionOperator(cond.Operator, out var op))
            {
                report.AddError($"{ownerLabel} Condition has invalid operator '{cond.Operator}'", beatName: beatName, lineId: lineId, choiceId: choiceId, storyVarId: cond.StoryVarId, beatId: beatId);
                return;
            }

            if (varTypesById.TryGetValue(cond.StoryVarId, out var varType))
            {
                if (op != ConditionOperator.Equals && op != ConditionOperator.NotEquals)
                {
                    if (varType != StoryVarType.Number || cond.Value.Type != StoryVarType.Number)
                    {
                        report.AddError(
                            $"{ownerLabel} Condition relational operator '{cond.Operator}' requires numeric variable and numeric value",
                            beatName: beatName,
                            lineId: lineId,
                            choiceId: choiceId,
                            storyVarId: cond.StoryVarId,
                            beatId: beatId);
                    }
                }
                else if (cond.Value.Type != varType)
                {
                    report.AddWarning(
                        $"{ownerLabel} Condition value type '{cond.Value.Type}' does not match variable '{cond.StoryVarId}' type '{varType}'",
                        beatName: beatName,
                        lineId: lineId,
                        choiceId: choiceId,
                        storyVarId: cond.StoryVarId,
                        beatId: beatId);
                }
            }
        }

        private static void ValidateResult(
            Result res,
            string ownerLabel,
            HashSet<string> varIds,
            Dictionary<string, StoryVarType> varTypesById,
            ValidationReport report,
            string beatName,
            string beatId,
            string? lineId,
            string? choiceId)
        {
            if (string.IsNullOrWhiteSpace(res.StoryVarId))
            {
                report.AddError($"{ownerLabel} Result has no variable selected", beatName: beatName, lineId: lineId, choiceId: choiceId, beatId: beatId);
                return;
            }

            if (!varIds.Contains(res.StoryVarId))
            {
                report.AddError($"{ownerLabel} Result references undefined Variable '{res.StoryVarId}'", beatName: beatName, lineId: lineId, choiceId: choiceId, storyVarId: res.StoryVarId, beatId: beatId);
                return;
            }

            if (!EnumHelpers.TryParseResultAction(res.Action, out var action))
            {
                report.AddError($"{ownerLabel} Result has invalid action '{res.Action}'", beatName: beatName, lineId: lineId, choiceId: choiceId, storyVarId: res.StoryVarId, beatId: beatId);
                return;
            }

            if (varTypesById.TryGetValue(res.StoryVarId, out var varType))
            {
                if (action == ResultAction.Set)
                {
                    if (res.Value.Type != varType)
                    {
                        if (res.Value.Type == StoryVarType.String && string.IsNullOrEmpty(res.Value.StringValue))
                        {
                            report.AddWarning(
                                $"{ownerLabel} Result value is an empty string for {varType} variable '{res.StoryVarId}'",
                                beatName: beatName,
                                lineId: lineId,
                                choiceId: choiceId,
                                storyVarId: res.StoryVarId,
                                beatId: beatId);
                        }
                        else
                        {
                            report.AddError(
                                $"{ownerLabel} Result value type '{res.Value.Type}' does not match variable '{res.StoryVarId}' type '{varType}'",
                                beatName: beatName,
                                lineId: lineId,
                                choiceId: choiceId,
                                storyVarId: res.StoryVarId,
                                beatId: beatId);
                        }
                    }
                }
                else if (varType != StoryVarType.Number || res.Value.Type != StoryVarType.Number)
                {
                    report.AddError(
                        $"{ownerLabel} Result action '{res.Action}' requires numeric variable and numeric value",
                        beatName: beatName,
                        lineId: lineId,
                        choiceId: choiceId,
                        storyVarId: res.StoryVarId,
                        beatId: beatId);
                }
            }
        }
    }
}
