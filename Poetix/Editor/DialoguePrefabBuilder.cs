#if UNITY_EDITOR
#nullable enable
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Poetix.UI;
using Poetix.UI.Themes;

namespace Poetix.Editor
{
    /// <summary>
    /// Single source of truth for the built-in dialogue UI layout. Builds the hierarchy in code and saves it as
    /// the package prefabs that <see cref="DialogueBoxCreator"/> places in scenes.
    /// </summary>
    public static class DialoguePrefabBuilder
    {
        /// <summary>Asset GUID of the built-in dialogue UI prefab shipped with the package.</summary>
        public const string DialogueBoxPrefabGuid = "28a916f4e7033d2498060b4bc04dba8e";

        /// <summary>Asset GUID of the built-in choice button prefab shipped with the package.</summary>
        public const string ChoiceButtonPrefabGuid = "86ad8df87d824f54ba8914d231a06857";

        private const string DialogueBoxPrefabName = "PoetixDialogueBox";
        private const string ChoiceButtonPrefabName = "ChoiceButton";

        /// <summary>Loads the built-in dialogue UI prefab, or null if it cannot be found.</summary>
        public static GameObject? LoadBuiltInDialogueBox() => LoadPrefab(DialogueBoxPrefabGuid, DialogueBoxPrefabName);

        /// <summary>Loads the built-in choice button prefab, or null if it cannot be found.</summary>
        public static GameObject? LoadBuiltInChoiceButton() => LoadPrefab(ChoiceButtonPrefabGuid, ChoiceButtonPrefabName);

        /// <summary>Returns true if the given prefab asset is one of the built-in package prefabs.</summary>
        public static bool IsBuiltInPrefab(GameObject? prefabAsset)
        {
            if (prefabAsset == null) return false;
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(prefabAsset));
            return guid == DialogueBoxPrefabGuid || guid == ChoiceButtonPrefabGuid;
        }

        /// <summary>
        /// Regenerates the built-in prefabs from code. Existing prefab files are overwritten in place, so their GUIDs
        /// and every reference to them are kept. For SDK maintainers; users never need to run this.
        /// </summary>
        [MenuItem("Tools/Poetix/Developer/Rebuild Built-in UI Prefabs", false, 200)]
        public static void RebuildBuiltInPrefabs()
        {
            string folder = GetPrefabFolder();
            Directory.CreateDirectory(FileUtil.GetPhysicalPath(folder));
            AssetDatabase.Refresh();

            var choiceObj = BuildChoiceButton();
            var choicePrefab = PrefabUtility.SaveAsPrefabAsset(choiceObj, $"{folder}/{ChoiceButtonPrefabName}.prefab");
            Object.DestroyImmediate(choiceObj);

            var uiObj = BuildDialogueBox(choicePrefab);
            // New dialogue boxes start with the Modern Minimal theme (built by DialogueThemeBuilder).
            var defaultTheme = DialogueThemeBuilder.LoadBuiltInTheme(DialogueThemeBuilder.DefaultThemeFolder);
            if (defaultTheme != null)
            {
                var boxSo = new SerializedObject(uiObj.GetComponent<DialogueBox>());
                boxSo.FindProperty("fallbackTheme").objectReferenceValue = defaultTheme;
                boxSo.ApplyModifiedPropertiesWithoutUndo();
                uiObj.GetComponent<DialogueBox>().ActiveTheme = defaultTheme;
            }
            else Debug.LogWarning("[Poetix] Built-in themes are missing; run Tools > Poetix > Developer > Rebuild Built-in Themes first.");
            PrefabUtility.SaveAsPrefabAsset(uiObj, $"{folder}/{DialogueBoxPrefabName}.prefab");
            Object.DestroyImmediate(uiObj);

            AssetDatabase.SaveAssets();
            Debug.Log($"[Poetix] Rebuilt built-in UI prefabs in {folder}.");
        }

        /// <summary>Builds a standalone choice button object (not saved).</summary>
        public static GameObject BuildChoiceButton()
        {
            var buttonObj = new GameObject(ChoiceButtonPrefabName, typeof(RectTransform));
            var rect = (RectTransform)buttonObj.transform;
            rect.sizeDelta = new Vector2(700f, 44f);

            var image = buttonObj.AddComponent<Image>();
            image.color = Color.white;
            buttonObj.AddComponent<CanvasGroup>();

            var button = buttonObj.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = new Color(0.12f, 0.16f, 0.24f, 0.95f);
            colors.highlightedColor = new Color(0.22f, 0.32f, 0.48f, 1f);
            colors.pressedColor = new Color(0.10f, 0.20f, 0.35f, 1f);
            colors.selectedColor = new Color(0.22f, 0.32f, 0.48f, 1f);
            colors.disabledColor = new Color(0.15f, 0.15f, 0.18f, 0.6f);
            button.colors = colors;

            var textObj = CreateChild("Text", buttonObj.transform);
            var textRect = (RectTransform)textObj.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(15f, 5f);
            textRect.offsetMax = new Vector2(-40f, -5f);
            var text = textObj.AddComponent<TextMeshProUGUI>();
            text.text = "Choice Text";
            text.fontSize = 18f;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.color = new Color(0.92f, 0.94f, 0.96f);
            text.raycastTarget = false;

            // Highlight marker (theme sprite or symbol) in the space before the text, and the lock icon at the end.
            var markerIconObj = CreateChild("MarkerIcon", buttonObj.transform);
            var markerIconRect = (RectTransform)markerIconObj.transform;
            markerIconRect.anchorMin = markerIconRect.anchorMax = new Vector2(0f, 0.5f);
            markerIconRect.pivot = new Vector2(0f, 0.5f);
            markerIconRect.anchoredPosition = new Vector2(10f, 0f);
            markerIconRect.sizeDelta = new Vector2(18f, 18f);
            var markerIcon = markerIconObj.AddComponent<Image>();
            markerIcon.raycastTarget = false;
            markerIcon.preserveAspect = true;
            markerIconObj.SetActive(false);

            var markerTextObj = CreateChild("MarkerText", buttonObj.transform);
            var markerTextRect = (RectTransform)markerTextObj.transform;
            markerTextRect.anchorMin = markerTextRect.anchorMax = new Vector2(0f, 0.5f);
            markerTextRect.pivot = new Vector2(0f, 0.5f);
            markerTextRect.anchoredPosition = new Vector2(8f, 0f);
            markerTextRect.sizeDelta = new Vector2(24f, 30f);
            var markerText = markerTextObj.AddComponent<TextMeshProUGUI>();
            markerText.fontSize = 18f;
            markerText.alignment = TextAlignmentOptions.Center;
            markerText.raycastTarget = false;
            markerTextObj.SetActive(false);

            var lockObj = CreateChild("LockIcon", buttonObj.transform);
            var lockRect = (RectTransform)lockObj.transform;
            lockRect.anchorMin = lockRect.anchorMax = new Vector2(1f, 0.5f);
            lockRect.pivot = new Vector2(1f, 0.5f);
            lockRect.anchoredPosition = new Vector2(-12f, 0f);
            lockRect.sizeDelta = new Vector2(20f, 20f);
            var lockImage = lockObj.AddComponent<Image>();
            lockImage.raycastTarget = false;
            lockImage.preserveAspect = true;
            lockObj.SetActive(false);

            var choiceButton = buttonObj.AddComponent<DialogueChoiceButton>();
            var so = new SerializedObject(choiceButton);
            so.FindProperty("button").objectReferenceValue = button;
            so.FindProperty("choiceText").objectReferenceValue = text;
            so.FindProperty("markerIcon").objectReferenceValue = markerIcon;
            so.FindProperty("markerText").objectReferenceValue = markerText;
            so.FindProperty("lockIcon").objectReferenceValue = lockImage;
            so.ApplyModifiedPropertiesWithoutUndo();

            return buttonObj;
        }

        /// <summary>
        /// Builds the complete Dialogue Box (not saved): a Dialogue Manager and the dialogue UI on one object, so a scene
        /// needs nothing else. When no choice button prefab is given, a hidden template child is created instead.
        /// </summary>
        /// <remarks>
        /// Optional parts that themes style are found by name (see <see cref="DialogueBoxParts"/>): Dimmer, PanelInner,
        /// Content, NamePlate, PortraitMask, and the continue prompt's Glyph and Icon.
        /// </remarks>
        public static GameObject BuildDialogueBox(GameObject? choiceButtonPrefab)
        {
            // The root holds only the settings users change; the Canvas lives on a child so its components (and the
            // canvas-driven Rect Transform) stay out of the root's Inspector.
            var root = new GameObject(DialogueBoxPrefabName);

            var manager = root.AddComponent<DialogueManager>();
            // Adding the component assigns the project's only story (DialogueManager.Reset); the package prefab must not
            // reference a project asset.
            manager.storyAsset = null;
            // The Dialogue Box Inspector shows the manager's settings, so the manager component itself stays hidden.
            manager.hideFlags = HideFlags.HideInInspector;
            var dialogueUI = root.AddComponent<DialogueBox>();

            var canvasObj = new GameObject("Canvas", typeof(RectTransform));
            canvasObj.transform.SetParent(root.transform, false);
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // Full-screen layer behind the panel (theme's background dimmer); shown with the panel when a theme uses it.
            var dimmerObj = CreateChild("Dimmer", canvasObj.transform);
            Stretch((RectTransform)dimmerObj.transform, 0f, 0f, 0f, 0f);
            var dimmerImg = dimmerObj.AddComponent<Image>();
            dimmerImg.color = Color.clear;
            dimmerImg.raycastTarget = false;
            dimmerImg.enabled = false;
            dimmerObj.AddComponent<CanvasGroup>();
            dimmerObj.SetActive(false);

            // Bottom dialogue panel; clicking anywhere on it advances.
            var panelObj = CreateChild("DialoguePanel", canvasObj.transform);
            var panelRect = (RectTransform)panelObj.transform;
            panelRect.anchorMin = new Vector2(0.5f, 0f);
            panelRect.anchorMax = new Vector2(0.5f, 0f);
            panelRect.pivot = new Vector2(0.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0f, 30f);
            panelRect.sizeDelta = new Vector2(1200f, 270f);
            var panelImg = panelObj.AddComponent<Image>();
            panelImg.color = new Color(0.08f, 0.10f, 0.15f, 0.94f);
            var panelBtn = panelObj.AddComponent<Button>();
            panelBtn.transition = Selectable.Transition.None;
            panelObj.AddComponent<CanvasGroup>();

            // Second layer on the panel (a parchment inside a frame, or a border).
            var innerObj = CreateChild("PanelInner", panelObj.transform);
            Stretch((RectTransform)innerObj.transform, 0f, 0f, 0f, 0f);
            var innerImg = innerObj.AddComponent<Image>();
            innerImg.raycastTarget = false;
            innerImg.enabled = false;

            // Everything inside the panel; the theme's content padding moves it away from the panel's edges.
            var contentObj = CreateChild("Content", panelObj.transform);
            Stretch((RectTransform)contentObj.transform, 20f, 15f, 20f, 15f);

            // Portrait frame, mask (shape) and image.
            var portContainer = CreateChild("PortraitContainer", contentObj.transform);
            var portContRect = (RectTransform)portContainer.transform;
            portContRect.anchorMin = new Vector2(0f, 0.5f);
            portContRect.anchorMax = new Vector2(0f, 0.5f);
            portContRect.pivot = new Vector2(0f, 0.5f);
            portContRect.anchoredPosition = new Vector2(5f, 0f);
            portContRect.sizeDelta = new Vector2(190f, 190f);
            var portBg = portContainer.AddComponent<Image>();
            portBg.color = new Color(0.15f, 0.18f, 0.25f, 0.8f);
            portBg.raycastTarget = false;

            var maskObj = CreateChild("PortraitMask", portContainer.transform);
            Stretch((RectTransform)maskObj.transform, 8f, 8f, 8f, 8f);
            var maskImg = maskObj.AddComponent<Image>();
            maskImg.raycastTarget = false;
            var mask = maskObj.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            var portraitObj = CreateChild("PortraitImage", maskObj.transform);
            Stretch((RectTransform)portraitObj.transform, 0f, 0f, 0f, 0f);
            var portImg = portraitObj.AddComponent<Image>();
            portImg.color = Color.white;
            portImg.preserveAspect = true;
            portImg.raycastTarget = false;
            portraitObj.SetActive(false);

            // Name and line, right of the portrait (moved left when a line has no portrait).
            var textAreaObj = CreateChild("TextArea", contentObj.transform);
            Stretch((RectTransform)textAreaObj.transform, 225f, 0f, 0f, 0f);

            // Speaker name inside a name plate that grows with the name.
            var plateObj = CreateChild("NamePlate", textAreaObj.transform);
            var plateRect = (RectTransform)plateObj.transform;
            plateRect.anchorMin = new Vector2(0f, 1f);
            plateRect.anchorMax = new Vector2(0f, 1f);
            plateRect.pivot = new Vector2(0f, 1f);
            plateRect.anchoredPosition = new Vector2(0f, -3f);
            var plateImg = plateObj.AddComponent<Image>();
            plateImg.raycastTarget = false;
            plateImg.enabled = false;
            var plateLayout = plateObj.AddComponent<HorizontalLayoutGroup>();
            plateLayout.childAlignment = TextAnchor.MiddleLeft;
            plateLayout.childControlWidth = true;
            plateLayout.childControlHeight = true;
            plateLayout.childForceExpandWidth = false;
            plateLayout.childForceExpandHeight = false;
            var plateFitter = plateObj.AddComponent<ContentSizeFitter>();
            plateFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            plateFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var nameObj = CreateChild("SpeakerName", plateObj.transform);
            var nameText = nameObj.AddComponent<TextMeshProUGUI>();
            nameText.text = "Speaker Name";
            nameText.fontSize = 26f;
            nameText.fontStyle = FontStyles.Bold;
            nameText.color = new Color(1f, 0.88f, 0.45f);
            nameText.raycastTarget = false;
#if UNITY_6000_0_OR_NEWER
            nameText.textWrappingMode = TextWrappingModes.NoWrap;
#else
#pragma warning disable CS0618
            nameText.enableWordWrapping = false;
#pragma warning restore CS0618
#endif

            // Dialogue line.
            var bodyObj = CreateChild("DialogueBody", textAreaObj.transform);
            var bodyRect = (RectTransform)bodyObj.transform;
            bodyRect.anchorMin = new Vector2(0f, 0f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.pivot = new Vector2(0f, 1f);
            bodyRect.offsetMin = new Vector2(0f, 10f);
            bodyRect.offsetMax = new Vector2(-15f, -50f);
            var bodyText = bodyObj.AddComponent<TextMeshProUGUI>();
            bodyText.text = "Dialogue line will stream here via typewriter playback...";
            bodyText.fontSize = 20f;
            bodyText.color = new Color(0.92f, 0.94f, 0.96f);
            bodyText.raycastTarget = false;
#if UNITY_6000_0_OR_NEWER
            bodyText.textWrappingMode = TextWrappingModes.Normal;
#else
#pragma warning disable CS0618
            bodyText.enableWordWrapping = true;
#pragma warning restore CS0618
#endif

            // Continue prompt: a symbol (Glyph) or the theme's sprite (Icon).
            var continueObj = CreateChild("ContinueIndicator", contentObj.transform);
            var contRect = (RectTransform)continueObj.transform;
            contRect.anchorMin = new Vector2(1f, 0f);
            contRect.anchorMax = new Vector2(1f, 0f);
            contRect.pivot = new Vector2(0.5f, 0.5f);
            contRect.anchoredPosition = new Vector2(-20f, 15f);
            contRect.sizeDelta = new Vector2(40f, 30f);
            continueObj.AddComponent<CanvasGroup>();
            var glyphObj = CreateChild("Glyph", continueObj.transform);
            Stretch((RectTransform)glyphObj.transform, 0f, 0f, 0f, 0f);
            var contText = glyphObj.AddComponent<TextMeshProUGUI>();
            contText.text = DialogueBox.ResolveSafeIndicatorText(contText, "▼");
            contText.fontSize = 18f;
            contText.alignment = TextAlignmentOptions.Center;
            contText.color = new Color(1f, 0.88f, 0.45f, 0.8f);
            var iconObj = CreateChild("Icon", continueObj.transform);
            Stretch((RectTransform)iconObj.transform, 4f, 4f, 4f, 4f);
            var iconImg = iconObj.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconObj.SetActive(false);
            var contBtn = continueObj.AddComponent<Button>();
            contBtn.transition = Selectable.Transition.None;
            contBtn.targetGraphic = contText;

            // Choices stack above the panel.
            var choicesObj = CreateChild("ChoicesContainer", panelObj.transform);
            var choicesRect = (RectTransform)choicesObj.transform;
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

            if (choiceButtonPrefab == null)
            {
                choiceButtonPrefab = BuildChoiceButton();
                choiceButtonPrefab.transform.SetParent(choicesObj.transform, false);
                choiceButtonPrefab.SetActive(false);
            }

            var uiSo = new SerializedObject(dialogueUI);
            uiSo.FindProperty("dialogueManager").objectReferenceValue = manager;
            uiSo.FindProperty("dialoguePanel").objectReferenceValue = panelObj;
            uiSo.FindProperty("speakerNameText").objectReferenceValue = nameText;
            uiSo.FindProperty("dialogueBodyText").objectReferenceValue = bodyText;
            uiSo.FindProperty("portraitImage").objectReferenceValue = portImg;
            uiSo.FindProperty("continueIndicator").objectReferenceValue = continueObj;
            uiSo.FindProperty("continueButton").objectReferenceValue = panelBtn;
            uiSo.FindProperty("choicesContainer").objectReferenceValue = choicesObj.transform;
            uiSo.FindProperty("choiceButtonPrefab").objectReferenceValue = choiceButtonPrefab;
            uiSo.ApplyModifiedPropertiesWithoutUndo();

            panelObj.SetActive(false);
            return root;
        }

        /// <summary>Stretches a rect over its parent, inset by the given distances.</summary>
        private static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static GameObject CreateChild(string name, Transform parent)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            return obj;
        }

        private static GameObject? LoadPrefab(string guid, string fallbackName)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path))
            {
                // The package may have been re-imported with new GUIDs; look for the file next to this script.
                path = $"{GetPrefabFolder()}/{fallbackName}.prefab";
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>Folder holding the built-in prefabs, resolved from this script so any install location works.</summary>
        private static string GetPrefabFolder()
        {
            foreach (string guid in AssetDatabase.FindAssets($"{nameof(DialoguePrefabBuilder)} t:MonoScript"))
            {
                string scriptPath = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(scriptPath) != nameof(DialoguePrefabBuilder)) continue;
                // <package>/Editor/DialoguePrefabBuilder.cs -> <package>/Runtime/UI/Prefabs
                string packageRoot = Path.GetDirectoryName(Path.GetDirectoryName(scriptPath))!.Replace('\\', '/');
                return $"{packageRoot}/Runtime/UI/Prefabs";
            }
            return "Packages/com.poetix.sdk/Runtime/UI/Prefabs";
        }
    }
}
#endif
