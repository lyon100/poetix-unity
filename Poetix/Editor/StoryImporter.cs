using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using PoetixSDK;
using PoetixSDK.Core;

namespace PoetixSDK.Editor
{
    [ScriptedImporter(5, "poetix")]
    public class StoryImporter : ScriptedImporter
    {
        internal const string MainObjectIdentifier = "Story";

        /// <summary>A character's portrait, stored by asset GUID so it can be resolved safely during import.</summary>
        [Serializable]
        private class PortraitAssignment
        {
            public string characterId = string.Empty;
            public string spriteGuid = string.Empty;
            public string spriteName = string.Empty;
        }

        // Kept in the .poetix file's import settings (its .meta), so the assignments survive re-importing an updated
        // story from the Poetix app. Written by CharacterPortraitImporter.
        [SerializeField, HideInInspector]
        private List<PortraitAssignment> portraits = new();

        // The story's generated constants file, if it has one (see StoryConstantsFile). The prefix is fixed when the file
        // is created, so renaming the story doesn't rename classes that game code uses.
        [SerializeField, HideInInspector]
        private string constantsFileGuid = string.Empty;
        [SerializeField, HideInInspector]
        private string constantsPrefix = string.Empty;

        /// <summary>
        /// The story in the Poetix app that this file gets its updates from (see <see cref="StorySync"/>). It's committed with
        /// the project so teammates see the link and every update gets the same version, but the sync key that reads the
        /// story is kept on each machine.
        /// </summary>
        [Serializable]
        internal class PoetixLink
        {
            public string storyId = string.Empty;
            // "draft" or a snapshot id. Pinned per file, so a project can hold several versions of a story side by side.
            public string versionId = string.Empty;
            // The snapshot's name at the last update. Empty for the live draft and for a snapshot without a name.
            public string versionName = string.Empty;
            public bool isSnapshot;
            public string snapshotDate = string.Empty;
            public string etag = string.Empty;
            public string updatedAt = string.Empty;
        }

        [SerializeField, HideInInspector]
        private PoetixLink link = new();

        internal PoetixLink Link => link ??= new PoetixLink();
        internal bool IsLinked => !string.IsNullOrEmpty(Link.storyId);

        /// <summary>Saves the link with the story's import settings. The caller re-imports the story.</summary>
        internal void SetLink(PoetixLink? newLink)
        {
            link = newLink ?? new PoetixLink();
            EditorUtility.SetDirty(this);
        }

        internal string ConstantsFileGuid => constantsFileGuid;
        internal string ConstantsPrefix => constantsPrefix;

        internal void TrackConstantsFile(string guid, string prefix)
        {
            constantsFileGuid = guid;
            constantsPrefix = prefix;
            EditorUtility.SetDirty(this);
            SaveAndReimport();
        }

        /// <summary>The characters that have a portrait, with the portrait's project path. A missing file gives an empty path.</summary>
        internal Dictionary<string, string> PortraitPaths()
        {
            var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var assignment in portraits)
            {
                if (assignment == null || string.IsNullOrEmpty(assignment.characterId)) continue;
                paths[assignment.characterId] = AssetDatabase.GUIDToAssetPath(assignment.spriteGuid);
            }
            return paths;
        }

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

            var asset = ScriptableObject.CreateInstance<StoryAsset>();
            asset.SetPayload(json);
            asset.SetPortraits(ResolvePortraits(ctx));
            asset.name = Path.GetFileNameWithoutExtension(ctx.assetPath);

            // The identifier decides the object's ID inside the file, which scenes use to reference the story. It must not
            // come from the file name: renaming the file (as Change Version... does) would break every reference.
            ctx.AddObjectToAsset(MainObjectIdentifier, asset);
            ctx.SetMainObject(asset);
        }

        private List<CharacterPortrait> ResolvePortraits(AssetImportContext ctx)
        {
            var resolved = new List<CharacterPortrait>();
            foreach (var assignment in portraits)
            {
                if (assignment == null || string.IsNullOrEmpty(assignment.characterId) || string.IsNullOrEmpty(assignment.spriteGuid)) continue;

                string path = AssetDatabase.GUIDToAssetPath(assignment.spriteGuid);
                if (string.IsNullOrEmpty(path))
                {
                    ctx.LogImportWarning($"The portrait for character '{assignment.characterId}' no longer exists. Assign it again in the story's Characters list.");
                    continue;
                }

                // Re-imports the story when the image changes, and makes sure it is imported before it is loaded here.
                ctx.DependsOnArtifact(path);
                Sprite? sprite = LoadSprite(path, assignment.spriteName);
                if (sprite != null)
                {
                    resolved.Add(new CharacterPortrait { characterId = assignment.characterId, portrait = sprite });
                }
            }
            return resolved;
        }

        private static Sprite? LoadSprite(string path, string spriteName)
        {
            Sprite? first = null;
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (obj is not Sprite sprite) continue;
                if (string.IsNullOrEmpty(spriteName) || sprite.name == spriteName) return sprite;
                first ??= sprite;
            }
            return first;
        }

        /// <summary>
        /// Assigns portraits to characters of a story and re-imports it. A null sprite removes the character's portrait.
        /// The assignments are saved in the story's import settings, so they survive re-importing the .poetix file. Nothing
        /// is re-imported when the story already has these portraits.
        /// </summary>
        /// <returns>False when the asset is not an imported .poetix file.</returns>
        internal static bool SetPortraits(StoryAsset story, IReadOnlyDictionary<string, Sprite?> changes)
        {
            string storyPath = AssetDatabase.GetAssetPath(story);
            if (AssetImporter.GetAtPath(storyPath) is not StoryImporter importer) return false;

            bool changed = false;
            foreach (var change in changes)
            {
                string spritePath = change.Value != null ? AssetDatabase.GetAssetPath(change.Value) : string.Empty;
                string spriteGuid = string.IsNullOrEmpty(spritePath) ? string.Empty : AssetDatabase.AssetPathToGUID(spritePath);
                var current = importer.portraits.Find(a => a != null && string.Equals(a.characterId, change.Key, StringComparison.OrdinalIgnoreCase));
                if (spriteGuid.Length == 0 ? current == null : current != null && current.spriteGuid == spriteGuid && current.spriteName == change.Value!.name) continue;

                changed = true;
                importer.portraits.RemoveAll(a => a == null || string.Equals(a.characterId, change.Key, StringComparison.OrdinalIgnoreCase));
                if (spriteGuid.Length == 0) continue;
                importer.portraits.Add(new PortraitAssignment
                {
                    characterId = change.Key,
                    spriteGuid = spriteGuid,
                    spriteName = change.Value!.name
                });
            }

            if (!changed) return true;
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
            return true;
        }

        /// <summary>Creates a new template .poetix asset in the currently selected Assets directory.</summary>
        [MenuItem("Assets/Create/Poetix/New Story Template (.poetix)", false, 11)]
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

            string templatePath = AssetDatabase.GenerateUniqueAssetPath(Path.Combine(folder, "NewStory.poetix").Replace('\\', '/'));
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
            var asset = AssetDatabase.LoadAssetAtPath<StoryAsset>(templatePath);
            if (asset != null)
            {
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }
        }
    }
}
