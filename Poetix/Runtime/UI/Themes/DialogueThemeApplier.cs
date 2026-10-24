#nullable enable
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PoetixSDK.Core;

namespace PoetixSDK.UI.Themes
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
        public ChoiceMarkerPosition MarkerPosition = ChoiceMarkerPosition.Before;
        public Color MarkerColor = Color.clear;
        public Sprite? LockIcon;
        public Sprite? LockedSprite;
        public FontStyles HighlightedFontStyle = FontStyles.Normal;
        public float HighlightRotation;

        public ChoiceNumberStyle NumberStyle = ChoiceNumberStyle.Prefix;
        public ChoiceNumerals Numerals = ChoiceNumerals.Arabic;
        public string NumberFormat = string.Empty;
        public Vector2 BadgeSize = new(28f, 28f);
        public Color NumberColor = Color.clear;
        public Color NumberHighlightedColor = Color.clear;
        public Sprite? BadgeSprite;
        public Color BadgeColor = Color.clear;
        public Color BadgeHighlightedColor = Color.clear;
        public float BadgeBorderScale = 1f;

        public bool Shadow;
        public Color ShadowColor = Color.clear;
        public Vector2 ShadowOffset;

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
                MarkerPosition = theme.choiceMarkerPosition,
                MarkerColor = theme.choiceMarkerColor,
                LockIcon = theme.lockIcon,
                LockedSprite = theme.choiceLockedSprite,
                HighlightedFontStyle = theme.choiceHighlightedFontStyle,
                HighlightRotation = theme.choiceHighlightRotation,
                NumberStyle = theme.choiceNumberStyle,
                Numerals = theme.choiceNumerals,
                NumberFormat = theme.choiceNumberFormat,
                BadgeSize = theme.choiceNumberBadgeSize * Mathf.Max(1f, textScale),
                NumberColor = theme.choiceNumberColor,
                NumberHighlightedColor = theme.choiceNumberHighlightedColor,
                BadgeSprite = theme.choiceNumberBadge.sprite,
                BadgeColor = theme.choiceNumberBadge.color,
                BadgeHighlightedColor = theme.choiceNumberBadgeHighlightedColor,
                BadgeBorderScale = theme.choiceNumberBadge.borderScale,
                Shadow = theme.shadowOnChoices && theme.shadowColor.a > 0.001f,
                ShadowColor = theme.shadowColor,
                ShadowOffset = theme.shadowOffset,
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
            RestoreBaseline(parts, baseline);
            ApplyTheme(theme, parts, baseline, textScale, namePlatePlacedByLayout: false);
        }

        /// <summary>Puts the parts back to their un-themed look (capturing it the first time).</summary>
        public static void RestoreBaseline(DialogueBoxParts parts, DialogueThemeBaseline baseline)
        {
            if (baseline.IsCaptured) baseline.Restore(parts);
            else baseline.Capture(parts);
        }

        /// <summary>
        /// Applies a theme on top of the restored baseline (and the layout, when one placed the parts). With
        /// <paramref name="namePlatePlacedByLayout"/>, the theme's name plate offset is added to the layout's position;
        /// otherwise to the un-themed position.
        /// </summary>
        public static void ApplyTheme(DialogueTheme? theme, DialogueBoxParts parts, DialogueThemeBaseline baseline, float textScale,
            bool namePlatePlacedByLayout)
        {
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
                if (parts.NamePlate != null)
                {
                    var plate = parts.NamePlate.rectTransform;
                    plate.anchoredPosition = (namePlatePlacedByLayout ? plate.anchoredPosition : baseline.NamePlatePosition) + theme.namePlateOffset;
                }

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
                if (parts.InlineChoiceLayout != null) parts.InlineChoiceLayout.spacing = theme.choiceSpacing;
            }

            ApplyExtras(theme, parts);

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
            image.type = style.tiled ? Image.Type.Tiled
                : style.sprite != null && style.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.color = style.color;
            image.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.05f, style.borderScale);
            if (hideWhenTransparent) image.enabled = style.IsVisible;
        }

        /// <summary>
        /// The theme's extra parts: corner ornaments, drop shadows, name plate decoration and tilt, portrait overlay, backdrop
        /// and tilt, the shared choice list background, and the continue prompt's label, key hint and button. Each is shown
        /// only when the theme uses it, so switching themes (or removing one) never leaves them behind.
        /// </summary>
        private static void ApplyExtras(DialogueTheme? theme, DialogueBoxParts parts)
        {
            for (int i = 0; i < parts.Corners.Length; i++)
            {
                var corner = parts.Corners[i];
                bool on = theme != null && theme.panelCornerOrnament.IsVisible;
                corner.gameObject.SetActive(on);
                if (!on) continue;
                ApplyImage(corner, theme!.panelCornerOrnament, hideWhenTransparent: false);
                corner.type = Image.Type.Simple;
                corner.preserveAspect = true;
                // Order: top-left, top-right, bottom-left, bottom-right. The sprite is drawn for the top-left corner and mirrored.
                bool right = i == 1 || i == 3;
                bool top = i < 2;
                var rect = corner.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(right ? 1f : 0f, top ? 1f : 0f);
                rect.sizeDelta = new Vector2(theme.panelCornerSize, theme.panelCornerSize);
                rect.anchoredPosition = new Vector2(right ? -theme.panelCornerInset : theme.panelCornerInset, top ? -theme.panelCornerInset : theme.panelCornerInset);
                rect.localScale = new Vector3(right ? -1f : 1f, top ? 1f : -1f, 1f);
            }

            SetShadow(parts.PanelShadow, theme, theme != null && theme.shadowOnPanel);
            SetShadow(parts.NamePlateShadow, theme, theme != null && theme.shadowOnNamePlate);
            SetShadow(parts.PortraitShadow, theme, theme != null && theme.shadowOnPortrait);

            if (parts.NamePlateDecoration != null)
            {
                bool on = theme != null && theme.namePlateDecoration.IsVisible;
                parts.NamePlateDecoration.gameObject.SetActive(on);
                if (on)
                {
                    ApplyImage(parts.NamePlateDecoration, theme!.namePlateDecoration, hideWhenTransparent: false);
                    var rect = parts.NamePlateDecoration.rectTransform;
                    rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
                    rect.pivot = new Vector2(0f, 0.5f);
                    rect.sizeDelta = theme.namePlateDecorationSize;
                    rect.anchoredPosition = theme.namePlateDecorationOffset;
                }
            }
            if (parts.NamePlate != null) parts.NamePlate.rectTransform.localEulerAngles = new Vector3(0f, 0f, theme != null ? theme.namePlateRotation : 0f);
            if (parts.PortraitFrame != null) parts.PortraitFrame.rectTransform.localEulerAngles = new Vector3(0f, 0f, theme != null ? theme.portraitRotation : 0f);

            if (parts.PortraitOverlay != null)
            {
                bool on = theme != null && theme.portraitOverlay.IsVisible;
                parts.PortraitOverlay.gameObject.SetActive(on);
                if (on)
                {
                    ApplyImage(parts.PortraitOverlay, theme!.portraitOverlay, hideWhenTransparent: false);
                    float inset = theme.portraitOverlayInset;
                    parts.PortraitOverlay.rectTransform.offsetMin = new Vector2(inset, inset);
                    parts.PortraitOverlay.rectTransform.offsetMax = new Vector2(-inset, -inset);
                }
            }
            if (parts.PortraitBackdrop != null)
            {
                bool on = theme != null && theme.portraitBackdrop.IsVisible;
                parts.PortraitBackdrop.gameObject.SetActive(on);
                if (on) ApplyImage(parts.PortraitBackdrop, theme!.portraitBackdrop, hideWhenTransparent: false);
            }

            if (parts.ChoiceListPanel != null)
            {
                if (theme != null) ApplyImage(parts.ChoiceListPanel, theme.choiceListPanel, hideWhenTransparent: true);
                else parts.ChoiceListPanel.enabled = false;
            }
            // Without a theme the restored baseline keeps the list's own padding.
            if (theme != null && parts.ChoiceLayout != null) parts.ChoiceLayout.padding = theme.choiceListPadding.ToRectOffset();

            var labelFont = theme != null ? ThemeFonts.Resolve(theme.speakerName) : null;
            if (parts.ContinueLabel != null)
            {
                bool on = theme != null && !string.IsNullOrEmpty(theme.continueLabel);
                parts.ContinueLabel.gameObject.SetActive(on);
                if (on)
                {
                    parts.ContinueLabel.text = theme!.continueLabel;
                    parts.ContinueLabel.color = theme.continueLabelColor.a > 0.001f ? theme.continueLabelColor : theme.continueColor;
                    if (labelFont != null) parts.ContinueLabel.font = labelFont;
                    // Sized like the name, which uses the same font.
                    parts.ContinueLabel.fontSize = Mathf.Max(14f, 16f * theme.speakerName.size);
                }
            }
            if (parts.ContinueKey != null)
            {
                bool on = theme != null && theme.continueShowKey;
                parts.ContinueKey.gameObject.SetActive(on);
                if (on)
                {
                    ApplyImage(parts.ContinueKey, theme!.continueKeyStyle, hideWhenTransparent: false);
                    if (parts.ContinueKeyText != null)
                    {
                        parts.ContinueKeyText.color = theme.continueColor;
                        if (labelFont != null) parts.ContinueKeyText.font = labelFont;
                    }
                }
            }
            if (parts.ContinueButton != null)
            {
                if (theme != null) ApplyImage(parts.ContinueButton, theme.continueButton, hideWhenTransparent: true);
                else parts.ContinueButton.enabled = false;
            }
            if (parts.ContinueMarker != null)
            {
                // The label and key hint sit left of the symbol, so the row keeps room for it.
                float size = theme != null ? theme.continueSize : 36f;
                parts.ContinueMarker.sizeDelta = new Vector2(size, size);
                var row = parts.ContinueMarker.parent;
                var rowLayout = row != null ? row.GetComponent<HorizontalLayoutGroup>() : null;
                if (rowLayout != null) rowLayout.padding = new RectOffset(0, Mathf.RoundToInt(size) + 8, 0, 0);
                var rowElement = row != null ? row.GetComponent<LayoutElement>() : null;
                if (rowElement != null) rowElement.minHeight = size;
                // On a button the symbol sits inside it.
                if (parts.ContinueIcon != null && parts.ContinueIcon.transform.parent == parts.ContinueMarker)
                {
                    bool onButton = theme != null && theme.continueButton.IsVisible;
                    float inset = onButton ? size * 0.2f : 4f;
                    parts.ContinueIcon.rectTransform.offsetMin = new Vector2(inset, inset);
                    parts.ContinueIcon.rectTransform.offsetMax = new Vector2(-inset, -inset);
                }
            }
        }

        private static void SetShadow(Shadow? shadow, DialogueTheme? theme, bool wanted)
        {
            if (shadow == null) return;
            bool on = wanted && theme != null && theme.shadowColor.a > 0.001f;
            shadow.enabled = on;
            if (!on) return;
            shadow.effectColor = theme!.shadowColor;
            shadow.effectDistance = theme.shadowOffset;
            shadow.useGraphicAlpha = true;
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
