#nullable enable
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poetix.UI.Themes
{
    /// <summary>How choice buttons look, built from a theme and handed to every <see cref="DialogueChoiceButton"/>.</summary>
    public sealed class DialogueChoiceStyle
    {
        public Sprite? NormalSprite;
        public Sprite? HighlightedSprite;
        public Sprite? PressedSprite;
        public float BorderScale = 1f;
        public Color NormalColor = Color.white;
        public Color HighlightedColor = Color.white;
        public Color PressedColor = Color.white;
        public Color LockedColor = Color.gray;

        public TMP_FontAsset? Font;
        public Material? FontMaterial;
        public float FontSize = 18f;
        public float CharacterSpacing;
        public FontStyles FontStyle = FontStyles.Normal;
        public Color TextColor = Color.white;
        public Color HighlightedTextColor = Color.white;
        public Color LockedTextColor = Color.gray;

        public float Height = 44f;
        public float TextInset = 15f;
        public float HighlightScale = 1f;
        public string MarkerText = string.Empty;
        public Sprite? MarkerSprite;
        public Sprite? LockIcon;

        /// <summary>Builds the style for a theme; <paramref name="baseFontSize"/> is the choice prefab's text size.</summary>
        public static DialogueChoiceStyle From(DialogueTheme theme, float baseFontSize, float textScale)
        {
            var bg = theme.choiceBackground;
            return new DialogueChoiceStyle
            {
                NormalSprite = bg.sprite,
                HighlightedSprite = theme.choiceHighlightedSprite != null ? theme.choiceHighlightedSprite : bg.sprite,
                PressedSprite = theme.choicePressedSprite != null ? theme.choicePressedSprite
                    : theme.choiceHighlightedSprite != null ? theme.choiceHighlightedSprite : bg.sprite,
                BorderScale = bg.borderScale,
                NormalColor = bg.color,
                HighlightedColor = theme.choiceHighlightedColor,
                PressedColor = theme.choicePressedColor,
                LockedColor = theme.choiceLockedColor,
                Font = ThemeFonts.Resolve(theme.choiceText),
                FontMaterial = theme.choiceText.material,
                FontSize = baseFontSize * theme.choiceText.size * textScale,
                CharacterSpacing = theme.choiceText.characterSpacing,
                FontStyle = theme.choiceText.fontStyle,
                TextColor = theme.choiceText.color,
                HighlightedTextColor = theme.choiceHighlightedTextColor,
                LockedTextColor = theme.choiceLockedTextColor,
                Height = Mathf.Max(theme.choiceHeight, theme.choiceHeight * textScale),
                TextInset = theme.choiceTextInset,
                HighlightScale = theme.choiceHighlightScale,
                MarkerText = theme.choiceMarkerText,
                MarkerSprite = theme.choiceMarkerSprite,
                LockIcon = theme.lockIcon,
            };
        }
    }

    /// <summary>
    /// Applies a <see cref="DialogueTheme"/> to the parts of a dialogue box layout, and the player's text size on top.
    /// The un-themed look is captured once (<see cref="DialogueThemeBaseline"/>) and restored before every application.
    /// </summary>
    public static class DialogueThemeApplier
    {
        /// <summary>Applies <paramref name="theme"/> (or only the baseline when null), with text sizes multiplied by <paramref name="textScale"/>.</summary>
        public static void Apply(DialogueTheme? theme, DialogueBoxParts parts, DialogueThemeBaseline baseline, float textScale = 1f)
        {
            if (baseline.IsCaptured) baseline.Restore(parts);
            else baseline.Capture(parts);

            if (theme != null)
            {
                ApplyText(parts.SpeakerName, theme.speakerName, baseline.SpeakerFontSize);
                ApplyText(parts.Body, theme.body, baseline.BodyFontSize);

                ApplyImage(parts.Panel, theme.panel, hideWhenTransparent: false);
                ApplyImage(parts.PanelInner, theme.panelInner, hideWhenTransparent: true);
                if (parts.PanelInner != null) SetInset(parts.PanelInner.rectTransform, theme.panelInnerInset);
                if (parts.Content != null) SetInset(parts.Content, theme.contentPadding);

                ApplyImage(parts.NamePlate, theme.namePlate, hideWhenTransparent: true);
                if (parts.NamePlateLayout != null) parts.NamePlateLayout.padding = theme.namePlatePadding.ToRectOffset();
                if (parts.NamePlate != null) parts.NamePlate.rectTransform.anchoredPosition = baseline.NamePlatePosition + theme.namePlateOffset;

                ApplyImage(parts.PortraitFrame, theme.portraitFrame, hideWhenTransparent: true);
                if (parts.PortraitMask != null)
                {
                    parts.PortraitMask.sprite = theme.portraitMask;
                    parts.PortraitMask.type = Image.Type.Simple;
                    var maskRect = parts.PortraitMask.rectTransform;
                    maskRect.offsetMin = new Vector2(theme.portraitPadding, theme.portraitPadding);
                    maskRect.offsetMax = new Vector2(-theme.portraitPadding, -theme.portraitPadding);
                }

                ApplyContinuePrompt(parts, theme);
                ApplyImage(parts.Dimmer, theme.dimmer, hideWhenTransparent: true);
                if (parts.ChoiceLayout != null) parts.ChoiceLayout.spacing = theme.choiceSpacing;
            }

            if (!Mathf.Approximately(textScale, 1f))
            {
                if (parts.SpeakerName != null) parts.SpeakerName.fontSize *= textScale;
                if (parts.Body != null) parts.Body.fontSize *= textScale;
            }
        }

        private static void ApplyText(TMP_Text? text, ThemeTextStyle style, float baseSize)
        {
            if (text == null) return;
            var font = ThemeFonts.Resolve(style);
            if (font != null) text.font = font;
            if (style.material != null) text.fontSharedMaterial = style.material;
            text.color = style.color;
            if (baseSize > 0f) text.fontSize = baseSize * style.size;
            text.characterSpacing = style.characterSpacing;
            text.fontStyle = style.fontStyle;
        }

        /// <summary>Styles an Image: sprite, tint, 9-slice when the sprite has borders, and border scale.</summary>
        public static void ApplyImage(Image? image, ThemeImageStyle style, bool hideWhenTransparent)
        {
            if (image == null) return;
            image.sprite = style.sprite;
            image.type = style.sprite != null && style.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.color = style.color;
            image.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.05f, style.borderScale);
            if (hideWhenTransparent) image.enabled = style.IsVisible;
        }

        private static void ApplyContinuePrompt(DialogueBoxParts parts, DialogueTheme theme)
        {
            bool useSprite = theme.continueSprite != null && parts.ContinueIcon != null;
            if (parts.ContinueIcon != null)
            {
                parts.ContinueIcon.gameObject.SetActive(useSprite);
                if (useSprite)
                {
                    parts.ContinueIcon.sprite = theme.continueSprite;
                    parts.ContinueIcon.type = Image.Type.Simple;
                    parts.ContinueIcon.preserveAspect = true;
                    parts.ContinueIcon.color = theme.continueColor;
                }
            }

            if (parts.ContinueGlyph != null)
            {
                parts.ContinueGlyph.gameObject.SetActive(!useSprite || parts.ContinueIcon == null);
                if (!useSprite)
                {
                    // The body font is tried first so the prompt matches the text; it falls back when the glyph is missing.
                    var bodyFont = ThemeFonts.Resolve(theme.body);
                    if (bodyFont != null && HasAllGlyphs(bodyFont, theme.continueText)) parts.ContinueGlyph.font = bodyFont;
                    if (!string.IsNullOrEmpty(theme.continueText))
                    {
                        parts.ContinueGlyph.text = DialogueBox.ResolveSafeIndicatorText(parts.ContinueGlyph, theme.continueText);
                    }
                }
                parts.ContinueGlyph.color = theme.continueColor;
            }
        }

        private static bool HasAllGlyphs(TMP_FontAsset font, string text)
        {
            foreach (char c in text)
            {
                if (!font.HasCharacter(c, true)) return false;
            }
            return true;
        }

        private static void SetInset(RectTransform rect, ThemePadding inset)
        {
            rect.offsetMin = new Vector2(inset.left, inset.bottom);
            rect.offsetMax = new Vector2(-inset.right, -inset.top);
        }

    }
}
