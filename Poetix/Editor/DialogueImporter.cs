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

        /// <summary>Creates a new template .story asset in the currently selected Assets directory.</summary>
        [MenuItem("Assets/Create/Poetix/New Story Template (.story)", false, 11)]
        public static void CreateNewStoryTemplate()
        {
            string folder = "Assets";
            var activeObj = Selection.activeObject;
            if (activeObj != null)
            {
                string path = AssetDatabase.GetAssetPath(activeObj);
                if (!string.IsNullOrEmpty(path))
                {
                    folder = Directory.Exists(path) ? path : (Path.GetDirectoryName(path) ?? "Assets");
                }
            }

            string templatePath = AssetDatabase.GenerateUniqueAssetPath(Path.Combine(folder, "NewStory.story").Replace('\\', '/'));
            string defaultJson = @"{
  ""formatVersion"": 1,
  ""story"": {
    ""_id"": ""story_new"",
    ""title"": ""New Story"",
    ""logline"": ""A fresh dialogue adventure."",
    ""description"": ""Created in Unity"",
    ""characters"": [
      { ""id"": ""hero"", ""name"": ""Hero"", ""description"": ""The main protagonist."", ""img"": """" }
    ],
    ""scenes"": [],
    ""blackboard"": []
  },
  ""beats"": [
    {
      ""_id"": ""root"",
      ""name"": ""Opening"",
      ""storyId"": ""story_new"",
      ""sceneId"": ""scene_default"",
      ""autoChoice"": false,
      ""lines"": [
        {
          ""id"": ""line_1"",
          ""characterId"": ""hero"",
          ""txt"": ""Hello, world! Welcome to Poetix."",
          ""order"": ""a0"",
          ""logic"": ""&&"",
          ""conditions"": [],
          ""results"": []
        }
      ],
      ""choices"": []
    }
  ]
}";
            File.WriteAllText(templatePath, defaultJson);
            AssetDatabase.ImportAsset(templatePath);
            var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>(templatePath);
            if (asset != null)
            {
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }
        }
    }
}
