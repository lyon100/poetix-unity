using System;
using System.Collections.Generic;

namespace Poetix.Core
{
    /// <summary>
    /// Validates story graph topology, referencing integrity, and semantic rules,
    /// producing an aggregated <see cref="ValidationReport"/>.
    /// </summary>
    public static class StoryValidator
    {
        /// <summary>
        /// Validates a story for referential integrity across characters, beats, blackboard variables, and choices.
        /// </summary>
        public static ValidationReport Validate(Story? story)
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
                    if (beat != null && !string.IsNullOrEmpty(beat.Id))
                    {
                        string beatName = !string.IsNullOrEmpty(beat.Name) ? beat.Name : beat.Id;
                        if (!beatIds.Add(beat.Id))
                        {
                            report.AddError($"Duplicate beat ID found: '{beat.Id}'", beatName: beatName, beatId: beat.Id);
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
            }

            var varIds = new HashSet<string>(StringComparer.Ordinal);
            var varNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (story.Blackboard != null)
            {
                foreach (var v in story.Blackboard)
                {
                    if (v != null && !string.IsNullOrEmpty(v.Id))
                    {
                        if (!varIds.Add(v.Id))
                        {
                            report.AddWarning($"Duplicate blackboard variable ID declared: '{v.Id}'", storyVarId: v.Id);
                        }

                        if (!string.IsNullOrWhiteSpace(v.Name))
                        {
                            if (!varNames.Add(v.Name))
                            {
                                report.AddWarning($"Duplicate blackboard variable name '{v.Name}' declared.", storyVarId: v.Id);
                            }
                        }
                    }
                }
            }

            if (story.Beats != null)
            {
                foreach (var beat in story.Beats)
                {
                    if (beat == null) continue;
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

                            if (line.Results != null)
                            {
                                foreach (var res in line.Results)
                                {
                                    if (res != null && !string.IsNullOrEmpty(res.StoryVarId) && !varIds.Contains(res.StoryVarId))
                                    {
                                        report.AddError($"Line '{line.Id}' Result references undefined Variable '{res.StoryVarId}'", beatName: beatName, lineId: line.Id, storyVarId: res.StoryVarId, beatId: beat.Id);
                                    }
                                }
                            }

                            if (line.Conditions != null)
                            {
                                foreach (var cond in line.Conditions)
                                {
                                    if (cond != null && !string.IsNullOrEmpty(cond.StoryVarId) && !varIds.Contains(cond.StoryVarId))
                                    {
                                        report.AddError($"Line '{line.Id}' Condition references undefined Variable '{cond.StoryVarId}'", beatName: beatName, lineId: line.Id, storyVarId: cond.StoryVarId, beatId: beat.Id);
                                    }
                                }
                            }
                        }
                    }

                    if (beat.Choices != null)
                    {
                        foreach (var choice in beat.Choices)
                        {
                            if (choice == null) continue;

                            if (!string.IsNullOrEmpty(choice.NextBeatId) && !beatIds.Contains(choice.NextBeatId))
                            {
                                report.AddError($"Choice '{choice.Id}' transitions to undefined Beat '{choice.NextBeatId}'", beatName: beatName, choiceId: choice.Id, beatId: beat.Id);
                            }

                            if (choice.Results != null)
                            {
                                foreach (var res in choice.Results)
                                {
                                    if (res != null && !string.IsNullOrEmpty(res.StoryVarId) && !varIds.Contains(res.StoryVarId))
                                    {
                                        report.AddError($"Choice '{choice.Id}' Result references undefined Variable '{res.StoryVarId}'", beatName: beatName, choiceId: choice.Id, storyVarId: res.StoryVarId, beatId: beat.Id);
                                    }
                                }
                            }

                            if (choice.Conditions != null)
                            {
                                foreach (var cond in choice.Conditions)
                                {
                                    if (cond != null && !string.IsNullOrEmpty(cond.StoryVarId) && !varIds.Contains(cond.StoryVarId))
                                    {
                                        report.AddError($"Choice '{choice.Id}' Condition references undefined Variable '{cond.StoryVarId}'", beatName: beatName, choiceId: choice.Id, storyVarId: cond.StoryVarId, beatId: beat.Id);
                                    }
                                }
                            }
                        }
                    }
                }
            }

            return report;
        }
    }
}
