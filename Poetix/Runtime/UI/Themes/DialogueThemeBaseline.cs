#nullable enable
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PoetixSDK.UI.Themes
{
    /// <summary>
    /// Snapshot of the un-themed look of a dialogue box's parts. Captured the first time a theme (or the player text size)
    /// is applied and restored before each re-application, so switching or clearing a theme never leaves styling behind.
    /// </summary>
    [Serializable]
    public class DialogueThemeBaseline
    {
        [Serializable]
        private struct TextState
        {
            public bool valid;
            public TMP_FontAsset? font;
            public Material? material;
            public Color color;
            public float fontSize;
            public float characterSpacing;
            public FontStyles fontStyle;
            public bool hasText;
            public string text;
        }

        [Serializable]
        private struct ImageState
        {
            public bool valid;
            public bool enabled;
            public Sprite? sprite;
            public Image.Type type;
            public Color color;
            public float pixelsPerUnitMultiplier;
        }

        [Serializable]
        private struct RectState
        {
            public bool valid;
            public Vector2 offsetMin;
            public Vector2 offsetMax;
            public Vector2 anchoredPosition;
        }

        [Serializable]
        private struct LayoutState
        {
            public bool valid;
            public int left;
            public int right;
            public int top;
            public int bottom;
            public float spacing;
        }

        [SerializeField] private bool captured;
        [SerializeField] private TextState speakerName;
        [SerializeField] private TextState body;
        [SerializeField] private TextState continueGlyph;
        [SerializeField] private ImageState panel;
        [SerializeField] private ImageState panelInner;
        [SerializeField] private ImageState namePlate;
        [SerializeField] private ImageState portraitFrame;
        [SerializeField] private ImageState portraitMask;
        [SerializeField] private ImageState continueIcon;
        [SerializeField] private ImageState dimmer;
        [SerializeField] private RectState content;
        [SerializeField] private RectState panelInnerRect;
        [SerializeField] private RectState namePlateRect;
        [SerializeField] private RectState portraitMaskRect;
        [SerializeField] private LayoutState namePlateLayout;
        [SerializeField] private LayoutState choiceLayout;
        [SerializeField] private bool continueGlyphActive;
        [SerializeField] private bool continueIconActive;

        /// <summary>Returns true if a baseline has been captured and not yet cleared.</summary>
        public bool IsCaptured => captured;

        /// <summary>Un-themed speaker name font size, or 0 if unknown.</summary>
        public float SpeakerFontSize => speakerName.valid ? speakerName.fontSize : 0f;

        /// <summary>Un-themed dialogue line font size, or 0 if unknown.</summary>
        public float BodyFontSize => body.valid ? body.fontSize : 0f;

        /// <summary>Un-themed name plate position, used as the origin of the theme's name plate offset.</summary>
        public Vector2 NamePlatePosition => namePlateRect.anchoredPosition;

        /// <summary>Records the current state of the parts.</summary>
        public void Capture(DialogueBoxParts parts)
        {
            // Speaker and line content is driven by the story, so only their styling is captured.
            speakerName = CaptureText(parts.SpeakerName, includeText: false);
            body = CaptureText(parts.Body, includeText: false);
            continueGlyph = CaptureText(parts.ContinueGlyph, includeText: true);
            panel = CaptureImage(parts.Panel);
            panelInner = CaptureImage(parts.PanelInner);
            namePlate = CaptureImage(parts.NamePlate);
            portraitFrame = CaptureImage(parts.PortraitFrame);
            portraitMask = CaptureImage(parts.PortraitMask);
            continueIcon = CaptureImage(parts.ContinueIcon);
            dimmer = CaptureImage(parts.Dimmer);
            content = CaptureRect(parts.Content);
            panelInnerRect = CaptureRect(parts.PanelInner != null ? parts.PanelInner.rectTransform : null);
            namePlateRect = CaptureRect(parts.NamePlate != null ? parts.NamePlate.rectTransform : null);
            portraitMaskRect = CaptureRect(parts.PortraitMask != null ? parts.PortraitMask.rectTransform : null);
            namePlateLayout = CaptureLayout(parts.NamePlateLayout);
            choiceLayout = CaptureLayout(parts.ChoiceLayout);
            continueGlyphActive = parts.ContinueGlyph != null && parts.ContinueGlyph.gameObject.activeSelf;
            continueIconActive = parts.ContinueIcon != null && parts.ContinueIcon.gameObject.activeSelf;
            captured = true;
        }

        /// <summary>Writes the captured state back onto the parts.</summary>
        public void Restore(DialogueBoxParts parts)
        {
            if (!captured) return;
            RestoreText(parts.SpeakerName, speakerName);
            RestoreText(parts.Body, body);
            RestoreText(parts.ContinueGlyph, continueGlyph);
            RestoreImage(parts.Panel, panel);
            RestoreImage(parts.PanelInner, panelInner);
            RestoreImage(parts.NamePlate, namePlate);
            RestoreImage(parts.PortraitFrame, portraitFrame);
            RestoreImage(parts.PortraitMask, portraitMask);
            RestoreImage(parts.ContinueIcon, continueIcon);
            RestoreImage(parts.Dimmer, dimmer);
            RestoreRect(parts.Content, content);
            RestoreRect(parts.PanelInner != null ? parts.PanelInner.rectTransform : null, panelInnerRect);
            RestoreRect(parts.NamePlate != null ? parts.NamePlate.rectTransform : null, namePlateRect);
            RestoreRect(parts.PortraitMask != null ? parts.PortraitMask.rectTransform : null, portraitMaskRect);
            RestoreLayout(parts.NamePlateLayout, namePlateLayout);
            RestoreLayout(parts.ChoiceLayout, choiceLayout);
            if (parts.ContinueGlyph != null && continueGlyph.valid) parts.ContinueGlyph.gameObject.SetActive(continueGlyphActive);
            if (parts.ContinueIcon != null && continueIcon.valid) parts.ContinueIcon.gameObject.SetActive(continueIconActive);
        }

        /// <summary>Discards the captured state so the next application captures a fresh baseline.</summary>
        public void Clear()
        {
            this.captured = false;
            speakerName = body = continueGlyph = default;
            panel = panelInner = namePlate = portraitFrame = portraitMask = continueIcon = dimmer = default;
            content = panelInnerRect = namePlateRect = portraitMaskRect = default;
            namePlateLayout = choiceLayout = default;
        }

        private static TextState CaptureText(TMP_Text? text, bool includeText)
        {
            if (text == null) return default;
            return new TextState
            {
                valid = true,
                font = text.font,
                material = text.fontSharedMaterial,
                color = text.color,
                fontSize = text.fontSize,
                characterSpacing = text.characterSpacing,
                fontStyle = text.fontStyle,
                hasText = includeText,
                text = includeText ? text.text : string.Empty,
            };
        }

        private static ImageState CaptureImage(Image? image)
        {
            if (image == null) return default;
            return new ImageState
            {
                valid = true,
                enabled = image.enabled,
                sprite = image.sprite,
                type = image.type,
                color = image.color,
                pixelsPerUnitMultiplier = image.pixelsPerUnitMultiplier,
            };
        }

        private static RectState CaptureRect(RectTransform? rect)
        {
            if (rect == null) return default;
            return new RectState { valid = true, offsetMin = rect.offsetMin, offsetMax = rect.offsetMax, anchoredPosition = rect.anchoredPosition };
        }

        private static LayoutState CaptureLayout(HorizontalOrVerticalLayoutGroup? layout)
        {
            if (layout == null) return default;
            var p = layout.padding;
            return new LayoutState { valid = true, left = p.left, right = p.right, top = p.top, bottom = p.bottom, spacing = layout.spacing };
        }

        private static void RestoreText(TMP_Text? text, TextState state)
        {
            if (text == null || !state.valid) return;
            if (state.font != null) text.font = state.font;
            if (state.material != null) text.fontSharedMaterial = state.material;
            text.color = state.color;
            text.fontSize = state.fontSize;
            text.characterSpacing = state.characterSpacing;
            text.fontStyle = state.fontStyle;
            if (state.hasText) text.text = state.text;
        }

        private static void RestoreImage(Image? image, ImageState state)
        {
            if (image == null || !state.valid) return;
            image.enabled = state.enabled;
            image.sprite = state.sprite;
            image.type = state.type;
            image.color = state.color;
            image.pixelsPerUnitMultiplier = state.pixelsPerUnitMultiplier > 0f ? state.pixelsPerUnitMultiplier : 1f;
        }

        private static void RestoreRect(RectTransform? rect, RectState state)
        {
            if (rect == null || !state.valid) return;
            rect.offsetMin = state.offsetMin;
            rect.offsetMax = state.offsetMax;
            rect.anchoredPosition = state.anchoredPosition;
        }

        private static void RestoreLayout(HorizontalOrVerticalLayoutGroup? layout, LayoutState state)
        {
            if (layout == null || !state.valid) return;
            layout.padding = new RectOffset(state.left, state.right, state.top, state.bottom);
            layout.spacing = state.spacing;
        }
    }
}
