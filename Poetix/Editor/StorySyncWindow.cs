using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PoetixSDK.Editor
{
    /// <summary>Adds a story from the Poetix app to the project with a code, so it can be updated later from its Inspector.</summary>
    internal class StorySyncWindow : EditorWindow
    {
        private string _code = string.Empty;
        private string _folder = StorySync.DefaultFolder;
        private bool _busy;
        private string _error = string.Empty;
        private StoryDownload? _download;
        private List<string> _existing = new();

        [MenuItem("Tools/Poetix/Add Story from Poetix...", false, 0)]
        private static void Open()
        {
            var window = GetWindow<StorySyncWindow>(true, "Add Story from Poetix");
            // Starts small; OnGUI then sets the height to fit what's shown.
            window.position = new Rect(window.position.x, window.position.y, 440, 120);
            window.Show();
        }

        private void OnGUI()
        {
            var content = EditorGUILayout.BeginVertical();
            DrawContents();
            EditorGUILayout.EndVertical();
            FitHeight(content);
        }

        /// <summary>Makes the window as tall as its contents, which grow once the story is found. The width can still change.</summary>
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
            EditorGUILayout.LabelField("In the Poetix app, open the story's settings and create a code for Unity. Paste it here. " +
                                       "You can update the story later from its Inspector.", EditorStyles.wordWrappedLabel);
            EditorGUILayout.Space(6);

            using (new EditorGUI.DisabledScope(_busy))
            {
                EditorGUI.BeginChangeCheck();
                _code = EditorGUILayout.TextField("Code", _code);
                if (EditorGUI.EndChangeCheck())
                {
                    _download = null;
                    _error = string.Empty;
                }

                using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(_code)))
                {
                    if (_download == null && GUILayout.Button(_busy ? "Getting the story..." : "Get Story", GUILayout.Height(24))) Download();
                }
            }

            if (_error.Length > 0) EditorGUILayout.HelpBox(_error, MessageType.Error);
            if (_download != null) DrawDownload(_download);
        }

        private void DrawDownload(StoryDownload download)
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField(download.Title, EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Version", download.Version);
            EditorGUILayout.LabelField("Beats", (download.Story.Beats?.Count(b => b != null && b.DeletedAt == null) ?? 0).ToString());
            EditorGUILayout.LabelField("Characters", (download.Story.Characters?.Count ?? 0).ToString());
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(6);

            if (_existing.Count > 0)
            {
                EditorGUILayout.HelpBox("This story is already in the project. Update that file to keep one copy.", MessageType.Info);
                foreach (string path in _existing)
                {
                    EditorGUILayout.BeginHorizontal();
                    using (new EditorGUI.DisabledScope(true))
                    {
                        EditorGUILayout.ObjectField(AssetDatabase.LoadMainAssetAtPath(path), typeof(Object), false);
                    }
                    if (GUILayout.Button("Update It", GUILayout.Width(90))) Finish(path);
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
            using (new EditorGUI.DisabledScope(!validFolder))
            {
                if (GUILayout.Button(_existing.Count > 0 ? "Add a Copy" : "Add to Project", GUILayout.Height(28)))
                {
                    Finish(existingPath: null);
                }
            }
        }

        private async void Download()
        {
            _busy = true;
            _error = string.Empty;
            try
            {
                _download = await StorySync.DownloadAsync(_code);
                _existing = _download != null ? StorySync.FindStoryFiles(_download.Story.Id) : new List<string>();
            }
            catch (StorySyncException ex)
            {
                _error = ex.Message;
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

        /// <summary>Updates <paramref name="existingPath"/>, or adds a new file in the chosen folder when it's null.</summary>
        private void Finish(string? existingPath)
        {
            if (_download == null) return;
            var download = _download;
            string code = _code;
            string folder = _folder;
            // Saving imports assets, which shouldn't happen in the middle of drawing this window.
            EditorApplication.delayCall += () =>
            {
                string path = existingPath ?? StorySync.AddToProject(download, code, folder);
                if (existingPath != null) StorySync.Save(download, existingPath, code);
                var asset = AssetDatabase.LoadMainAssetAtPath(path);
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            };
            Close();
            GUIUtility.ExitGUI();
        }
    }
}
