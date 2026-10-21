using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Poetix.UI.Themes
{
    /// <summary>
    /// Snapshot of the un-themed visual state of a dialogue view. Captured the first time a theme is applied
    /// and restored before each re-application, so switching or clearing a theme never leaves stale styling behind.
    /// </summary>
    [Serializable]
    public class DialogueThemeBaseline
    {
        [Serializable]
        private struct TextState
        {
            public bool valid;
            public TMP_FontAsset? font;
            public Color color;
            public float fontSize;
            public bool hasText;
            public string text;
        }

        [Serializable]
        private struct ImageState
        {
            public bool valid;
            public Sprite? sprite;
            public Image.Type type;
            public Color color;
        }

        [SerializeField] private bool captured;
        [SerializeField] private TextState speakerName;
        [SerializeField] private TextState dialogueBody;
        [SerializeField] private TextState continueText;
        [SerializeField] private ImageState panel;
        [SerializeField] private ImageState portraitFrame;
        [SerializeField] private ImageState continueImage;

        /// <summary>Returns true if a baseline has been captured and not yet cleared.</summary>
        public bool IsCaptured => captured;

        /// <summary>Un-themed speaker name font size, or 0 if unknown.</summary>
        public float SpeakerFontSize => speakerName.valid ? speakerName.fontSize : 0f;

        /// <summary>Un-themed dialogue body font size, or 0 if unknown.</summary>
        public float BodyFontSize => dialogueBody.valid ? dialogueBody.fontSize : 0f;

        /// <summary>Records the current state of the given view elements. Any element may be null.</summary>
        public void Capture(TMP_Text? speaker, TMP_Text? body, Image? panelImage, Image? frameImage, TMP_Text? contText, Image? contImage)
        {
            // Speaker and body content is driven by the story, so only their styling is captured.
            speakerName = CaptureText(speaker, includeText: false);
            dialogueBody = CaptureText(body, includeText: false);
            continueText = CaptureText(contText, includeText: true);
            panel = CaptureImage(panelImage);
            portraitFrame = CaptureImage(frameImage);
            continueImage = CaptureImage(contImage);
            captured = true;
        }

        /// <summary>Overrides the captured font sizes, used to migrate scenes themed before baselines existed.</summary>
        public void OverrideFontSizes(float speakerSize, float bodySize)
        {
            if (speakerSize > 0f && speakerName.valid) speakerName.fontSize = speakerSize;
            if (bodySize > 0f && dialogueBody.valid) dialogueBody.fontSize = bodySize;
        }

        /// <summary>Writes the captured state back onto the given view elements.</summary>
        public void Restore(TMP_Text? speaker, TMP_Text? body, Image? panelImage, Image? frameImage, TMP_Text? contText, Image? contImage)
        {
            if (!captured) return;
            RestoreText(speaker, speakerName);
            RestoreText(body, dialogueBody);
            RestoreText(contText, continueText);
            RestoreImage(panelImage, panel);
            RestoreImage(frameImage, portraitFrame);
            RestoreImage(contImage, continueImage);
        }

        /// <summary>Discards the captured state so the next theme application captures a fresh baseline.</summary>
        public void Clear()
        {
            captured = false;
            speakerName = default;
            dialogueBody = default;
            continueText = default;
            panel = default;
            portraitFrame = default;
            continueImage = default;
        }

        private static TextState CaptureText(TMP_Text? text, bool includeText)
        {
            if (text == null) return default;
            return new TextState
            {
                valid = true,
                font = text.font,
                color = text.color,
                fontSize = text.fontSize,
                hasText = includeText,
                text = includeText ? text.text : string.Empty
            };
        }

        private static ImageState CaptureImage(Image? image)
        {
            if (image == null) return default;
            return new ImageState { valid = true, sprite = image.sprite, type = image.type, color = image.color };
        }

        private static void RestoreText(TMP_Text? text, TextState state)
        {
            if (text == null || !state.valid) return;
            if (state.font != null) text.font = state.font;
            text.color = state.color;
            text.fontSize = state.fontSize;
            if (state.hasText) text.text = state.text;
        }

        private static void RestoreImage(Image? image, ImageState state)
        {
            if (image == null || !state.valid) return;
            image.sprite = state.sprite;
            image.type = state.type;
            image.color = state.color;
        }
    }
}
