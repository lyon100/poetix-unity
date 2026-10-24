#if UNITY_EDITOR
#nullable enable
using TMPro;
using UnityEditor;
using UnityEngine;

namespace PoetixSDK.Editor
{
    /// <summary>
    /// Detects and imports TextMesh Pro Essential Resources (default font and settings). Without them the dialogue
    /// box renders no text, and TMP only asks for them once Play Mode is running, when importing is not possible.
    /// </summary>
    public static class TmpEssentials
    {
        private static bool? _cachedInstalled;

        static TmpEssentials()
        {
            EditorApplication.projectChanged += () => _cachedInstalled = null;
        }

        /// <summary>Returns true if a TMP Settings asset exists in the project.</summary>
        public static bool IsInstalled
        {
            get
            {
                _cachedInstalled ??= AssetDatabase.FindAssets("t:TMP_Settings").Length > 0;
                return _cachedInstalled.Value;
            }
        }

        /// <summary>
        /// Imports TMP Essential Resources if they are missing. The import finishes shortly after this call returns;
        /// UI placed meanwhile picks up the default font automatically because TMP's font asset GUID is fixed.
        /// </summary>
        /// <returns>True if an import was started.</returns>
        public static bool ImportIfMissing()
        {
            if (IsInstalled) return false;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[Poetix] TextMesh Pro Essential Resources are missing. Exit Play Mode and use " +
                                 "Window > TextMeshPro > Import TMP Essential Resources.");
                return false;
            }

            Debug.Log("[Poetix] Importing TextMesh Pro Essential Resources, which the dialogue UI needs to display text.");
            TMP_PackageResourceImporter.ImportResources(importEssentials: true, importExamples: false, interactive: false);
            _cachedInstalled = null;
            return true;
        }
    }
}
#endif
