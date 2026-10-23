#if UNITY_EDITOR
#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using Poetix.UI.Themes;
using Object = UnityEngine.Object;

namespace Poetix.Editor
{
    /// <summary>
    /// Single source of truth for the built-in themes. Sets the import settings of their sprites, creates their font
    /// assets, and writes the four theme assets from code into <c>Runtime/UI/Themes/BuiltIn</c>. Existing assets are
    /// overwritten in place, so their GUIDs and every reference to them are kept. For SDK maintainers.
    /// </summary>
    public static class DialogueThemeBuilder
    {
        /// <summary>Folder (and asset name) of each built-in theme, in the order they are listed.</summary>
        public static readonly string[] BuiltInThemeFolders = { "ModernMinimal", "FantasyParchment", "RetroPixel", "HighContrast" };

        /// <summary>The theme new dialogue boxes start with.</summary>
        public const string DefaultThemeFolder = "ModernMinimal";

        private const string BuiltInFolderMarker = "/Runtime/UI/Themes/BuiltIn/";

        // Sprites: (path below BuiltIn, 9-slice border in pixels, pixel art).
        private static readonly (string Path, int Border, bool Pixel)[] Sprites =
        {
            ("Shared/Sprites/Lock.png", 0, false),
            ("Shared/Sprites/GradientUp.png", 0, false),
            ("ModernMinimal/Sprites/RoundedPanel.png", 22, false),
            ("ModernMinimal/Sprites/RoundedButton.png", 14, false),
            ("ModernMinimal/Sprites/Pill.png", 23, false),
            ("ModernMinimal/Sprites/CircleMask.png", 0, false),
            ("ModernMinimal/Sprites/CircleRing.png", 0, false),
            ("ModernMinimal/Sprites/Chevron.png", 0, false),
            ("HighContrast/Sprites/Border.png", 16, false),
            ("HighContrast/Sprites/ButtonOutlined.png", 16, false),
            ("HighContrast/Sprites/ButtonSolid.png", 16, false),
            ("HighContrast/Sprites/Triangle.png", 0, false),
            ("HighContrast/Sprites/TriangleDown.png", 0, false),
            ("RetroPixel/Sprites/PixelBox.png", 3, true),
            ("RetroPixel/Sprites/PixelCursor.png", 0, true),
            ("RetroPixel/Sprites/PixelArrowDown.png", 0, true),
            ("FantasyParchment/Sprites/WoodPanel.png", 14, true),
            ("FantasyParchment/Sprites/Parchment.png", 12, true),
            ("FantasyParchment/Sprites/WoodPlaque.png", 10, true),
            ("FantasyParchment/Sprites/ParchmentButton.png", 10, true),
            ("FantasyParchment/Sprites/ParchmentButtonPressed.png", 10, true),
            ("FantasyParchment/Sprites/WoodButton.png", 10, true),
            ("FantasyParchment/Sprites/ArrowBrown.png", 0, true),
            ("FantasyParchment/Sprites/ArrowBeige.png", 0, true),
        };

        /// <summary>Loads a built-in theme by folder name, or null when the themes have not been built.</summary>
        public static DialogueTheme? LoadBuiltInTheme(string folder) =>
            AssetDatabase.LoadAssetAtPath<DialogueTheme>($"{GetBuiltInFolder()}/{folder}/{folder}.asset");

        /// <summary>The built-in themes in display order (missing ones are skipped).</summary>
        public static List<DialogueTheme> LoadBuiltInThemes()
        {
            var themes = new List<DialogueTheme>();
            foreach (string folder in BuiltInThemeFolders)
            {
                var theme = LoadBuiltInTheme(folder);
                if (theme != null) themes.Add(theme);
            }
            return themes;
        }

        /// <summary>True for the themes that ship with the package (edit a copy made with Customize instead).</summary>
        public static bool IsBuiltIn(Object? theme)
        {
            if (theme == null) return false;
            return AssetDatabase.GetAssetPath(theme).Replace('\\', '/').Contains(BuiltInFolderMarker);
        }

        /// <summary>
        /// Copies a theme into <c>Assets/Poetix/Themes</c> so it can be edited. The copy keeps using the original's fonts,
        /// sprites and sounds until they are replaced.
        /// </summary>
        public static DialogueTheme? CreateEditableCopy(DialogueTheme theme)
        {
            const string folder = "Assets/Poetix/Themes";
            if (!AssetDatabase.IsValidFolder("Assets/Poetix")) AssetDatabase.CreateFolder("Assets", "Poetix");
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Poetix", "Themes");
            string name = string.IsNullOrWhiteSpace(theme.themeName) ? theme.name : theme.themeName;
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{name}.asset");

            var copy = Object.Instantiate(theme);
            copy.themeName = name.EndsWith("(Custom)", StringComparison.Ordinal) ? name : name + " (Custom)";
            AssetDatabase.CreateAsset(copy, path);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<DialogueTheme>(path);
        }

        [MenuItem("Tools/Poetix/Developer/Rebuild Built-in Themes", false, 201)]
        public static void RebuildBuiltInThemes()
        {
            string root = GetBuiltInFolder();
            AssetDatabase.Refresh();
            ConfigureSprites(root);
            ConfigureSounds(root);
            var fonts = EnsureFontAssets(root);

            Sprite? S(string path) => AssetDatabase.LoadAssetAtPath<Sprite>($"{root}/{path}");
            AudioClip? A(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{root}/{path}");
            TMP_FontAsset? F(string name) => fonts.TryGetValue(name, out var font) ? font : null;

            var themes = new Dictionary<string, DialogueTheme>
            {
                ["ModernMinimal"] = ModernMinimal(S, A, F),
                ["FantasyParchment"] = FantasyParchment(S, A, F),
                ["RetroPixel"] = RetroPixel(S, A, F),
                ["HighContrast"] = HighContrast(S, A, F),
            };

            foreach (var pair in themes)
            {
                string path = $"{root}/{pair.Key}/{pair.Key}.asset";
                pair.Value.name = pair.Key;
                var existing = AssetDatabase.LoadAssetAtPath<DialogueTheme>(path);
                if (existing != null)
                {
                    EditorUtility.CopySerialized(pair.Value, existing);
                    existing.name = pair.Key;
                    EditorUtility.SetDirty(existing);
                    Object.DestroyImmediate(pair.Value);
                }
                else
                {
                    AssetDatabase.CreateAsset(pair.Value, path);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Poetix] Rebuilt built-in themes in {root}.");
        }

        // ---------------------------------------------------------------- Theme definitions

        private static Color Rgb(float r, float g, float b, float a = 1f) => new(r, g, b, a);

        private static DialogueTheme ModernMinimal(Func<string, Sprite?> s, Func<string, AudioClip?> a, Func<string, TMP_FontAsset?> f)
        {
            var accent = Rgb(0.36f, 0.55f, 1f);
            var t = ScriptableObject.CreateInstance<DialogueTheme>();
            t.themeName = "Modern Minimal";
            t.description = "Dark, rounded and calm, with a soft gradient behind the box. Fits most games.";
            t.speakerName = new ThemeTextStyle { font = f("Inter_18pt-SemiBold"), color = Color.white, size = 0.85f };
            t.body = new ThemeTextStyle { font = f("Inter_18pt-Regular"), color = Rgb(0.88f, 0.9f, 0.93f), size = 1.05f };
            t.choiceText = new ThemeTextStyle { font = f("Inter_18pt-Regular"), color = Rgb(0.9f, 0.92f, 0.95f), size = 1f };
            t.panel = new ThemeImageStyle(s("ModernMinimal/Sprites/RoundedPanel.png"), Rgb(0.07f, 0.08f, 0.10f, 0.92f));
            t.panelInner = new ThemeImageStyle(null, Color.clear);
            t.contentPadding = new ThemePadding(24, 24, 20, 20);
            t.namePlate = new ThemeImageStyle(s("ModernMinimal/Sprites/Pill.png"), accent);
            t.namePlatePadding = new ThemePadding(16, 16, 4, 6);
            t.portraitFrame = new ThemeImageStyle(s("ModernMinimal/Sprites/CircleMask.png"), accent);
            t.portraitMask = s("ModernMinimal/Sprites/CircleMask.png");
            t.portraitPadding = 6f;
            t.choiceBackground = new ThemeImageStyle(s("ModernMinimal/Sprites/RoundedButton.png"), Rgb(0.12f, 0.14f, 0.18f, 0.95f));
            t.choiceHighlightedColor = accent;
            t.choicePressedColor = Rgb(0.28f, 0.45f, 0.9f);
            t.choiceLockedColor = Rgb(0.12f, 0.13f, 0.16f, 0.6f);
            t.choiceHighlightedTextColor = Color.white;
            t.choiceLockedTextColor = Rgb(0.5f, 0.52f, 0.56f);
            t.choiceHeight = 46f;
            t.choiceSpacing = 8f;
            t.choiceTextInset = 20f;
            t.choiceHighlightScale = 1.03f;
            t.lockIcon = s("Shared/Sprites/Lock.png");
            t.continueSprite = s("ModernMinimal/Sprites/Chevron.png");
            t.continueColor = Rgb(0.36f, 0.55f, 1f, 0.9f);
            t.continueAnimation = ContinuePromptAnimation.Bounce;
            t.dimmer = new ThemeImageStyle(s("Shared/Sprites/GradientUp.png"), Rgb(0f, 0f, 0f, 0.55f));
            t.openAnimation = DialogueOpenAnimation.SlideUp;
            t.openDuration = 0.22f;
            t.closeDuration = 0.15f;
            t.choiceStagger = 0.05f;
            SetSounds(t, a, "ModernMinimal", ".ogg", 0.06f);
            return t;
        }

        private static DialogueTheme FantasyParchment(Func<string, Sprite?> s, Func<string, AudioClip?> a, Func<string, TMP_FontAsset?> f)
        {
            var ink = Rgb(0.23f, 0.15f, 0.08f);
            var cream = Rgb(0.98f, 0.93f, 0.80f);
            var t = ScriptableObject.CreateInstance<DialogueTheme>();
            t.themeName = "Fantasy Parchment";
            t.description = "Warm parchment in a wooden frame, with a carved name plaque. For fantasy and RPG stories.";
            t.speakerName = new ThemeTextStyle { font = f("Cinzel-Bold"), color = cream, size = 0.85f, characterSpacing = 2f };
            t.body = new ThemeTextStyle { font = f("Alegreya-Regular"), color = ink, size = 1.15f };
            t.choiceText = new ThemeTextStyle { font = f("Alegreya-Regular"), color = ink, size = 1.1f };
            t.panel = new ThemeImageStyle(s("FantasyParchment/Sprites/WoodPanel.png"), Color.white, 2f);
            t.panelInner = new ThemeImageStyle(s("FantasyParchment/Sprites/Parchment.png"), Color.white, 2f);
            t.panelInnerInset = new ThemePadding(20, 20, 20, 20);
            t.contentPadding = new ThemePadding(36, 32, 28, 26);
            t.namePlate = new ThemeImageStyle(s("FantasyParchment/Sprites/WoodPlaque.png"), Color.white, 2f);
            t.namePlatePadding = new ThemePadding(22, 22, 8, 10);
            t.namePlateOffset = new Vector2(0f, 40f);
            t.portraitFrame = new ThemeImageStyle(s("FantasyParchment/Sprites/WoodPanel.png"), Color.white, 1.5f);
            t.portraitMask = null;
            t.portraitPadding = 14f;
            t.choiceBackground = new ThemeImageStyle(s("FantasyParchment/Sprites/ParchmentButton.png"), Color.white, 2f);
            t.choiceHighlightedSprite = s("FantasyParchment/Sprites/WoodButton.png");
            t.choiceHighlightedColor = Color.white;
            t.choicePressedSprite = s("FantasyParchment/Sprites/WoodButton.png");
            t.choicePressedColor = Rgb(0.85f, 0.85f, 0.85f);
            t.choiceLockedColor = Rgb(1f, 1f, 1f, 0.55f);
            t.choiceHighlightedTextColor = cream;
            t.choiceLockedTextColor = Rgb(0.45f, 0.38f, 0.3f);
            t.choiceHeight = 48f;
            t.choiceSpacing = 6f;
            t.choiceTextInset = 40f;
            t.choiceHighlightScale = 1f;
            t.choiceMarkerSprite = s("FantasyParchment/Sprites/ArrowBeige.png");
            t.lockIcon = s("Shared/Sprites/Lock.png");
            t.continueSprite = s("FantasyParchment/Sprites/ArrowBrown.png");
            t.continueColor = Color.white;
            t.continueAnimation = ContinuePromptAnimation.Pulse;
            t.dimmer = new ThemeImageStyle(s("Shared/Sprites/GradientUp.png"), Rgb(0.1f, 0.05f, 0f, 0.5f));
            t.openAnimation = DialogueOpenAnimation.Fade;
            t.openDuration = 0.3f;
            t.closeDuration = 0.2f;
            t.choiceStagger = 0.06f;
            SetSounds(t, a, "FantasyParchment", ".ogg", 0.1f);
            return t;
        }

        private static DialogueTheme RetroPixel(Func<string, Sprite?> s, Func<string, AudioClip?> a, Func<string, TMP_FontAsset?> f)
        {
            var gold = Rgb(1f, 0.85f, 0.25f);
            var t = ScriptableObject.CreateInstance<DialogueTheme>();
            t.themeName = "Retro Pixel";
            t.description = "A classic RPG text box: pixel font, white pixel border, blinking cursor and 8-bit sounds.";
            t.speakerName = new ThemeTextStyle { font = f("PixelifySans-SemiBold"), color = gold, size = 0.9f };
            t.body = new ThemeTextStyle { font = f("PixelifySans-Regular"), color = Color.white, size = 1.1f };
            t.choiceText = new ThemeTextStyle { font = f("PixelifySans-Regular"), color = Color.white, size = 1.1f };
            t.panel = new ThemeImageStyle(s("RetroPixel/Sprites/PixelBox.png"), Color.white, 4f);
            t.panelInner = new ThemeImageStyle(null, Color.clear);
            t.contentPadding = new ThemePadding(28, 28, 22, 22);
            t.namePlate = new ThemeImageStyle(s("RetroPixel/Sprites/PixelBox.png"), Color.white, 3f);
            t.namePlatePadding = new ThemePadding(16, 16, 8, 10);
            t.namePlateOffset = new Vector2(0f, 42f);
            t.portraitFrame = new ThemeImageStyle(s("RetroPixel/Sprites/PixelBox.png"), Color.white, 3f);
            t.portraitMask = null;
            t.portraitPadding = 12f;
            t.choiceBackground = new ThemeImageStyle(s("RetroPixel/Sprites/PixelBox.png"), Color.white, 3f);
            t.choiceHighlightedColor = Color.white;
            t.choicePressedColor = Rgb(0.8f, 0.8f, 0.8f);
            t.choiceLockedColor = Rgb(0.7f, 0.7f, 0.7f);
            t.choiceHighlightedTextColor = gold;
            t.choiceLockedTextColor = Rgb(0.55f, 0.55f, 0.65f);
            t.choiceHeight = 44f;
            t.choiceSpacing = 4f;
            t.choiceTextInset = 40f;
            t.choiceHighlightScale = 1f;
            t.choiceMarkerSprite = s("RetroPixel/Sprites/PixelCursor.png");
            t.lockIcon = s("Shared/Sprites/Lock.png");
            t.continueSprite = s("RetroPixel/Sprites/PixelArrowDown.png");
            t.continueColor = Color.white;
            t.continueAnimation = ContinuePromptAnimation.Blink;
            t.dimmer = new ThemeImageStyle(null, Color.clear);
            t.openAnimation = DialogueOpenAnimation.None;
            t.openDuration = 0f;
            t.closeDuration = 0f;
            t.choiceStagger = 0f;
            SetSounds(t, a, "RetroPixel", ".wav", 0f);
            return t;
        }

        private static DialogueTheme HighContrast(Func<string, Sprite?> s, Func<string, AudioClip?> a, Func<string, TMP_FontAsset?> f)
        {
            var yellow = Rgb(1f, 0.84f, 0f);
            var t = ScriptableObject.CreateInstance<DialogueTheme>();
            t.themeName = "High Contrast";
            t.description = "Maximum readability: solid black, bold borders, large clear type (Atkinson Hyperlegible) and no motion.";
            t.speakerName = new ThemeTextStyle { font = f("AtkinsonHyperlegible-Bold"), color = yellow, size = 1f };
            t.body = new ThemeTextStyle { font = f("AtkinsonHyperlegible-Regular"), color = Color.white, size = 1.2f };
            t.choiceText = new ThemeTextStyle { font = f("AtkinsonHyperlegible-Regular"), color = Color.white, size = 1.2f };
            t.panel = new ThemeImageStyle(s("HighContrast/Sprites/ButtonSolid.png"), Color.black);
            t.panelInner = new ThemeImageStyle(s("HighContrast/Sprites/Border.png"), yellow);
            t.panelInnerInset = new ThemePadding(0, 0, 0, 0);
            t.contentPadding = new ThemePadding(26, 26, 20, 20);
            t.namePlate = new ThemeImageStyle(null, Color.clear);
            t.portraitFrame = new ThemeImageStyle(s("HighContrast/Sprites/ButtonOutlined.png"), Color.white);
            t.portraitPadding = 8f;
            t.choiceBackground = new ThemeImageStyle(s("HighContrast/Sprites/ButtonOutlined.png"), Color.white);
            t.choiceHighlightedSprite = s("HighContrast/Sprites/ButtonSolid.png");
            t.choiceHighlightedColor = yellow;
            t.choicePressedSprite = s("HighContrast/Sprites/ButtonSolid.png");
            t.choicePressedColor = Rgb(1f, 0.95f, 0.5f);
            t.choiceLockedColor = Rgb(0.5f, 0.5f, 0.5f);
            t.choiceHighlightedTextColor = Color.black;
            t.choiceLockedTextColor = Rgb(0.75f, 0.75f, 0.75f);
            t.choiceHeight = 54f;
            t.choiceSpacing = 10f;
            t.choiceTextInset = 44f;
            t.choiceHighlightScale = 1f;
            t.choiceMarkerSprite = s("HighContrast/Sprites/Triangle.png");
            t.lockIcon = s("Shared/Sprites/Lock.png");
            t.continueSprite = s("HighContrast/Sprites/TriangleDown.png");
            t.continueColor = yellow;
            t.continueAnimation = ContinuePromptAnimation.None;
            t.dimmer = new ThemeImageStyle(s("Shared/Sprites/GradientUp.png"), Rgb(0f, 0f, 0f, 0.75f));
            t.openAnimation = DialogueOpenAnimation.None;
            t.openDuration = 0f;
            t.closeDuration = 0f;
            t.choiceStagger = 0f;
            SetSounds(t, a, "HighContrast", ".ogg", 0f);
            return t;
        }

        private static void SetSounds(DialogueTheme t, Func<string, AudioClip?> a, string folder, string extension, float pitchVariation)
        {
            t.openSound = a($"{folder}/Sounds/Open{extension}");
            t.closeSound = a($"{folder}/Sounds/Close{extension}");
            t.nextLineSound = a($"{folder}/Sounds/Next{extension}");
            t.choiceHoverSound = a($"{folder}/Sounds/Hover{extension}");
            t.choiceSelectSound = a($"{folder}/Sounds/Select{extension}");
            t.typingSound = a($"{folder}/Sounds/Blip{extension}");
            t.typingPitchVariation = pitchVariation;
        }

        // ---------------------------------------------------------------- Import settings and fonts

        private static void ConfigureSprites(string root)
        {
            foreach (var (path, border, pixel) in Sprites)
            {
                string assetPath = $"{root}/{path}";
                if (!(AssetImporter.GetAtPath(assetPath) is TextureImporter importer))
                {
                    Debug.LogWarning($"[Poetix] Missing theme sprite {assetPath}.");
                    continue;
                }
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = pixel ? FilterMode.Point : FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.spriteBorder = new Vector4(border, border, border, border);
                importer.SaveAndReimport();
            }
        }

        private static void ConfigureSounds(string root)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { root }))
            {
                if (!(AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) is AudioImporter importer)) continue;
                importer.forceToMono = true;
                importer.loadInBackground = false;
                var settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }

        /// <summary>
        /// Creates a dynamic TMP font asset next to every font file that has none. Dynamic assets start empty and add
        /// letters when text needs them, so the package stays small and any language's characters work.
        /// </summary>
        private static Dictionary<string, TMP_FontAsset> EnsureFontAssets(string root)
        {
            var fonts = new Dictionary<string, TMP_FontAsset>();
            foreach (string guid in AssetDatabase.FindAssets("t:Font", new[] { $"{root}/Fonts" }))
            {
                string fontPath = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(fontPath);
                string assetPath = $"{Path.GetDirectoryName(fontPath)!.Replace('\\', '/')}/{name} SDF.asset";

                var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
                if (fontAsset == null)
                {
                    var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
                    // 48 px sampling on a 512 atlas is enough for dialogue text up to about 48 px; more atlases are added when full.
                    fontAsset = TMP_FontAsset.CreateFontAsset(font, 48, 5, GlyphRenderMode.SDFAA, 512, 512, AtlasPopulationMode.Dynamic, true);
                    if (fontAsset == null)
                    {
                        Debug.LogWarning($"[Poetix] Could not create a font asset for {fontPath}.");
                        continue;
                    }
                    fontAsset.name = $"{name} SDF";
                    AssetDatabase.CreateAsset(fontAsset, assetPath);
                    fontAsset.atlasTextures[0].name = $"{name} Atlas";
                    AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
                    fontAsset.material.name = $"{name} Material";
                    AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
                    EditorUtility.SetDirty(fontAsset);
                }
                else
                {
                    // Letters added while previewing are dropped, so the package files stay unchanged.
                    fontAsset.ClearFontAssetData(true);
                }
                fonts[name] = fontAsset;
            }
            AssetDatabase.SaveAssets();
            return fonts;
        }

        /// <summary>
        /// Empties the built-in fonts' atlases. Dynamic fonts add letters while text is shown in the editor (e.g. theme
        /// previews); clearing keeps the package files small and unchanged.
        /// </summary>
        [MenuItem("Tools/Poetix/Developer/Clear Built-in Font Atlases", false, 202)]
        public static void ClearFontAtlases()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { $"{GetBuiltInFolder()}/Fonts" }))
            {
                var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (fontAsset == null) continue;
                fontAsset.ClearFontAssetData(true);
                EditorUtility.SetDirty(fontAsset);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Folder holding the built-in themes, resolved from this script so any install location works.</summary>
        public static string GetBuiltInFolder()
        {
            foreach (string guid in AssetDatabase.FindAssets($"{nameof(DialogueThemeBuilder)} t:MonoScript"))
            {
                string scriptPath = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(scriptPath) != nameof(DialogueThemeBuilder)) continue;
                // <package>/Editor/DialogueThemeBuilder.cs -> <package>/Runtime/UI/Themes/BuiltIn
                string packageRoot = Path.GetDirectoryName(Path.GetDirectoryName(scriptPath))!.Replace('\\', '/');
                return $"{packageRoot}/Runtime/UI/Themes/BuiltIn";
            }
            return "Packages/com.poetix.sdk/Runtime/UI/Themes/BuiltIn";
        }
    }
}
#endif
