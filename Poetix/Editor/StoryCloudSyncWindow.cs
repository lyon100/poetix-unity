#if UNITY_EDITOR
#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Poetix.Editor
{
    /// <summary>
    /// Editor window for downloading, importing, and synchronizing remote story JSON models
    /// directly from web authoring tools, cloud CMS exports, or raw Git URLs.
    /// </summary>
    public class StoryCloudSyncWindow : EditorWindow
    {
        private const string PrefKeyUrl = "Poetix_CloudSync_Url";
        private const string PrefKeyFolder = "Poetix_CloudSync_Folder";
        private const string PrefKeyFileName = "Poetix_CloudSync_FileName";
        private const string PrefKeyAutoConstants = "Poetix_CloudSync_AutoConstants";
        private const string PrefKeyValidate = "Poetix_CloudSync_Validate";
        private const string PrefKeyOverwrite = "Poetix_CloudSync_Overwrite";
        private const string PrefKeyRecentUrls = "Poetix_CloudSync_RecentUrls";

        private string _syncUrl = string.Empty;
        private string _targetFolder = "Assets/Stories";
        private string _storyFileName = string.Empty;
        private bool _autoGenerateConstants = true;
        private bool _validateStory = true;
        private bool _overwrite = true;
        private bool _isSyncing = false;

        private StoryCloudSyncResult? _lastResult;
        private Vector2 _scrollPos;
        private List<string> _recentUrls = new();

        [MenuItem("Tools/Poetix/Cloud Sync...", false, 2)]
        public static void OpenWindow()
        {
            var window = GetWindow<StoryCloudSyncWindow>("Cloud Sync");
            window.minSize = new Vector2(460, 420);
            window.Show();
        }

        private void OnEnable()
        {
            _syncUrl = EditorPrefs.GetString(PrefKeyUrl, "");
            _targetFolder = EditorPrefs.GetString(PrefKeyFolder, "Assets/Stories");
            _storyFileName = EditorPrefs.GetString(PrefKeyFileName, "");
            _autoGenerateConstants = EditorPrefs.GetBool(PrefKeyAutoConstants, true);
            _validateStory = EditorPrefs.GetBool(PrefKeyValidate, true);
            _overwrite = EditorPrefs.GetBool(PrefKeyOverwrite, true);

            string recent = EditorPrefs.GetString(PrefKeyRecentUrls, "");
            if (!string.IsNullOrEmpty(recent))
            {
                _recentUrls = recent.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();
            }
        }

        private void OnDisable()
        {
            SavePreferences();
        }

        private void SavePreferences()
        {
            EditorPrefs.SetString(PrefKeyUrl, _syncUrl);
            EditorPrefs.SetString(PrefKeyFolder, _targetFolder);
            EditorPrefs.SetString(PrefKeyFileName, _storyFileName);
            EditorPrefs.SetBool(PrefKeyAutoConstants, _autoGenerateConstants);
            EditorPrefs.SetBool(PrefKeyValidate, _validateStory);
            EditorPrefs.SetBool(PrefKeyOverwrite, _overwrite);
            EditorPrefs.SetString(PrefKeyRecentUrls, string.Join(";", _recentUrls));
        }

        private void OnGUI()
        {
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

            // --- Header ---
            EditorGUILayout.Space(6);
            var headerStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 16 };
            EditorGUILayout.LabelField("☁ Poetix Story Cloud Sync", headerStyle);
            EditorGUILayout.LabelField("Fetch and sync dialogue trees directly from web export endpoints, cloud CMS, or Git repositories.", EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space(8);

            // --- Section 1: Remote Source ---
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Remote Source", EditorStyles.boldLabel);

            _syncUrl = EditorGUILayout.TextField("Story URL / Endpoint", _syncUrl);

            if (_recentUrls.Count > 0)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PrefixLabel("Recent URLs");
                if (EditorGUILayout.DropdownButton(new GUIContent("Select Recent..."), FocusType.Keyboard))
                {
                    var menu = new GenericMenu();
                    foreach (string u in _recentUrls)
                    {
                        string localU = u;
                        menu.AddItem(new GUIContent(localU), false, () =>
                        {
                            _syncUrl = localU;
                            Repaint();
                        });
                    }
                    menu.AddSeparator("");
                    menu.AddItem(new GUIContent("Clear History"), false, () =>
                    {
                        _recentUrls.Clear();
                        SavePreferences();
                        Repaint();
                    });
                    menu.ShowAsContext();
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(6);

            // --- Section 2: Local Project Destination ---
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Project Destination", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            _targetFolder = EditorGUILayout.TextField("Target Folder", _targetFolder);
            if (GUILayout.Button("Browse...", GUILayout.Width(70)))
            {
                string chosen = EditorUtility.OpenFolderPanel("Choose Stories Directory", Application.dataPath, "");
                if (!string.IsNullOrEmpty(chosen))
                {
                    if (chosen.StartsWith(Application.dataPath, StringComparison.OrdinalIgnoreCase))
                    {
                        _targetFolder = "Assets" + chosen.Substring(Application.dataPath.Length).Replace('\\', '/');
                    }
                    else
                    {
                        EditorUtility.DisplayDialog("Invalid Directory", "Folder must be located inside the current Unity project's Assets/ folder.", "OK");
                    }
                }
            }
            EditorGUILayout.EndHorizontal();

            _storyFileName = EditorGUILayout.TextField("Filename Override", _storyFileName);
            EditorGUILayout.LabelField("(Leave blank to automatically infer filename from story title)", EditorStyles.miniLabel);

            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(6);

            // --- Section 3: Options ---
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Options", EditorStyles.boldLabel);
            _autoGenerateConstants = EditorGUILayout.Toggle("Auto-generate C# Constants", _autoGenerateConstants);
            _validateStory = EditorGUILayout.Toggle("Validate Story Graph", _validateStory);
            _overwrite = EditorGUILayout.Toggle("Overwrite Existing File", _overwrite);
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(10);

            // --- Action Button ---
            EditorGUI.BeginDisabledGroup(string.IsNullOrWhiteSpace(_syncUrl) || _isSyncing);
            Color prevColor = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.25f, 0.75f, 1f, 1f);

            if (GUILayout.Button(_isSyncing ? "⏳ Syncing..." : "☁ Sync Latest Story", GUILayout.Height(36)))
            {
                PerformSync();
            }

            GUI.backgroundColor = prevColor;
            EditorGUI.EndDisabledGroup();

            // --- Results Card ---
            if (_lastResult != null)
            {
                EditorGUILayout.Space(10);
                DrawResultCard(_lastResult);
            }

            EditorGUILayout.EndScrollView();
        }

        private async void PerformSync()
        {
            if (_isSyncing) return;
            GUI.FocusControl(null);
            SavePreferences();

            string url = _syncUrl.Trim();
            if (!_recentUrls.Contains(url))
            {
                _recentUrls.Insert(0, url);
                if (_recentUrls.Count > 8) _recentUrls.RemoveAt(_recentUrls.Count - 1);
                SavePreferences();
            }

            var options = new StoryCloudSyncOptions
            {
                TargetFolderPath = _targetFolder,
                StoryFileName = string.IsNullOrWhiteSpace(_storyFileName) ? null : _storyFileName.Trim(),
                AutoGenerateConstants = _autoGenerateConstants,
                ValidateStory = _validateStory,
                OverwriteExisting = _overwrite
            };

            _isSyncing = true;
            Repaint();

            try
            {
                _lastResult = await StoryCloudSyncUtility.SyncFromUrlAsync(url, options);

                if (_lastResult.Success)
                {
                    EditorUtility.DisplayDialog("Poetix Cloud Sync",
                        $"Successfully synced story '{_lastResult.ParsedStory?.Title ?? "Story"}'!\n" +
                        $"Saved to: {_lastResult.SavedFilePath}\n" +
                        $"Beats: {_lastResult.BeatCount} | Characters: {_lastResult.CharacterCount} | Variables: {_lastResult.VariableCount}",
                        "OK");
                }
                else
                {
                    EditorUtility.DisplayDialog("Poetix Cloud Sync Failed", _lastResult.ErrorMessage ?? "Unknown error", "OK");
                }
            }
            finally
            {
                _isSyncing = false;
                Repaint();
            }
        }

        private void DrawResultCard(StoryCloudSyncResult result)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            if (result.Success)
            {
                EditorGUILayout.HelpBox($"✓ Story successfully synced from remote endpoint!", MessageType.Info);
                EditorGUILayout.LabelField($"• Story Title:", result.ParsedStory?.Title ?? "(Untitled)");
                EditorGUILayout.LabelField($"• Narrative Beats:", $"{result.BeatCount} beats");
                EditorGUILayout.LabelField($"• Characters:", $"{result.CharacterCount} characters");
                EditorGUILayout.LabelField($"• Blackboard Variables:", $"{result.VariableCount} variables");
                EditorGUILayout.LabelField($"• Saved Asset:", result.SavedFilePath ?? "");

                if (!string.IsNullOrEmpty(result.ConstantsFilePath))
                {
                    EditorGUILayout.LabelField($"• Constants Generated:", result.ConstantsFilePath);
                }

                EditorGUILayout.Space(6);
                EditorGUILayout.BeginHorizontal();

                if (result.DialogueAsset != null)
                {
                    if (GUILayout.Button("Ping Asset", GUILayout.Height(24)))
                    {
                        EditorGUIUtility.PingObject(result.DialogueAsset);
                        Selection.activeObject = result.DialogueAsset;
                    }

                    if (GUILayout.Button("Inspect in Story Inspector", GUILayout.Height(24)))
                    {
                        StoryInspectorWindow.OpenWithAsset(result.DialogueAsset);
                    }
                }

                EditorGUILayout.EndHorizontal();
            }
            else
            {
                EditorGUILayout.HelpBox($"Sync Failed: {result.ErrorMessage}", MessageType.Error);

                if (result.ValidationReport != null && !result.ValidationReport.IsValid)
                {
                    EditorGUILayout.LabelField("Validation Issues:", EditorStyles.boldLabel);
                    foreach (var err in result.ValidationReport.Errors)
                    {
                        EditorGUILayout.LabelField($"• [{err.Level}] {err.Message}", EditorStyles.wordWrappedMiniLabel);
                    }
                }
            }

            EditorGUILayout.EndVertical();
        }
    }
}
#endif
