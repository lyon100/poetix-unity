#if UNITY_EDITOR
#nullable enable
using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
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

        public static void CreateModernMinimalCanvas() => CreateStandardDialogueCanvas(DialogueTheme.CreateModernMinimal());
        public static void CreateFantasyParchmentCanvas() => CreateStandardDialogueCanvas(DialogueTheme.CreateFantasyParchment());
        public static void CreateCyberGoldCanvas() => CreateStandardDialogueCanvas(DialogueTheme.CreateCyberGold());
        public static void CreateRetro8BitCanvas() => CreateStandardDialogueCanvas(DialogueTheme.CreateRetro8Bit());
        public static void CreateCleanMinimalWhiteCanvas() => CreateStandardDialogueCanvas(DialogueTheme.CreateMinimalWhite());

        /// <summary>Creates a fully wired Standard Dialogue Canvas with an optional visual theme preset applied.</summary>
        public static GameObject CreateStandardDialogueCanvas(DialogueTheme? theme)
        {
            // 1. Ensure EventSystem exists in the scene
            EnsureEventSystem();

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

            // 3. Create DialogueCanvas
            var canvasObj = new GameObject("DialogueCanvas");
            Undo.RegisterCreatedObjectUndo(canvasObj, "Create Standard Dialogue Canvas");

            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // 4. Bottom Dialogue Panel
            var panelObj = new GameObject("DialoguePanel");
            panelObj.transform.SetParent(canvasObj.transform, false);
            var panelRect = panelObj.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0f);
            panelRect.anchorMax = new Vector2(0.5f, 0f);
            panelRect.pivot = new Vector2(0.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0f, 30f);
            panelRect.sizeDelta = new Vector2(1200f, 270f);

            var panelImg = panelObj.AddComponent<Image>();
            panelImg.color = new Color(0.08f, 0.10f, 0.15f, 0.94f);

            var panelBtn = panelObj.AddComponent<Button>();
            panelBtn.transition = Selectable.Transition.None;

            // 5. Portrait Container & Image
            var portContainer = new GameObject("PortraitContainer");
            portContainer.transform.SetParent(panelObj.transform, false);
            var portContRect = portContainer.AddComponent<RectTransform>();
            portContRect.anchorMin = new Vector2(0f, 0.5f);
            portContRect.anchorMax = new Vector2(0f, 0.5f);
            portContRect.pivot = new Vector2(0f, 0.5f);
            portContRect.anchoredPosition = new Vector2(25f, 0f);
            portContRect.sizeDelta = new Vector2(190f, 190f);

            var portBg = portContainer.AddComponent<Image>();
            portBg.color = new Color(0.15f, 0.18f, 0.25f, 0.8f);

            var portraitObj = new GameObject("PortraitImage");
            portraitObj.transform.SetParent(portContainer.transform, false);
            var portRect = portraitObj.AddComponent<RectTransform>();
            portRect.anchorMin = Vector2.zero;
            portRect.anchorMax = Vector2.one;
            portRect.offsetMin = new Vector2(8f, 8f);
            portRect.offsetMax = new Vector2(-8f, -8f);
            var portImg = portraitObj.AddComponent<Image>();
            portImg.color = Color.white;

            // 6. Speaker Name Label
            var nameObj = new GameObject("SpeakerName");
            nameObj.transform.SetParent(panelObj.transform, false);
            var nameRect = nameObj.AddComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0f, 1f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.pivot = new Vector2(0f, 1f);
            nameRect.offsetMin = new Vector2(245f, -55f);
            nameRect.offsetMax = new Vector2(-35f, -18f);

            var nameText = nameObj.AddComponent<TextMeshProUGUI>();
            nameText.text = "Speaker Name";
            nameText.fontSize = 26f;
            nameText.fontStyle = FontStyles.Bold;
            nameText.color = new Color(1f, 0.88f, 0.45f);

            // 7. Dialogue Body Text
            var bodyObj = new GameObject("DialogueBody");
            bodyObj.transform.SetParent(panelObj.transform, false);
            var bodyRect = bodyObj.AddComponent<RectTransform>();
            bodyRect.anchorMin = new Vector2(0f, 0f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.pivot = new Vector2(0f, 1f);
            bodyRect.offsetMin = new Vector2(245f, 25f);
            bodyRect.offsetMax = new Vector2(-35f, -65f);

            var bodyText = bodyObj.AddComponent<TextMeshProUGUI>();
            bodyText.text = "Dialogue line will stream here via typewriter playback...";
            bodyText.fontSize = 20f;
            bodyText.color = new Color(0.92f, 0.94f, 0.96f);
#if UNITY_6000_0_OR_NEWER
            bodyText.textWrappingMode = TextWrappingModes.Normal;
#else
#pragma warning disable CS0618
            bodyText.enableWordWrapping = true;
#pragma warning restore CS0618
#endif

            // 8. Continue Indicator
            var continueObj = new GameObject("ContinueIndicator");
            continueObj.transform.SetParent(panelObj.transform, false);
            var contRect = continueObj.AddComponent<RectTransform>();
            contRect.anchorMin = new Vector2(1f, 0f);
            contRect.anchorMax = new Vector2(1f, 0f);
            contRect.pivot = new Vector2(1f, 0f);
            contRect.anchoredPosition = new Vector2(-20f, 15f);
            contRect.sizeDelta = new Vector2(40f, 30f);

            var contText = continueObj.AddComponent<TextMeshProUGUI>();
            contText.text = StandardDialogueUI.ResolveSafeIndicatorText(contText, "▼");
            contText.fontSize = 18f;
            contText.alignment = TextAlignmentOptions.Center;
            contText.color = new Color(1f, 0.88f, 0.45f, 0.8f);

            var contBtn = continueObj.AddComponent<Button>();
            contBtn.transition = Selectable.Transition.ColorTint;

            // 9. Choices Container
            var choicesObj = new GameObject("ChoicesContainer");
            choicesObj.transform.SetParent(panelObj.transform, false);
            var choicesRect = choicesObj.AddComponent<RectTransform>();
            choicesRect.anchorMin = new Vector2(0.5f, 1f);
            choicesRect.anchorMax = new Vector2(0.5f, 1f);
            choicesRect.pivot = new Vector2(0.5f, 0f);
            choicesRect.anchoredPosition = new Vector2(0f, 20f);
            choicesRect.sizeDelta = new Vector2(800f, 200f);

            var choicesLayout = choicesObj.AddComponent<VerticalLayoutGroup>();
            choicesLayout.spacing = 8f;
            choicesLayout.childAlignment = TextAnchor.LowerCenter;
            choicesLayout.childControlWidth = true;
            choicesLayout.childControlHeight = false;
            choicesLayout.childForceExpandWidth = true;
            choicesLayout.childForceExpandHeight = false;

            var choicesFitter = choicesObj.AddComponent<ContentSizeFitter>();
            choicesFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // 9b. Default Choice Button Template / Prefab
            GameObject? choiceButtonPrefab = null;
            string[] guids = AssetDatabase.FindAssets("t:Prefab ChoiceButton");
            if (guids != null && guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                choiceButtonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }

            if (choiceButtonPrefab == null)
            {
                var templateObj = new GameObject("ChoiceButtonTemplate");
                templateObj.transform.SetParent(choicesObj.transform, false);
                var btnRect = templateObj.AddComponent<RectTransform>();
                btnRect.sizeDelta = new Vector2(700f, 44f);

                var btnImg = templateObj.AddComponent<Image>();
                btnImg.color = new Color(0.12f, 0.16f, 0.24f, 0.95f);

                var btnComp = templateObj.AddComponent<Button>();
                var colors = btnComp.colors;
                colors.normalColor = new Color(0.12f, 0.16f, 0.24f, 0.95f);
                colors.highlightedColor = new Color(0.22f, 0.32f, 0.48f, 1f);
                colors.pressedColor = new Color(0.10f, 0.20f, 0.35f, 1f);
                colors.selectedColor = new Color(0.22f, 0.32f, 0.48f, 1f);
                colors.disabledColor = new Color(0.15f, 0.15f, 0.18f, 0.6f);
                btnComp.colors = colors;

                var btnTextObj = new GameObject("Text");
                btnTextObj.transform.SetParent(templateObj.transform, false);
                var btnTextRect = btnTextObj.AddComponent<RectTransform>();
                btnTextRect.anchorMin = Vector2.zero;
                btnTextRect.anchorMax = Vector2.one;
                btnTextRect.offsetMin = new Vector2(15f, 5f);
                btnTextRect.offsetMax = new Vector2(-15f, -5f);

                var btnText = btnTextObj.AddComponent<TextMeshProUGUI>();
                btnText.text = "Choice Text";
                btnText.fontSize = 18f;
                btnText.alignment = TextAlignmentOptions.MidlineLeft;
                btnText.color = new Color(0.92f, 0.94f, 0.96f);

                var choiceBtnScript = templateObj.AddComponent<DialogueChoiceButton>();
                SerializedObject btnSo = new SerializedObject(choiceBtnScript);
                btnSo.FindProperty("button").objectReferenceValue = btnComp;
                btnSo.FindProperty("choiceText").objectReferenceValue = btnText;
                btnSo.ApplyModifiedProperties();

                templateObj.SetActive(false);
                choiceButtonPrefab = templateObj;
            }

            // 10. Wire StandardDialogueUI
            var dialogueUI = canvasObj.AddComponent<StandardDialogueUI>();
            SerializedObject uiSo = new SerializedObject(dialogueUI);
            uiSo.FindProperty("dialogueRunner").objectReferenceValue = runner;
            uiSo.FindProperty("dialoguePanel").objectReferenceValue = panelObj;
            uiSo.FindProperty("speakerNameText").objectReferenceValue = nameText;
            uiSo.FindProperty("dialogueBodyText").objectReferenceValue = bodyText;
            uiSo.FindProperty("portraitImage").objectReferenceValue = portImg;
            uiSo.FindProperty("continueIndicator").objectReferenceValue = continueObj;
            uiSo.FindProperty("continueButton").objectReferenceValue = panelBtn;
            uiSo.FindProperty("choicesContainer").objectReferenceValue = choicesObj.transform;
            uiSo.FindProperty("choiceButtonPrefab").objectReferenceValue = choiceButtonPrefab;
            if (theme != null)
            {
                uiSo.FindProperty("activeTheme").objectReferenceValue = theme;
            }
            uiSo.ApplyModifiedProperties();

            if (theme != null)
            {
                dialogueUI.ApplyTheme(theme);
            }

            // 11. Add DeveloperDebugHUD (developer testing suite, auto-suppressed in release builds)
            var debugHud = canvasObj.AddComponent<DeveloperDebugHUD>();
            SerializedObject hudSo = new SerializedObject(debugHud);
            hudSo.FindProperty("dialogueRunner").objectReferenceValue = runner;
            hudSo.FindProperty("dialogueUI").objectReferenceValue = dialogueUI;
            hudSo.ApplyModifiedProperties();

            panelObj.SetActive(false);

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

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Poetix SDK", "Theme Presets created successfully in Assets/Poetix/Themes/", "OK");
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
