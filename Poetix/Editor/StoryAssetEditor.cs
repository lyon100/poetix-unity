using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using PoetixSDK.Core;

namespace PoetixSDK.Editor
{
    /// <summary>
    /// Custom Inspector for StoryAsset ScriptableObjects imported from Poetix .poetix files.
    /// Shows the story's title, characters, counts and an issue summary, opens the Story Viewer, and offers constants for code.
    /// </summary>
    [CustomEditor(typeof(StoryAsset))]
    public class StoryAssetEditor : UnityEditor.Editor
    {
        private Story? _cachedStory;
        private string? _cachedPayload;
        private ValidationReport? _lastValidationReport;

        private void OnEnable() => StoryAutoImport.StatusChanged += Repaint;

        private void OnDisable() => StoryAutoImport.StatusChanged -= Repaint;

        public override void OnInspectorGUI()
        {
            var asset = (StoryAsset)target;
            if (asset == null || string.IsNullOrEmpty(asset.JsonPayload))
            {
                EditorGUILayout.HelpBox("StoryAsset payload is empty.", MessageType.Warning);
                return;
            }

            if (_cachedStory == null || !string.Equals(_cachedPayload, asset.JsonPayload, StringComparison.Ordinal))
            {
                try
                {
                    _cachedStory = JsonParser.ParseStory(asset.JsonPayload);
                    _cachedPayload = asset.JsonPayload;
                    _lastValidationReport = null;
                }
                catch (Exception ex)
                {
                    EditorGUILayout.HelpBox($"Failed to parse story payload: {ex.Message}", MessageType.Error);
                    return;
                }
            }

            // Imported assets are drawn read-only; these controls edit the story's import settings instead.
            GUI.enabled = true;

            // --- Header Banner ---
            EditorGUILayout.Space(6);
            var titleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleLeft,
                richText = true
            };

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();

            Texture2D? thumbTex = FindThumbnailTexture(_cachedStory.Thumbnail);
            if (thumbTex != null)
            {
                Rect r = GUILayoutUtility.GetRect(64, 64, GUILayout.Width(64), GUILayout.Height(64));
                GUI.DrawTexture(r, thumbTex, ScaleMode.ScaleToFit);
                EditorGUILayout.Space(8);
            }

            EditorGUILayout.BeginVertical();
            string title = !string.IsNullOrEmpty(_cachedStory.Title) ? _cachedStory.Title : target.name;
            GUILayout.Label(title, titleStyle);

            var wordWrappedStyle = new GUIStyle(EditorStyles.wordWrappedMiniLabel) { richText = true };

            if (!string.IsNullOrEmpty(_cachedStory.Logline))
            {
                string logline = FormatWithDefaultBlackboard(_cachedStory.Logline, _cachedStory.Blackboard);
                GUILayout.Label(logline, wordWrappedStyle);
            }

            if (!string.IsNullOrEmpty(_cachedStory.Synopsis))
            {
                EditorGUILayout.Space(2);
                string synopsis = FormatWithDefaultBlackboard(_cachedStory.Synopsis, _cachedStory.Blackboard);
                GUILayout.Label($"<i>{synopsis}</i>", wordWrappedStyle);
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(6);

            DrawCharacters(asset, _cachedStory);

            EditorGUILayout.Space(6);

            DrawConstants(asset, _cachedStory);

            EditorGUILayout.Space(6);

            // --- Stats Card ---
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Story", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Beats", (_cachedStory.Beats?.Count(b => b != null && b.DeletedAt == null) ?? 0).ToString());
            EditorGUILayout.LabelField("Characters", (_cachedStory.Characters?.Count ?? 0).ToString());
            EditorGUILayout.LabelField("Variables", (_cachedStory.Blackboard?.Count ?? 0).ToString());

            _lastValidationReport ??= StoryValidator.Validate(_cachedStory);
            int problems = _lastValidationReport.Errors.Count + _lastValidationReport.Warnings.Count;
            string summary = problems == 0
                ? "No problems found"
                : $"{problems} {(problems == 1 ? "problem" : "problems")} — see Issues in the Story Viewer";
            EditorGUILayout.LabelField("Issues", summary);
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(8);

            // --- Action Buttons ---
            if (GUILayout.Button("Open in Story Viewer", GUILayout.Height(28)))
            {
                StoryViewerWindow.OpenWithAsset(asset);
            }
        }

        /// <summary>
        /// Lists the story's characters with their portraits. They come from the Poetix app and update by themselves when
        /// the story is imported, so they are shown read-only.
        /// </summary>
        private static void DrawCharacters(StoryAsset asset, Story story)
        {
            var characters = story.Characters;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Characters", EditorStyles.boldLabel);

            if (characters == null || characters.Count == 0)
            {
                EditorGUILayout.LabelField("This story has no characters.", EditorStyles.miniLabel);
                EditorGUILayout.EndVertical();
                return;
            }

            string path = AssetDatabase.GetAssetPath(asset);
            bool busy = StoryAutoImport.IsBusy(path);
            bool missing = false;
            foreach (var character in characters)
            {
                if (character == null || string.IsNullOrEmpty(character.Id)) continue;
                string label = string.IsNullOrEmpty(character.Name) ? "(no name)" : character.Name;
                var portrait = asset.GetPortrait(character.Id);

                if (portrait != null)
                {
                    using (new EditorGUI.DisabledScope(true))
                    {
                        EditorGUILayout.ObjectField(label, portrait, typeof(Sprite), false);
                    }
                }
                else if (string.IsNullOrWhiteSpace(character.Img))
                {
                    EditorGUILayout.LabelField(label, "No image in the Poetix app");
                }
                else
                {
                    missing = true;
                    EditorGUILayout.LabelField(label, busy ? "Downloading..." : "Not downloaded");
                }
            }

            var problems = StoryAutoImport.GetProblems(path);
            if (problems.Length > 0) EditorGUILayout.HelpBox(string.Join("\n", problems), MessageType.Warning);
            if (missing || problems.Length > 0)
            {
                using (new EditorGUI.DisabledScope(busy))
                {
                    if (GUILayout.Button(busy ? "Downloading..." : "Try Again")) StoryAutoImport.Enqueue(path);
                }
            }
            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// Offers the story's constants file, for people writing code. Nothing is created until someone asks for it.
        /// </summary>
        private static void DrawConstants(StoryAsset asset, Story story)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Constants for Code", EditorStyles.boldLabel);

            string? path = StoryConstantsFile.PathOf(asset);
            if (path == null)
            {
                EditorGUILayout.LabelField("Write code without typos. Create a C# file with constants for beat and variable names, " +
                                           "kept up to date with the story. Only needed if you write code.", EditorStyles.wordWrappedMiniLabel);
                if (GUILayout.Button("Generate"))
                {
                    // Generating re-imports the story, which replaces this Inspector's target, so it runs after this GUI pass.
                    EditorApplication.delayCall += () =>
                    {
                        if (asset != null) EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(StoryConstantsFile.Generate(asset)));
                    };
                }
            }
            else
            {
                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUILayout.ObjectField("File", AssetDatabase.LoadMainAssetAtPath(path), typeof(UnityEngine.Object), false);
                }
                string prefix = StoryConstantsFile.PrefixOf(asset) ?? string.Empty;
                EditorGUILayout.LabelField($"Use {prefix}Beats and {prefix}Variables in your code.",
                    EditorStyles.wordWrappedMiniLabel);
                EditorGUILayout.LabelField("This file updates with the story. If a beat or variable is renamed or removed, code using it " +
                                           "shows a compile error, so you know what to fix. Delete the file to stop using it.",
                    EditorStyles.wordWrappedMiniLabel);
            }

            var duplicates = story.Beats?
                .Where(b => b != null && b.DeletedAt == null && !string.IsNullOrWhiteSpace(b.Name))
                .GroupBy(b => b.Name, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();
            if (duplicates != null && duplicates.Count > 0)
            {
                EditorGUILayout.HelpBox($"Beats with the same name can't be told apart from code: {string.Join(", ", duplicates)}. Rename them in the Poetix app.",
                    MessageType.Warning);
            }
            EditorGUILayout.EndVertical();
        }

        private static Texture2D? FindThumbnailTexture(string? thumbnail)
        {
            if (string.IsNullOrEmpty(thumbnail)) return null;
            if (thumbnail!.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                thumbnail.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            // 1. Direct path check
            var directTex = AssetDatabase.LoadAssetAtPath<Texture2D>(thumbnail);
            if (directTex != null) return directTex;
            var directSprite = AssetDatabase.LoadAssetAtPath<Sprite>(thumbnail);
            if (directSprite != null && directSprite.texture != null) return directSprite.texture;

            string searchName = Path.GetFileNameWithoutExtension(thumbnail);
            if (string.IsNullOrEmpty(searchName)) return null;

            // 2. Texture2D asset search
            string[] guids = AssetDatabase.FindAssets($"{searchName} t:Texture2D");
            if (guids != null && guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex != null) return tex;
            }

            // 3. Sprite asset search
            guids = AssetDatabase.FindAssets($"{searchName} t:Sprite");
            if (guids != null && guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null && sprite.texture != null) return sprite.texture;
            }

            return null;
        }

        private static string FormatWithDefaultBlackboard(string? text, System.Collections.Generic.IEnumerable<StoryVar>? blackboard)
        {
            if (string.IsNullOrEmpty(text) || !text!.Contains("{{")) return text ?? string.Empty;
            try
            {
                var options = new SimulatorOptions { StrictMode = false };
                var bb = new RuntimeBlackboard(blackboard ?? System.Linq.Enumerable.Empty<StoryVar>(), options);
                return bb.FormatTemplateText(text);
            }
            catch
            {
                return text;
            }
        }
    }
}
