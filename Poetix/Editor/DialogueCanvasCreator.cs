#if UNITY_EDITOR
#nullable enable
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using Poetix.UI;
using Poetix.UI.Themes;
using Object = UnityEngine.Object;

namespace Poetix.Editor
{
    /// <summary>
    /// Editor utility for creating a pre-styled, ready-to-use Standard Dialogue Canvas
    /// in any active Unity scene with 1 click.
    /// </summary>
    public static class DialogueCanvasCreator
    {
        [MenuItem("GameObject/UI/Poetix/Standard Dialogue Canvas", false, 10)]
        [MenuItem("Tools/Poetix/UI/Create Standard Dialogue Canvas", false, 20)]
        public static void CreateStandardDialogueCanvas()
        {
            CreateStandardDialogueCanvas(null);
        }

        // Presets are saved as theme assets so the scene keeps its theme after reloading.
        public static void CreateModernMinimalCanvas() => CreateStandardDialogueCanvas(GetOrCreateThemePresetAsset("ModernMinimal", DialogueTheme.CreateModernMinimal));
        public static void CreateFantasyParchmentCanvas() => CreateStandardDialogueCanvas(GetOrCreateThemePresetAsset("FantasyParchment", DialogueTheme.CreateFantasyParchment));
        public static void CreateHighContrastCanvas() => CreateStandardDialogueCanvas(GetOrCreateThemePresetAsset("HighContrast", DialogueTheme.CreateHighContrast));
        public static void CreateCyberGoldCanvas() => CreateStandardDialogueCanvas(GetOrCreateThemePresetAsset("CyberGold", DialogueTheme.CreateCyberGold));
        public static void CreateRetro8BitCanvas() => CreateStandardDialogueCanvas(GetOrCreateThemePresetAsset("Retro8Bit", DialogueTheme.CreateRetro8Bit));
        public static void CreateCleanMinimalWhiteCanvas() => CreateStandardDialogueCanvas(GetOrCreateThemePresetAsset("CleanMinimalWhite", DialogueTheme.CreateMinimalWhite));

        /// <summary>Creates a fully wired Standard Dialogue Canvas with an optional visual theme preset applied.</summary>
        public static GameObject CreateStandardDialogueCanvas(DialogueTheme? theme)
        {
            // 1. Ensure EventSystem exists in the scene, and the TMP font the dialogue text needs
            EnsureEventSystem();
            TmpEssentials.ImportIfMissing();

            // 2. Ensure DialogueRunner exists in the scene
#if UNITY_2023_1_OR_NEWER
            DialogueRunner runner = UnityEngine.Object.FindAnyObjectByType<DialogueRunner>();
#else
            DialogueRunner runner = UnityEngine.Object.FindObjectOfType<DialogueRunner>();
#endif
            if (runner == null)
            {
                var managerObj = new GameObject("DialogueManager");
                runner = managerObj.AddComponent<DialogueRunner>();
                runner.playOnStart = false;
                Undo.RegisterCreatedObjectUndo(managerObj, "Create Dialogue Manager");
            }

            // 3. Place the built-in dialogue UI prefab, linked so package updates flow into the scene.
            GameObject canvasObj;
            var prefab = DialoguePrefabBuilder.LoadBuiltInDialogueUI();
            if (prefab != null)
            {
                canvasObj = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            }
            else
            {
                Debug.LogWarning("[Poetix] Built-in dialogue UI prefab not found; building an unlinked copy instead. " +
                                 "Reinstall the Poetix package to restore it.");
                canvasObj = DialoguePrefabBuilder.BuildDialogueUI(DialoguePrefabBuilder.LoadBuiltInChoiceButton());
            }
            Undo.RegisterCreatedObjectUndo(canvasObj, "Create Standard Dialogue Canvas");

            // 4. Scene-specific settings are stored as overrides on the instance.
            var dialogueUI = canvasObj.GetComponent<StandardDialogueUI>();
            SerializedObject uiSo = new SerializedObject(dialogueUI);
            uiSo.FindProperty("dialogueRunner").objectReferenceValue = runner;
            if (theme != null)
            {
                uiSo.FindProperty("activeTheme").objectReferenceValue = theme;
            }
            var characterDatabase = AssetDatabase.LoadAssetAtPath<Poetix.UI.Characters.CharacterDatabase>(CharacterPortraitImporter.DatabasePath);
            if (characterDatabase != null)
            {
                uiSo.FindProperty("characterDatabase").objectReferenceValue = characterDatabase;
            }
            uiSo.ApplyModifiedProperties();

            if (theme != null)
            {
                dialogueUI.ApplyTheme(theme);
            }

            // The Developer Debug Menu is opt-in: enable it from the Debugging section of the Standard Dialogue UI inspector.

            Selection.activeGameObject = canvasObj;
            Debug.Log($"[Poetix] Standard Dialogue Canvas {(theme != null ? $"({theme.themeName})" : "")} created successfully in scene.", canvasObj);
            return canvasObj;
        }

        /// <summary>Generates pre-configured theme asset files for all built-in presets in Assets/Poetix/Themes.</summary>
        [MenuItem("Tools/Poetix/UI/Create Theme Preset Assets", false, 30)]
        public static void CreateThemePresetAssets()
        {
            string folder = "Assets/Poetix/Themes";
            if (!AssetDatabase.IsValidFolder("Assets/Poetix"))
            {
                AssetDatabase.CreateFolder("Assets", "Poetix");
            }
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder("Assets/Poetix", "Themes");
            }

            CreateOrUpdateThemeAsset(folder + "/ModernMinimal.asset", DialogueTheme.CreateModernMinimal());
            CreateOrUpdateThemeAsset(folder + "/FantasyParchment.asset", DialogueTheme.CreateFantasyParchment());
            CreateOrUpdateThemeAsset(folder + "/Retro8Bit.asset", DialogueTheme.CreateRetro8Bit());
            CreateOrUpdateThemeAsset(folder + "/CyberGold.asset", DialogueTheme.CreateCyberGold());
            CreateOrUpdateThemeAsset(folder + "/CleanMinimalWhite.asset", DialogueTheme.CreateMinimalWhite());
            CreateOrUpdateThemeAsset(folder + "/HighContrast.asset", DialogueTheme.CreateHighContrast());

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Poetix SDK", "Theme Presets created successfully in Assets/Poetix/Themes/", "OK");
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

        private static void CreateOrUpdateThemeAsset(string path, DialogueTheme theme)
        {
            var existing = AssetDatabase.LoadAssetAtPath<DialogueTheme>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(theme, path);
            }
            else
            {
                EditorUtility.CopySerialized(theme, existing);
                EditorUtility.SetDirty(existing);
            }
        }

        private static void EnsureEventSystem()
        {
#if UNITY_2023_1_OR_NEWER
            if (Object.FindAnyObjectByType<EventSystem>() != null)
#else
            if (Object.FindObjectOfType<EventSystem>() != null)
#endif
            {
                return;
            }

            var eventObj = new GameObject("EventSystem");
            eventObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            eventObj.AddComponent<InputSystemUIInputModule>();
#else
            eventObj.AddComponent<StandaloneInputModule>();
#endif
            Undo.RegisterCreatedObjectUndo(eventObj, "Create EventSystem");
        }
    }
}
#endif
