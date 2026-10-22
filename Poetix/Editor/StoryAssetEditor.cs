using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Poetix.Core;

namespace Poetix.Editor
{
    /// <summary>
    /// Custom Inspector for StoryAsset ScriptableObjects imported from Poetix .poetix files.
    /// Provides story metadata diagnostics, beat/variable stats, and 1-click validation and constants generation.
    /// </summary>
    [CustomEditor(typeof(StoryAsset))]
    public class StoryAssetEditor : UnityEditor.Editor
    {
        private Story? _cachedStory;
        private string? _cachedPayload;
        private ValidationReport? _lastValidationReport;
        private bool _showRawJson = false;
        private bool _showCloudSync = false;
        private bool _isSyncing = false;
        private bool _isImportingPortraits = false;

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

            // --- Stats Card ---
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Story Statistics", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"• Beats:", $"{_cachedStory.Beats?.Count ?? 0} narrative beats");
            EditorGUILayout.LabelField($"• Characters:", $"{_cachedStory.Characters?.Count ?? 0} declared characters");
            EditorGUILayout.LabelField($"• Blackboard Variables:", $"{_cachedStory.Blackboard?.Count ?? 0} state variables");
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(8);

            // --- Action Buttons ---
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Validate Story Graph", GUILayout.Height(28)))
            {
                _lastValidationReport = StoryValidator.Validate(_cachedStory);
            }

            if (GUILayout.Button("Generate Story Constants", GUILayout.Height(28)))
            {
                GenerateConstantsForAsset(asset, _cachedStory);
            }

            EditorGUILayout.EndHorizontal();

            // --- Validation Results Display ---
            if (_lastValidationReport != null)
            {
                EditorGUILayout.Space(6);
                if (_lastValidationReport.IsValid && _lastValidationReport.Warnings.Count == 0)
                {
                    EditorGUILayout.HelpBox("Story graph is 100% valid! (0 errors, 0 warnings)", MessageType.Info);
                }
                else
                {
                    if (!_lastValidationReport.IsValid)
                    {
                        EditorGUILayout.HelpBox($"{_lastValidationReport.Errors.Count} Validation Error(s) Found:", MessageType.Error);
                        foreach (var err in _lastValidationReport.Errors)
                        {
                            EditorGUILayout.LabelField($"• [{err.Level}] {err.Message}", EditorStyles.wordWrappedMiniLabel);
                        }
                    }
                    if (_lastValidationReport.Warnings.Count > 0)
                    {
                        EditorGUILayout.HelpBox($"{_lastValidationReport.Warnings.Count} Warning(s) Found:", MessageType.Warning);
                        foreach (var warn in _lastValidationReport.Warnings)
                        {
                            EditorGUILayout.LabelField($"• [{warn.Level}] {warn.Message}", EditorStyles.wordWrappedMiniLabel);
                        }
                    }
                }
            }

            // --- Raw JSON Foldout ---
            EditorGUILayout.Space(10);
            _showRawJson = EditorGUILayout.Foldout(_showRawJson, "Inspect Raw Story JSON");
            if (_showRawJson)
            {
                EditorGUILayout.TextArea(asset.JsonPayload, GUILayout.MaxHeight(250));
            }

            // --- Cloud Sync Foldout ---
            EditorGUILayout.Space(10);
            _showCloudSync = EditorGUILayout.Foldout(_showCloudSync, "☁ Cloud Sync (Remote Export / CMS)");
            if (_showCloudSync)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField("Synchronize this asset directly with a remote URL:", EditorStyles.wordWrappedMiniLabel);

                // Keyed by asset GUID so the URL survives editor restarts (instance IDs change between sessions).
                string prefKey = $"Poetix_CloudSyncUrl_{AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset))}";
                string url = EditorPrefs.GetString(prefKey, "");
                EditorGUI.BeginChangeCheck();
                url = EditorGUILayout.TextField("URL / Story ID", url);
                if (EditorGUI.EndChangeCheck())
                {
                    EditorPrefs.SetString(prefKey, url);
                }

                EditorGUILayout.BeginHorizontal();
                EditorGUI.BeginDisabledGroup(string.IsNullOrWhiteSpace(url) || _isSyncing);
                if (GUILayout.Button(_isSyncing ? "⏳ Syncing..." : "☁ Sync Latest Story", GUILayout.Height(26)))
                {
                    _ = PerformAssetSyncAsync(url, asset);
                }
                EditorGUI.EndDisabledGroup();

                if (GUILayout.Button("Open Cloud Sync Tool...", GUILayout.Height(26)))
                {
                    StoryCloudSyncWindow.OpenWindow();
                }
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
            }
        }

        /// <summary>
        /// Lists the story's characters with their portraits. Portraits are saved in the story's import settings, so
        /// they survive re-importing the .poetix file.
        /// </summary>
        private void DrawCharacters(StoryAsset asset, Story story)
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

            Dictionary<string, Sprite?>? changes = null;
            foreach (var character in characters)
            {
                if (character == null || string.IsNullOrEmpty(character.Id)) continue;
                string label = string.IsNullOrEmpty(character.Name) ? character.Id : character.Name;
                var current = asset.GetPortrait(character.Id);

                EditorGUI.BeginChangeCheck();
                var picked = (Sprite?)EditorGUILayout.ObjectField(new GUIContent(label, $"Character ID: {character.Id}"),
                    current, typeof(Sprite), false);
                if (EditorGUI.EndChangeCheck())
                {
                    changes ??= new Dictionary<string, Sprite?>(StringComparer.OrdinalIgnoreCase);
                    changes[character.Id] = picked;
                }
            }

            EditorGUILayout.Space(2);
            EditorGUI.BeginDisabledGroup(_isImportingPortraits);
            if (GUILayout.Button(new GUIContent(_isImportingPortraits ? "Importing Portraits..." : "Import Portraits from Poetix",
                    "Downloads each character's image from the Poetix app. Portraits you assigned yourself are kept.")))
            {
                ImportPortraits(asset);
            }
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndVertical();

            if (changes != null)
            {
                // Re-importing replaces this Inspector's target, so it runs after this GUI pass.
                var pending = changes;
                EditorApplication.delayCall += () =>
                {
                    if (asset != null) StoryImporter.SetPortraits(asset, pending);
                };
            }
        }

        private static void GenerateConstantsForAsset(StoryAsset asset, Story story)
        {
            try
            {
                string targetFolder = Path.Combine(Application.dataPath, "Scripts", "Generated");
                if (!Directory.Exists(targetFolder))
                {
                    Directory.CreateDirectory(targetFolder);
                }

                string assetName = !string.IsNullOrEmpty(asset.name) ? asset.name : "Story";
                string prefix = StoryConstantsGenerator.SanitizeIdentifier(assetName);
                string targetFile = Path.Combine(targetFolder, $"{prefix}Constants.cs");
                var options = new StoryConstantsGeneratorOptions
                {
                    Namespace = "Poetix.Generated",
                    ClassPrefix = prefix
                };

                string code = StoryConstantsGenerator.GenerateSource(story, options);
                File.WriteAllText(targetFile, code);
                AssetDatabase.Refresh();

                string relPath = "Assets" + targetFile.Substring(Application.dataPath.Length).Replace('\\', '/');
                EditorUtility.DisplayDialog("Poetix SDK", $"Successfully generated story constants at:\n{relPath}", "OK");
            }
            catch (Exception ex)
            {
                EditorUtility.DisplayDialog("Poetix SDK", $"Failed to generate story constants: {ex.Message}", "OK");
            }
        }

        private async void ImportPortraits(StoryAsset asset)
        {
            if (_isImportingPortraits) return;
            _isImportingPortraits = true;
            Repaint();

            try
            {
                var result = await CharacterPortraitImporter.ImportAsync(asset);
                CharacterPortraitImporter.ShowResultDialog(asset, result);
            }
            finally
            {
                _isImportingPortraits = false;
                Repaint();
            }
        }

        private async System.Threading.Tasks.Task PerformAssetSyncAsync(string url, StoryAsset asset)
        {
            if (_isSyncing) return;
            _isSyncing = true;
            Repaint();

            try
            {
                var res = await StoryCloudSyncUtility.SyncToAssetAsync(url, asset, autoGenerateConstants: false);
                if (res.Success)
                {
                    _cachedPayload = null; // force reload story
                    _cachedStory = null;

                    bool refreshConstants = EditorUtility.DisplayDialog(
                        "Poetix Cloud Sync",
                        $"Successfully synced '{asset.name}' from cloud!\nBeats: {res.BeatCount}, Characters: {res.CharacterCount}, Blackboard: {res.VariableCount}\n\nWould you like to refresh and regenerate type-safe Story Constants now?",
                        "Refresh Constants",
                        "Skip"
                    );

                    if (refreshConstants && res.ParsedStory != null)
                    {
                        StoryCloudSyncUtility.GenerateConstantsForStory(res.ParsedStory, asset.name);
                        EditorUtility.DisplayDialog("Poetix SDK", $"Story Constants refreshed for '{asset.name}'.", "OK");
                    }
                }
                else
                {
                    EditorUtility.DisplayDialog("Poetix Cloud Sync Failed", res.ErrorMessage ?? "Failed to sync remote story.", "OK");
                }
            }
            finally
            {
                _isSyncing = false;
                Repaint();
            }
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
