using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PoetixSDK.Editor
{
    /// <summary>
    /// Adds a version of a story from the Poetix app to the project, so it can be updated later from its Inspector. The
    /// story's sync key is pasted once per machine; more versions of the same story can be added without pasting again.
    /// </summary>
    internal class StorySyncWindow : EditorWindow
    {
        private List<StorySync.KnownStory> _known = new();
        private int _storyIndex;
        private string _key = string.Empty;
        // A known story whose key stopped working, e.g. regenerated in the app, shows a field to paste the current one.
        private bool _replacingKey;
        private string _folder = StorySync.DefaultFolder;
        private bool _busy;
        private string _error = string.Empty;

        private StoryVersions? _versions;
        private string _versionsKey = string.Empty;
        private int _versionIndex;
        // The files already in the project for each version id.
        private Dictionary<string, List<string>> _existing = new();

        [MenuItem("Tools/Poetix/Add Story from Poetix...", false, 0)]
        private static void Open()
        {
            var window = GetWindow<StorySyncWindow>(true, "Add Story from Poetix");
            // Starts small; OnGUI then sets the height to fit what's shown.
            window.position = new Rect(window.position.x, window.position.y, 440, 120);
            window.Show();
        }

        private void OnEnable()
        {
            _known = StorySync.GetKnownStories();
        }

        private bool AnotherStory => _storyIndex >= _known.Count;

        private string ChosenKey => AnotherStory || _replacingKey ? _key.Trim() : StorySync.GetKey(_known[_storyIndex].id);

        private void OnGUI()
        {
            var content = EditorGUILayout.BeginVertical();
            DrawContents();
            EditorGUILayout.EndVertical();
            FitHeight(content);
        }

        /// <summary>Makes the window as tall as its contents, which grow once the versions are found. The width can still change.</summary>
        private void FitHeight(Rect content)
        {
            if (Event.current.type != EventType.Repaint) return;
            float height = Mathf.Ceil(content.yMax + 8);
            if (Mathf.Abs(position.height - height) < 1) return;

            minSize = new Vector2(360, height);
            maxSize = new Vector2(4000, height);
            position = new Rect(position.x, position.y, position.width, height);
        }

        private void DrawContents()
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Copy the sync key from the story's settings in Poetix (Game engines), paste it here, then choose a " +
                                       "version. You can add more versions of the same story later without pasting again.",
                                       EditorStyles.wordWrappedLabel);
            EditorGUILayout.Space(6);

            using (new EditorGUI.DisabledScope(_busy))
            {
                EditorGUI.BeginChangeCheck();
                if (_known.Count > 0) _storyIndex = EditorGUILayout.Popup("Story", _storyIndex, StoryNames());
                bool storyChanged = EditorGUI.EndChangeCheck();
                if (storyChanged)
                {
                    _replacingKey = false;
                    _key = string.Empty;
                }

                EditorGUI.BeginChangeCheck();
                if (AnotherStory || _replacingKey) _key = EditorGUILayout.TextField("Sync key", _key);
                if (EditorGUI.EndChangeCheck() || storyChanged)
                {
                    _versions = null;
                    _error = string.Empty;
                }

                using (new EditorGUI.DisabledScope(ChosenKey.Length == 0))
                {
                    if (_versions == null && GUILayout.Button(_busy ? "Getting the versions..." : "Get Versions", GUILayout.Height(24))) GetVersions();
                }
            }

            if (_error.Length > 0) EditorGUILayout.HelpBox(_error, MessageType.Error);
            if (_versions != null) DrawVersions(_versions);
        }

        /// <summary>The known stories by title, then "Another story…". Stories with the same title show the end of their key.</summary>
        private string[] StoryNames()
        {
            var names = _known.Select(s =>
            {
                string title = string.IsNullOrWhiteSpace(s.title) ? "Untitled story" : s.title;
                if (_known.Count(o => o.title == s.title) < 2) return title;
                string key = StorySync.GetKey(s.id);
                return $"{title} (…{key.Substring(System.Math.Max(0, key.Length - 4))})";
            }).ToList();
            names.Add("Another story…");
            return names.ToArray();
        }

        private void DrawVersions(StoryVersions versions)
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(string.IsNullOrWhiteSpace(versions.Title) ? "Untitled story" : versions.Title, EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(_busy))
            {
                // Snapshots made in the app while this window is open.
                if (GUILayout.Button(new GUIContent("Refresh", "Get the story's versions again from Poetix."), GUILayout.Width(70))) GetVersions();
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("Version", EditorStyles.miniBoldLabel);
            for (int i = 0; i < versions.Versions.Count; i++)
            {
                var version = versions.Versions[i];
                string label = _existing.ContainsKey(version.Id) ? $"{version.Label}  (in project)" : version.Label;
                if (GUILayout.Toggle(_versionIndex == i, label, EditorStyles.radioButton) && _versionIndex != i) _versionIndex = i;
            }
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(6);

            if (versions.Versions.Count == 0) return;
            var chosen = versions.Versions[Mathf.Clamp(_versionIndex, 0, versions.Versions.Count - 1)];

            bool inProject = _existing.TryGetValue(chosen.Id, out var paths);
            if (inProject)
            {
                EditorGUILayout.HelpBox($"{chosen.Label} is already in the project. Update that file to keep one copy.", MessageType.Info);
                foreach (string path in paths!)
                {
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField("In project", GUILayout.Width(70));
                    using (new EditorGUI.DisabledScope(true))
                    {
                        EditorGUILayout.ObjectField(AssetDatabase.LoadMainAssetAtPath(path), typeof(Object), false);
                    }
                    using (new EditorGUI.DisabledScope(_busy))
                    {
                        if (GUILayout.Button("Update It", GUILayout.Width(90))) UpdateExisting(path);
                    }
                    EditorGUILayout.EndHorizontal();
                }
                EditorGUILayout.Space(6);
            }

            EditorGUILayout.BeginHorizontal();
            _folder = EditorGUILayout.TextField("Folder", _folder);
            if (GUILayout.Button("Choose...", GUILayout.Width(80))) ChooseFolder();
            EditorGUILayout.EndHorizontal();

            bool validFolder = _folder == "Assets" || _folder.StartsWith("Assets/");
            if (!validFolder) EditorGUILayout.HelpBox("Choose a folder inside Assets.", MessageType.Warning);
            using (new EditorGUI.DisabledScope(!validFolder || _busy))
            {
                string action = _busy ? "Adding..." : inProject ? "Add a Copy" : "Add to Project";
                if (GUILayout.Button(action, GUILayout.Height(28))) Add(chosen.Id);
            }
        }

        private async void GetVersions()
        {
            // A refresh uses the key the versions came from, which may have been pasted to replace a known story's key.
            string key = _versions != null ? _versionsKey : ChosenKey;
            // A key pasted in place of a known story's must be that story's.
            string? storyId = _replacingKey ? _known[_storyIndex].id : null;
            string? chosenId = _versions != null ? _versions.Versions.ElementAtOrDefault(_versionIndex)?.Id : null;
            _busy = true;
            _error = string.Empty;
            try
            {
                var versions = await StorySync.GetVersionsAsync(key, storyId);
                StorySync.SetKey(versions.StoryId, key, versions.Title);
                _versions = versions;
                _versionsKey = key;
                _replacingKey = false;
                // A refresh keeps the chosen version when it's still there.
                _versionIndex = Mathf.Max(0, versions.Versions.FindIndex(v => v.Id == chosenId));
                _existing = new Dictionary<string, List<string>>();
                foreach (var version in versions.Versions)
                {
                    var paths = StorySync.FindStoryFiles(versions.StoryId, version.Id);
                    if (paths.Count > 0) _existing[version.Id] = paths;
                }
            }
            catch (StorySyncException ex)
            {
                _error = ex.Message;
                if (ex.NeedsNewKey && !AnotherStory)
                {
                    _replacingKey = true;
                    _versions = null;
                }
            }
            finally
            {
                _busy = false;
                Repaint();
            }
        }

        private void ChooseFolder()
        {
            string chosen = EditorUtility.OpenFolderPanel("Folder for the story", _folder, string.Empty);
            if (string.IsNullOrEmpty(chosen)) return;

            string project = Path.GetFullPath(Application.dataPath + "/..").Replace('\\', '/').TrimEnd('/') + "/";
            chosen = chosen.Replace('\\', '/');
            _folder = chosen.StartsWith(project) ? chosen.Substring(project.Length) : chosen;
        }

        // Both run after an await, outside of drawing this window, so saving and importing assets is safe.

        private async void Add(string versionId)
        {
            _busy = true;
            _error = string.Empty;
            try
            {
                var download = await StorySync.DownloadAsync(_versionsKey, versionId);
                Finish(StorySync.AddToProject(download!, _versionsKey, _folder));
            }
            catch (StorySyncException ex)
            {
                _error = ex.Message;
                _busy = false;
                Repaint();
            }
        }

        private async void UpdateExisting(string path)
        {
            _busy = true;
            _error = string.Empty;
            try
            {
                await StorySync.UpdateAsync(path);
                Finish(path);
            }
            catch (StorySyncException ex)
            {
                _error = ex.Message;
                _busy = false;
                Repaint();
            }
        }

        private void Finish(string path)
        {
            var asset = AssetDatabase.LoadMainAssetAtPath(path);
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
            if (this != null) Close();
        }
    }
}
