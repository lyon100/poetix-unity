#if UNITY_EDITOR
#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Poetix.Core;
using Poetix.Core.Diagnostics;

namespace Poetix.Editor
{
    /// <summary>
    /// Visual Story Inspector Editor Window for Poetix dialogue stories.
    /// Provides deep narrative inspection: story beat exploration with visual jump shortcuts,
    /// character directory, blackboard variable tables, and graph health validation diagnostics.
    /// </summary>
    public class StoryInspectorWindow : EditorWindow
    {
        private struct DiscoveredStory
        {
            public string DisplayName;
            public string FilePath;
            public DialogueAsset? Asset;
            public string JsonPayload;
        }

        private readonly List<DiscoveredStory> _discoveredStories = new();
        private string[] _storyNames = Array.Empty<string>();
        private int _selectedStoryIndex = 0;

        private Story? _activeStory;
        private string _activeStoryPayload = string.Empty;
        private ValidationReport? _validationReport;

        private int _selectedTab = 0; // 0: Beats, 1: Scenes, 2: Characters, 3: Blackboard, 4: Health
        private readonly string[] _tabTitles = new[] { "Beats Explorer", "Scenes", "Characters", "Blackboard Variables", "Graph Health" };

        private string _searchFilter = string.Empty;
        private string? _selectedBeatId;
        private Vector2 _beatListScroll;
        private Vector2 _beatDetailScroll;
        private Vector2 _scenesScroll;
        private Vector2 _charScroll;
        private Vector2 _blackboardScroll;
        private Vector2 _healthScroll;

        private static GUIStyle? s_RichBoldLabel;
        private static GUIStyle? s_RichLabel;
        private static GUIStyle? s_RichWordWrappedLabel;
        private static GUIStyle? s_RichMiniLabel;
        private static GUIStyle? s_HeaderTitleStyle;
        private static GUIStyle? s_BeatTitleStyle;
        private static GUIStyle? s_BeatButtonNormal;
        private static GUIStyle? s_InitialAvatarBox;

        private readonly Dictionary<string, Texture2D?> _portraitCache = new(StringComparer.OrdinalIgnoreCase);
        private Texture2D? _cachedThumbnailTex;
        private string? _cachedThumbnailPath;

        private static void EnsureStyles()
        {
            if (s_RichBoldLabel != null && s_RichBoldLabel.normal != null && s_BeatButtonNormal != null) return;

            s_RichBoldLabel = new GUIStyle(EditorStyles.boldLabel) { richText = true };
            s_RichLabel = new GUIStyle(EditorStyles.label) { richText = true };
            s_RichWordWrappedLabel = new GUIStyle(EditorStyles.wordWrappedLabel) { richText = true };
            s_RichMiniLabel = new GUIStyle(EditorStyles.miniLabel) { richText = true };

            s_HeaderTitleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 15,
                richText = true,
                alignment = TextAnchor.MiddleLeft
            };

            s_BeatTitleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 15,
                richText = true
            };

            s_BeatButtonNormal = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleLeft,
                richText = true,
                margin = new RectOffset(2, 2, 1, 1),
                padding = new RectOffset(6, 6, 4, 4)
            };

            s_InitialAvatarBox = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 22,
                fontStyle = FontStyle.Bold
            };
        }

        private Texture2D? GetStoryThumbnailTexture(string? thumbnail)
        {
            if (string.IsNullOrEmpty(thumbnail)) return null;
            if (_cachedThumbnailTex != null && string.Equals(_cachedThumbnailPath, thumbnail, StringComparison.OrdinalIgnoreCase))
            {
                return _cachedThumbnailTex;
            }

            _cachedThumbnailPath = thumbnail;
            _cachedThumbnailTex = LoadTextureOrSprite(thumbnail);
            return _cachedThumbnailTex;
        }

        private void DrawStoryHeaderCard()
        {
            if (_activeStory == null) return;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();

            Texture2D? thumb = GetStoryThumbnailTexture(_activeStory.Thumbnail);
            if (thumb != null)
            {
                Rect r = GUILayoutUtility.GetRect(64, 64, GUILayout.Width(64), GUILayout.Height(64));
                GUI.DrawTexture(r, thumb, ScaleMode.ScaleToFit);
                EditorGUILayout.Space(8);
            }

            EditorGUILayout.BeginVertical();
            string title = !string.IsNullOrEmpty(_activeStory.Title) ? _activeStory.Title : "Untitled Story";
            GUILayout.Label(title, s_HeaderTitleStyle);

            if (!string.IsNullOrEmpty(_activeStory.Logline))
            {
                string logline = FormatWithDefaultBlackboard(_activeStory.Logline, _activeStory.Blackboard);
                GUILayout.Label(logline, s_RichWordWrappedLabel);
            }

            if (!string.IsNullOrEmpty(_activeStory.Synopsis))
            {
                EditorGUILayout.Space(2);
                string synopsis = FormatWithDefaultBlackboard(_activeStory.Synopsis, _activeStory.Blackboard);
                GUILayout.Label($"<i>{synopsis}</i>", s_RichWordWrappedLabel);
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        /// <summary>Opens the Story Inspector window from the Unity Tools menu.</summary>
        [MenuItem("Tools/Poetix/Story Inspector", false, 1)]
        public static void OpenWindow()
        {
            var window = GetWindow<StoryInspectorWindow>("Story Inspector");
            window.minSize = new Vector2(820, 520);
            window.RefreshStoryList();
            window.Show();
        }

        [MenuItem("Assets/Poetix/Inspect in Story Inspector", false, 19)]
        public static void InspectSelectedAsset()
        {
            var selected = Selection.activeObject;
            if (selected is DialogueAsset da)
            {
                OpenWithAsset(da);
                return;
            }

            string path = AssetDatabase.GetAssetPath(selected);
            if (!string.IsNullOrEmpty(path) && path.EndsWith(".story", StringComparison.OrdinalIgnoreCase))
            {
                OpenWithPath(path);
            }
        }

        [MenuItem("Assets/Poetix/Inspect in Story Inspector", true)]
        public static bool ValidateInspectSelectedAsset()
        {
            var selected = Selection.activeObject;
            if (selected == null) return false;
            if (selected is DialogueAsset) return true;
            string path = AssetDatabase.GetAssetPath(selected);
            return !string.IsNullOrEmpty(path) && path.EndsWith(".story", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Double-click hook opening the Story Inspector for .story or DialogueAsset assets.</summary>
        [UnityEditor.Callbacks.OnOpenAsset(1)]
#if UNITY_6000_5_OR_NEWER
        // Instance ID APIs are compile errors from Unity 6.5.
        public static bool OnOpenAsset(EntityId entityId, int line)
        {
            var obj = EditorUtility.EntityIdToObject(entityId);
#else
        public static bool OnOpenAsset(int instanceID, int line)
        {
#pragma warning disable CS0618 // Deprecated in Unity 6.3 and 6.4 in favor of EntityId
            var obj = EditorUtility.InstanceIDToObject(instanceID);
#pragma warning restore CS0618
#endif
            if (obj is DialogueAsset da)
            {
                OpenWithAsset(da);
                return true;
            }

            string path = obj != null ? AssetDatabase.GetAssetPath(obj) : string.Empty;
            if (!string.IsNullOrEmpty(path) && path.EndsWith(".story", StringComparison.OrdinalIgnoreCase))
            {
                OpenWithPath(path);
                return true;
            }

            return false;
        }

        /// <summary>Opens the Story Inspector and immediately displays the given DialogueAsset.</summary>
        public static void OpenWithAsset(DialogueAsset asset)
        {
            var window = GetWindow<StoryInspectorWindow>("Story Inspector");
            window.minSize = new Vector2(820, 520);
            window.RefreshStoryList();
            int idx = window._discoveredStories.FindIndex(s => s.Asset == asset);
            if (idx >= 0)
            {
                window._selectedStoryIndex = idx;
                window.LoadActiveStory();
            }
            window.Show();
        }

        /// <summary>Opens the Story Inspector and loads the specified file path.</summary>
        public static void OpenWithPath(string filePath)
        {
            var window = GetWindow<StoryInspectorWindow>("Story Inspector");
            window.minSize = new Vector2(820, 520);
            window.RefreshStoryList();
            string normalized = filePath.Replace('\\', '/');
            int idx = window._discoveredStories.FindIndex(s => string.Equals(s.FilePath.Replace('\\', '/'), normalized, StringComparison.OrdinalIgnoreCase));
            if (idx >= 0)
            {
                window._selectedStoryIndex = idx;
                window.LoadActiveStory();
            }
            window.Show();
        }

        private void OnEnable()
        {
            RefreshStoryList();
        }

        public void RefreshStoryList()
        {
            _discoveredStories.Clear();

            // 1. Search for DialogueAsset assets
            string[] daGuids = AssetDatabase.FindAssets("t:DialogueAsset");
            foreach (string guid in daGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>(path);
                if (asset != null && !string.IsNullOrEmpty(asset.JsonPayload))
                {
                    _discoveredStories.Add(new DiscoveredStory
                    {
                        DisplayName = $"{asset.name} (DialogueAsset)",
                        FilePath = path,
                        Asset = asset,
                        JsonPayload = asset.JsonPayload
                    });
                }
            }

            // 2. Search for loose .story files on disk
            if (Directory.Exists(Application.dataPath))
            {
                string[] files = Directory.GetFiles(Application.dataPath, "*.story", SearchOption.AllDirectories);
                foreach (string f in files)
                {
                    string relPath = "Assets" + f.Substring(Application.dataPath.Length).Replace('\\', '/');
                    if (_discoveredStories.Any(s => string.Equals(s.FilePath, relPath, StringComparison.OrdinalIgnoreCase)))
                    {
                        continue;
                    }

                    try
                    {
                        string content = File.ReadAllText(f);
                        string fileName = Path.GetFileNameWithoutExtension(f);
                        _discoveredStories.Add(new DiscoveredStory
                        {
                            DisplayName = $"{fileName} (.story)",
                            FilePath = relPath,
                            Asset = null,
                            JsonPayload = content
                        });
                    }
                    catch
                    {
                        // Ignore unreadable files
                    }
                }
            }

            _storyNames = _discoveredStories.Select(s => s.DisplayName).ToArray();
            if (_selectedStoryIndex >= _discoveredStories.Count)
            {
                _selectedStoryIndex = Math.Max(0, _discoveredStories.Count - 1);
            }

            LoadActiveStory();
        }

        private void LoadActiveStory()
        {
            _cachedThumbnailTex = null;
            _cachedThumbnailPath = null;
            _portraitCache.Clear();

            if (_discoveredStories.Count == 0 || _selectedStoryIndex >= _discoveredStories.Count)
            {
                _activeStory = null;
                _activeStoryPayload = string.Empty;
                _validationReport = null;
                return;
            }

            var storyInfo = _discoveredStories[_selectedStoryIndex];
            if (string.Equals(_activeStoryPayload, storyInfo.JsonPayload, StringComparison.Ordinal) && _activeStory != null)
            {
                return;
            }

            try
            {
                _activeStory = JsonParser.ParseStory(storyInfo.JsonPayload);
                _activeStoryPayload = storyInfo.JsonPayload;
                _validationReport = StoryValidator.Validate(_activeStory);

                if (_activeStory?.Beats != null && _activeStory.Beats.Count > 0)
                {
                    if (string.IsNullOrEmpty(_selectedBeatId) || !_activeStory.Beats.Any(b => b.Id == _selectedBeatId))
                    {
                        var rootIds = GetRootBeatIds(_activeStory.Beats);
                        var firstRoot = _activeStory.Beats.FirstOrDefault(b => b != null && b.DeletedAt == null && rootIds.Contains(b.Id));
                        _selectedBeatId = firstRoot != null ? firstRoot.Id : _activeStory.Beats[0].Id;
                    }
                }
            }
            catch (Exception ex)
            {
                _activeStory = null;
                _validationReport = null;
                Debug.LogError($"[StoryInspector] Failed to parse story JSON: {ex.Message}");
            }
        }

        private static HashSet<string> GetRootBeatIds(IReadOnlyList<Beat>? beats)
        {
            var rootIds = new HashSet<string>(StringComparer.Ordinal);
            if (beats == null || beats.Count == 0) return rootIds;

            var nonRootIds = new HashSet<string>(StringComparer.Ordinal);
            var activeBeats = beats.Where(b => b != null && b.DeletedAt == null).ToList();
            foreach (var beat in activeBeats)
            {
                if (beat.Choices == null) continue;
                foreach (var choice in beat.Choices)
                {
                    if (choice != null && !string.IsNullOrEmpty(choice.NextBeatId))
                    {
                        nonRootIds.Add(choice.NextBeatId);
                    }
                }
            }

            foreach (var beat in activeBeats)
            {
                if (!string.IsNullOrEmpty(beat.Id) && !nonRootIds.Contains(beat.Id))
                {
                    rootIds.Add(beat.Id);
                }
            }

            return rootIds;
        }

        private void OnGUI()
        {
            EnsureStyles();
            DrawTopToolbar();

            if (_activeStory == null)
            {
                EditorGUILayout.HelpBox("No valid story selected or loaded. Create or import a .story file to begin.", MessageType.Info);
                return;
            }

            DrawStoryHeaderCard();
            DrawTabNavigation();
            EditorGUILayout.Space(4);

            switch (_selectedTab)
            {
                case 0: DrawBeatsExplorerTab(); break;
                case 1: DrawScenesTab(); break;
                case 2: DrawCharactersTab(); break;
                case 3: DrawBlackboardTab(); break;
                case 4: DrawGraphHealthTab(); break;
            }
        }

        private void DrawTopToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            GUILayout.Label("Story:", GUILayout.Width(45));
            if (_storyNames.Length > 0)
            {
                int newIndex = EditorGUILayout.Popup(_selectedStoryIndex, _storyNames, EditorStyles.toolbarPopup, GUILayout.Width(240));
                if (newIndex != _selectedStoryIndex)
                {
                    _selectedStoryIndex = newIndex;
                    LoadActiveStory();
                }
            }
            else
            {
                GUILayout.Label("(No stories found)", EditorStyles.miniLabel, GUILayout.Width(240));
            }

            if (GUILayout.Button("↻ Refresh", EditorStyles.toolbarButton, GUILayout.Width(70)))
            {
                RefreshStoryList();
            }

            GUILayout.FlexibleSpace();

            GUILayout.Label("Search:", GUILayout.Width(50));
            _searchFilter = EditorGUILayout.TextField(_searchFilter, EditorStyles.toolbarSearchField, GUILayout.Width(180));
            if (GUILayout.Button("✕", EditorStyles.toolbarButton, GUILayout.Width(22)))
            {
                _searchFilter = string.Empty;
                GUI.FocusControl(null);
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawTabNavigation()
        {
            EditorGUILayout.Space(2);
            int beatsCount = _activeStory?.Beats?.Count ?? 0;
            int scenesCount = _activeStory?.Scenes?.Count ?? 0;
            int charsCount = _activeStory?.Characters?.Count ?? 0;
            int varsCount = _activeStory?.Blackboard?.Count ?? 0;
            int issueCount = (_validationReport?.Errors.Count ?? 0) + (_validationReport?.Warnings.Count ?? 0);

            string healthTitle = issueCount > 0 ? $"Graph Health ({issueCount} ⚠)" : "Graph Health (✔)";

            string[] dynamicTitles = new[]
            {
                $"Beats ({beatsCount})",
                $"Scenes ({scenesCount})",
                $"Characters ({charsCount})",
                $"Blackboard ({varsCount})",
                healthTitle
            };

            _selectedTab = GUILayout.Toolbar(_selectedTab, dynamicTitles, GUILayout.Height(26));
        }

        private void DrawBeatsExplorerTab()
        {
            if (_activeStory?.Beats == null || _activeStory.Beats.Count == 0)
            {
                EditorGUILayout.HelpBox("This story contains no beats.", MessageType.Info);
                return;
            }

            var allBeats = _activeStory.Beats.Where(b => b != null && b.DeletedAt == null).ToList();
            var rootIds = GetRootBeatIds(allBeats);

            // Filter beats based on search term across beat id, name, line text, character, and choices
            var filteredBeats = allBeats.Where(b =>
                string.IsNullOrEmpty(_searchFilter) ||
                (b.Name != null && b.Name.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0) ||
                (b.Id != null && b.Id.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0) ||
                (b.Lines != null && b.Lines.Any(l =>
                    (l.Txt != null && l.Txt.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (l.CharacterId != null && l.CharacterId.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0))) ||
                (b.Choices != null && b.Choices.Any(c =>
                    (c.Txt != null && c.Txt.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (c.NextBeatId != null && c.NextBeatId.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0)))
            ).ToList();

            EditorGUILayout.BeginHorizontal();

            // Left Pane: Beat List
            EditorGUILayout.BeginVertical(GUILayout.Width(310));
            GUILayout.Label("<b>Beats</b>", s_RichBoldLabel);

            _beatListScroll = EditorGUILayout.BeginScrollView(_beatListScroll, EditorStyles.helpBox);
            foreach (var beat in filteredBeats)
            {
                bool isSelected = string.Equals(_selectedBeatId, beat.Id, StringComparison.Ordinal);
                bool isRoot = rootIds.Contains(beat.Id);

                string badge = isRoot ? "★ Root" : (beat.AutoChoice ? "⚡ Auto" : "");
                string title = string.IsNullOrEmpty(beat.Name) ? beat.Id : beat.Name;
                int lineCount = beat.Lines?.Count ?? 0;
                int choiceCount = beat.Choices?.Count ?? 0;

                string label = $"<b>{title}</b>  <color=#888888>[{lineCount}L/{choiceCount}C]</color>  <color=#FFD700>{badge}</color>";
                var prevBg = GUI.backgroundColor;
                if (isSelected) GUI.backgroundColor = new Color(0.35f, 0.65f, 1f, 1f);
                if (GUILayout.Button(label, s_BeatButtonNormal!))
                {
                    _selectedBeatId = beat.Id;
                }
                GUI.backgroundColor = prevBg;
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();

            // Right Pane: Detail View for Selected Beat
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            var selectedBeat = allBeats.FirstOrDefault(b => string.Equals(b.Id, _selectedBeatId, StringComparison.Ordinal));
            if (selectedBeat != null)
            {
                DrawBeatDetail(selectedBeat);
            }
            else
            {
                GUILayout.Label("Select a beat from the explorer on the left to inspect details.", EditorStyles.centeredGreyMiniLabel);
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.EndHorizontal();
        }

        private void DrawBeatDetail(Beat beat)
        {
            _beatDetailScroll = EditorGUILayout.BeginScrollView(_beatDetailScroll);

            string title = string.IsNullOrEmpty(beat.Name) ? beat.Id : beat.Name;
            GUILayout.Label($"Beat: <b>{title}</b>", s_BeatTitleStyle);
            GUILayout.Label($"ID: <color=#888888>{beat.Id}</color> | AutoChoice: {beat.AutoChoice}", s_RichMiniLabel);
            EditorGUILayout.Space(6);

            // Spoken Lines
            GUILayout.Label("<b>Spoken Lines:</b>", s_RichBoldLabel);
            if (beat.Lines == null || beat.Lines.Count == 0)
            {
                GUILayout.Label("<color=#888888>(No lines in this beat)</color>", s_RichMiniLabel);
            }
            else
            {
                for (int i = 0; i < beat.Lines.Count; i++)
                {
                    var line = beat.Lines[i];
                    EditorGUILayout.BeginVertical("box");
                    string speaker = string.IsNullOrEmpty(line.CharacterId)
                        ? "<color=#888888>(no speaker)</color>"
                        : $"<color=#FFD700>{ResolveCharacterName(line.CharacterId)}</color>";
                    GUILayout.Label($"<b>{speaker}</b> <color=#888888>(#{i + 1})</color>:", s_RichLabel);
                    GUILayout.Label($"\"{line.Txt}\"", s_RichWordWrappedLabel);

                    if (line.Conditions != null && line.Conditions.Count > 0)
                    {
                        GUILayout.Label($"<color=#77AAFF>↳ Condition ({line.Logic}): {FormatConditions(line.Conditions, line.Logic)}</color>", s_RichMiniLabel);
                    }

                    EditorGUILayout.EndVertical();
                    EditorGUILayout.Space(2);
                }
            }

            EditorGUILayout.Space(8);

            // Outgoing Choices
            GUILayout.Label("<b>Outgoing Choices & Transitions:</b>", s_RichBoldLabel);
            if (beat.Choices == null || beat.Choices.Count == 0)
            {
                GUILayout.Label("<color=#888888>(Terminal beat — no outgoing choices)</color>", s_RichMiniLabel);
            }
            else
            {
                for (int i = 0; i < beat.Choices.Count; i++)
                {
                    var choice = beat.Choices[i];
                    EditorGUILayout.BeginVertical("box");

                    string choiceText = string.IsNullOrEmpty(choice.Txt) ? "(Untitled Choice)" : choice.Txt;
                    GUILayout.Label($"<b>[{i + 1}]</b> \"{choiceText}\"", s_RichWordWrappedLabel);

                    if (choice.Conditions != null && choice.Conditions.Count > 0)
                    {
                        GUILayout.Label($"<color=#FFAA55>↳ Requires ({choice.Logic}): {FormatConditions(choice.Conditions, choice.Logic)}</color>", s_RichMiniLabel);
                    }

                    if (choice.Results != null && choice.Results.Count > 0)
                    {
                        GUILayout.Label($"<color=#88DD88>↳ Mutates: {FormatResults(choice.Results)}</color>", s_RichMiniLabel);
                    }

                    EditorGUILayout.Space(3);

                    if (!string.IsNullOrEmpty(choice.NextBeatId))
                    {
                        var targetBeat = _activeStory?.Beats?.FirstOrDefault(b => string.Equals(b.Id, choice.NextBeatId, StringComparison.OrdinalIgnoreCase) || string.Equals(b.Name, choice.NextBeatId, StringComparison.OrdinalIgnoreCase));
                        string targetName = targetBeat != null ? (!string.IsNullOrEmpty(targetBeat.Name) ? targetBeat.Name : targetBeat.Id) : choice.NextBeatId;

                        var jumpContent = new GUIContent($"↳ Jump to Beat:  {targetName}", $"Jump to beat '{targetName}' ({choice.NextBeatId})");
                        if (GUILayout.Button(jumpContent, GUILayout.Height(24), GUILayout.ExpandWidth(true)))
                        {
                            _selectedBeatId = targetBeat != null ? targetBeat.Id : choice.NextBeatId;
                        }
                    }
                    else
                    {
                        GUILayout.Label("<color=#FF8888>↳ Terminal Choice (No Target Beat)</color>", s_RichMiniLabel);
                    }

                    EditorGUILayout.EndVertical();
                    EditorGUILayout.Space(2);
                }
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawScenesTab()
        {
            _scenesScroll = EditorGUILayout.BeginScrollView(_scenesScroll);

            var scenes = _activeStory?.Scenes;
            var beats = _activeStory?.Beats ?? new List<Beat>();

            if (scenes == null || scenes.Count == 0)
            {
                EditorGUILayout.HelpBox("No scenes are declared in this story. Beats are currently organized in the root story graph.", MessageType.Info);

                if (beats.Count > 0)
                {
                    EditorGUILayout.Space(6);
                    EditorGUILayout.LabelField($"<b>All Beats ({beats.Count}):</b>", s_RichBoldLabel);
                    foreach (var beat in beats)
                    {
                        DrawSceneBeatItem(beat);
                    }
                }
                EditorGUILayout.EndScrollView();
                return;
            }

            var filteredScenes = scenes.Where(s =>
                string.IsNullOrEmpty(_searchFilter) ||
                (s.Name != null && s.Name.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0) ||
                (s.Id != null && s.Id.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0) ||
                beats.Any(b => b.SceneId == s.Id && (
                    (b.Name != null && b.Name.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (b.Id != null && b.Id.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0)
                ))
            ).ToList();

            var assignedSceneIds = new HashSet<string>(scenes.Select(s => s.Id));
            var unassignedBeats = beats.Where(b => string.IsNullOrEmpty(b.SceneId) || !assignedSceneIds.Contains(b.SceneId)).ToList();

            foreach (var scene in filteredScenes)
            {
                EditorGUILayout.BeginVertical("box");

                string sceneName = string.IsNullOrEmpty(scene.Name) ? scene.Id : scene.Name;
                var sceneBeats = beats.Where(b => string.Equals(b.SceneId, scene.Id, StringComparison.Ordinal)).ToList();

                EditorGUILayout.BeginHorizontal();
                GUILayout.Label($"<b><size=13>🎬 {sceneName}</size></b>", s_RichBoldLabel);
                GUILayout.FlexibleSpace();
                GUILayout.Label($"ID: <color=#888888>{scene.Id}</color>  ({sceneBeats.Count} beats)", s_RichMiniLabel);
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space(2);

                if (sceneBeats.Count == 0)
                {
                    GUILayout.Label("<i>(No beats assigned to this scene)</i>", s_RichMiniLabel);
                }
                else
                {
                    foreach (var beat in sceneBeats)
                    {
                        DrawSceneBeatItem(beat);
                    }
                }

                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(4);
            }

            if (unassignedBeats.Count > 0 && (string.IsNullOrEmpty(_searchFilter) || unassignedBeats.Any(b => (b.Name != null && b.Name.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0) || (b.Id != null && b.Id.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0))))
            {
                EditorGUILayout.BeginVertical("box");
                GUILayout.Label("<b><size=13>General / Unassigned Beats</size></b>", s_RichBoldLabel);
                GUILayout.Label($"{unassignedBeats.Count} beat(s) not bound to a declared scene.", s_RichMiniLabel);
                EditorGUILayout.Space(2);

                foreach (var beat in unassignedBeats)
                {
                    DrawSceneBeatItem(beat);
                }

                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawSceneBeatItem(Beat beat)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            string bName = string.IsNullOrEmpty(beat.Name) ? beat.Id : beat.Name;
            GUILayout.Label($"• <b>{bName}</b> <color=#888888>({beat.Id})</color> - {beat.Lines?.Count ?? 0} line(s), {beat.Choices?.Count ?? 0} choice(s)", s_RichLabel);
            GUILayout.FlexibleSpace();

            if (GUILayout.Button("↳ View in Explorer", EditorStyles.miniButton, GUILayout.Width(120)))
            {
                _selectedBeatId = beat.Id;
                _selectedTab = 0;
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawCharactersTab()
        {
            if (_activeStory?.Characters == null || _activeStory.Characters.Count == 0)
            {
                EditorGUILayout.HelpBox("No characters are declared in this story blackboard.", MessageType.Info);
                return;
            }

            _charScroll = EditorGUILayout.BeginScrollView(_charScroll);

            var filtered = _activeStory.Characters.Where(c =>
                string.IsNullOrEmpty(_searchFilter) ||
                (c.Name != null && c.Name.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0) ||
                (c.Id != null && c.Id.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0)
            ).ToList();

            foreach (var c in filtered)
            {
                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.BeginHorizontal();

                // Dynamic portrait preview or monogram avatar
                string name = string.IsNullOrEmpty(c.Name) ? c.Id : c.Name;
                Texture2D? portraitTex = FindPortraitTexture(c);
                if (portraitTex != null)
                {
                    GUI.DrawTexture(GUILayoutUtility.GetRect(64, 64, GUILayout.Width(64), GUILayout.Height(64)), portraitTex, ScaleMode.ScaleToFit);
                }
                else
                {
                    string initial = !string.IsNullOrEmpty(name) ? name.Substring(0, 1).ToUpperInvariant() : "?";
                    GUILayout.Box(initial, s_InitialAvatarBox, GUILayout.Width(64), GUILayout.Height(64));
                }

                EditorGUILayout.BeginVertical();
                GUILayout.Label($"<b><size=14>{name}</size></b>", s_RichBoldLabel);
                GUILayout.Label($"ID: <color=#888888>{c.Id}</color>", s_RichMiniLabel);
                if (!string.IsNullOrEmpty(c.Description))
                {
                    GUILayout.Label($"Description: {c.Description}", s_RichMiniLabel);
                }
                EditorGUILayout.EndVertical();

                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(2);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawBlackboardTab()
        {
            if (_activeStory?.Blackboard == null || _activeStory.Blackboard.Count == 0)
            {
                EditorGUILayout.HelpBox("No blackboard state variables are declared in this story.", MessageType.Info);
                return;
            }

            _blackboardScroll = EditorGUILayout.BeginScrollView(_blackboardScroll);

            var filtered = _activeStory.Blackboard.Where(v =>
                string.IsNullOrEmpty(_searchFilter) ||
                (v.Name != null && v.Name.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0) ||
                (v.Id != null && v.Id.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0) ||
                (v.Type != null && v.Type.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0)
            ).ToList();

            EditorGUILayout.BeginHorizontal("box");
            GUILayout.Label("<b>Variable Name</b>", s_RichBoldLabel, GUILayout.Width(220));
            GUILayout.Label("<b>Type</b>", s_RichBoldLabel, GUILayout.Width(100));
            GUILayout.Label("<b>Default Value</b>", s_RichBoldLabel, GUILayout.ExpandWidth(true));
            EditorGUILayout.EndHorizontal();

            foreach (var v in filtered)
            {
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                string vName = string.IsNullOrEmpty(v.Name) ? v.Id : v.Name;
                GUILayout.Label($"<b>{vName}</b>", s_RichLabel, GUILayout.Width(220));
                string vType = v.Type ?? "unknown";
                GUILayout.Label(vType, s_RichLabel, GUILayout.Width(100));

                string valStr = v.Value.ToString();
                GUILayout.Label(valStr, s_RichLabel, GUILayout.ExpandWidth(true));

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawGraphHealthTab()
        {
            _healthScroll = EditorGUILayout.BeginScrollView(_healthScroll);

            if (_validationReport == null)
            {
                GUILayout.Label("Validation not performed yet.");
                EditorGUILayout.EndScrollView();
                return;
            }

            if (_validationReport.IsValid && _validationReport.Warnings.Count == 0)
            {
                EditorGUILayout.HelpBox("✔ Story Graph is 100% Healthy! 0 errors, 0 warnings found.", MessageType.Info);
            }
            else
            {
                if (!_validationReport.IsValid)
                {
                    EditorGUILayout.HelpBox($"{_validationReport.Errors.Count} Validation Error(s) Detected:", MessageType.Error);
                    foreach (var err in _validationReport.Errors)
                    {
                        DrawDiagnosticEntry(err);
                    }
                }

                if (_validationReport.Warnings.Count > 0)
                {
                    EditorGUILayout.HelpBox($"{_validationReport.Warnings.Count} Validation Warning(s) Detected:", MessageType.Warning);
                    foreach (var warn in _validationReport.Warnings)
                    {
                        DrawDiagnosticEntry(warn);
                    }
                }
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawDiagnosticEntry(SimulatorDiagnostic diag)
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.BeginHorizontal();

            GUILayout.Label($"• [{diag.Level}] {diag.Message}", s_RichWordWrappedLabel);

            // If the diagnostic references a beat, offer a 1-click jump button
            if (!string.IsNullOrEmpty(diag.BeatId))
            {
                if (GUILayout.Button($"↳ Jump to Beat ({diag.BeatId})", GUILayout.MinWidth(180), GUILayout.ExpandWidth(false)))
                {
                    _selectedTab = 0;
                    _selectedBeatId = diag.BeatId;
                }
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(2);
        }

        private string ResolveVarName(string varId)
        {
            if (string.IsNullOrEmpty(varId)) return string.Empty;
            if (_activeStory?.Blackboard != null)
            {
                var v = _activeStory.Blackboard.Find(x =>
                    string.Equals(x.Id, varId, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(x.Name, varId, StringComparison.OrdinalIgnoreCase));
                if (v != null && !string.IsNullOrEmpty(v.Name))
                {
                    return v.Name;
                }
            }
            return varId;
        }

        private string FormatConditions(IReadOnlyList<Condition>? conditions, string logic)
        {
            if (conditions == null || conditions.Count == 0) return string.Empty;
            var list = new List<string>(conditions.Count);
            foreach (var c in conditions)
            {
                string varName = ResolveVarName(c.StoryVarId);
                string opStr = c.Operator ?? "==";
                string valStr = c.Value.ToString();
                list.Add($"{varName} {opStr} {valStr}");
            }
            string sep = logic == "||" ? " || " : " && ";
            return string.Join(sep, list);
        }

        private string FormatResults(IReadOnlyList<Result>? results)
        {
            if (results == null || results.Count == 0) return string.Empty;
            var list = new List<string>(results.Count);
            foreach (var r in results)
            {
                string varName = ResolveVarName(r.StoryVarId);
                string act = r.Action == "set" ? "=" : r.Action;
                list.Add($"{varName} {act} {r.Value}");
            }
            return string.Join(", ", list);
        }

        private Texture2D? FindPortraitTexture(Character character)
        {
            if (character == null) return null;
            string cacheKey = $"{character.Id}_{character.Img}_{character.Name}";
            if (_portraitCache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            Texture2D? tex = null;

            // 1. Query character.Img first (e.g. "kael_portrait")
            if (!string.IsNullOrEmpty(character.Img))
            {
                tex = LoadTextureOrSprite(character.Img);
            }

            // 2. Query character.Name
            if (tex == null && !string.IsNullOrEmpty(character.Name))
            {
                tex = LoadTextureOrSprite(character.Name);
            }

            // 3. Fallback to character.Id
            if (tex == null && !string.IsNullOrEmpty(character.Id))
            {
                tex = LoadTextureOrSprite(character.Id);
            }

            _portraitCache[cacheKey] = tex;
            return tex;
        }

        private static Texture2D? LoadTextureOrSprite(string? query)
        {
            if (string.IsNullOrEmpty(query)) return null;
            if (query!.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                query.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            // 1. Direct path check
            var directTex = AssetDatabase.LoadAssetAtPath<Texture2D>(query);
            if (directTex != null) return directTex;
            var directSprite = AssetDatabase.LoadAssetAtPath<Sprite>(query);
            if (directSprite != null && directSprite.texture != null) return directSprite.texture;

            string searchName = Path.GetFileNameWithoutExtension(query);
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

        private string ResolveCharacterName(string charId)
        {
            if (_activeStory?.Characters == null) return charId;
            var match = _activeStory.Characters.FirstOrDefault(c => string.Equals(c.Id, charId, StringComparison.OrdinalIgnoreCase));
            return match != null && !string.IsNullOrEmpty(match.Name) ? match.Name : charId;
        }

        private static string FormatWithDefaultBlackboard(string? text, IEnumerable<StoryVar>? blackboard)
        {
            if (string.IsNullOrEmpty(text) || !text!.Contains("{{")) return text ?? string.Empty;
            try
            {
                var options = new SimulatorOptions { StrictMode = false };
                var bb = new RuntimeBlackboard(blackboard ?? Enumerable.Empty<StoryVar>(), options);
                return bb.FormatTemplateText(text);
            }
            catch
            {
                return text;
            }
        }
    }
}
#endif
