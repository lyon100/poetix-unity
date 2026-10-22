#if UNITY_EDITOR
#nullable enable
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Poetix.UI;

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

            var button = buttonObj.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = new Color(0.12f, 0.16f, 0.24f, 0.95f);
            colors.highlightedColor = new Color(0.22f, 0.32f, 0.48f, 1f);
            colors.pressedColor = new Color(0.10f, 0.20f, 0.35f, 1f);
            colors.selectedColor = new Color(0.22f, 0.32f, 0.48f, 1f);
            colors.disabledColor = new Color(0.15f, 0.15f, 0.18f, 0.6f);
            button.colors = colors;

            var textObj = new GameObject("Text", typeof(RectTransform));
            textObj.transform.SetParent(buttonObj.transform, false);
            var textRect = (RectTransform)textObj.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(15f, 5f);
            textRect.offsetMax = new Vector2(-15f, -5f);

            var text = textObj.AddComponent<TextMeshProUGUI>();
            text.text = "Choice Text";
            text.fontSize = 18f;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.color = new Color(0.92f, 0.94f, 0.96f);

            var choiceButton = buttonObj.AddComponent<DialogueChoiceButton>();
            var so = new SerializedObject(choiceButton);
            so.FindProperty("button").objectReferenceValue = button;
            so.FindProperty("choiceText").objectReferenceValue = text;
            so.ApplyModifiedPropertiesWithoutUndo();

            return buttonObj;
        }

        /// <summary>
        /// Builds the complete Dialogue Box (not saved): a Dialogue Manager and the dialogue UI on one object, so a scene
        /// needs nothing else. When no choice button prefab is given, a hidden template child is created instead.
        /// </summary>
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

            // Portrait frame and image.
            var portContainer = CreateChild("PortraitContainer", panelObj.transform);
            var portContRect = (RectTransform)portContainer.transform;
            portContRect.anchorMin = new Vector2(0f, 0.5f);
            portContRect.anchorMax = new Vector2(0f, 0.5f);
            portContRect.pivot = new Vector2(0f, 0.5f);
            portContRect.anchoredPosition = new Vector2(25f, 0f);
            portContRect.sizeDelta = new Vector2(190f, 190f);
            var portBg = portContainer.AddComponent<Image>();
            portBg.color = new Color(0.15f, 0.18f, 0.25f, 0.8f);

            var portraitObj = CreateChild("PortraitImage", portContainer.transform);
            var portRect = (RectTransform)portraitObj.transform;
            portRect.anchorMin = Vector2.zero;
            portRect.anchorMax = Vector2.one;
            portRect.offsetMin = new Vector2(8f, 8f);
            portRect.offsetMax = new Vector2(-8f, -8f);
            var portImg = portraitObj.AddComponent<Image>();
            portImg.color = Color.white;
            portImg.preserveAspect = true;
            portraitObj.SetActive(false);

            // Speaker name.
            var nameObj = CreateChild("SpeakerName", panelObj.transform);
            var nameRect = (RectTransform)nameObj.transform;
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

            // Dialogue body.
            var bodyObj = CreateChild("DialogueBody", panelObj.transform);
            var bodyRect = (RectTransform)bodyObj.transform;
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

            // Continue indicator.
            var continueObj = CreateChild("ContinueIndicator", panelObj.transform);
            var contRect = (RectTransform)continueObj.transform;
            contRect.anchorMin = new Vector2(1f, 0f);
            contRect.anchorMax = new Vector2(1f, 0f);
            contRect.pivot = new Vector2(1f, 0f);
            contRect.anchoredPosition = new Vector2(-20f, 15f);
            contRect.sizeDelta = new Vector2(40f, 30f);
            var contText = continueObj.AddComponent<TextMeshProUGUI>();
            contText.text = DialogueBox.ResolveSafeIndicatorText(contText, "▼");
            contText.fontSize = 18f;
            contText.alignment = TextAlignmentOptions.Center;
            contText.color = new Color(1f, 0.88f, 0.45f, 0.8f);
            var contBtn = continueObj.AddComponent<Button>();
            contBtn.transition = Selectable.Transition.ColorTint;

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
