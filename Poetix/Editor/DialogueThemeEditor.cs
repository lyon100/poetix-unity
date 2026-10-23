#if UNITY_EDITOR
#nullable enable
using UnityEditor;
using UnityEngine;
using Poetix.UI;
using Poetix.UI.Themes;
using Object = UnityEngine.Object;

namespace Poetix.Editor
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
            ("Panel", new[] { "panel", "panelInner", "panelInnerInset", "contentPadding" }),
            ("Name Plate", new[] { "namePlate", "namePlatePadding", "namePlateOffset" }),
            ("Portrait", new[] { "portraitFrame", "portraitMask", "portraitPadding" }),
            ("Choices", new[]
            {
                "choiceBackground", "choiceHighlightedSprite", "choiceHighlightedColor", "choicePressedSprite", "choicePressedColor",
                "choiceLockedColor", "choiceHighlightedTextColor", "choiceLockedTextColor", "choiceHeight", "choiceSpacing",
                "choiceTextInset", "choiceHighlightScale", "choiceMarkerText", "choiceMarkerSprite", "lockIcon",
            }),
            ("Continue Prompt", new[] { "continueText", "continueSprite", "continueColor", "continueAnimation" }),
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

            serializedObject.ApplyModifiedProperties();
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
                    _preview = DialogueThemePreview.Render(theme, 960, 540);
                }
                if (_preview != null) GUI.DrawTexture(rect, _preview, ScaleMode.ScaleToFit);
                else EditorGUI.HelpBox(rect, "Preview unavailable: the built-in Dialogue Box prefab is missing.", MessageType.None);
            }
            EditorGUILayout.Space(4);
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
            if (theme == null || Application.isPlaying) return;
#if UNITY_6000_6_OR_NEWER
            var boxes = Object.FindObjectsByType<DialogueBox>(FindObjectsInactive.Include);
#elif UNITY_2023_1_OR_NEWER
            var boxes = Object.FindObjectsByType<DialogueBox>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
            var boxes = Object.FindObjectsOfType<DialogueBox>(true);
#endif
            foreach (var box in boxes)
            {
                if (box.ActiveTheme == theme) box.RefreshThemePreview();
            }
        }
    }
}
#endif
