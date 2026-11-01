#if UNITY_EDITOR
#nullable enable
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using PoetixSDK.UI;
using PoetixSDK.UI.Themes;
using Object = UnityEngine.Object;

namespace PoetixSDK.Editor
{
    /// <summary>
    /// Adds the built-in Dialogue Box to the open scene. The Dialogue Box is a single object that holds both the
    /// Dialogue Manager (plays the story) and the dialogue UI, so nothing else needs to be set up.
    /// </summary>
    public static class DialogueBoxCreator
    {
        [MenuItem("GameObject/Poetix/Dialogue Box", false, 10)]
        [MenuItem("Tools/Poetix/Create Dialogue Box", false, 0)]
        public static void CreateDialogueBoxMenu()
        {
            var existing = FindDialogueBoxes();
            if (existing.Count > 0 &&
                !EditorUtility.DisplayDialog("Poetix",
                    $"This scene already has a Dialogue Box ('{existing[0].name}'). A scene normally needs only one.",
                    "Create Another", "Cancel"))
            {
                Selection.activeGameObject = existing[0].gameObject;
                EditorGUIUtility.PingObject(existing[0].gameObject);
                return;
            }

            var box = CreateDialogueBox();
            OfferToRemoveStandaloneManagers(box.GetComponent<DialogueManager>());
        }

        /// <summary>Adds a Dialogue Manager with no Dialogue Box, for a dialogue UI of your own.</summary>
        [MenuItem("GameObject/Poetix/Dialogue Manager", false, 11)]
        public static void CreateDialogueManagerMenu()
        {
            foreach (var manager in FindAll<DialogueManager>())
            {
                if (EditorUtility.IsPersistent(manager)) continue;
                if (!EditorUtility.DisplayDialog("Poetix",
                        $"This scene already has a Dialogue Manager on '{manager.name}'. A scene normally needs only one.",
                        "Create Another", "Cancel"))
                {
                    Selection.activeGameObject = manager.gameObject;
                    EditorGUIUtility.PingObject(manager.gameObject);
                    return;
                }
                break;
            }

            var go = new GameObject("PoetixDialogueManager");
            // Nothing on this object is drawn, so its position means nothing. A manager added to another object keeps its Transform.
            go.transform.hideFlags = HideFlags.HideInInspector;
            Undo.RegisterCreatedObjectUndo(go, "Create Dialogue Manager");
            var created = go.AddComponent<DialogueManager>();
            var story = FindOnlyStory();
            if (story != null)
            {
                var so = new SerializedObject(created);
                so.FindProperty("storyAsset").objectReferenceValue = story;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            Selection.activeGameObject = go;
        }

        /// <summary>Creates a fully wired Dialogue Box, with an optional theme, and selects it.</summary>
        public static GameObject CreateDialogueBox(DialogueTheme? theme = null)
        {
            TmpEssentials.ImportIfMissing();

            // Place the built-in prefab, linked so package updates flow into the scene.
            GameObject boxObj;
            var prefab = DialoguePrefabBuilder.LoadBuiltInDialogueBox();
            if (prefab != null)
            {
                boxObj = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            }
            else
            {
                Debug.LogWarning("[Poetix] Built-in Dialogue Box prefab not found; building an unlinked copy instead. " +
                                 "Reinstall the Poetix package to restore it.");
                boxObj = DialoguePrefabBuilder.BuildDialogueBox(DialoguePrefabBuilder.LoadBuiltInChoiceButton());
            }
            Undo.RegisterCreatedObjectUndo(boxObj, "Create Dialogue Box");

            // Scene-specific settings are stored as overrides on the instance.
            var runner = boxObj.GetComponent<DialogueManager>();
            if (runner != null && runner.StoryAsset == null)
            {
                var story = FindOnlyStory();
                if (story != null)
                {
                    var runnerSo = new SerializedObject(runner);
                    runnerSo.FindProperty("storyAsset").objectReferenceValue = story;
                    runnerSo.ApplyModifiedProperties();
                }
            }

            var dialogueBox = boxObj.GetComponent<DialogueBox>();
            if (theme != null)
            {
                var boxSo = new SerializedObject(dialogueBox);
                boxSo.FindProperty("activeTheme").objectReferenceValue = theme;
                boxSo.ApplyModifiedProperties();
                dialogueBox.ApplyTheme(theme);
            }

            Selection.activeGameObject = boxObj;
            return boxObj;
        }

        /// <summary>
        /// Dialogue Managers on their own objects (e.g. a "DialogueManager" from an older setup) compete with the one
        /// inside the Dialogue Box. Offers to move their story into the new box and remove them.
        /// </summary>
        private static void OfferToRemoveStandaloneManagers(DialogueManager? keep)
        {
            if (keep == null) return;
            var standalone = FindStandaloneManagers();
            if (standalone.Count == 0) return;

            string names = string.Join(", ", standalone.ConvertAll(r => $"'{r.name}'"));
            if (!EditorUtility.DisplayDialog("Poetix",
                    $"The new Dialogue Box includes its own Dialogue Manager, so {names} is no longer needed and would " +
                    "compete with it. Remove it?", "Remove", "Keep"))
            {
                return;
            }

            RemoveStandaloneManagers(keep, standalone);
        }

        /// <summary>
        /// Removes the given standalone runners, first copying the story of the first one into
        /// <paramref name="keep"/> when it has none. Objects that hold nothing else are deleted.
        /// </summary>
        public static void RemoveStandaloneManagers(DialogueManager keep, List<DialogueManager> standalone)
        {
            var keepSo = new SerializedObject(keep);
            var storyProp = keepSo.FindProperty("storyAsset");
            foreach (var runner in standalone)
            {
                if (storyProp.objectReferenceValue == null && runner.StoryAsset != null)
                {
                    storyProp.objectReferenceValue = runner.StoryAsset;
                }
            }
            keepSo.ApplyModifiedProperties();

            // Dialogue boxes that pointed at a removed runner switch to the kept one instead of showing "Missing".
            foreach (var box in FindDialogueBoxes())
            {
                var boxSo = new SerializedObject(box);
                var runnerProp = boxSo.FindProperty("dialogueManager");
                if (runnerProp.objectReferenceValue is DialogueManager referenced && standalone.Contains(referenced))
                {
                    var own = box.GetComponent<DialogueManager>();
                    runnerProp.objectReferenceValue = own != null ? own : keep;
                    boxSo.ApplyModifiedProperties();
                }
            }

            foreach (var runner in standalone)
            {
                if (runner == null) continue;
                var go = runner.gameObject;
                // Just a Transform and the runner means the object exists only for the runner.
                bool onlyManager = go.transform.childCount == 0 && go.GetComponents<Component>().Length <= 2;
                if (onlyManager) Undo.DestroyObjectImmediate(go);
                else Undo.DestroyObjectImmediate(runner);
            }
        }

        /// <summary>Dialogue Managers in the open scenes that are not part of a Dialogue Box.</summary>
        public static List<DialogueManager> FindStandaloneManagers()
        {
            var result = new List<DialogueManager>();
            foreach (var runner in FindAll<DialogueManager>())
            {
                if (runner.GetComponent<DialogueBox>() == null && !EditorUtility.IsPersistent(runner)) result.Add(runner);
            }
            return result;
        }

        private static List<DialogueBox> FindDialogueBoxes()
        {
            var result = new List<DialogueBox>();
            foreach (var box in FindAll<DialogueBox>())
            {
                if (!EditorUtility.IsPersistent(box)) result.Add(box);
            }
            return result;
        }

        private static T[] FindAll<T>() where T : Object
        {
#if UNITY_6000_6_OR_NEWER
            return Object.FindObjectsByType<T>();
#elif UNITY_2023_1_OR_NEWER
            return Object.FindObjectsByType<T>(FindObjectsSortMode.None);
#else
            return Object.FindObjectsOfType<T>();
#endif
        }

        private static StoryAsset? FindOnlyStory()
        {
            string[] guids = AssetDatabase.FindAssets("t:StoryAsset");
            return guids.Length == 1 ? AssetDatabase.LoadAssetAtPath<StoryAsset>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }
    }
}
#endif
