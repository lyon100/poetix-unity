#if UNITY_EDITOR
#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using PoetixSDK.UI.Themes;
using Object = UnityEngine.Object;

namespace PoetixSDK.Editor
{
    /// <summary>
    /// Single source of truth for the built-in themes. Sets the import settings of their sprites and sounds, and writes
    /// the four theme assets from code into <c>Runtime/UI/Themes/BuiltIn</c>. Themes reference font files; their
    /// TextMesh Pro font assets are made in memory when a theme is applied (<see cref="ThemeFonts"/>). Existing assets are
    /// overwritten in place, so their GUIDs and every reference to them are kept. For SDK maintainers.
    /// </summary>
    public static class DialogueThemeBuilder
    {
        /// <summary>Folder (and asset name) of each built-in theme, in the order they are listed.</summary>
        public static readonly string[] BuiltInThemeFolders =
        {
            "ModernMinimal", "FantasyParchment", "RetroPixel", "SciFiHud", "ComicPop", "HighContrast",
        };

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
            ("FantasyParchment/Sprites/FramePanel.png", 16, false),
            ("FantasyParchment/Sprites/ParchmentPanel.png", 14, false),
            ("FantasyParchment/Sprites/Ribbon.png", 30, false),
            ("FantasyParchment/Sprites/Rivet.png", 0, false),
            ("FantasyParchment/Sprites/ArchFrame.png", 0, false),
            ("FantasyParchment/Sprites/ArchMask.png", 0, false),
            ("FantasyParchment/Sprites/Diamond.png", 0, false),
            ("FantasyParchment/Sprites/ChoiceCream.png", 8, false),
            ("FantasyParchment/Sprites/ChoiceCreamLit.png", 8, false),
            ("FantasyParchment/Sprites/ChoiceCreamLocked.png", 8, false),
            ("FantasyParchment/Sprites/WaxSeal.png", 0, false),
            ("FantasyParchment/Sprites/SealChevron.png", 0, false),
            ("RetroPixel/Sprites/RoundBox.png", 4, true),
            ("RetroPixel/Sprites/PixelFrame.png", 3, true),
            ("ModernMinimal/Sprites/ChevronRight.png", 0, false),
            ("ModernMinimal/Sprites/KeyCap.png", 10, false),
            ("HighContrast/Sprites/BadgeSquare.png", 8, false),
            ("HighContrast/Sprites/BadgeSolid.png", 8, false),
            ("SciFiHud/Sprites/HudPanel.png", 22, false),
            ("SciFiHud/Sprites/HudChoice.png", 12, false),
            ("SciFiHud/Sprites/HudChoiceLit.png", 12, false),
            ("SciFiHud/Sprites/HudChoiceLocked.png", 12, false),
            ("SciFiHud/Sprites/HudPortrait.png", 16, false),
            ("SciFiHud/Sprites/HudTab.png", 8, false),
            ("SciFiHud/Sprites/Stripes.png", 0, false),
            ("SciFiHud/Sprites/Brackets.png", 20, false),
            ("SciFiHud/Sprites/Square.png", 4, false),
            ("SciFiHud/Sprites/KeyBox.png", 6, false),
            ("SciFiHud/Sprites/ChevronRight.png", 0, false),
            ("SciFiHud/Sprites/ChevronDown.png", 0, false),
            ("SciFiHud/Sprites/Grid.png", 0, false),
            ("ComicPop/Sprites/ComicPanel.png", 20, false),
            ("ComicPop/Sprites/ComicChoice.png", 8, false),
            ("ComicPop/Sprites/ComicChoiceLit.png", 8, false),
            ("ComicPop/Sprites/ComicChoiceLocked.png", 8, false),
            ("ComicPop/Sprites/ComicBanner.png", 8, false),
            ("ComicPop/Sprites/ComicFrame.png", 10, false),
            ("ComicPop/Sprites/CircleBadge.png", 0, false),
            ("ComicPop/Sprites/Disc.png", 0, false),
            ("ComicPop/Sprites/Arrow.png", 0, false),
            ("ComicPop/Sprites/Halftone.png", 0, false),
            // Style library: extra pieces to mix into custom themes.
            ("Library/Panels/SharpPanel.png", 4, false),
            ("Library/Panels/OutlinePanel.png", 12, false),
            ("Library/Panels/DoubleBorder.png", 12, false),
            ("Library/Panels/ChamferPanel.png", 18, false),
            ("Library/Panels/SoftPanel.png", 38, false),
            ("Library/Panels/PixelBevel.png", 6, true),
            ("Library/NamePlates/Tab.png", 16, false),
            ("Library/NamePlates/Underline.png", 5, false),
            ("Library/Portraits/RoundedSquare.png", 0, false),
            ("Library/Portraits/Hexagon.png", 0, false),
            ("Library/Markers/Dot.png", 0, false),
            ("Library/Markers/Arrow.png", 0, false),
            ("Library/Markers/HandCursor.png", 0, true),
            ("Library/Markers/SwordCursor.png", 0, true),
            ("Library/ContinuePrompts/ArrowDown.png", 0, false),
            ("Library/ContinuePrompts/ThreeDots.png", 0, false),
            ("Library/Dimmers/Vignette.png", 0, false),
            ("Library/Dimmers/Letterbox.png", 0, true),
        };

        // Sprites whose 9-slice border differs per side (left, bottom, right, top).
        private static readonly Dictionary<string, Vector4> SideBorders = new()
        {
            ["FantasyParchment/Sprites/Ribbon.png"] = new Vector4(30, 12, 30, 12),
            ["SciFiHud/Sprites/HudTab.png"] = new Vector4(8, 8, 22, 8),
        };

        // Pattern sprites drawn tiled (ThemeImageStyle.tiled); their textures repeat instead of clamping.
        private static readonly HashSet<string> PatternSprites = new()
        {
            "SciFiHud/Sprites/Grid.png", "ComicPop/Sprites/Halftone.png",
        };

        /// <summary>The style library folder: extra sprites and sounds to mix into custom themes.</summary>
        public static string GetLibraryFolder() => $"{GetBuiltInFolder()}/Library";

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

        /// <summary>
        /// Regenerates the built-in themes. For SDK maintainers, run in batch mode with -executeMethod; it has no menu
        /// item so users never see it.
        /// </summary>
        public static void RebuildBuiltInThemes()
        {
            string root = GetBuiltInFolder();
            AssetDatabase.Refresh();
            ConfigureSprites(root);
            ConfigureSounds(root);

            Sprite? S(string path) => AssetDatabase.LoadAssetAtPath<Sprite>($"{root}/{path}");
            AudioClip? A(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{root}/{path}");
            Font? F(string file) => AssetDatabase.LoadAssetAtPath<Font>($"{root}/Fonts/{file}");

            var themes = new Dictionary<string, DialogueTheme>
            {
                ["ModernMinimal"] = ModernMinimal(S, A, F),
                ["FantasyParchment"] = FantasyParchment(S, A, F),
                ["RetroPixel"] = RetroPixel(S, A, F),
                ["SciFiHud"] = SciFiHud(S, A, F),
                ["ComicPop"] = ComicPop(S, A, F),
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

        private static DialogueTheme ModernMinimal(Func<string, Sprite?> s, Func<string, AudioClip?> a, Func<string, Font?> f)
        {
            var accent = Rgb(0.36f, 0.55f, 1f);
            var t = ScriptableObject.CreateInstance<DialogueTheme>();
            t.themeName = "Modern Minimal";
            t.description = "Dark, rounded and calm, with a soft gradient behind the box. Fits most games.";
            t.speakerName = new ThemeTextStyle { fontFile = f("Inter/Inter_18pt-SemiBold.ttf"), color = Color.white, size = 0.85f };
            t.body = new ThemeTextStyle { fontFile = f("Inter/Inter_18pt-Regular.ttf"), color = Rgb(0.88f, 0.9f, 0.93f), size = 1.05f };
            t.choiceText = new ThemeTextStyle { fontFile = f("Inter/Inter_18pt-Regular.ttf"), color = Rgb(0.9f, 0.92f, 0.95f), size = 1f };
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
            t.choiceNumberStyle = ChoiceNumberStyle.Badge;
            t.choiceNumberBadge = new ThemeImageStyle(s("ModernMinimal/Sprites/CircleMask.png"), Rgb(1f, 1f, 1f, 0.08f));
            t.choiceNumberBadgeHighlightedColor = Rgb(1f, 1f, 1f, 0.25f);
            t.choiceNumberBadgeSize = new Vector2(26f, 26f);
            t.choiceNumberColor = Rgb(0.62f, 0.66f, 0.74f);
            t.choiceNumberHighlightedColor = Color.white;
            t.choiceTextInset = 12f;
            t.choiceMarkerSprite = s("ModernMinimal/Sprites/ChevronRight.png");
            t.choiceMarkerPosition = ChoiceMarkerPosition.After;
            t.lockIcon = s("Shared/Sprites/Lock.png");
            t.continueSprite = s("ModernMinimal/Sprites/Chevron.png");
            t.continueColor = Rgb(0.36f, 0.55f, 1f, 0.9f);
            t.continueAnimation = ContinuePromptAnimation.Bounce;
            t.continueShowKey = true;
            t.continueKeyStyle = new ThemeImageStyle(s("ModernMinimal/Sprites/KeyCap.png"), Rgb(0.36f, 0.55f, 1f, 0.6f));
            t.dimmer = new ThemeImageStyle(s("Shared/Sprites/GradientUp.png"), Rgb(0f, 0f, 0f, 0.55f));
            t.openAnimation = DialogueOpenAnimation.SlideUp;
            t.openDuration = 0.22f;
            t.closeDuration = 0.15f;
            t.choiceStagger = 0.05f;
            SetSounds(t, a, "ModernMinimal", ".ogg", 0.06f);
            return t;
        }

        private static DialogueTheme FantasyParchment(Func<string, Sprite?> s, Func<string, AudioClip?> a, Func<string, Font?> f)
        {
            var ink = Rgb(0.23f, 0.15f, 0.08f);
            var cream = Rgb(0.98f, 0.93f, 0.80f);
            var wineRed = Rgb(0.55f, 0.16f, 0.12f);
            var t = ScriptableObject.CreateInstance<DialogueTheme>();
            t.themeName = "Fantasy Parchment";
            t.description = "Parchment in a wooden frame with brass rivets, a red ribbon banner, an arched portrait and a wax seal. For fantasy and RPG stories.";
            t.speakerName = new ThemeTextStyle
            {
                fontFile = f("Cinzel/Cinzel-Bold.ttf"), color = cream, size = 0.9f, characterSpacing = 4f, fontStyle = FontStyles.SmallCaps,
            };
            t.body = new ThemeTextStyle { fontFile = f("Alegreya/Alegreya-Regular.ttf"), color = ink, size = 1.15f };
            t.choiceText = new ThemeTextStyle { fontFile = f("Alegreya/Alegreya-Regular.ttf"), color = ink, size = 1.1f };
            t.panel = new ThemeImageStyle(s("FantasyParchment/Sprites/FramePanel.png"), Color.white);
            t.panelInner = new ThemeImageStyle(s("FantasyParchment/Sprites/ParchmentPanel.png"), Color.white);
            t.panelInnerInset = new ThemePadding(12, 12, 12, 12);
            t.contentPadding = new ThemePadding(34, 30, 30, 24);
            t.panelCornerOrnament = new ThemeImageStyle(s("FantasyParchment/Sprites/Rivet.png"), Color.white);
            t.panelCornerSize = 12f;
            t.panelCornerInset = 3f;
            t.shadowColor = Rgb(0f, 0f, 0f, 0.45f);
            t.shadowOffset = new Vector2(0f, -6f);
            t.shadowOnNamePlate = false;
            t.shadowOnChoices = false;
            t.namePlate = new ThemeImageStyle(s("FantasyParchment/Sprites/Ribbon.png"), Color.white);
            t.namePlatePadding = new ThemePadding(44, 44, 9, 18);
            t.suggestedLayout = PoetixSDK.Core.Layout.LayoutPreset.Storybook;
            t.portraitFrame = new ThemeImageStyle(s("FantasyParchment/Sprites/ArchFrame.png"), Color.white);
            t.portraitMask = s("FantasyParchment/Sprites/ArchMask.png");
            t.portraitPadding = 9f;
            t.choiceBackground = new ThemeImageStyle(s("FantasyParchment/Sprites/ChoiceCream.png"), Color.white);
            t.choiceHighlightedSprite = s("FantasyParchment/Sprites/ChoiceCreamLit.png");
            t.choiceHighlightedColor = Color.white;
            t.choicePressedSprite = s("FantasyParchment/Sprites/ChoiceCreamLit.png");
            t.choicePressedColor = Rgb(0.92f, 0.9f, 0.86f);
            t.choiceLockedSprite = s("FantasyParchment/Sprites/ChoiceCreamLocked.png");
            t.choiceLockedColor = Color.white;
            t.choiceHighlightedTextColor = Rgb(0.16f, 0.1f, 0.05f);
            t.choiceHighlightedFontStyle = FontStyles.Bold;
            t.choiceLockedTextColor = Rgb(0.42f, 0.36f, 0.28f);
            t.choiceHeight = 48f;
            t.choiceSpacing = 8f;
            t.choiceTextInset = 22f;
            t.choiceHighlightScale = 1f;
            t.choiceNumberStyle = ChoiceNumberStyle.Badge;
            t.choiceNumerals = PoetixSDK.Core.ChoiceNumerals.Roman;
            t.choiceNumberFormat = "{0}.";
            t.choiceNumberBadge = new ThemeImageStyle(null, Color.clear);
            t.choiceNumberBadgeSize = new Vector2(40f, 28f);
            t.choiceNumberColor = wineRed;
            t.choiceNumberHighlightedColor = wineRed;
            t.choiceMarkerSprite = s("FantasyParchment/Sprites/Diamond.png");
            t.choiceMarkerPosition = ChoiceMarkerPosition.BothEnds;
            t.choiceMarkerColor = Color.white;
            t.lockIcon = s("Shared/Sprites/Lock.png");
            t.continueSprite = s("FantasyParchment/Sprites/SealChevron.png");
            t.continueColor = cream;
            t.continueButton = new ThemeImageStyle(s("FantasyParchment/Sprites/WaxSeal.png"), Color.white);
            t.continueSize = 48f;
            t.continueAnimation = ContinuePromptAnimation.Pulse;
            t.dimmer = new ThemeImageStyle(s("Shared/Sprites/GradientUp.png"), Rgb(0.1f, 0.05f, 0f, 0.5f));
            t.openAnimation = DialogueOpenAnimation.Fade;
            t.openDuration = 0.3f;
            t.closeDuration = 0.2f;
            t.choiceStagger = 0.06f;
            SetSounds(t, a, "FantasyParchment", ".ogg", 0.1f);
            return t;
        }

        private static DialogueTheme RetroPixel(Func<string, Sprite?> s, Func<string, AudioClip?> a, Func<string, Font?> f)
        {
            var gold = Rgb(1f, 0.85f, 0.25f);
            var t = ScriptableObject.CreateInstance<DialogueTheme>();
            t.themeName = "Retro Pixel";
            t.description = "A classic RPG text box: rounded pixel borders, one box for all choices, a yellow cursor, pixel font and 8-bit sounds.";
            // Pixelify Sans has small letters for its size.
            t.speakerName = new ThemeTextStyle { fontFile = f("PixelifySans/PixelifySans-SemiBold.ttf"), color = gold, size = 1.05f };
            t.body = new ThemeTextStyle { fontFile = f("PixelifySans/PixelifySans-Regular.ttf"), color = Color.white, size = 1.45f };
            t.choiceText = new ThemeTextStyle { fontFile = f("PixelifySans/PixelifySans-Regular.ttf"), color = Color.white, size = 1.2f };
            t.panel = new ThemeImageStyle(s("RetroPixel/Sprites/RoundBox.png"), Color.white, 4f);
            t.panelInner = new ThemeImageStyle(null, Color.clear);
            t.contentPadding = new ThemePadding(30, 30, 24, 24);
            t.namePlate = new ThemeImageStyle(s("RetroPixel/Sprites/RoundBox.png"), Color.white, 3f);
            t.namePlatePadding = new ThemePadding(18, 18, 8, 10);
            t.suggestedLayout = PoetixSDK.Core.Layout.LayoutPreset.JRPG;
            t.portraitFrame = new ThemeImageStyle(s("RetroPixel/Sprites/PixelFrame.png"), Color.white, 2f);
            t.portraitMask = null;
            t.portraitPadding = 6f;
            t.portraitBackdrop = new ThemeImageStyle(null, Rgb(0.56f, 0.63f, 0.94f));
            // All choices share one pixel box; the buttons themselves are invisible and the cursor marks the highlight.
            t.choiceListPanel = new ThemeImageStyle(s("RetroPixel/Sprites/RoundBox.png"), Color.white, 4f);
            t.choiceNumberStyle = ChoiceNumberStyle.None;
            t.choiceListPadding = new ThemePadding(22, 22, 20, 20);
            t.choiceBackground = new ThemeImageStyle(null, Color.clear);
            t.choiceHighlightedColor = Color.clear;
            t.choicePressedColor = Color.clear;
            t.choiceLockedColor = Color.clear;
            t.choiceHighlightedTextColor = gold;
            t.choiceLockedTextColor = Rgb(0.6f, 0.62f, 0.8f);
            t.choiceHeight = 44f;
            t.choiceSpacing = 2f;
            t.choiceTextInset = 40f;
            t.choiceHighlightScale = 1f;
            t.choiceMarkerSprite = s("RetroPixel/Sprites/PixelCursor.png");
            t.choiceMarkerColor = gold;
            t.lockIcon = s("Shared/Sprites/Lock.png");
            t.continueSprite = s("RetroPixel/Sprites/PixelArrowDown.png");
            t.continueColor = gold;
            t.continueSize = 28f;
            t.continueAnimation = ContinuePromptAnimation.Blink;
            t.dimmer = new ThemeImageStyle(null, Color.clear);
            t.openAnimation = DialogueOpenAnimation.None;
            t.openDuration = 0f;
            t.closeDuration = 0f;
            t.choiceStagger = 0f;
            SetSounds(t, a, "RetroPixel", ".wav", 0f);
            return t;
        }

        private static DialogueTheme SciFiHud(Func<string, Sprite?> s, Func<string, AudioClip?> a, Func<string, Font?> f)
        {
            var cyan = Rgb(0.22f, 0.86f, 1f);
            var deep = Rgb(0.02f, 0.06f, 0.1f);
            var grey = Rgb(0.6f, 0.68f, 0.75f);
            var t = ScriptableObject.CreateInstance<DialogueTheme>();
            t.themeName = "Sci-Fi HUD";
            t.description = "A cyan heads-up display: cut corners, a slanted name tab, corner brackets on the portrait, square number badges and a grid behind.";
            t.speakerName = new ThemeTextStyle
            {
                fontFile = f("ChakraPetch/ChakraPetch-SemiBold.ttf"), color = deep, size = 0.8f, characterSpacing = 12f, fontStyle = FontStyles.UpperCase,
            };
            t.body = new ThemeTextStyle { fontFile = f("IBMPlexSans/IBMPlexSans-Regular.ttf"), color = Rgb(0.85f, 0.9f, 0.94f), size = 1.15f };
            t.choiceText = new ThemeTextStyle { fontFile = f("IBMPlexSans/IBMPlexSans-Regular.ttf"), color = Rgb(0.82f, 0.87f, 0.91f), size = 1.05f };
            t.panel = new ThemeImageStyle(s("SciFiHud/Sprites/HudPanel.png"), Color.white);
            t.panelInner = new ThemeImageStyle(null, Color.clear);
            t.contentPadding = new ThemePadding(30, 30, 26, 22);
            t.namePlate = new ThemeImageStyle(s("SciFiHud/Sprites/HudTab.png"), cyan);
            t.namePlatePadding = new ThemePadding(18, 34, 7, 8);
            t.namePlateDecoration = new ThemeImageStyle(s("SciFiHud/Sprites/Stripes.png"), cyan);
            t.namePlateDecorationSize = new Vector2(36f, 15f);
            t.namePlateDecorationOffset = new Vector2(4f, 0f);
            t.suggestedLayout = PoetixSDK.Core.Layout.LayoutPreset.SideChoices;
            t.portraitFrame = new ThemeImageStyle(s("SciFiHud/Sprites/HudPortrait.png"), Color.white);
            t.portraitPadding = 0f;
            t.portraitOverlay = new ThemeImageStyle(s("SciFiHud/Sprites/Brackets.png"), cyan);
            t.portraitOverlayInset = -8f;
            t.choiceBackground = new ThemeImageStyle(s("SciFiHud/Sprites/HudChoice.png"), Color.white);
            t.choiceHighlightedSprite = s("SciFiHud/Sprites/HudChoiceLit.png");
            t.choiceHighlightedColor = Color.white;
            t.choicePressedSprite = s("SciFiHud/Sprites/HudChoiceLit.png");
            t.choicePressedColor = Rgb(0.8f, 0.9f, 0.95f);
            t.choiceLockedSprite = s("SciFiHud/Sprites/HudChoiceLocked.png");
            t.choiceLockedColor = Color.white;
            t.choiceHighlightedTextColor = Color.white;
            t.choiceHighlightedFontStyle = FontStyles.Bold;
            t.choiceLockedTextColor = Rgb(0.42f, 0.48f, 0.54f);
            t.choiceHeight = 50f;
            t.choiceSpacing = 10f;
            t.choiceTextInset = 8f;
            t.choiceHighlightScale = 1f;
            t.choiceNumberStyle = ChoiceNumberStyle.Badge;
            t.choiceNumberBadge = new ThemeImageStyle(s("SciFiHud/Sprites/Square.png"), Rgb(0.13f, 0.2f, 0.27f));
            t.choiceNumberBadgeHighlightedColor = cyan;
            t.choiceNumberBadgeSize = new Vector2(36f, 36f);
            t.choiceNumberColor = grey;
            t.choiceNumberHighlightedColor = deep;
            t.choiceMarkerSprite = s("SciFiHud/Sprites/ChevronRight.png");
            t.choiceMarkerPosition = ChoiceMarkerPosition.After;
            t.choiceMarkerColor = cyan;
            t.lockIcon = s("Shared/Sprites/Lock.png");
            t.continueSprite = s("SciFiHud/Sprites/ChevronDown.png");
            t.continueColor = cyan;
            t.continueSize = 22f;
            t.continueLabel = "CONTINUE";
            t.continueLabelColor = grey;
            t.continueShowKey = true;
            t.continueKeyStyle = new ThemeImageStyle(s("SciFiHud/Sprites/KeyBox.png"), cyan);
            t.continueAnimation = ContinuePromptAnimation.Blink;
            t.dimmer = new ThemeImageStyle(s("SciFiHud/Sprites/Grid.png"), Color.white) { tiled = true };
            t.openAnimation = DialogueOpenAnimation.Fade;
            t.openDuration = 0.18f;
            t.closeDuration = 0.12f;
            t.choiceStagger = 0.04f;
            SetSounds(t, a, "SciFiHud", ".ogg", 0.08f);
            return t;
        }

        private static DialogueTheme ComicPop(Func<string, Sprite?> s, Func<string, AudioClip?> a, Func<string, Font?> f)
        {
            var ink = Rgb(0.07f, 0.07f, 0.07f);
            var yellow = Rgb(1f, 0.84f, 0f);
            var t = ScriptableObject.CreateInstance<DialogueTheme>();
            t.themeName = "Comic Pop";
            t.description = "Comic book panels: thick ink outlines, hard shadows, a tilted yellow name banner, circled numbers and halftone dots.";
            t.speakerName = new ThemeTextStyle { fontFile = f("Bangers/Bangers-Regular.ttf"), color = ink, size = 1.25f, characterSpacing = 3f };
            t.body = new ThemeTextStyle { fontFile = f("Archivo/Archivo-Medium.ttf"), color = ink, size = 1.15f };
            t.choiceText = new ThemeTextStyle { fontFile = f("Archivo/Archivo-Bold.ttf"), color = ink, size = 1.05f };
            t.panel = new ThemeImageStyle(s("ComicPop/Sprites/ComicPanel.png"), Color.white);
            t.panelInner = new ThemeImageStyle(null, Color.clear);
            t.contentPadding = new ThemePadding(30, 30, 26, 22);
            t.shadowColor = ink;
            t.shadowOffset = new Vector2(9f, -9f);
            t.namePlate = new ThemeImageStyle(s("ComicPop/Sprites/ComicBanner.png"), Color.white);
            t.namePlatePadding = new ThemePadding(18, 22, 4, 4);
            t.namePlateRotation = 3f;
            t.suggestedLayout = PoetixSDK.Core.Layout.LayoutPreset.SideChoices;
            t.portraitFrame = new ThemeImageStyle(s("ComicPop/Sprites/ComicFrame.png"), Color.white);
            t.portraitPadding = 10f;
            t.portraitBackdrop = new ThemeImageStyle(s("ComicPop/Sprites/Halftone.png"), Rgb(0.85f, 0.65f, 0f)) { tiled = true };
            t.portraitRotation = 3f;
            t.choiceBackground = new ThemeImageStyle(s("ComicPop/Sprites/ComicChoice.png"), Color.white);
            t.choiceHighlightedSprite = s("ComicPop/Sprites/ComicChoiceLit.png");
            t.choiceHighlightedColor = Color.white;
            t.choicePressedSprite = s("ComicPop/Sprites/ComicChoiceLit.png");
            t.choicePressedColor = Rgb(0.92f, 0.92f, 0.92f);
            t.choiceLockedSprite = s("ComicPop/Sprites/ComicChoiceLocked.png");
            t.choiceLockedColor = Color.white;
            t.choiceHighlightedTextColor = ink;
            t.choiceLockedTextColor = Rgb(0.4f, 0.4f, 0.4f);
            t.choiceHeight = 48f;
            t.choiceSpacing = 14f;
            t.choiceTextInset = 12f;
            t.choiceHighlightScale = 1.04f;
            t.choiceHighlightRotation = 2f;
            t.choiceNumberStyle = ChoiceNumberStyle.Badge;
            t.choiceNumberBadge = new ThemeImageStyle(s("ComicPop/Sprites/CircleBadge.png"), Color.white);
            t.choiceNumberBadgeHighlightedColor = ink;
            t.choiceNumberBadgeSize = new Vector2(30f, 30f);
            t.choiceNumberColor = ink;
            t.choiceNumberHighlightedColor = yellow;
            t.choiceMarkerSprite = s("ComicPop/Sprites/Arrow.png");
            t.choiceMarkerPosition = ChoiceMarkerPosition.After;
            t.choiceMarkerColor = ink;
            t.lockIcon = s("Shared/Sprites/Lock.png");
            t.continueSprite = s("ComicPop/Sprites/Arrow.png");
            t.continueColor = yellow;
            t.continueLabel = "NEXT";
            t.continueLabelColor = ink;
            t.continueButton = new ThemeImageStyle(s("ComicPop/Sprites/Disc.png"), ink);
            t.continueSize = 44f;
            t.continueAnimation = ContinuePromptAnimation.Bounce;
            t.dimmer = new ThemeImageStyle(s("ComicPop/Sprites/Halftone.png"), Rgb(0f, 0f, 0f, 0.18f)) { tiled = true };
            t.openAnimation = DialogueOpenAnimation.Pop;
            t.openDuration = 0.2f;
            t.closeDuration = 0.12f;
            t.choiceStagger = 0.06f;
            SetSounds(t, a, "ComicPop", ".ogg", 0.12f);
            return t;
        }

        private static DialogueTheme HighContrast(Func<string, Sprite?> s, Func<string, AudioClip?> a, Func<string, Font?> f)
        {
            var yellow = Rgb(1f, 0.84f, 0f);
            var t = ScriptableObject.CreateInstance<DialogueTheme>();
            t.themeName = "High Contrast";
            t.description = "Maximum readability: solid black, bold borders, large clear type (Atkinson Hyperlegible) and no motion.";
            t.speakerName = new ThemeTextStyle { fontFile = f("AtkinsonHyperlegible/AtkinsonHyperlegible-Bold.ttf"), color = yellow, size = 1f };
            t.body = new ThemeTextStyle { fontFile = f("AtkinsonHyperlegible/AtkinsonHyperlegible-Regular.ttf"), color = Color.white, size = 1.2f };
            t.choiceText = new ThemeTextStyle { fontFile = f("AtkinsonHyperlegible/AtkinsonHyperlegible-Regular.ttf"), color = Color.white, size = 1.2f };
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
            t.choiceNumberStyle = ChoiceNumberStyle.Badge;
            t.choiceNumberBadge = new ThemeImageStyle(s("HighContrast/Sprites/BadgeSquare.png"), Color.white);
            t.choiceNumberBadgeHighlightedColor = Color.black;
            t.choiceNumberBadgeSize = new Vector2(32f, 32f);
            t.choiceNumberColor = Color.white;
            t.choiceNumberHighlightedColor = yellow;
            t.choiceMarkerSprite = s("HighContrast/Sprites/Triangle.png");
            t.lockIcon = s("Shared/Sprites/Lock.png");
            t.continueSprite = s("HighContrast/Sprites/TriangleDown.png");
            t.continueColor = yellow;
            t.continueLabel = "CONTINUE";
            t.continueShowKey = true;
            t.continueKeyStyle = new ThemeImageStyle(s("HighContrast/Sprites/Border.png"), yellow, 0.5f);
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
                importer.wrapMode = PatternSprites.Contains(path) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.filterMode = pixel ? FilterMode.Point : FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.spriteBorder = SideBorders.TryGetValue(path, out var sides) ? sides : new Vector4(border, border, border, border);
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
