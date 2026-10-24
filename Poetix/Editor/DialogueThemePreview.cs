#if UNITY_EDITOR
#nullable enable
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using PoetixSDK.Core;
using PoetixSDK.Core.Layout;
using PoetixSDK.UI;
using PoetixSDK.UI.Themes;
using Object = UnityEngine.Object;

namespace PoetixSDK.Editor
{
    /// <summary>
    /// Renders the built-in dialogue box with a theme and sample content (a long name, a long line, three choices with
    /// one locked and one highlighted) into a texture, without touching any scene. Used by the theme Inspector.
    /// </summary>
    public static class DialogueThemePreview
    {
        private const string SampleSpeaker = "Archmage Eldrin";
        private const string SampleLine = "The old gate has not opened in a hundred years. If you mean to pass, " +
                                          "you will need more than courage, traveller.";

        private static readonly Color Backdrop = new(0.32f, 0.42f, 0.5f);

        /// <summary>Renders <paramref name="theme"/> at the given size; null when the built-in prefab is missing.</summary>
        /// <param name="layout">Layout preset to show; null keeps the prefab's (Classic).</param>
        /// <param name="layoutSettings">Exact layout settings to show (e.g. a dialogue box's own); wins over <paramref name="layout"/>.</param>
        /// <param name="showChoices">Show sample choices; when false, the line waits with the continue prompt.</param>
        public static Texture2D? Render(DialogueTheme? theme, int width, int height, Sprite? portrait = null, LayoutPreset? layout = null,
            PoetixSDK.UI.Layout.DialogueLayoutSettings? layoutSettings = null, bool showChoices = true)
        {
            var prefab = DialoguePrefabBuilder.LoadBuiltInDialogueBox();
            if (prefab == null) return null;

            // A private preview scene keeps the open scenes untouched.
            var scene = EditorSceneManager.NewPreviewScene();
            RenderTexture? target = null;
            try
            {
                // The canvas is drawn in world space at its 1920x1080 reference size, filling an orthographic camera.
                var cameraObj = new GameObject("PreviewCamera") { hideFlags = HideFlags.HideAndDontSave };
                SceneManager.MoveGameObjectToScene(cameraObj, scene);
                var camera = cameraObj.AddComponent<Camera>();
                camera.enabled = false;
                camera.scene = scene;
                camera.orthographic = true;
                camera.orthographicSize = 540f;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 100f;
                camera.transform.position = new Vector3(0f, 0f, -10f);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Backdrop;
                camera.cullingMask = ~0;

                var instance = Object.Instantiate(prefab);
                instance.hideFlags = HideFlags.HideAndDontSave;
                SceneManager.MoveGameObjectToScene(instance, scene);

                var canvas = instance.GetComponentInChildren<Canvas>(true);
                var scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler != null) scaler.enabled = false;
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.worldCamera = camera;
                var canvasRect = (RectTransform)canvas.transform;
                canvasRect.anchorMin = canvasRect.anchorMax = new Vector2(0.5f, 0.5f);
                canvasRect.pivot = new Vector2(0.5f, 0.5f);
                canvasRect.sizeDelta = new Vector2(1920f, 1080f);
                canvasRect.position = Vector3.zero;
                canvasRect.localScale = Vector3.one;

                var box = instance.GetComponent<DialogueBox>();
                if (layoutSettings != null) JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(layoutSettings), box.Layout);
                else if (layout != null) box.Layout.UsePreset(layout.Value);
                box.ActiveTheme = theme;
                box.ShowPreview(SampleSpeaker, SampleLine, showChoices ? SampleChoices() : new List<SimChoice>(), portrait != null ? portrait : SamplePortrait(), highlightedChoice: 0);

                RefreshLayout(instance, canvas);
                target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
                camera.targetTexture = target;
                camera.aspect = (float)width / height;
                camera.Render();

                var previous = RenderTexture.active;
                RenderTexture.active = target;
                var texture = new Texture2D(width, height, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave };
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                RenderTexture.active = previous;
                camera.targetTexture = null;
                return texture;
            }
            finally
            {
                if (target != null) RenderTexture.ReleaseTemporary(target);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        /// <summary>
        /// Writes PNGs of every built-in theme in its suggested layout to <paramref name="folder"/> (for checking the themes):
        /// <c>Name.png</c> with choices, <c>Name-Line.png</c> with the continue prompt.
        /// </summary>
        public static void SaveBuiltInPreviews(string folder, int width = 1280, int height = 720)
        {
            Directory.CreateDirectory(folder);
            foreach (var theme in DialogueThemeBuilder.LoadBuiltInThemes())
            {
                foreach (bool choices in new[] { true, false })
                {
                    var texture = Render(theme, width, height, null, theme.suggestedLayout, showChoices: choices);
                    if (texture == null) continue;
                    File.WriteAllBytes(Path.Combine(folder, theme.name + (choices ? ".png" : "-Line.png")), texture.EncodeToPNG());
                    Object.DestroyImmediate(texture);
                }
            }
        }

        /// <summary>Writes a PNG of one theme in every layout preset to <paramref name="folder"/> (for checking layouts).</summary>
        public static void SaveLayoutPreviews(string folder, DialogueTheme? theme, int width = 1280, int height = 720)
        {
            Directory.CreateDirectory(folder);
            foreach (LayoutPreset preset in System.Enum.GetValues(typeof(LayoutPreset)))
            {
                if (preset == LayoutPreset.Custom || preset == LayoutPreset.Manual) continue;
                var texture = Render(theme, width, height, null, preset);
                if (texture == null) continue;
                File.WriteAllBytes(Path.Combine(folder, preset + ".png"), texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
            }
        }

        /// <summary>Batch-mode entry point: <c>-executeMethod PoetixSDK.Editor.DialogueThemePreview.SavePreviewsFromCommandLine -previewFolder &lt;dir&gt;</c>.</summary>
        public static void SavePreviewsFromCommandLine()
        {
            var args = System.Environment.GetCommandLineArgs();
            int index = System.Array.IndexOf(args, "-previewFolder");
            string folder = index >= 0 && index + 1 < args.Length ? args[index + 1] : "ThemePreviews";
            SaveBuiltInPreviews(folder);
            Debug.Log($"[Poetix] Saved theme previews to {folder}.");
        }

        private static Sprite? s_samplePortrait;

        // A neutral silhouette (Editor/Icons/preview-portrait.png) so previews show each theme's portrait frame.
        private static Sprite? SamplePortrait()
        {
            if (s_samplePortrait != null) return s_samplePortrait;
            foreach (string guid in AssetDatabase.FindAssets("preview-portrait t:Texture2D"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.Replace('\\', '/').EndsWith("/Editor/Icons/preview-portrait.png")) continue;
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture == null) continue;
                s_samplePortrait = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
                s_samplePortrait.hideFlags = HideFlags.HideAndDontSave;
                return s_samplePortrait;
            }
            return null;
        }

        private static List<SimChoice> SampleChoices() => new()
        {
            new SimChoice { Id = "1", Text = "Show the gatekeeper the silver key." },
            new SimChoice { Id = "2", Text = "Ask about the hundred years." },
            new SimChoice { Id = "3", Text = "Pay the toll of 50 gold.", ConditionEval = new ConditionEval { Result = false, Expression = "gold >= 50" } },
            new SimChoice { Id = "4", Text = "Turn back." },
        };

        private static void RefreshLayout(GameObject root, Canvas canvas)
        {
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(false)) text.ForceMeshUpdate(true, true);
            for (int i = 0; i < 2; i++)
            {
                foreach (var rect in root.GetComponentsInChildren<RectTransform>(false))
                {
                    if (rect.GetComponent<LayoutGroup>() != null || rect.GetComponent<ContentSizeFitter>() != null)
                    {
                        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
                    }
                }
                Canvas.ForceUpdateCanvases();
            }
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(false)) text.ForceMeshUpdate(true, true);
            Canvas.ForceUpdateCanvases();
        }
    }
}
#endif
