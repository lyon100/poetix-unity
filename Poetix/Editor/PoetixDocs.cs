#if UNITY_EDITOR
#nullable enable
using UnityEditor;
using UnityEngine;

namespace PoetixSDK.Editor
{
    /// <summary>Opens the Poetix guides on the website, which are the SDK's documentation.</summary>
    internal static class PoetixDocs
    {
        [MenuItem("Tools/Poetix/Documentation", false, 20)]
        private static void OpenGuide() => Application.OpenURL(PoetixDocsUrls.Quickstart);

        public static void OpenCustomUiGuide() => Application.OpenURL(PoetixDocsUrls.CustomUi);
    }
}
#endif
