using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using DialogueSystem;
using DialogueSystem.Core;

namespace DialogueSystem.Editor
{
    [ScriptedImporter(1, "story")]
    public class DialogueImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx)
        {
            string json = File.ReadAllText(ctx.assetPath);
            
            Story storyRoot = null;
            try
            {
                storyRoot = JsonParser.ParseStory(json);
                ValidateStory(storyRoot);
            }
            catch (Exception e)
            {
                ctx.LogImportError($"Failed to parse or validate story: {e.Message}");
                return;
            }

            var asset = ScriptableObject.CreateInstance<DialogueAsset>();
            asset.SetPayload(json);

            ctx.AddObjectToAsset("main obj", asset);
            ctx.SetMainObject(asset);
        }

        private void ValidateStory(Story root)
        {
            var charIds = new HashSet<string>();
            foreach (var ch in root.Characters) charIds.Add(ch.Id);

            var beatIds = new HashSet<string>();
            foreach (var beat in root.Beats) beatIds.Add(beat.Id);

            var varIds = new HashSet<string>();
            foreach (var v in root.Blackboard) varIds.Add(v.Id);

            foreach (var beat in root.Beats)
            {
                foreach (var line in beat.Lines)
                {
                    if (!string.IsNullOrEmpty(line.CharacterId) && !charIds.Contains(line.CharacterId))
                        throw new Exception($"Line {line.Id} references missing Character {line.CharacterId}");
                    
                    foreach (var res in line.Results)
                    {
                        if (!string.IsNullOrEmpty(res.StoryVarId) && !varIds.Contains(res.StoryVarId))
                            throw new Exception($"Line {line.Id} Result references missing Variable {res.StoryVarId}");
                    }
                    foreach (var cond in line.Conditions)
                    {
                        if (!string.IsNullOrEmpty(cond.StoryVarId) && !varIds.Contains(cond.StoryVarId))
                            throw new Exception($"Line {line.Id} Condition references missing Variable {cond.StoryVarId}");
                    }
                }
                foreach (var choice in beat.Choices)
                {
                    if (!string.IsNullOrEmpty(choice.NextBeatId) && !beatIds.Contains(choice.NextBeatId))
                        throw new Exception($"Choice {choice.Id} transitions to missing Beat {choice.NextBeatId}");
                    
                    foreach (var res in choice.Results)
                    {
                        if (!string.IsNullOrEmpty(res.StoryVarId) && !varIds.Contains(res.StoryVarId))
                            throw new Exception($"Choice {choice.Id} Result references missing Variable {res.StoryVarId}");
                    }
                    foreach (var cond in choice.Conditions)
                    {
                        if (!string.IsNullOrEmpty(cond.StoryVarId) && !varIds.Contains(cond.StoryVarId))
                            throw new Exception($"Choice {choice.Id} Condition references missing Variable {cond.StoryVarId}");
                    }
                }
            }
        }
    }
}
