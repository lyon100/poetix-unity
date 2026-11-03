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

        // Updates from Poetix
        private string _codeInput = string.Empty;
        private bool _switchingVersion;
        private bool _needsNewCode;
        private bool _syncing;
        private string _syncError = string.Empty;

        private void OnEnable()
        {
            StoryAutoImport.StatusChanged += Repaint;
            StorySync.StatusChanged += Repaint;
        }

        private void OnDisable()
        {
            StoryAutoImport.StatusChanged -= Repaint;
            StorySync.StatusChanged -= Repaint;
        }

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

            DrawUpdates(asset);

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
        /// Links the story to the Poetix app with a code, and updates it when asked. The code stays on this machine; the
        /// link is in the story's import settings, so teammates see it and only need to paste a code.
        /// </summary>
        private void DrawUpdates(StoryAsset asset)
        {
            string path = AssetDatabase.GetAssetPath(asset);
            if (AssetImporter.GetAtPath(path) is not StoryImporter importer) return;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Updates from Poetix", EditorStyles.boldLabel);

            string code = StorySync.GetCode(path);
            if (!importer.IsLinked || code.Length == 0)
            {
                EditorGUILayout.LabelField(importer.IsLinked
                    ? "This story is linked to the Poetix app. To get updates on this computer, paste a code from the story's settings in Poetix."
                    : "Get updates for this story from the Poetix app. In the story's settings in Poetix, create a code for Unity and paste it here.",
                    EditorStyles.wordWrappedMiniLabel);
                DrawCodeField(path, "Update from Poetix", canCancel: false);
            }
            else
            {
                var link = importer.Link;
                if (!_syncing && !_switchingVersion && Event.current.type == EventType.Layout) _ = StorySync.CheckAsync(path);
                var status = StorySync.GetStatus(path);

                EditorGUILayout.LabelField("Version", StoryDownload.VersionLabel(link.isSnapshot, link.snapshotDate));
                string updated = StoryDownload.FormatDate(link.updatedAt, withTime: true);
                if (updated.Length > 0) EditorGUILayout.LabelField("Last updated", updated);
                EditorGUILayout.LabelField("Status", _syncing ? "Updating..." : StatusLabel(status.state));

                bool knowsVersion = status.state == StorySync.SyncState.UpToDate || status.state == StorySync.SyncState.UpdateAvailable;
                if (knowsVersion && (status.isSnapshot != link.isSnapshot || (status.isSnapshot && status.snapshotDate != link.snapshotDate)))
                {
                    string version = StoryDownload.VersionLabel(status.isSnapshot, status.snapshotDate);
                    EditorGUILayout.HelpBox($"Your code gets a different version: {version}. Update to switch to it.", MessageType.Info);
                }

                if (_switchingVersion)
                {
                    EditorGUILayout.LabelField("Each code gets one version of the story: the latest draft or one snapshot. In the story's settings " +
                                               "in Poetix, create a code for the version you want, then paste it here.", EditorStyles.wordWrappedMiniLabel);
                    DrawCodeField(path, "Switch", canCancel: true);
                }
                else if (_needsNewCode || (status.state == StorySync.SyncState.Failed && status.needsNewCode))
                {
                    // Nothing works until there's another code, so the field to paste it replaces the buttons.
                    if (_syncError.Length == 0) EditorGUILayout.HelpBox(status.message, MessageType.Warning);
                    DrawCodeField(path, "Update from Poetix", canCancel: false);
                }
                else
                {
                    if (status.state == StorySync.SyncState.Failed) EditorGUILayout.HelpBox(status.message, MessageType.Warning);
                    using (new EditorGUI.DisabledScope(_syncing))
                    {
                        EditorGUILayout.BeginHorizontal();
                        if (GUILayout.Button("Update")) RunUpdate(path, code);
                        if (GUILayout.Button("Check for Updates")) _ = StorySync.CheckAsync(path, force: true);
                        EditorGUILayout.EndHorizontal();

                        EditorGUILayout.BeginHorizontal();
                        if (GUILayout.Button(new GUIContent("Switch Version", "Use the latest draft or a snapshot, with a code for that version.")))
                        {
                            _switchingVersion = true;
                            _codeInput = string.Empty;
                            _syncError = string.Empty;
                        }
                        if (GUILayout.Button("Open in Poetix")) Application.OpenURL(StorySyncClient.StoryPageUrl(link.storyId));
                        EditorGUILayout.EndHorizontal();
                    }
                }
            }

            if (_syncError.Length > 0) EditorGUILayout.HelpBox(_syncError, MessageType.Error);
            EditorGUILayout.EndVertical();
        }

        private void DrawCodeField(string path, string action, bool canCancel)
        {
            using (new EditorGUI.DisabledScope(_syncing))
            {
                _codeInput = EditorGUILayout.TextField("Code", _codeInput);
                EditorGUILayout.BeginHorizontal();
                using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(_codeInput)))
                {
                    if (GUILayout.Button(_syncing ? "Updating..." : action)) RunUpdate(path, _codeInput);
                }
                if (canCancel && GUILayout.Button("Cancel", GUILayout.Width(70)))
                {
                    _switchingVersion = false;
                    _codeInput = string.Empty;
                    _syncError = string.Empty;
                }
                EditorGUILayout.EndHorizontal();
            }
        }

        private static string StatusLabel(StorySync.SyncState state) => state switch
        {
            StorySync.SyncState.UpToDate => "Up to date",
            StorySync.SyncState.UpdateAvailable => "Update available",
            StorySync.SyncState.Failed => "Couldn't check",
            _ => "Checking..."
        };

        private async void RunUpdate(string path, string code)
        {
            _syncing = true;
            _syncError = string.Empty;
            try
            {
                await StorySync.UpdateAsync(path, code, title => EditorUtility.DisplayDialog("A different story",
                    $"This code is for \"{title}\", not the story in this file. Replace this file with it?", "Replace", "Cancel"));
                _switchingVersion = false;
                _needsNewCode = false;
                _codeInput = string.Empty;
            }
            catch (StorySyncException ex)
            {
                _syncError = ex.Message;
                // Pasting another code is the only way forward, unless the person is already doing that.
                if (ex.NeedsNewCode && !_switchingVersion) _needsNewCode = true;
            }
            finally
            {
                _syncing = false;
                // Updating re-imports the story, which may have replaced this Inspector.
                if (this != null) Repaint();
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
