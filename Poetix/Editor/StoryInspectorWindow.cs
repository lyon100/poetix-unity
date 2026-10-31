#if UNITY_EDITOR
#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using PoetixSDK.Core;
using PoetixSDK.Core.Diagnostics;

namespace PoetixSDK.Editor
{
    /// <summary>
    /// Read-only Story Inspector window for Poetix stories: beats with their lines, choices, conditions and results,
    /// scenes, characters, the blackboard, and story issues shown both where they occur and in an Issues tab.
    /// Wording follows the Poetix app's story tester, and IDs are never shown.
    /// </summary>
    public class StoryInspectorWindow : EditorWindow
    {
        private struct DiscoveredStory
        {
            public string DisplayName;
            public string FilePath;
            public StoryAsset? Asset;
            public string JsonPayload;
        }

        private readonly struct Issue
        {
            public readonly SimulatorDiagnostic Diagnostic;
            public readonly bool IsCleanup;

            public Issue(SimulatorDiagnostic diagnostic, bool isCleanup)
            {
                Diagnostic = diagnostic;
                IsCleanup = isCleanup;
            }
        }

        private readonly List<DiscoveredStory> _discoveredStories = new();
        private string[] _storyNames = Array.Empty<string>();
        private int _selectedStoryIndex = 0;

        private Story? _activeStory;
        private string _activeStoryPayload = string.Empty;
        private ValidationReport? _validationReport;
        private List<SimulatorDiagnostic> _cleanup = new();

        // Derived from the active story when it loads
        private List<Beat> _activeBeats = new();
        private readonly Dictionary<string, Beat> _beatsById = new(StringComparer.Ordinal);
        private readonly Dictionary<string, List<Issue>> _issuesByBeatId = new(StringComparer.Ordinal);
        private readonly HashSet<string> _speakingCharIds = new(StringComparer.Ordinal);
        private readonly HashSet<string> _unusedVarIds = new(StringComparer.Ordinal);

        private int _selectedTab = 0; // 0: Beats, 1: Scenes, 2: Characters, 3: Blackboard, 4: Issues

        private string _searchFilter = string.Empty;
        private string? _selectedBeatId;
        private Vector2 _beatListScroll;
        private Vector2 _beatDetailScroll;
        private Vector2 _scenesScroll;
        private Vector2 _charScroll;
        private Vector2 _blackboardScroll;
        private Vector2 _issuesScroll;

        // Window labels may use rich text; story text never does, so markup in a line is shown as written.
        private static GUIStyle? s_RichBoldLabel;
        private static GUIStyle? s_HeaderTitleStyle;
        private static GUIStyle? s_BeatTitleStyle;
        private static GUIStyle? s_BeatButton;
        private static GUIStyle? s_InitialAvatarBox;
        private static GUIStyle? s_Text;
        private static GUIStyle? s_ItalicText;
        private static GUIStyle? s_Name;
        private static GUIStyle? s_GreyMini;
        private static GUIStyle? s_GreyItalic;
        private static GUIStyle? s_Tag;

        private readonly Dictionary<string, Texture2D?> _portraitCache = new(StringComparer.OrdinalIgnoreCase);
        private Texture2D? _cachedThumbnailTex;
        private string? _cachedThumbnailPath;

        private static void EnsureStyles()
        {
            if (s_RichBoldLabel != null && s_RichBoldLabel.normal != null && s_BeatButton != null) return;

            s_RichBoldLabel = new GUIStyle(EditorStyles.boldLabel) { richText = true };

            s_HeaderTitleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleLeft
            };

            s_BeatTitleStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 15, wordWrap = true };

            s_BeatButton = new GUIStyle(GUI.skin.button)
            {
                margin = new RectOffset(2, 2, 1, 1)
            };

            s_InitialAvatarBox = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 22,
                fontStyle = FontStyle.Bold
            };

            s_Text = new GUIStyle(EditorStyles.wordWrappedLabel) { richText = false };
            s_ItalicText = new GUIStyle(s_Text) { fontStyle = FontStyle.Italic };
            s_Name = new GUIStyle(EditorStyles.boldLabel) { richText = false };

            var grey = EditorStyles.label.normal.textColor;
            grey.a = 0.6f;
            s_GreyMini = new GUIStyle(EditorStyles.wordWrappedMiniLabel) { richText = false };
            s_GreyMini.normal.textColor = grey;
            s_GreyItalic = new GUIStyle(s_Text) { fontStyle = FontStyle.Italic };
            s_GreyItalic.normal.textColor = grey;

            s_Tag = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(4, 4, 0, 0)
            };
            s_Tag.normal.background = EditorGUIUtility.whiteTexture;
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
                GUILayout.Label(FormatWithDefaultBlackboard(_activeStory.Logline, _activeStory.Blackboard), s_Text);
            }

            if (!string.IsNullOrEmpty(_activeStory.Synopsis))
            {
                EditorGUILayout.Space(2);
                GUILayout.Label(FormatWithDefaultBlackboard(_activeStory.Synopsis, _activeStory.Blackboard), s_ItalicText);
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
            if (selected is StoryAsset da)
            {
                OpenWithAsset(da);
                return;
            }

            string path = AssetDatabase.GetAssetPath(selected);
            if (!string.IsNullOrEmpty(path) && path.EndsWith(".poetix", StringComparison.OrdinalIgnoreCase))
            {
                OpenWithPath(path);
            }
        }

        [MenuItem("Assets/Poetix/Inspect in Story Inspector", true)]
        public static bool ValidateInspectSelectedAsset()
        {
            var selected = Selection.activeObject;
            if (selected == null) return false;
            if (selected is StoryAsset) return true;
            string path = AssetDatabase.GetAssetPath(selected);
            return !string.IsNullOrEmpty(path) && path.EndsWith(".poetix", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Double-click hook opening the Story Inspector for .poetix or StoryAsset assets.</summary>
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
            if (obj is StoryAsset da)
            {
                OpenWithAsset(da);
                return true;
            }

            string path = obj != null ? AssetDatabase.GetAssetPath(obj) : string.Empty;
            if (!string.IsNullOrEmpty(path) && path.EndsWith(".poetix", StringComparison.OrdinalIgnoreCase))
            {
                OpenWithPath(path);
                return true;
            }

            return false;
        }

        /// <summary>Opens the Story Inspector and immediately displays the given StoryAsset.</summary>
        public static void OpenWithAsset(StoryAsset asset)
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

        // Picks up re-imports and Cloud Syncs without pressing Refresh.
        private void OnProjectChange()
        {
            RefreshStoryList();
            Repaint();
        }

        public void RefreshStoryList()
        {
            string? selectedPath = _selectedStoryIndex < _discoveredStories.Count ? _discoveredStories[_selectedStoryIndex].FilePath : null;
            _discoveredStories.Clear();

            // 1. Search for StoryAsset assets
            string[] daGuids = AssetDatabase.FindAssets("t:StoryAsset");
            foreach (string guid in daGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<StoryAsset>(path);
                if (asset != null && !string.IsNullOrEmpty(asset.JsonPayload))
                {
                    _discoveredStories.Add(new DiscoveredStory
                    {
                        DisplayName = asset.name,
                        FilePath = path,
                        Asset = asset,
                        JsonPayload = asset.JsonPayload
                    });
                }
            }

            // 2. Loose .poetix files on disk. Any .poetix under Assets imports as a StoryAsset, so these are files that failed to import.
            if (Directory.Exists(Application.dataPath))
            {
                string[] files = Directory.GetFiles(Application.dataPath, "*.poetix", SearchOption.AllDirectories);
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
                            DisplayName = $"{fileName} (can't be used yet)",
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

            int previous = selectedPath != null
                ? _discoveredStories.FindIndex(s => string.Equals(s.FilePath, selectedPath, StringComparison.OrdinalIgnoreCase))
                : -1;
            if (previous >= 0)
            {
                _selectedStoryIndex = previous;
            }
            else if (_selectedStoryIndex >= _discoveredStories.Count)
            {
                _selectedStoryIndex = Math.Max(0, _discoveredStories.Count - 1);
            }

            LoadActiveStory();
        }

        private StoryAsset? ActiveAsset =>
            _selectedStoryIndex < _discoveredStories.Count ? _discoveredStories[_selectedStoryIndex].Asset : null;

        private void LoadActiveStory()
        {
            if (_discoveredStories.Count == 0 || _selectedStoryIndex >= _discoveredStories.Count)
            {
                _activeStory = null;
                _activeStoryPayload = string.Empty;
                _validationReport = null;
                _cleanup = new List<SimulatorDiagnostic>();
                RebuildDerivedData();
                return;
            }

            // Unchanged content (including content that failed to parse) is not re-read, so a broken file logs once.
            var storyInfo = _discoveredStories[_selectedStoryIndex];
            if (string.Equals(_activeStoryPayload, storyInfo.JsonPayload, StringComparison.Ordinal))
            {
                return;
            }

            _cachedThumbnailTex = null;
            _cachedThumbnailPath = null;
            _portraitCache.Clear();

            try
            {
                _activeStory = JsonParser.ParseStory(storyInfo.JsonPayload);
                _activeStoryPayload = storyInfo.JsonPayload;
                _validationReport = StoryValidator.Validate(_activeStory);
                _cleanup = StoryValidator.FindCleanup(_activeStory);
            }
            catch (Exception ex)
            {
                _activeStory = null;
                _activeStoryPayload = storyInfo.JsonPayload;
                _validationReport = null;
                _cleanup = new List<SimulatorDiagnostic>();
                Debug.LogError($"[StoryInspector] Failed to read story '{storyInfo.DisplayName}': {ex.Message}");
            }

            RebuildDerivedData();

            if (_activeBeats.Count > 0 && (string.IsNullOrEmpty(_selectedBeatId) || !_beatsById.ContainsKey(_selectedBeatId!)))
            {
                var rootIds = GetRootBeatIds(_activeBeats);
                var firstRoot = _activeBeats.FirstOrDefault(b => rootIds.Contains(b.Id));
                SelectBeat((firstRoot ?? _activeBeats[0]).Id);
            }
        }

        private void RebuildDerivedData()
        {
            _activeBeats = _activeStory?.Beats?.Where(b => b != null && b.DeletedAt == null).ToList() ?? new List<Beat>();
            _beatsById.Clear();
            foreach (var beat in _activeBeats)
            {
                if (!string.IsNullOrEmpty(beat.Id) && !_beatsById.ContainsKey(beat.Id)) _beatsById[beat.Id] = beat;
            }

            _issuesByBeatId.Clear();
            if (_validationReport != null)
            {
                foreach (var d in _validationReport.Errors.Concat(_validationReport.Warnings)) AddBeatIssue(new Issue(d, false));
            }
            foreach (var d in _cleanup) AddBeatIssue(new Issue(d, true));

            _speakingCharIds.Clear();
            foreach (var beat in _activeBeats)
            {
                if (beat.Lines == null) continue;
                foreach (var line in beat.Lines)
                {
                    if (line != null && !string.IsNullOrEmpty(line.CharacterId)) _speakingCharIds.Add(line.CharacterId);
                }
            }

            _unusedVarIds.Clear();
            foreach (var d in _cleanup)
            {
                if (!string.IsNullOrEmpty(d.StoryVarId)) _unusedVarIds.Add(d.StoryVarId!);
            }
        }

        private void AddBeatIssue(Issue issue)
        {
            string? beatId = issue.Diagnostic.BeatId;
            if (string.IsNullOrEmpty(beatId) || !_beatsById.ContainsKey(beatId!)) return;
            if (!_issuesByBeatId.TryGetValue(beatId!, out var list))
            {
                list = new List<Issue>();
                _issuesByBeatId[beatId!] = list;
            }
            list.Add(issue);
        }

        private static HashSet<string> GetRootBeatIds(IReadOnlyList<Beat> activeBeats)
        {
            var rootIds = new HashSet<string>(StringComparer.Ordinal);
            var nonRootIds = new HashSet<string>(StringComparer.Ordinal);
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

        private void SelectBeat(string? beatId)
        {
            if (string.Equals(_selectedBeatId, beatId, StringComparison.Ordinal)) return;
            _selectedBeatId = beatId;
            _beatDetailScroll = Vector2.zero;
        }

        private void ViewBeat(string? beatId)
        {
            SelectBeat(beatId);
            _selectedTab = 0;
            GUI.FocusControl(null);
        }

        private void OnGUI()
        {
            EnsureStyles();
            DrawTopToolbar();

            if (_activeStory == null)
            {
                string message = _discoveredStories.Count == 0
                    ? "No stories found. Add a .poetix file from the Poetix app to your project to begin."
                    : "This story file couldn't be read. See the Console for details.";
                EditorGUILayout.HelpBox(message, MessageType.Info);
                return;
            }

            DrawStoryHeaderCard();
            DrawTabNavigation();
            EditorGUILayout.Space(4);

            switch (_selectedTab)
            {
                case 0: DrawBeatsTab(); break;
                case 1: DrawScenesTab(); break;
                case 2: DrawCharactersTab(); break;
                case 3: DrawBlackboardTab(); break;
                case 4: DrawIssuesTab(); break;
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
            int problemCount = ProblemCount();

            string[] titles =
            {
                $"Beats ({_activeBeats.Count})",
                $"Scenes ({_activeStory?.Scenes?.Count ?? 0})",
                $"Characters ({_activeStory?.Characters?.Count ?? 0})",
                $"Blackboard ({_activeStory?.Blackboard?.Count ?? 0})",
                problemCount > 0 ? $"Issues ({problemCount})" : "Issues ✔"
            };

            _selectedTab = GUILayout.Toolbar(_selectedTab, titles, GUILayout.Height(26));
        }

        private int ProblemCount() => (_validationReport?.Errors.Count ?? 0) + (_validationReport?.Warnings.Count ?? 0);

        private bool Matches(string? text) =>
            !string.IsNullOrEmpty(text) && text!.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0;

        private bool BeatMatchesSearch(Beat b) =>
            string.IsNullOrEmpty(_searchFilter) ||
            Matches(b.Name) ||
            (b.Lines != null && b.Lines.Any(l => l != null && (Matches(l.Txt) || Matches(ResolveCharacterName(l.CharacterId))))) ||
            (b.Choices != null && b.Choices.Any(c => c != null && Matches(c.Txt)));

        // ---------------------------------------------------------------- Beats

        private void DrawBeatsTab()
        {
            if (_activeBeats.Count == 0)
            {
                EditorGUILayout.HelpBox("This story has no beats.", MessageType.Info);
                return;
            }

            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.BeginVertical(GUILayout.Width(290));
            _beatListScroll = EditorGUILayout.BeginScrollView(_beatListScroll, EditorStyles.helpBox);
            bool anyShown = false;
            foreach (var beat in _activeBeats)
            {
                if (!BeatMatchesSearch(beat)) continue;
                anyShown = true;
                DrawBeatListRow(beat);
            }
            if (!anyShown)
            {
                GUILayout.Label("No beats match the search.", s_GreyMini);
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            if (_selectedBeatId != null && _beatsById.TryGetValue(_selectedBeatId, out var selectedBeat))
            {
                DrawBeatDetail(selectedBeat);
            }
            else
            {
                GUILayout.Label("Select a beat on the left to see its lines and choices.", EditorStyles.centeredGreyMiniLabel);
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.EndHorizontal();
        }

        private void DrawBeatListRow(Beat beat)
        {
            bool isSelected = string.Equals(_selectedBeatId, beat.Id, StringComparison.Ordinal);
            Rect row = GUILayoutUtility.GetRect(0, 36, GUILayout.ExpandWidth(true));

            var prevBg = GUI.backgroundColor;
            if (isSelected) GUI.backgroundColor = new Color(0.35f, 0.65f, 1f, 1f);
            if (GUI.Button(row, GUIContent.none, s_BeatButton!))
            {
                SelectBeat(beat.Id);
                GUI.FocusControl(null);
            }
            GUI.backgroundColor = prevBg;

            var icon = IssueIcon(beat.Id);
            float iconWidth = icon != null ? 20f : 0f;
            var nameRect = new Rect(row.x + 6, row.y + 2, row.width - 12 - iconWidth, 18);
            var metaRect = new Rect(row.x + 6, row.y + 18, row.width - 12 - iconWidth, 16);
            GUI.Label(nameRect, BeatLabel(beat), s_Name);

            string meta = $"{Count(beat.Lines?.Count ?? 0, "line")} · {Count(beat.Choices?.Count ?? 0, "choice")}";
            if (beat.AutoChoice) meta += " · Auto";
            GUI.Label(metaRect, meta, EditorStyles.miniLabel);

            if (icon != null)
            {
                GUI.Label(new Rect(row.xMax - 24, row.y + (row.height - 18) / 2, 18, 18), icon);
            }
        }

        private GUIContent? IssueIcon(string beatId)
        {
            if (!_issuesByBeatId.TryGetValue(beatId, out var issues)) return null;
            if (issues.Any(i => !i.IsCleanup && i.Diagnostic.Level == DiagnosticLevel.Error))
                return EditorGUIUtility.IconContent("console.erroricon.sml");
            if (issues.Any(i => !i.IsCleanup))
                return EditorGUIUtility.IconContent("console.warnicon.sml");
            return null;
        }

        private void DrawBeatDetail(Beat beat)
        {
            _beatDetailScroll = EditorGUILayout.BeginScrollView(_beatDetailScroll);
            _issuesByBeatId.TryGetValue(beat.Id, out var beatIssues);

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(BeatLabel(beat), s_BeatTitleStyle);
            GUILayout.FlexibleSpace();
            if (beat.AutoChoice) DrawTag("Auto");
            EditorGUILayout.EndHorizontal();

            string? sceneName = ResolveSceneName(beat.SceneId);
            if (sceneName != null)
            {
                GUILayout.Label($"Scene: {sceneName}", s_GreyMini);
            }

            if (beat.AutoChoice)
            {
                GUILayout.Label("Auto: moves on by itself to the choice whose conditions pass. The player doesn't see these choices.", s_GreyMini);
            }

            DrawIssues(beatIssues, i => i.Diagnostic.LineId == null && i.Diagnostic.ChoiceId == null);
            EditorGUILayout.Space(6);

            GUILayout.Label("Lines", s_RichBoldLabel);
            if (beat.Lines == null || beat.Lines.Count == 0)
            {
                GUILayout.Label("No lines", s_GreyMini);
            }
            else
            {
                for (int i = 0; i < beat.Lines.Count; i++)
                {
                    var line = beat.Lines[i];
                    if (line == null) continue;
                    EditorGUILayout.BeginVertical("box");

                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Label($"Line {i + 1}", EditorStyles.miniLabel, GUILayout.Width(46));
                    if (!string.IsNullOrEmpty(line.CharacterId))
                    {
                        GUILayout.Label(ResolveCharacterName(line.CharacterId), s_Name);
                    }
                    GUILayout.FlexibleSpace();
                    EditorGUILayout.EndHorizontal();

                    DrawConditionGate(line, "Plays if");
                    if (string.IsNullOrWhiteSpace(line.Txt))
                        GUILayout.Label(line.Results != null && line.Results.Count > 0
                            ? "<empty line: not shown in the game; its results still apply>"
                            : "<empty line: not shown in the game>", s_GreyItalic);
                    else
                        GUILayout.Label(line.Txt, s_Text);
                    DrawResults(line.Results);
                    DrawIssues(beatIssues, issue => issue.Diagnostic.LineId != null && issue.Diagnostic.LineId == line.Id);

                    EditorGUILayout.EndVertical();
                }
            }

            EditorGUILayout.Space(8);

            GUILayout.Label("Choices", s_RichBoldLabel);
            if (beat.Choices == null || beat.Choices.Count == 0)
            {
                GUILayout.Label("No choices — the path ends after this beat.", s_GreyMini);
            }
            else
            {
                for (int i = 0; i < beat.Choices.Count; i++)
                {
                    var choice = beat.Choices[i];
                    if (choice == null) continue;
                    EditorGUILayout.BeginVertical("box");

                    GUILayout.Label($"Choice {i + 1}", EditorStyles.miniLabel);
                    DrawConditionGate(choice, "Available if");
                    if (!string.IsNullOrWhiteSpace(choice.Txt))
                    {
                        GUILayout.Label(choice.Txt, s_Text);
                    }
                    else if (!beat.AutoChoice)
                    {
                        GUILayout.Label("<no text>", s_GreyItalic);
                    }
                    DrawResults(choice.Results);

                    EditorGUILayout.Space(2);
                    if (string.IsNullOrEmpty(choice.NextBeatId))
                    {
                        string ending = beat.AutoChoice
                            ? "No target beat — the path ends here if this choice passes."
                            : "No target beat — picking it ends this path.";
                        GUILayout.Label(ending, s_GreyMini);
                    }
                    else if (_beatsById.TryGetValue(choice.NextBeatId, out var target))
                    {
                        if (GUILayout.Button($"→  {BeatLabel(target)}", GUILayout.Height(22), GUILayout.ExpandWidth(true)))
                        {
                            SelectBeat(target.Id);
                            GUI.FocusControl(null);
                        }
                    }
                    else
                    {
                        GUILayout.Label("→  (missing beat)", s_GreyMini);
                    }

                    DrawIssues(beatIssues, issue => issue.Diagnostic.ChoiceId != null && issue.Diagnostic.ChoiceId == choice.Id);

                    EditorGUILayout.EndVertical();
                }
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawTag(string text)
        {
            var prev = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.5f, 0.5f, 0.5f, 0.35f);
            GUILayout.Label(text, s_Tag, GUILayout.ExpandWidth(false));
            GUI.backgroundColor = prev;
        }

        private void DrawConditionGate(Conditional item, string label)
        {
            if (item.Conditions == null || item.Conditions.Count == 0) return;
            var conditions = item.Conditions.Where(c => c != null).ToList();
            if (conditions.Count == 1)
            {
                GUILayout.Label($"{label} · {FormatCondition(conditions[0])}", s_GreyMini);
                return;
            }

            string combine = item.Logic == "||" ? "needs any of" : "needs all of";
            GUILayout.Label($"{label} · {combine}", s_GreyMini);
            foreach (var c in conditions)
            {
                GUILayout.Label($"      {FormatCondition(c)}", s_GreyMini);
            }
        }

        private void DrawResults(List<Result>? results)
        {
            if (results == null) return;
            foreach (var r in results)
            {
                if (r != null) GUILayout.Label(FormatResult(r), s_GreyMini);
            }
        }

        private static void DrawIssues(List<Issue>? issues, Func<Issue, bool> where)
        {
            if (issues == null) return;
            foreach (var issue in issues)
            {
                if (where(issue)) DrawIssue(issue);
            }
        }

        private static void DrawIssue(Issue issue)
        {
            if (issue.IsCleanup)
            {
                GUILayout.Label(issue.Diagnostic.Message, s_GreyMini);
                return;
            }

            var type = issue.Diagnostic.Level == DiagnosticLevel.Error ? MessageType.Error : MessageType.Warning;
            EditorGUILayout.HelpBox(issue.Diagnostic.Message, type);
        }

        // ---------------------------------------------------------------- Scenes

        private void DrawScenesTab()
        {
            var scenes = _activeStory?.Scenes;
            if (scenes == null || scenes.Count == 0)
            {
                EditorGUILayout.HelpBox("This story has no scenes.", MessageType.Info);
                return;
            }

            _scenesScroll = EditorGUILayout.BeginScrollView(_scenesScroll);
            bool searching = !string.IsNullOrEmpty(_searchFilter);
            bool anyShown = false;

            var sceneIds = new HashSet<string>(scenes.Where(s => s != null).Select(s => s.Id), StringComparer.Ordinal);
            foreach (var scene in scenes)
            {
                if (scene == null) continue;
                var sceneBeats = _activeBeats.Where(b => string.Equals(b.SceneId, scene.Id, StringComparison.Ordinal)).ToList();
                bool sceneMatches = !searching || Matches(scene.Name);
                var shownBeats = sceneMatches ? sceneBeats : sceneBeats.Where(BeatMatchesSearch).ToList();
                if (!sceneMatches && shownBeats.Count == 0) continue;

                anyShown = true;
                DrawSceneGroup(SceneLabel(scene), sceneBeats.Count, shownBeats, "No beats in this scene");
            }

            var unassigned = _activeBeats.Where(b => string.IsNullOrEmpty(b.SceneId) || !sceneIds.Contains(b.SceneId)).ToList();
            var shownUnassigned = searching ? unassigned.Where(BeatMatchesSearch).ToList() : unassigned;
            if (shownUnassigned.Count > 0)
            {
                anyShown = true;
                DrawSceneGroup("Beats without a scene", unassigned.Count, shownUnassigned, string.Empty);
            }

            if (!anyShown)
            {
                GUILayout.Label("No scenes or beats match the search.", s_GreyMini);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawSceneGroup(string title, int beatCount, List<Beat> shownBeats, string emptyText)
        {
            EditorGUILayout.BeginVertical("box");

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(title, s_Name, GUILayout.ExpandWidth(false));
            GUILayout.Label($"· {Count(beatCount, "beat")}", EditorStyles.miniLabel);
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();

            if (shownBeats.Count == 0)
            {
                GUILayout.Label(emptyText, s_GreyMini);
            }
            foreach (var beat in shownBeats)
            {
                DrawSceneBeatItem(beat);
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(4);
        }

        private void DrawSceneBeatItem(Beat beat)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            GUILayout.Label(BeatLabel(beat), EditorStyles.label, GUILayout.ExpandWidth(false));
            GUILayout.Label($"— {Count(beat.Lines?.Count ?? 0, "line")} · {Count(beat.Choices?.Count ?? 0, "choice")}{(beat.AutoChoice ? " · Auto" : string.Empty)}", EditorStyles.miniLabel);
            GUILayout.FlexibleSpace();

            var icon = IssueIcon(beat.Id);
            if (icon != null) GUILayout.Label(icon, GUILayout.Width(18), GUILayout.Height(18));

            if (GUILayout.Button("View", EditorStyles.miniButton, GUILayout.Width(60)))
            {
                ViewBeat(beat.Id);
            }
            EditorGUILayout.EndHorizontal();
        }

        // ---------------------------------------------------------------- Characters

        private void DrawCharactersTab()
        {
            if (_activeStory?.Characters == null || _activeStory.Characters.Count == 0)
            {
                EditorGUILayout.HelpBox("This story has no characters.", MessageType.Info);
                return;
            }

            _charScroll = EditorGUILayout.BeginScrollView(_charScroll);

            var filtered = _activeStory.Characters.Where(c => c != null && (
                string.IsNullOrEmpty(_searchFilter) || Matches(c.Name) || Matches(c.Description))).ToList();
            if (filtered.Count == 0)
            {
                GUILayout.Label("No characters match the search.", s_GreyMini);
            }

            foreach (var c in filtered)
            {
                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.BeginHorizontal();

                string name = CharacterLabel(c);
                Rect portraitRect = GUILayoutUtility.GetRect(64, 64, GUILayout.Width(64), GUILayout.Height(64));
                if (!DrawPortrait(portraitRect, c))
                {
                    string initial = !string.IsNullOrWhiteSpace(c.Name) ? c.Name.Trim().Substring(0, 1).ToUpperInvariant() : "?";
                    GUI.Box(portraitRect, initial, s_InitialAvatarBox);
                }
                EditorGUILayout.Space(6);

                EditorGUILayout.BeginVertical();
                GUILayout.Label(name, s_Name);
                if (!string.IsNullOrWhiteSpace(c.Description))
                {
                    GUILayout.Label(c.Description, s_Text);
                }
                else
                {
                    GUILayout.Label("No description", s_GreyMini);
                }

                if (!_speakingCharIds.Contains(c.Id))
                {
                    GUILayout.Label("No lines in this story", s_GreyMini);
                }
                EditorGUILayout.EndVertical();

                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(2);
            }

            EditorGUILayout.EndScrollView();
        }

        /// <summary>
        /// Draws the character's portrait: the one assigned on the StoryAsset first (what the Dialogue Box uses),
        /// otherwise a project texture matching the character's image, name or ID. Returns false when none is found.
        /// </summary>
        private bool DrawPortrait(Rect rect, Character character)
        {
            var sprite = ActiveAsset != null ? ActiveAsset.GetPortrait(character.Id) : null;
            if (sprite != null && sprite.texture != null)
            {
                DrawSprite(rect, sprite);
                return true;
            }

            var tex = FindPortraitTexture(character);
            if (tex == null) return false;
            GUI.DrawTexture(rect, tex, ScaleMode.ScaleToFit);
            return true;
        }

        private static void DrawSprite(Rect rect, Sprite sprite)
        {
            var tex = sprite.texture;
            Rect source;
            try
            {
                source = sprite.textureRect;
            }
            catch
            {
                // Tightly packed sprites have no rectangle; fall back to the whole texture.
                GUI.DrawTexture(rect, tex, ScaleMode.ScaleToFit);
                return;
            }

            var uv = new Rect(source.x / tex.width, source.y / tex.height, source.width / tex.width, source.height / tex.height);
            float aspect = source.width / source.height;
            Rect fitted = rect;
            if (aspect > 1f)
            {
                fitted.height = rect.width / aspect;
                fitted.y += (rect.height - fitted.height) / 2f;
            }
            else
            {
                fitted.width = rect.height * aspect;
                fitted.x += (rect.width - fitted.width) / 2f;
            }
            GUI.DrawTextureWithTexCoords(fitted, tex, uv);
        }

        // ---------------------------------------------------------------- Blackboard

        private void DrawBlackboardTab()
        {
            if (_activeStory?.Blackboard == null || _activeStory.Blackboard.Count == 0)
            {
                EditorGUILayout.HelpBox("This story has no variables.", MessageType.Info);
                return;
            }

            _blackboardScroll = EditorGUILayout.BeginScrollView(_blackboardScroll);

            var filtered = _activeStory.Blackboard.Where(v => v != null && (
                string.IsNullOrEmpty(_searchFilter) || Matches(v.Name) || Matches(v.Type))).ToList();

            EditorGUILayout.BeginHorizontal("box");
            GUILayout.Label("Name", s_Name, GUILayout.Width(220));
            GUILayout.Label("Type", s_Name, GUILayout.Width(90));
            GUILayout.Label("Starting value", s_Name, GUILayout.ExpandWidth(true));
            EditorGUILayout.EndHorizontal();

            if (filtered.Count == 0)
            {
                GUILayout.Label("No variables match the search.", s_GreyMini);
            }

            foreach (var v in filtered)
            {
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label(VariableLabel(v), EditorStyles.label, GUILayout.Width(220));
                GUILayout.Label(v.Type ?? "unknown", EditorStyles.label, GUILayout.Width(90));
                GUILayout.Label(FormatValue(v.Value), EditorStyles.label, GUILayout.ExpandWidth(true));
                if (_unusedVarIds.Contains(v.Id))
                {
                    GUILayout.Label("Not used in the story", EditorStyles.miniLabel, GUILayout.ExpandWidth(false));
                }
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        // ---------------------------------------------------------------- Issues

        private void DrawIssuesTab()
        {
            _issuesScroll = EditorGUILayout.BeginScrollView(_issuesScroll);

            int errors = _validationReport?.Errors.Count ?? 0;
            int warnings = _validationReport?.Warnings.Count ?? 0;

            if (errors + warnings == 0)
            {
                GUILayout.Label("No problems found", s_Name);
            }
            else
            {
                var parts = new List<string>();
                if (errors > 0) parts.Add(Count(errors, "error"));
                if (warnings > 0) parts.Add(Count(warnings, "warning"));
                GUILayout.Label(string.Join(" · ", parts), s_Name);
            }

            if (errors > 0)
            {
                EditorGUILayout.HelpBox("This story can't be used until these errors are fixed in the Poetix app.", MessageType.Info);
            }

            if (_validationReport != null && errors + warnings > 0)
            {
                EditorGUILayout.Space(6);
                GUILayout.Label("Problems", s_RichBoldLabel);
                GUILayout.Label("These break or look wrong in the game.", s_GreyMini);
                var problems = _validationReport.Errors.Concat(_validationReport.Warnings).Select(d => new Issue(d, false));
                DrawIssueGroups(problems.ToList());
            }

            if (_cleanup.Count > 0)
            {
                EditorGUILayout.Space(10);
                GUILayout.Label("Cleanup", s_RichBoldLabel);
                GUILayout.Label("Harmless, but worth tidying up.", s_GreyMini);
                DrawIssueGroups(_cleanup.Select(d => new Issue(d, true)).ToList());
            }

            EditorGUILayout.EndScrollView();
        }

        /// <summary>Draws issues grouped by beat, in story order, with story-wide issues first.</summary>
        private void DrawIssueGroups(List<Issue> issues)
        {
            var storyWide = issues.Where(i => string.IsNullOrEmpty(i.Diagnostic.BeatId) || !_beatsById.ContainsKey(i.Diagnostic.BeatId!)).ToList();
            if (storyWide.Count > 0)
            {
                EditorGUILayout.BeginVertical("box");
                GUILayout.Label("Story", s_Name);
                foreach (var issue in storyWide) DrawIssueRow(issue);
                EditorGUILayout.EndVertical();
            }

            foreach (var beat in _activeBeats)
            {
                var beatIssues = issues.Where(i => string.Equals(i.Diagnostic.BeatId, beat.Id, StringComparison.Ordinal)).ToList();
                if (beatIssues.Count == 0) continue;

                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label(BeatLabel(beat), s_Name);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("View beat", EditorStyles.miniButton, GUILayout.Width(80)))
                {
                    ViewBeat(beat.Id);
                }
                EditorGUILayout.EndHorizontal();
                foreach (var issue in beatIssues) DrawIssueRow(issue);
                EditorGUILayout.EndVertical();
            }
        }

        private static void DrawIssueRow(Issue issue)
        {
            EditorGUILayout.BeginHorizontal();
            if (!issue.IsCleanup)
            {
                string iconName = issue.Diagnostic.Level == DiagnosticLevel.Error ? "console.erroricon.sml" : "console.warnicon.sml";
                GUILayout.Label(EditorGUIUtility.IconContent(iconName), GUILayout.Width(18), GUILayout.Height(18));
            }
            GUILayout.Label(issue.Diagnostic.Message, issue.IsCleanup ? s_GreyMini : s_Text);
            EditorGUILayout.EndHorizontal();
        }

        // ---------------------------------------------------------------- Formatting

        private string ResolveVarName(string varId)
        {
            if (string.IsNullOrEmpty(varId)) return "(no variable)";
            var v = _activeStory?.Blackboard?.Find(x => x != null && string.Equals(x.Id, varId, StringComparison.Ordinal));
            if (v == null) return "(missing variable)";
            return VariableLabel(v);
        }

        private string FormatCondition(Condition c) =>
            $"{ResolveVarName(c.StoryVarId)} {c.Operator ?? "=="} {FormatValue(c.Value)}";

        private string FormatResult(Result r)
        {
            string varName = ResolveVarName(r.StoryVarId);
            return r.Action switch
            {
                "set" => $"{varName} → {FormatValue(r.Value)}",
                "increment" => $"{varName} +{FormatValue(r.Value)}",
                "decrement" => $"{varName} -{FormatValue(r.Value)}",
                _ => $"{varName} {r.Action} {FormatValue(r.Value)}"
            };
        }

        /// <summary>Formats a value the way the Poetix app shows it: strings quoted, booleans lowercase.</summary>
        private static string FormatValue(StoryValue value) => value.Type switch
        {
            StoryVarType.Number => value.NumberValue.ToString(CultureInfo.InvariantCulture),
            StoryVarType.Boolean => value.BoolValue ? "true" : "false",
            _ => $"\"{value.StringValue}\""
        };

        private static string Count(int count, string word) => $"{count} {word}{(count == 1 ? string.Empty : "s")}";

        private static string BeatLabel(Beat beat) => !string.IsNullOrWhiteSpace(beat.Name) ? beat.Name : "(unnamed beat)";

        private static string SceneLabel(Scene scene) => !string.IsNullOrWhiteSpace(scene.Name) ? scene.Name : "(unnamed scene)";

        private static string CharacterLabel(Character c) => !string.IsNullOrWhiteSpace(c.Name) ? c.Name : "(unnamed character)";

        private static string VariableLabel(StoryVar v) => !string.IsNullOrWhiteSpace(v.Name) ? v.Name : "(unnamed variable)";

        private string? ResolveSceneName(string? sceneId)
        {
            if (string.IsNullOrEmpty(sceneId)) return null;
            var scene = _activeStory?.Scenes?.FirstOrDefault(s => s != null && string.Equals(s.Id, sceneId, StringComparison.Ordinal));
            return scene != null ? SceneLabel(scene) : null;
        }

        private string ResolveCharacterName(string? charId)
        {
            if (string.IsNullOrEmpty(charId)) return string.Empty;
            var match = _activeStory?.Characters?.FirstOrDefault(c => c != null && string.Equals(c.Id, charId, StringComparison.OrdinalIgnoreCase));
            return match != null ? CharacterLabel(match) : "(missing character)";
        }

        private Texture2D? FindPortraitTexture(Character character)
        {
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
