#if UNITY_EDITOR
#nullable enable
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Poetix.UI;
using Poetix.UI.Themes;
using Object = UnityEngine.Object;

namespace Poetix.Editor
{
    /// <summary>
    /// Adds the built-in Dialogue Box to the open scene. The Dialogue Box is a single object that holds both the
    /// Dialogue Runner (plays the story) and the dialogue UI, so nothing else needs to be set up.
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
            OfferToRemoveStandaloneRunners(box.GetComponent<DialogueRunner>());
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
            var runner = boxObj.GetComponent<DialogueRunner>();
            if (runner != null && runner.storyAsset == null)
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
            var boxSo = new SerializedObject(dialogueBox);
            if (theme != null)
            {
                boxSo.FindProperty("activeTheme").objectReferenceValue = theme;
            }
            var characterDatabase = AssetDatabase.LoadAssetAtPath<Poetix.UI.Characters.CharacterDatabase>(CharacterPortraitImporter.DatabasePath);
            if (characterDatabase != null)
            {
                boxSo.FindProperty("characterDatabase").objectReferenceValue = characterDatabase;
            }
            boxSo.ApplyModifiedProperties();

            if (theme != null)
            {
                dialogueBox.ApplyTheme(theme);
            }

            Selection.activeGameObject = boxObj;
            return boxObj;
        }

        /// <summary>
        /// Dialogue Runners on their own objects (e.g. a "DialogueManager" from an older setup) compete with the one
        /// inside the Dialogue Box. Offers to move their story into the new box and remove them.
        /// </summary>
        private static void OfferToRemoveStandaloneRunners(DialogueRunner? keep)
        {
            if (keep == null) return;
            var standalone = FindStandaloneRunners();
            if (standalone.Count == 0) return;

            string names = string.Join(", ", standalone.ConvertAll(r => $"'{r.name}'"));
            if (!EditorUtility.DisplayDialog("Poetix",
                    $"The new Dialogue Box includes its own Dialogue Runner, so {names} is no longer needed and would " +
                    "compete with it. Remove it?", "Remove", "Keep"))
            {
                return;
            }

            RemoveStandaloneRunners(keep, standalone);
        }

        /// <summary>
        /// Removes the given standalone runners, first copying the story of the first one into
        /// <paramref name="keep"/> when it has none. Objects that hold nothing else are deleted.
        /// </summary>
        public static void RemoveStandaloneRunners(DialogueRunner keep, List<DialogueRunner> standalone)
        {
            var keepSo = new SerializedObject(keep);
            var storyProp = keepSo.FindProperty("storyAsset");
            foreach (var runner in standalone)
            {
                if (storyProp.objectReferenceValue == null && runner.storyAsset != null)
                {
                    storyProp.objectReferenceValue = runner.storyAsset;
                }
            }
            keepSo.ApplyModifiedProperties();

            // Dialogue boxes that pointed at a removed runner switch to the kept one instead of showing "Missing".
            foreach (var box in FindDialogueBoxes())
            {
                var boxSo = new SerializedObject(box);
                var runnerProp = boxSo.FindProperty("dialogueRunner");
                if (runnerProp.objectReferenceValue is DialogueRunner referenced && standalone.Contains(referenced))
                {
                    var own = box.GetComponent<DialogueRunner>();
                    runnerProp.objectReferenceValue = own != null ? own : keep;
                    boxSo.ApplyModifiedProperties();
                }
            }

            foreach (var runner in standalone)
            {
                if (runner == null) continue;
                var go = runner.gameObject;
                // Just a Transform and the runner means the object exists only for the runner.
                bool onlyRunner = go.transform.childCount == 0 && go.GetComponents<Component>().Length <= 2;
                if (onlyRunner) Undo.DestroyObjectImmediate(go);
                else Undo.DestroyObjectImmediate(runner);
            }
        }

        /// <summary>Dialogue Runners in the open scenes that are not part of a Dialogue Box.</summary>
        public static List<DialogueRunner> FindStandaloneRunners()
        {
            var result = new List<DialogueRunner>();
            foreach (var runner in FindAll<DialogueRunner>())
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

        /// <summary>
        /// Returns the saved theme asset for a built-in preset, creating it in Assets/Poetix/Themes if missing.
        /// An existing asset is returned untouched so user edits to it are kept.
        /// </summary>
        public static DialogueTheme GetOrCreateThemePresetAsset(string assetName, Func<DialogueTheme> factory)
        {
            foreach (string guid in AssetDatabase.FindAssets($"{assetName} t:DialogueTheme"))
            {
                string existingPath = AssetDatabase.GUIDToAssetPath(guid);
                if (string.Equals(System.IO.Path.GetFileNameWithoutExtension(existingPath), assetName, StringComparison.Ordinal))
                {
                    var existing = AssetDatabase.LoadAssetAtPath<DialogueTheme>(existingPath);
                    if (existing != null) return existing;
                }
            }

            const string folder = "Assets/Poetix/Themes";
            if (!AssetDatabase.IsValidFolder("Assets/Poetix")) AssetDatabase.CreateFolder("Assets", "Poetix");
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Poetix", "Themes");

            var theme = factory();
            AssetDatabase.CreateAsset(theme, $"{folder}/{assetName}.asset");
            AssetDatabase.SaveAssets();
            return theme;
        }
    }
}
#endif
