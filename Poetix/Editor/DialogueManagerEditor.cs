#if UNITY_EDITOR
#nullable enable
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;
using PoetixSDK.UI;
using Object = UnityEngine.Object;

namespace PoetixSDK.Editor
{
    /// <summary>
    /// Custom Inspector for a <see cref="DialogueManager"/> on its own object (e.g. with a custom dialogue UI). On a
    /// Dialogue Box the manager is hidden and <see cref="DialogueBoxEditor"/> draws the same settings through
    /// <see cref="DialogueManagerGUI"/>.
    /// </summary>
    [CustomEditor(typeof(DialogueManager), true)]
    [CanEditMultipleObjects]
    public class DialogueManagerEditor : UnityEditor.Editor
    {
        private void OnEnable()
        {
            DialogueManagerGUI.RefreshStoryPaths();
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DialogueManagerGUI.WidenLabels();

            DialogueManagerGUI.DrawStoryRow(serializedObject);
            DialogueManagerGUI.DrawPlayOnStart(serializedObject);

            if (targets.Length == 1)
            {
                EditorGUILayout.Space(4);
                DrawConnectedDialogueBoxes((DialogueManager)target);
                DialogueManagerGUI.DrawStoryCheck(serializedObject);
            }

            EditorGUILayout.Space(6);
            int listeners = targets.Length == 1 ? DialogueManagerGUI.CountEventListeners((DialogueManager)target) : 0;
            if (DialogueManagerGUI.BeginSection(listeners > 0 ? $"Events ({listeners})" : "Events", "Events"))
            {
                EditorGUILayout.LabelField(DialogueManagerGUI.EventsHelp, EditorStyles.wordWrappedMiniLabel);
                DialogueManagerGUI.DrawEventFields(serializedObject);
                DialogueManagerGUI.EndSection();
            }

            if (DialogueManagerGUI.BeginSection("Debugging"))
            {
                DialogueManagerGUI.DrawDebuggingFields(serializedObject);
                DialogueManagerGUI.EndSection();
            }

            if (DialogueManagerGUI.BeginSection("Advanced"))
            {
                DialogueManagerGUI.DrawAdvancedFields(serializedObject);
                DialogueManagerGUI.EndSection();
            }

            DrawExtraProperties();

            serializedObject.ApplyModifiedProperties();
            DialogueManagerGUI.ResetLabels();
        }

        /// <summary>
        /// Lists the dialogue boxes that will show this manager's lines. In edit mode this predicts what the manager and
        /// the boxes connect to at play time; in Play Mode it shows the live list.
        /// </summary>
        private static void DrawConnectedDialogueBoxes(DialogueManager manager)
        {
            if (EditorUtility.IsPersistent(manager)) return;

            var boxes = Application.isPlaying ? LiveBoxes(manager) : PredictBoxes(manager);

            if (boxes.Count == 0)
            {
                EditorGUILayout.HelpBox("No Dialogue Box is connected. Use the ready-made Poetix one, or show the lines " +
                                        "in your own UI with a little code.", MessageType.Info);
                EditorGUILayout.BeginHorizontal();
                if (!Application.isPlaying && GUILayout.Button("Create Dialogue Box"))
                {
                    DialogueBoxCreator.CreateDialogueBoxMenu();
                    GUIUtility.ExitGUI();
                }
                if (GUILayout.Button(new GUIContent("Using Your Own UI", "Opens the guide to building your own dialogue UI.")))
                {
                    PoetixDocs.OpenCustomUiGuide();
                    GUIUtility.ExitGUI();
                }
                EditorGUILayout.EndHorizontal();
                return;
            }

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(new GUIContent("Dialogue Boxes",
                "Dialogue boxes that show this story's lines. Dialogue boxes connect themselves; click one to select it."));
            EditorGUILayout.BeginVertical();
            foreach (var box in boxes)
            {
                if (GUILayout.Button(box.name, EditorStyles.linkLabel))
                {
                    Selection.activeObject = box.gameObject;
                    EditorGUIUtility.PingObject(box.gameObject);
                }
            }
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        private static List<DialogueBox> LiveBoxes(DialogueManager manager)
        {
            var result = new List<DialogueBox>();
            foreach (var box in DialogueBox.EnabledBoxes)
            {
                if (box != null && box.ConnectedManager == manager) result.Add(box);
            }
            return result;
        }

        // Mirrors play-time behavior: each Dialogue Box connects to its assigned manager, else the one on its own object,
        // else the scene's manager.
        private static List<DialogueBox> PredictBoxes(DialogueManager manager)
        {
            var result = new List<DialogueBox>();
            var scene = manager.gameObject.scene;
            var sceneManager = FindManagerInScene();
            foreach (var box in FindAllBoxes())
            {
                if (!IsLive(box) || box.gameObject.scene != scene) continue;
                var assigned = new SerializedObject(box).FindProperty("dialogueManager")?.objectReferenceValue;
                if (assigned == null) assigned = box.GetComponent<DialogueManager>();
                bool connects = assigned != null ? assigned == manager : sceneManager == manager;
                if (connects) result.Add(box);
            }
            return result;
        }

        /// <summary>Draws serialized fields added by subclasses so they are never hidden by the grouped layout.</summary>
        private void DrawExtraProperties()
        {
            var extras = new List<string>();
            var iterator = serializedObject.GetIterator();
            for (bool enter = true; iterator.NextVisible(enter); enter = false)
            {
                if (!DialogueManagerGUI.KnownProperties.Contains(iterator.name)) extras.Add(iterator.name);
            }
            if (extras.Count == 0) return;

            if (DialogueManagerGUI.BeginSection("Additional Settings"))
            {
                foreach (string name in extras) EditorGUILayout.PropertyField(serializedObject.FindProperty(name), true);
                DialogueManagerGUI.EndSection();
            }
        }

        // isActiveAndEnabled is not reliable in edit mode for components that do not run in the editor.
        private static bool IsLive(Behaviour behaviour) => behaviour.enabled && behaviour.gameObject.activeInHierarchy;

        private static DialogueBox[] FindAllBoxes()
        {
#if UNITY_6000_6_OR_NEWER
            return Object.FindObjectsByType<DialogueBox>();
#elif UNITY_2023_1_OR_NEWER
            return Object.FindObjectsByType<DialogueBox>(FindObjectsSortMode.None);
#else
            return Object.FindObjectsOfType<DialogueBox>();
#endif
        }

        private static DialogueManager? FindManagerInScene()
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindAnyObjectByType<DialogueManager>();
#else
            return Object.FindObjectOfType<DialogueManager>();
#endif
        }
    }

    /// <summary>
    /// Draws <see cref="DialogueManager"/> settings. Shared by the manager's own Inspector and the Dialogue Box
    /// Inspector, which shows them for the manager on the same object.
    /// </summary>
    internal static class DialogueManagerGUI
    {
        public const string EventsHelp = "Make things happen at these moments: press +, drag in an object, then pick what it " +
                                         "should do. For example, turn off player movement when a conversation starts and " +
                                         "back on when it ends.";

        // Wide enough for the longest setting names, indented, so they aren't cut off in a normal-sized Inspector.
        private const float LabelWidth = 190f;

        private static readonly string[] EventProperties =
        {
            "onDialogueStarted", "onDialogueEnded", "onLineShown", "onChoicePicked"
        };

        // Drawn by hand.
        public static readonly HashSet<string> KnownProperties = new()
        {
            "m_Script", "storyAsset", "startingBeatName", "playOnStart", "dontDestroyOnLoad",
            "onDialogueStarted", "onDialogueEnded", "onLineShown", "onChoicePicked", "strictMode",
            "maxHistoryCapacity"
        };

        private static string[] s_storyPaths = System.Array.Empty<string>();

        /// <summary>Call before drawing an Inspector, with <see cref="ResetLabels"/> after it so other components aren't affected.</summary>
        public static void WidenLabels()
        {
            EditorGUIUtility.labelWidth = Mathf.Max(EditorGUIUtility.labelWidth, Mathf.Min(LabelWidth, EditorGUIUtility.currentViewWidth * 0.6f));
        }

        public static void ResetLabels() => EditorGUIUtility.labelWidth = 0f;

        public static void RefreshStoryPaths()
        {
            var guids = AssetDatabase.FindAssets("t:StoryAsset");
            s_storyPaths = new string[guids.Length];
            for (int i = 0; i < guids.Length; i++) s_storyPaths[i] = AssetDatabase.GUIDToAssetPath(guids[i]);
        }

        public static void DrawStoryRow(SerializedObject so)
        {
            var story = so.FindProperty("storyAsset");
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(story, new GUIContent("Story", story.tooltip));
            if (s_storyPaths.Length > 1 &&
                EditorGUILayout.DropdownButton(new GUIContent("Choose"), FocusType.Passive, GUILayout.Width(64)))
            {
                RefreshStoryPaths();
                var targetObjects = so.targetObjects;
                var menu = new GenericMenu();
                foreach (string path in s_storyPaths)
                {
                    var asset = AssetDatabase.LoadAssetAtPath<StoryAsset>(path);
                    if (asset == null) continue;
                    // '/' opens a submenu in GenericMenu; a look-alike slash keeps the full path on one line.
                    string label = $"{asset.name}   ({path.Replace('/', '∕')})";
                    menu.AddItem(new GUIContent(label), story.objectReferenceValue == asset, () =>
                    {
                        // The menu callback runs after this GUI pass, so it works on a fresh SerializedObject.
                        var fresh = new SerializedObject(targetObjects);
                        fresh.FindProperty("storyAsset").objectReferenceValue = asset;
                        fresh.ApplyModifiedProperties();
                    });
                }
                menu.ShowAsContext();
            }
            EditorGUILayout.EndHorizontal();
        }

        public static void DrawPlayOnStart(SerializedObject so)
        {
            var playOnStart = so.FindProperty("playOnStart");
            EditorGUILayout.PropertyField(playOnStart, new GUIContent("Play When Scene Starts", playOnStart.tooltip));
            if (playOnStart.boolValue || playOnStart.hasMultipleDifferentValues)
            {
                EditorGUI.indentLevel++;
                var startingBeat = so.FindProperty("startingBeatName");
                EditorGUILayout.PropertyField(startingBeat, new GUIContent("Start From", startingBeat.tooltip));
                EditorGUI.indentLevel--;
            }
        }

        /// <summary>Explains a missing story and offers the project's only story when there is exactly one.</summary>
        public static void DrawStoryCheck(SerializedObject so)
        {
            var story = so.FindProperty("storyAsset");
            if (story.objectReferenceValue != null || story.hasMultipleDifferentValues) return;

            bool playOnStart = so.FindProperty("playOnStart").boolValue;
            string message = playOnStart
                ? "No story assigned, so nothing will play when the scene starts."
                : "No story assigned. Each Dialogue Starter will need its own story.";
            var type = playOnStart ? MessageType.Warning : MessageType.Info;

            if (s_storyPaths.Length == 0)
            {
                EditorGUILayout.HelpBox(message + " Add a .poetix file exported from the Poetix app to your project.", type);
                return;
            }

            EditorGUILayout.HelpBox(message, type);
            if (s_storyPaths.Length == 1)
            {
                var only = AssetDatabase.LoadAssetAtPath<StoryAsset>(s_storyPaths[0]);
                if (only != null && GUILayout.Button($"Use {only.name}"))
                {
                    story.objectReferenceValue = only;
                }
            }
        }

        public static int CountEventListeners(DialogueManager manager)
        {
            int count = 0;
            foreach (string name in EventProperties)
            {
                var field = typeof(DialogueManager).GetField(name,
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (field?.GetValue(manager) is UnityEventBase evt) count += evt.GetPersistentEventCount();
            }
            return count;
        }

        public static void DrawEventFields(SerializedObject so)
        {
            foreach (string name in EventProperties)
            {
                EditorGUILayout.PropertyField(so.FindProperty(name));
            }
        }

        public static void DrawDebuggingFields(SerializedObject so)
        {
            var strict = so.FindProperty("strictMode");
            EditorGUILayout.PropertyField(strict, new GUIContent("Stop on Story Errors", strict.tooltip));
        }

        public static void DrawAdvancedFields(SerializedObject so)
        {
            var keep = so.FindProperty("dontDestroyOnLoad");
            EditorGUILayout.PropertyField(keep, new GUIContent("Keep Between Scenes", keep.tooltip));
            var history = so.FindProperty("maxHistoryCapacity");
            EditorGUILayout.PropertyField(history, new GUIContent("History Size", history.tooltip));
            if (history.intValue < 0) history.intValue = 0;
        }

        public static bool BeginSection(string title, string? key = null)
        {
            string stateKey = $"Poetix.DialogueManager.{key ?? title}";
            bool expanded = SessionState.GetBool(stateKey, false);
            bool newExpanded = EditorGUILayout.Foldout(expanded, title, true, EditorStyles.foldoutHeader);
            if (newExpanded != expanded) SessionState.SetBool(stateKey, newExpanded);
            if (newExpanded) EditorGUI.indentLevel++;
            return newExpanded;
        }

        public static void EndSection()
        {
            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }
    }
}
#endif
