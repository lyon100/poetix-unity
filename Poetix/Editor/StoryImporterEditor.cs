#if UNITY_EDITOR
#nullable enable
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace PoetixSDK.Editor
{
    /// <summary>
    /// What selecting a .poetix file shows. A story has no import settings to change, so instead of Unity's default rows
    /// (Script, Asset Postprocessor, Imported Object) this only draws the story itself, through <see cref="StoryAssetEditor"/>.
    /// </summary>
    [CustomEditor(typeof(StoryImporter))]
    internal class StoryImporterEditor : ScriptedImporterEditor
    {
        private UnityEditor.Editor? _storyEditor;

        public override bool showImportedObject => false;

        protected override bool needsApplyRevert => false;

        public override void OnDisable()
        {
            if (_storyEditor != null) DestroyImmediate(_storyEditor);
            base.OnDisable();
        }

        public override void OnInspectorGUI()
        {
            if (!(assetTarget is StoryAsset))
            {
                EditorGUILayout.HelpBox("This story file couldn't be read. The Console has the details.", MessageType.Error);
                return;
            }

            CreateCachedEditor(assetTarget, typeof(StoryAssetEditor), ref _storyEditor);
            _storyEditor!.OnInspectorGUI();
        }
    }
}
#endif
