#if UNITY_EDITOR
#nullable enable
using System;
using UnityEditor;
using UnityEngine;

namespace PoetixSDK.Editor
{
    /// <summary>Opens the guide that ships with the SDK. It works offline and matches the installed version.</summary>
    internal static class PoetixDocs
    {
        private const string CustomUiHeading = "### Building Your Own Dialogue UI";

        [MenuItem("Tools/Poetix/Documentation", false, 20)]
        private static void OpenGuide() => Open(null);

        public static void OpenCustomUiGuide() => Open(CustomUiHeading);

        /// <summary>The guide's path, found next to this script because the SDK can be a package or a folder in Assets.</summary>
        internal static string? GuidePath()
        {
            foreach (string guid in AssetDatabase.FindAssets($"{nameof(PoetixDocs)} t:MonoScript"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                const string suffix = "/Editor/" + nameof(PoetixDocs) + ".cs";
                if (path.EndsWith(suffix, StringComparison.Ordinal))
                {
                    return path.Substring(0, path.Length - suffix.Length) + "/QUICKSTART.md";
                }
            }
            return null;
        }

        /// <summary>The 1-based line of a heading, or -1 when the text doesn't have it.</summary>
        internal static int FindLine(string text, string heading)
        {
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].TrimEnd() == heading) return i + 1;
            }
            return -1;
        }

        internal static int CustomUiLine(string text) => FindLine(text, CustomUiHeading);

        private static void Open(string? heading)
        {
            string? path = GuidePath();
            var guide = path != null ? AssetDatabase.LoadAssetAtPath<TextAsset>(path) : null;
            if (guide == null)
            {
                Debug.LogWarning("[Poetix] Couldn't find QUICKSTART.md in the Poetix SDK folder.");
                return;
            }
            AssetDatabase.OpenAsset(guide, heading != null ? FindLine(guide.text, heading) : -1);
        }
    }
}
#endif
