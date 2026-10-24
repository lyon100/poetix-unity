#if UNITY_EDITOR
#nullable enable
using UnityEditor;
using UnityEngine;
using PoetixSDK.UI;
using PoetixSDK.UI.Themes;
using Object = UnityEngine.Object;

namespace PoetixSDK.Editor
{
    /// <summary>
    /// Inspector for <see cref="DialogueTheme"/>: a live preview, a Customize button for the built-in themes (which are
    /// read-only), and the settings grouped into sections.
    /// </summary>
    [CustomEditor(typeof(DialogueTheme))]
    public class DialogueThemeEditor : UnityEditor.Editor
    {
        private static readonly (string Title, string[] Properties)[] Sections =
        {
            ("Text", new[] { "speakerName", "body", "choiceText" }),
            ("Layout", new[] { "suggestedLayout" }),
            ("Panel", new[] { "panel", "panelInner", "panelInnerInset", "contentPadding", "panelCornerOrnament", "panelCornerSize", "panelCornerInset" }),
            ("Name Plate", new[]
            {
                "namePlate", "namePlatePadding", "namePlateOffset", "namePlateRotation", "namePlateDecoration", "namePlateDecorationSize",
                "namePlateDecorationOffset",
            }),
            ("Portrait", new[] { "portraitFrame", "portraitMask", "portraitPadding", "portraitBackdrop", "portraitOverlay", "portraitOverlayInset", "portraitRotation" }),
            ("Shadows", new[] { "shadowColor", "shadowOffset", "shadowOnPanel", "shadowOnNamePlate", "shadowOnChoices", "shadowOnPortrait" }),
            ("Choices", new[]
            {
                "choiceBackground", "choiceHighlightedSprite", "choiceHighlightedColor", "choicePressedSprite", "choicePressedColor",
                "choiceLockedColor", "choiceLockedSprite", "choiceHighlightedTextColor", "choiceHighlightedFontStyle", "choiceLockedTextColor",
                "choiceHeight", "choiceSpacing", "choiceTextInset", "choiceHighlightScale", "choiceHighlightRotation", "lockIcon",
            }),
            ("Choice Markers", new[] { "choiceMarkerPosition", "choiceMarkerText", "choiceMarkerSprite", "choiceMarkerColor" }),
            ("Choice Numbers", new[]
            {
                "choiceNumberStyle", "choiceNumerals", "choiceNumberFormat", "choiceNumberColor", "choiceNumberHighlightedColor",
                "choiceNumberBadge", "choiceNumberBadgeHighlightedColor", "choiceNumberBadgeSize",
            }),
            ("Choice List", new[] { "choiceListPanel", "choiceListPadding" }),
            ("Continue Prompt", new[]
            {
                "continueText", "continueSprite", "continueColor", "continueAnimation", "continueLabel", "continueLabelColor", "continueShowKey", "continueKeyStyle",
                "continueButton", "continueSize",
            }),
            ("Background Dimmer", new[] { "dimmer" }),
            ("Motion", new[] { "openAnimation", "openDuration", "closeDuration", "choiceStagger" }),
            ("Sounds", new[] { "openSound", "closeSound", "nextLineSound", "choiceHoverSound", "choiceSelectSound", "typingSound", "typingPitchVariation" }),
        };

        private Texture2D? _preview;
        private bool _previewDirty = true;

        private void OnEnable()
        {
            _previewDirty = true;
        }

        private void OnDisable()
        {
            if (_preview != null) DestroyImmediate(_preview);
        }

        public override bool RequiresConstantRepaint() => false;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var theme = (DialogueTheme)target;
            bool builtIn = DialogueThemeBuilder.IsBuiltIn(theme);

            DrawPreview(theme);

            if (builtIn)
            {
                EditorGUILayout.HelpBox("This is a built-in theme, so it cannot be changed (package updates replace it). " +
                                        "Customize makes your own copy to edit.", MessageType.Info);
                if (GUILayout.Button("Customize"))
                {
                    var copy = DialogueThemeBuilder.CreateEditableCopy(theme);
                    if (copy != null)
                    {
                        Selection.activeObject = copy;
                        EditorGUIUtility.PingObject(copy);
                    }
                    GUIUtility.ExitGUI();
                }
                EditorGUILayout.Space(4);
            }

            using (new EditorGUI.DisabledScope(builtIn))
            {
                EditorGUI.BeginChangeCheck();
                EditorGUILayout.PropertyField(serializedObject.FindProperty("themeName"), new GUIContent("Name"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("description"));
                EditorGUILayout.Space(4);

                foreach (var (title, properties) in Sections)
                {
                    string key = $"Poetix.DialogueTheme.{title}";
                    bool expanded = SessionState.GetBool(key, false);
                    bool newExpanded = EditorGUILayout.Foldout(expanded, title, true, EditorStyles.foldoutHeader);
                    if (newExpanded != expanded) SessionState.SetBool(key, newExpanded);
                    if (!newExpanded) continue;

                    EditorGUI.indentLevel++;
                    foreach (string name in properties)
                    {
                        var prop = serializedObject.FindProperty(name);
                        if (prop != null) EditorGUILayout.PropertyField(prop, true);
                    }
                    EditorGUI.indentLevel--;
                    EditorGUILayout.Space(4);
                }

                if (EditorGUI.EndChangeCheck()) _previewDirty = true;
            }

            if (!builtIn) DrawLibraryHint();

            serializedObject.ApplyModifiedProperties();
        }

        private static void DrawLibraryHint()
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("The Style Library has extra panels, name plates, portrait shapes, choice markers, continue prompts, " +
                                       "background dimmers and sounds to use in your theme. Drag them into any slot above.",
                EditorStyles.wordWrappedMiniLabel);
            if (GUILayout.Button("Show Style Library"))
            {
                var folder = AssetDatabase.LoadAssetAtPath<Object>(DialogueThemeBuilder.GetLibraryFolder());
                if (folder != null)
                {
                    Selection.activeObject = folder;
                    EditorGUIUtility.PingObject(folder);
                }
            }
            EditorGUILayout.EndVertical();
        }

        private void DrawPreview(DialogueTheme theme)
        {
            float width = EditorGUIUtility.currentViewWidth - 30f;
            var rect = GUILayoutUtility.GetRect(width, width * 9f / 16f);
            if (Event.current.type == EventType.Repaint)
            {
                if (_previewDirty || _preview == null)
                {
                    _previewDirty = false;
                    if (_preview != null) DestroyImmediate(_preview);
                    // Fixed render size; the texture is scaled to the Inspector width.
                    _preview = DialogueThemePreview.Render(theme, 960, 540, null, theme.suggestedLayout);
                }
                if (_preview != null) GUI.DrawTexture(rect, _preview, ScaleMode.ScaleToFit);
                else EditorGUI.HelpBox(rect, "Preview unavailable: the built-in Dialogue Box prefab is missing.", MessageType.None);
            }
            EditorGUILayout.Space(4);
        }
    }

    /// <summary>
    /// When a theme asset is deleted, dialogue boxes in open scenes that used it switch to the built-in default theme.
    /// Boxes elsewhere (closed scenes, prefabs) fall back on their own when loaded (DialogueBox.EffectiveTheme).
    /// </summary>
    internal sealed class DialogueThemeDeletionWatcher : AssetModificationProcessor
    {
        private static AssetDeleteResult OnWillDeleteAsset(string path, RemoveAssetOptions options)
        {
            if (AssetDatabase.GetMainAssetTypeAtPath(path) != typeof(DialogueTheme)) return AssetDeleteResult.DidNotDelete;
            var deleted = AssetDatabase.LoadAssetAtPath<DialogueTheme>(path);
            var users = new System.Collections.Generic.List<DialogueBox>();
            foreach (var box in DialogueThemeChangeWatcher.BoxesInOpenScenes())
            {
                if (box.ActiveTheme == deleted) users.Add(box);
            }
            if (users.Count == 0) return AssetDeleteResult.DidNotDelete;

            // After the delete: switch the boxes that used it to the default theme and save that with the scene.
            EditorApplication.delayCall += () =>
            {
                var fallback = DialogueThemeBuilder.LoadBuiltInTheme(DialogueThemeBuilder.DefaultThemeFolder);
                foreach (var box in users)
                {
                    if (box == null) continue;
                    box.ActiveTheme = fallback;
                    box.RefreshThemePreview();
                    if (box.gameObject.scene.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(box.gameObject.scene);
                }
                Debug.Log($"[Poetix] The deleted theme was used by {users.Count} dialogue box(es); they now use the default theme.");
            };
            return AssetDeleteResult.DidNotDelete;
        }
    }

    /// <summary>Re-applies a theme to the dialogue boxes in open scenes when the theme asset is edited.</summary>
    [InitializeOnLoad]
    internal static class DialogueThemeChangeWatcher
    {
        static DialogueThemeChangeWatcher()
        {
            DialogueTheme.Changed += theme =>
            {
                // Deferred: OnValidate is too early to change other objects.
                EditorApplication.delayCall += () => Refresh(theme);
            };
        }

        private static void Refresh(DialogueTheme theme)
        {
            // Also in Play Mode, so a theme can be tuned while the game runs (RefreshThemePreview only records edits outside it).
            if (theme == null) return;
            foreach (var box in BoxesInOpenScenes())
            {
                if (box.EffectiveTheme == theme) box.RefreshThemePreview();
            }
        }

        internal static DialogueBox[] BoxesInOpenScenes()
        {
#if UNITY_6000_6_OR_NEWER
            return Object.FindObjectsByType<DialogueBox>(FindObjectsInactive.Include);
#elif UNITY_2023_1_OR_NEWER
            return Object.FindObjectsByType<DialogueBox>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
            return Object.FindObjectsOfType<DialogueBox>(true);
#endif
        }
    }
}
#endif
