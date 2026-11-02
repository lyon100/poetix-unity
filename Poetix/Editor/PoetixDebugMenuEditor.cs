#if UNITY_EDITOR
#nullable enable
using UnityEditor;
using UnityEngine;
using PoetixSDK.UI;

namespace PoetixSDK.Editor
{
    /// <summary>
    /// Inspector for a <see cref="PoetixDebugMenu"/> on its own object. On a Dialogue Box the component is hidden and the
    /// box's Debugging section draws the same settings (<see cref="DrawSettings"/>).
    /// </summary>
    [CustomEditor(typeof(PoetixDebugMenu))]
    [CanEditMultipleObjects]
    public class PoetixDebugMenuEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DialogueManagerGUI.WidenLabels();
            var manager = serializedObject.FindProperty("dialogueManager");
            EditorGUILayout.PropertyField(manager, new GUIContent("Dialogue Manager", manager.tooltip));
            DrawSettings(serializedObject);
            serializedObject.ApplyModifiedProperties();
        }

        /// <summary>Open Key, Size and Also in Release Builds, with a warning while release builds are allowed.</summary>
        public static void DrawSettings(SerializedObject menu)
        {
            Draw(menu, "openKey", "Open Key");
            Draw(menu, "uiScale", "Size");
            var release = Draw(menu, "alsoInReleaseBuilds", "Also in Release Builds");
            if (release != null && (release.boolValue || release.hasMultipleDifferentValues))
            {
                EditorGUILayout.HelpBox("Players of a release build can open this menu and change story variables. " +
                                        "Turn this off before releasing the game.", MessageType.Warning);
            }
        }

        private static SerializedProperty? Draw(SerializedObject so, string name, string label)
        {
            var prop = so.FindProperty(name);
            if (prop != null) EditorGUILayout.PropertyField(prop, new GUIContent(label, prop.tooltip));
            return prop;
        }
    }
}
#endif
