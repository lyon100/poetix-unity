#if UNITY_EDITOR
#nullable enable
using UnityEditor;
using UnityEngine;
using PoetixSDK.UI;

namespace PoetixSDK.Editor
{
    /// <summary>
    /// Shows the Poetix badge at the right edge of Hierarchy rows for objects with a Dialogue Box, a Dialogue Starter or a
    /// Dialogue Manager, so the Poetix objects in a scene are easy to spot.
    /// </summary>
    [InitializeOnLoad]
    internal static class PoetixHierarchyIcons
    {
        /// <summary>Asset GUID of the Poetix icon (Editor/Icons/poetix-with-bg.png).</summary>
        public const string BadgeGuid = "403c43e62c287bd4f94c8837812821a5";

        private static Texture2D? s_badge;
        private static bool s_badgeLoaded;

        static PoetixHierarchyIcons()
        {
#if UNITY_6000_5_OR_NEWER
            // Instance ID APIs are compile errors from Unity 6.5.
            EditorApplication.hierarchyWindowItemByEntityIdOnGUI += (entityId, rect) =>
                Draw(EditorUtility.EntityIdToObject(entityId) as GameObject, rect);
#else
            EditorApplication.hierarchyWindowItemOnGUI += (instanceId, rect) =>
            {
#pragma warning disable CS0618 // Deprecated in Unity 6.3 and 6.4 in favor of EntityId
                Draw(EditorUtility.InstanceIDToObject(instanceId) as GameObject, rect);
#pragma warning restore CS0618
            };
#endif
        }

        /// <summary>The badge texture, or null if the package's icon is missing.</summary>
        public static Texture2D? Badge
        {
            get
            {
                if (!s_badgeLoaded)
                {
                    s_badgeLoaded = true;
                    string path = AssetDatabase.GUIDToAssetPath(BadgeGuid);
                    if (!string.IsNullOrEmpty(path)) s_badge = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                }
                return s_badge;
            }
        }

        private static void Draw(GameObject? go, Rect row)
        {
            if (go == null || Event.current.type != EventType.Repaint) return;
            if (go.GetComponent<DialogueBox>() == null && go.GetComponent<DialogueStarter>() == null &&
                go.GetComponent<DialogueManager>() == null)
            {
                return;
            }

            var badge = Badge;
            if (badge == null) return;
            float size = row.height;
            float x = row.xMax - size;
            // Prefab instance roots have an "open prefab" arrow at the right edge; stay clear of it.
            if (PrefabUtility.IsAnyPrefabInstanceRoot(go)) x -= size;
            GUI.DrawTexture(new Rect(x, row.y, size, size), badge, ScaleMode.ScaleToFit);
        }
    }
}
#endif
