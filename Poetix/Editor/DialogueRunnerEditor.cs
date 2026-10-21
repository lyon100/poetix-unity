#if UNITY_EDITOR
#nullable enable
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;
using Poetix.UI;
using Object = UnityEngine.Object;

namespace Poetix.Editor
{
    /// <summary>
    /// Custom Inspector for <see cref="DialogueRunner"/>. Shows the story and how it starts, which dialogue boxes are
    /// connected, and groups events, debugging and rarely changed settings into collapsed sections.
    /// </summary>
    [CustomEditor(typeof(DialogueRunner), true)]
    [CanEditMultipleObjects]
    public class DialogueRunnerEditor : UnityEditor.Editor
    {
        private static readonly string[] EventProperties =
        {
            "onDialogueStarted", "onDialogueEnded", "onLineReady", "onChoiceSelected"
        };

        // Drawn by hand or deliberately hidden (persistBlackboardState only appears once it has been turned off).
        private static readonly HashSet<string> KnownProperties = new()
        {
            "m_Script", "storyAsset", "startingBeatName", "playOnStart", "persistBlackboardState", "dontDestroyOnLoad",
            "onDialogueStarted", "onDialogueEnded", "onLineReady", "onChoiceSelected", "strictMode",
            "logDiagnosticsToConsole", "maxHistoryCapacity", "dialogueViews"
        };

        private string[] _storyPaths = System.Array.Empty<string>();

        private void OnEnable()
        {
            RefreshStoryList();
        }

        private void RefreshStoryList()
        {
            var guids = AssetDatabase.FindAssets("t:StoryAsset");
            _storyPaths = new string[guids.Length];
            for (int i = 0; i < guids.Length; i++) _storyPaths[i] = AssetDatabase.GUIDToAssetPath(guids[i]);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            DrawStoryRow();

            var playOnStart = serializedObject.FindProperty("playOnStart");
            EditorGUILayout.PropertyField(playOnStart, new GUIContent("Play When Scene Starts", playOnStart.tooltip));
            if (playOnStart.boolValue || playOnStart.hasMultipleDifferentValues)
            {
                EditorGUI.indentLevel++;
                var startingBeat = serializedObject.FindProperty("startingBeatName");
                EditorGUILayout.PropertyField(startingBeat, new GUIContent("Start From", startingBeat.tooltip));
                EditorGUI.indentLevel--;
            }

            if (targets.Length == 1)
            {
                EditorGUILayout.Space(4);
                DrawConnectedDialogueBoxes((DialogueRunner)target);
                DrawStoryCheck();
            }

            EditorGUILayout.Space(6);
            DrawEventsSection();

            if (BeginSection("Debugging"))
            {
                var strict = serializedObject.FindProperty("strictMode");
                EditorGUILayout.PropertyField(strict, new GUIContent("Stop on Story Errors (Editor only)", strict.tooltip));
                EndSection();
            }

            if (BeginSection("Advanced"))
            {
                var keep = serializedObject.FindProperty("dontDestroyOnLoad");
                EditorGUILayout.PropertyField(keep, new GUIContent("Keep Between Scenes", keep.tooltip));
                var history = serializedObject.FindProperty("maxHistoryCapacity");
                EditorGUILayout.PropertyField(history, new GUIContent("History Size", history.tooltip));
                if (history.intValue < 0) history.intValue = 0;

                // Normally hidden: shown only so a runner that had it turned off can be switched back.
                var persist = serializedObject.FindProperty("persistBlackboardState");
                if (!persist.boolValue || persist.hasMultipleDifferentValues)
                {
                    EditorGUILayout.PropertyField(persist, new GUIContent("Remember Story Variables", persist.tooltip));
                    EditorGUILayout.HelpBox("Story variables are reset at the start of every conversation, so choices made in " +
                                            "one conversation are forgotten in the next. To start a new game, leave this on " +
                                            "and call ResetBlackboard() instead.", MessageType.Warning);
                }
                EndSection();
            }

            DrawExtraProperties();

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawStoryRow()
        {
            var story = serializedObject.FindProperty("storyAsset");
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(story, new GUIContent("Story", story.tooltip));
            if (_storyPaths.Length > 1 &&
                EditorGUILayout.DropdownButton(new GUIContent("Choose"), FocusType.Passive, GUILayout.Width(64)))
            {
                RefreshStoryList();
                var menu = new GenericMenu();
                foreach (string path in _storyPaths)
                {
                    string captured = path;
                    var asset = AssetDatabase.LoadAssetAtPath<StoryAsset>(captured);
                    if (asset == null) continue;
                    // '/' opens a submenu in GenericMenu; a look-alike slash keeps the full path on one line.
                    string label = $"{asset.name}   ({captured.Replace('/', '∕')})";
                    menu.AddItem(new GUIContent(label), story.objectReferenceValue == asset, () =>
                    {
                        serializedObject.Update();
                        serializedObject.FindProperty("storyAsset").objectReferenceValue = asset;
                        serializedObject.ApplyModifiedProperties();
                    });
                }
                menu.ShowAsContext();
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawStoryCheck()
        {
            var story = serializedObject.FindProperty("storyAsset");
            if (story.objectReferenceValue != null) return;

            bool playOnStart = serializedObject.FindProperty("playOnStart").boolValue;
            string message = playOnStart
                ? "No story assigned, so nothing will play when the scene starts."
                : "No story assigned. Each Dialogue Trigger will need its own story.";

            if (_storyPaths.Length == 0)
            {
                EditorGUILayout.HelpBox(message + " Import a .story file exported from the Poetix app.",
                    playOnStart ? MessageType.Warning : MessageType.Info);
                return;
            }

            EditorGUILayout.HelpBox(message, playOnStart ? MessageType.Warning : MessageType.Info);
            if (_storyPaths.Length == 1)
            {
                var only = AssetDatabase.LoadAssetAtPath<StoryAsset>(_storyPaths[0]);
                if (only != null && GUILayout.Button($"Use {only.name}"))
                {
                    story.objectReferenceValue = only;
                }
            }
        }

        /// <summary>
        /// Lists the dialogue boxes that will show this runner's lines. In edit mode this predicts what the runner and the
        /// boxes connect to at play time; in Play Mode it shows the live list.
        /// </summary>
        private static void DrawConnectedDialogueBoxes(DialogueRunner runner)
        {
            if (EditorUtility.IsPersistent(runner)) return;

            var boxes = Application.isPlaying ? LiveViews(runner) : PredictViews(runner);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(new GUIContent("Dialogue Boxes",
                "Dialogue boxes that show this runner's lines. Dialogue boxes connect themselves; click one to select it."));
            if (boxes.Count == 0)
            {
                EditorGUILayout.LabelField("None connected", EditorStyles.boldLabel);
            }
            else
            {
                EditorGUILayout.BeginVertical();
                foreach (var box in boxes)
                {
                    string label = box.gameObject == runner.gameObject ? $"{box.name} (this object)" : box.name;
                    if (GUILayout.Button(label, EditorStyles.linkLabel))
                    {
                        Selection.activeObject = box.gameObject;
                        EditorGUIUtility.PingObject(box.gameObject);
                    }
                }
                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndHorizontal();

            if (boxes.Count == 0)
            {
                EditorGUILayout.HelpBox("No dialogue box is connected, so lines will not be shown.", MessageType.Warning);
                if (!Application.isPlaying && GUILayout.Button("Create Dialogue Box"))
                {
                    DialogueBoxCreator.CreateDialogueBoxMenu();
                    GUIUtility.ExitGUI();
                }
            }
        }

        private static List<DialogueViewBase> LiveViews(DialogueRunner runner)
        {
            var result = new List<DialogueViewBase>();
            foreach (var view in runner.DialogueViews)
            {
                if (view != null) result.Add(view);
            }
            return result;
        }

        // Mirrors play-time behavior: the runner uses its own list, or every view in the scene when that list is empty,
        // and each DialogueBox registers itself with its assigned runner (or the scene's runner when unassigned).
        private static List<DialogueViewBase> PredictViews(DialogueRunner runner)
        {
            var result = new List<DialogueViewBase>();
            var scene = runner.gameObject.scene;

            foreach (var view in runner.DialogueViews)
            {
                if (view != null && IsLive(view) && !result.Contains(view)) result.Add(view);
            }

            var sceneRunner = FindRunnerInScene();
            foreach (var view in FindAllViews())
            {
                if (!IsLive(view) || view.gameObject.scene != scene || result.Contains(view)) continue;

                bool connects;
                if (view is DialogueBox)
                {
                    var assigned = new SerializedObject(view).FindProperty("dialogueRunner")?.objectReferenceValue;
                    connects = assigned != null ? assigned == runner : sceneRunner == runner;
                }
                else
                {
                    connects = runner.DialogueViews.Count == 0;
                }

                if (connects) result.Add(view);
            }
            return result;
        }

        private void DrawEventsSection()
        {
            int connected = 0;
            foreach (string name in EventProperties)
            {
                if (FindEvent(name) is UnityEventBase evt) connected += evt.GetPersistentEventCount();
            }

            string title = connected > 0 ? $"Events ({connected})" : "Events";
            if (!BeginSection(title, "Events")) return;

            EditorGUILayout.LabelField("React to conversations without code, e.g. pause player movement while one is open.",
                EditorStyles.wordWrappedMiniLabel);
            foreach (string name in EventProperties)
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty(name));
            }
            EndSection();
        }

        private UnityEventBase? FindEvent(string propertyName)
        {
            if (targets.Length != 1) return null;
            var field = typeof(DialogueRunner).GetField(propertyName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            return field?.GetValue(target) as UnityEventBase;
        }

        /// <summary>Draws serialized fields added by subclasses so they are never hidden by the grouped layout.</summary>
        private void DrawExtraProperties()
        {
            var extras = new List<string>();
            var iterator = serializedObject.GetIterator();
            for (bool enter = true; iterator.NextVisible(enter); enter = false)
            {
                if (!KnownProperties.Contains(iterator.name)) extras.Add(iterator.name);
            }
            if (extras.Count == 0) return;

            if (BeginSection("Additional Settings"))
            {
                foreach (string name in extras) EditorGUILayout.PropertyField(serializedObject.FindProperty(name), true);
                EndSection();
            }
        }

        private static bool BeginSection(string title, string? key = null)
        {
            string stateKey = $"Poetix.DialogueRunner.{key ?? title}";
            bool expanded = SessionState.GetBool(stateKey, false);
            bool newExpanded = EditorGUILayout.Foldout(expanded, title, true, EditorStyles.foldoutHeader);
            if (newExpanded != expanded) SessionState.SetBool(stateKey, newExpanded);
            if (newExpanded) EditorGUI.indentLevel++;
            return newExpanded;
        }

        private static void EndSection()
        {
            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }

        // isActiveAndEnabled is not reliable in edit mode for components that do not run in the editor.
        private static bool IsLive(Behaviour behaviour) => behaviour.enabled && behaviour.gameObject.activeInHierarchy;

        private static DialogueViewBase[] FindAllViews()
        {
#if UNITY_6000_6_OR_NEWER
            return Object.FindObjectsByType<DialogueViewBase>();
#elif UNITY_2023_1_OR_NEWER
            return Object.FindObjectsByType<DialogueViewBase>(FindObjectsSortMode.None);
#else
            return Object.FindObjectsOfType<DialogueViewBase>();
#endif
        }

        private static DialogueRunner? FindRunnerInScene()
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindAnyObjectByType<DialogueRunner>();
#else
            return Object.FindObjectOfType<DialogueRunner>();
#endif
        }
    }
}
#endif
