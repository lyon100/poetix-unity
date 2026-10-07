#if UNITY_EDITOR
#nullable enable
using UnityEditor;
using UnityEngine;
using Poetix.UI;
using Poetix.UI.Themes;

namespace Poetix.Editor
{
    /// <summary>
    /// Custom Inspector for <see cref="StandardDialogueUI"/> components.
    /// Provides 1-click visual theme preset preview and application directly from the inspector.
    /// </summary>
    [CustomEditor(typeof(StandardDialogueUI), true)]
    [CanEditMultipleObjects]
    public class StandardDialogueUIEditor : UnityEditor.Editor
    {
        private enum ThemePresetOption
        {
            ModernMinimal,
            FantasyParchment,
            Retro8Bit,
            CyberGold,
            CleanMinimalWhite
        }

        private ThemePresetOption _selectedPreset = ThemePresetOption.ModernMinimal;

        public override void OnInspectorGUI()
        {
            // Draw default StandardDialogueUI fields
            DrawDefaultInspector();

            EditorGUILayout.Space(12);

            // --- Quick Theme Preset Applicator ---
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Theme Preset Quick-Apply", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Preview or swap visual themes across fonts, window frames, choice buttons, and continue indicator.", EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space(4);

            _selectedPreset = (ThemePresetOption)EditorGUILayout.EnumPopup("Preset", _selectedPreset);

            EditorGUILayout.Space(4);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Apply Theme Preset", GUILayout.Height(28)))
            {
                ApplyPresetToTargets(_selectedPreset);
            }
            if (GUILayout.Button("Generate Preset Assets...", GUILayout.Height(28), GUILayout.Width(170)))
            {
                DialogueCanvasCreator.CreateThemePresetAssets();
                ApplyPresetToTargets(_selectedPreset);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void ApplyPresetToTargets(ThemePresetOption preset)
        {
            string assetName = preset switch
            {
                ThemePresetOption.ModernMinimal => "ModernMinimal",
                ThemePresetOption.FantasyParchment => "FantasyParchment",
                ThemePresetOption.Retro8Bit => "Retro8Bit",
                ThemePresetOption.CyberGold => "CyberGold",
                ThemePresetOption.CleanMinimalWhite => "CleanMinimalWhite",
                _ => "ModernMinimal"
            };

            DialogueTheme? theme = null;
            string[] guids = AssetDatabase.FindAssets($"{assetName} t:DialogueTheme");
            if (guids != null && guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                theme = AssetDatabase.LoadAssetAtPath<DialogueTheme>(path);
            }

            if (theme == null)
            {
                theme = preset switch
                {
                    ThemePresetOption.ModernMinimal => DialogueTheme.CreateModernMinimal(),
                    ThemePresetOption.FantasyParchment => DialogueTheme.CreateFantasyParchment(),
                    ThemePresetOption.Retro8Bit => DialogueTheme.CreateRetro8Bit(),
                    ThemePresetOption.CyberGold => DialogueTheme.CreateCyberGold(),
                    ThemePresetOption.CleanMinimalWhite => DialogueTheme.CreateMinimalWhite(),
                    _ => DialogueTheme.CreateModernMinimal()
                };
            }

            foreach (var targetObj in targets)
            {
                if (targetObj is StandardDialogueUI ui)
                {
                    Undo.RegisterFullObjectHierarchyUndo(ui.gameObject, $"Apply Theme Preset {preset}");
                    ui.ActiveTheme = theme;
                    EditorUtility.SetDirty(ui);
                    EditorUtility.SetDirty(ui.gameObject);
                    if (!Application.isPlaying && ui.gameObject.scene.IsValid())
                    {
                        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
                    }
                }
            }
        }
    }
}
#endif
