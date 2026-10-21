using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Poetix.Core.Themes;
using Poetix.UI.Audio;

namespace Poetix.UI.Themes
{
    /// <summary>
    /// ScriptableObject preset engine defining comprehensive typography, window framing, choice button palette,
    /// continue indicator styling, and audio SFX for dialogue UI presentation.
    /// </summary>
    [CreateAssetMenu(fileName = "NewDialogueTheme", menuName = "Poetix/Dialogue Theme", order = 10)]
    public class DialogueTheme : ScriptableObject
    {
        [Header("Theme Metadata")]
        [Tooltip("Human-readable title of this theme preset.")]
        public string themeName = "Custom Theme";

        [Header("Typography")]
        [Tooltip("Optional custom TextMeshPro font asset. If null, preserves the canvas default font.")]
        public TMP_FontAsset? fontAsset;

        [Tooltip("Text color for the speaker name label.")]
        public Color speakerNameColor = new Color(1f, 0.88f, 0.45f, 1f);

        [Tooltip("Font size multiplier for speaker name (1.0 = default size).")]
        [Range(0.5f, 2f)]
        public float speakerNameSizeMultiplier = 1f;

        [Tooltip("Text color for the dialogue body stream.")]
        public Color bodyTextColor = new Color(0.92f, 0.94f, 0.96f, 1f);

        [Tooltip("Font size multiplier for dialogue body text (1.0 = default size).")]
        [Range(0.5f, 2f)]
        public float bodyTextSizeMultiplier = 1f;

        [Header("Panel & Frame Styling")]
        [Tooltip("Optional 9-sliced sprite for the dialogue window background.")]
        public Sprite? panelBackgroundSprite;

        [Tooltip("Image type used when rendering the panel background sprite.")]
        public Image.Type panelImageType = Image.Type.Sliced;

        [Tooltip("Background tint color for the main dialogue panel.")]
        public Color panelTintColor = new Color(0.08f, 0.10f, 0.15f, 0.94f);

        [Tooltip("Optional frame sprite for character portrait boxes.")]
        public Sprite? portraitFrameSprite;

        [Tooltip("Background tint color for portrait container.")]
        public Color portraitFrameColor = new Color(0.15f, 0.18f, 0.25f, 0.8f);

        [Header("Choice Button Styling")]
        [Tooltip("Optional custom sliced sprite for choice buttons.")]
        public Sprite? choiceButtonSprite;

        [Tooltip("Normal button color tint.")]
        public Color choiceNormalColor = new Color(0.12f, 0.16f, 0.24f, 0.95f);

        [Tooltip("Highlighted / hover button color tint.")]
        public Color choiceHighlightedColor = new Color(0.22f, 0.32f, 0.48f, 1f);

        [Tooltip("Pressed button color tint.")]
        public Color choicePressedColor = new Color(0.10f, 0.20f, 0.35f, 1f);

        [Tooltip("Disabled / locked button color tint.")]
        public Color choiceDisabledColor = new Color(0.15f, 0.15f, 0.18f, 0.6f);

        [Tooltip("Text color for choice button labels.")]
        public Color choiceTextColor = new Color(0.92f, 0.94f, 0.96f, 1f);

        [Header("Continue Indicator Styling")]
        [Tooltip("Text glyph displayed as the continue prompt (e.g. ▼, ▶, ◆).")]
        public string continueIndicatorText = "▼";

        [Tooltip("Optional sprite graphic for the continue prompt instead of or alongside text.")]
        public Sprite? continueIndicatorSprite;

        [Tooltip("Tint color for the continue indicator.")]
        public Color continueIndicatorColor = new Color(1f, 0.88f, 0.45f, 0.8f);

        [Header("Audio SFX Preset")]
        [Tooltip("Optional open conversation SFX preset clip.")]
        public AudioClip? dialogueOpenClip;

        [Tooltip("Optional close conversation SFX preset clip.")]
        public AudioClip? dialogueCloseClip;

        [Tooltip("Optional next line progression SFX preset clip.")]
        public AudioClip? dialogueNextClip;

        [Tooltip("Optional choice hover SFX preset clip.")]
        public AudioClip? choiceHoverClip;

        [Tooltip("Optional choice select SFX preset clip.")]
        public AudioClip? choiceSelectClip;

        [Tooltip("Optional typewriter character blip SFX preset clip.")]
        public AudioClip? typewriterBlipClip;

        /// <summary>Populates this ScriptableObject using values from a pure C# ThemeStyleData definition.</summary>
        public void ApplyStyleData(ThemeStyleData data)
        {
            if (data == null) return;
            var resolved = ThemeFallbackResolver.Resolve(data);

            themeName = resolved.ThemeName;
            speakerNameColor = ToUnityColor(resolved.SpeakerNameColor);
            speakerNameSizeMultiplier = resolved.SpeakerNameSizeMultiplier;
            bodyTextColor = ToUnityColor(resolved.BodyTextColor);
            bodyTextSizeMultiplier = resolved.BodyTextSizeMultiplier;
            panelTintColor = ToUnityColor(resolved.PanelTintColor);
            portraitFrameColor = ToUnityColor(resolved.PortraitFrameColor);
            choiceNormalColor = ToUnityColor(resolved.ChoiceNormalColor);
            choiceHighlightedColor = ToUnityColor(resolved.ChoiceHighlightedColor);
            choicePressedColor = ToUnityColor(resolved.ChoicePressedColor);
            choiceDisabledColor = ToUnityColor(resolved.ChoiceDisabledColor);
            choiceTextColor = ToUnityColor(resolved.ChoiceTextColor);
            continueIndicatorText = resolved.ContinueIndicatorText;
            continueIndicatorColor = ToUnityColor(resolved.ContinueIndicatorColor);
        }

        private static Color ToUnityColor(ThemeColor c) => new(c.R, c.G, c.B, c.A);

        /// <summary>Creates a transient DialogueTheme instance configured with Modern Minimal Dark/Silver preset.</summary>
        public static DialogueTheme CreateModernMinimal()
        {
            var theme = CreateInstance<DialogueTheme>();
            theme.ApplyStyleData(ThemeFallbackResolver.CreateModernMinimal());
            return theme;
        }

        /// <summary>Creates a transient DialogueTheme instance configured with Fantasy Parchment preset.</summary>
        public static DialogueTheme CreateFantasyParchment()
        {
            var theme = CreateInstance<DialogueTheme>();
            theme.ApplyStyleData(ThemeFallbackResolver.CreateFantasyParchment());
            return theme;
        }

        /// <summary>Creates a transient DialogueTheme instance configured with Retro 8-Bit Pixel preset.</summary>
        public static DialogueTheme CreateRetro8Bit()
        {
            var theme = CreateInstance<DialogueTheme>();
            theme.ApplyStyleData(ThemeFallbackResolver.CreateRetro8Bit());
            return theme;
        }

        /// <summary>Creates a transient DialogueTheme instance configured with Cyber Gold preset.</summary>
        public static DialogueTheme CreateCyberGold()
        {
            var theme = CreateInstance<DialogueTheme>();
            theme.ApplyStyleData(ThemeFallbackResolver.CreateCyberGold());
            return theme;
        }

        /// <summary>Creates a transient DialogueTheme instance configured with Clean Minimal White preset.</summary>
        public static DialogueTheme CreateMinimalWhite()
        {
            var theme = CreateInstance<DialogueTheme>();
            theme.ApplyStyleData(ThemeFallbackResolver.CreateMinimalWhite());
            return theme;
        }

        /// <summary>Alias for <see cref="CreateMinimalWhite"/>.</summary>
        public static DialogueTheme CreateCleanMinimalWhite() => CreateMinimalWhite();

        /// <summary>Creates a transient DialogueTheme instance configured with the High Contrast accessibility preset.</summary>
        public static DialogueTheme CreateHighContrast()
        {
            var theme = CreateInstance<DialogueTheme>();
            theme.ApplyStyleData(ThemeFallbackResolver.CreateHighContrast());
            return theme;
        }
    }
}
