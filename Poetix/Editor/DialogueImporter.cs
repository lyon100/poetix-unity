using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using Poetix;
using Poetix.Core;

namespace Poetix.Editor
{
    [ScriptedImporter(1, "story")]
    public class DialogueImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx)
        {
            string json = File.ReadAllText(ctx.assetPath);
            
            Story storyRoot;
            try
            {
                storyRoot = JsonParser.ParseStory(json);
            }
            catch (Exception e)
            {
                ctx.LogImportError($"Failed to parse story JSON: {e.Message}");
                return;
            }

            var report = StoryValidator.Validate(storyRoot);
            foreach (var warning in report.Warnings)
            {
                ctx.LogImportWarning(warning.ToString());
            }

            if (!report.IsValid)
            {
                foreach (var error in report.Errors)
                {
                    ctx.LogImportError(error.ToString());
                }
                return;
            }

            var asset = ScriptableObject.CreateInstance<DialogueAsset>();
            asset.SetPayload(json);

            string assetName = Path.GetFileNameWithoutExtension(ctx.assetPath);
            ctx.AddObjectToAsset(assetName, asset);
            ctx.SetMainObject(asset);
        }
    }
}
