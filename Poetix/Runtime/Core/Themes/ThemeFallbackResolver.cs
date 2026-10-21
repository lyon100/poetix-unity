using System;

namespace Poetix.Core.Themes
{
    /// <summary>
    /// Pure C# RGB color representation for engine-agnostic theme styling and testable fallback resolution.
    /// </summary>
    public readonly struct ThemeColor : IEquatable<ThemeColor>
    {
        /// <summary>Red channel (0 to 1).</summary>
        public float R { get; }

        /// <summary>Green channel (0 to 1).</summary>
        public float G { get; }

        /// <summary>Blue channel (0 to 1).</summary>
        public float B { get; }

        /// <summary>Alpha channel (0 to 1).</summary>
        public float A { get; }

        /// <summary>Creates a new color with specified RGBA channels.</summary>
        public ThemeColor(float r, float g, float b, float a = 1f)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        /// <summary>Checks equality against another color.</summary>
        public bool Equals(ThemeColor other)
        {
            return Math.Abs(R - other.R) < 0.001f &&
                   Math.Abs(G - other.G) < 0.001f &&
                   Math.Abs(B - other.B) < 0.001f &&
                   Math.Abs(A - other.A) < 0.001f;
        }

        /// <summary>Checks equality against an object.</summary>
        public override bool Equals(object? obj) => obj is ThemeColor other && Equals(other);

        /// <summary>Gets the hash code for this color.</summary>
        public override int GetHashCode() => HashCode.Combine(R, G, B, A);

        /// <summary>Returns a formatted string representing this color.</summary>
        public override string ToString() => $"RGBA({R:F2}, {G:F2}, {B:F2}, {A:F2})";
    }

    /// <summary>
    /// Pure data transfer object containing the full visual and typography styling configuration of a dialogue theme.
    /// </summary>
    public class ThemeStyleData
    {
        /// <summary>Name of the theme preset.</summary>
        public string ThemeName { get; set; } = "Default Theme";

        /// <summary>Speaker name typography color.</summary>
        public ThemeColor SpeakerNameColor { get; set; } = new(1f, 0.88f, 0.45f, 1f);

        /// <summary>Speaker name font size multiplier.</summary>
        public float SpeakerNameSizeMultiplier { get; set; } = 1f;

        /// <summary>Dialogue body text color.</summary>
        public ThemeColor BodyTextColor { get; set; } = new(0.92f, 0.94f, 0.96f, 1f);

        /// <summary>Dialogue body text font size multiplier.</summary>
        public float BodyTextSizeMultiplier { get; set; } = 1f;

        /// <summary>Panel background tint color.</summary>
        public ThemeColor PanelTintColor { get; set; } = new(0.08f, 0.10f, 0.15f, 0.94f);

        /// <summary>Portrait container frame background color.</summary>
        public ThemeColor PortraitFrameColor { get; set; } = new(0.15f, 0.18f, 0.25f, 0.8f);

        /// <summary>Choice button normal state color.</summary>
        public ThemeColor ChoiceNormalColor { get; set; } = new(0.12f, 0.16f, 0.24f, 0.95f);

        /// <summary>Choice button highlighted state color.</summary>
        public ThemeColor ChoiceHighlightedColor { get; set; } = new(0.22f, 0.32f, 0.48f, 1f);

        /// <summary>Choice button pressed state color.</summary>
        public ThemeColor ChoicePressedColor { get; set; } = new(0.10f, 0.20f, 0.35f, 1f);

        /// <summary>Choice button disabled/locked state color.</summary>
        public ThemeColor ChoiceDisabledColor { get; set; } = new(0.15f, 0.15f, 0.18f, 0.6f);

        /// <summary>Choice button text color.</summary>
        public ThemeColor ChoiceTextColor { get; set; } = new(0.92f, 0.94f, 0.96f, 1f);

        /// <summary>Text symbol for the continue indicator.</summary>
        public string ContinueIndicatorText { get; set; } = "▼";

        /// <summary>Continue indicator color.</summary>
        public ThemeColor ContinueIndicatorColor { get; set; } = new(1f, 0.88f, 0.45f, 0.8f);
    }

    /// <summary>
    /// Pure C# theme engine providing fallback resolution and built-in theme presets
    /// (Fantasy Parchment, Modern Minimal Dark/Silver, Retro 8-Bit Pixel, Cyber Gold, Clean Minimal White).
    /// </summary>
    public static class ThemeFallbackResolver
    {
        /// <summary>
        /// Resolves a theme configuration, replacing missing, zero-alpha, or invalid values with sensible defaults.
        /// </summary>
        /// <param name="theme">The input theme to validate and resolve.</param>
        /// <returns>A fully resolved ThemeStyleData with guaranteed valid typography and colors.</returns>
        public static ThemeStyleData Resolve(ThemeStyleData? theme)
        {
            var fallback = CreateModernMinimal();
            if (theme == null)
            {
                return fallback;
            }

            var resolved = new ThemeStyleData
            {
                ThemeName = string.IsNullOrWhiteSpace(theme.ThemeName) ? fallback.ThemeName : theme.ThemeName,
                SpeakerNameColor = ResolveColor(theme.SpeakerNameColor, fallback.SpeakerNameColor),
                SpeakerNameSizeMultiplier = theme.SpeakerNameSizeMultiplier <= 0f ? 1f : theme.SpeakerNameSizeMultiplier,
                BodyTextColor = ResolveColor(theme.BodyTextColor, fallback.BodyTextColor),
                BodyTextSizeMultiplier = theme.BodyTextSizeMultiplier <= 0f ? 1f : theme.BodyTextSizeMultiplier,
                PanelTintColor = ResolveColor(theme.PanelTintColor, fallback.PanelTintColor),
                PortraitFrameColor = ResolveColor(theme.PortraitFrameColor, fallback.PortraitFrameColor),
                ChoiceNormalColor = ResolveColor(theme.ChoiceNormalColor, fallback.ChoiceNormalColor),
                ChoiceHighlightedColor = ResolveColor(theme.ChoiceHighlightedColor, fallback.ChoiceHighlightedColor),
                ChoicePressedColor = ResolveColor(theme.ChoicePressedColor, fallback.ChoicePressedColor),
                ChoiceDisabledColor = ResolveColor(theme.ChoiceDisabledColor, fallback.ChoiceDisabledColor),
                ChoiceTextColor = ResolveColor(theme.ChoiceTextColor, fallback.ChoiceTextColor),
                ContinueIndicatorText = string.IsNullOrWhiteSpace(theme.ContinueIndicatorText) ? fallback.ContinueIndicatorText : theme.ContinueIndicatorText,
                ContinueIndicatorColor = ResolveColor(theme.ContinueIndicatorColor, fallback.ContinueIndicatorColor)
            };

            return resolved;
        }

        private static ThemeColor ResolveColor(ThemeColor candidate, ThemeColor fallback)
        {
            // If candidate has 0 alpha (completely transparent or uninitialized), use fallback
            if (candidate.A <= 0.001f)
            {
                return fallback;
            }
            return candidate;
        }

        /// <summary>Creates the built-in Modern Minimal Dark/Silver theme preset.</summary>
        public static ThemeStyleData CreateModernMinimal()
        {
            return new ThemeStyleData
            {
                ThemeName = "Modern Minimal Dark/Silver",
                SpeakerNameColor = new ThemeColor(0.88f, 0.90f, 0.93f, 1f),
                SpeakerNameSizeMultiplier = 1f,
                BodyTextColor = new ThemeColor(0.81f, 0.85f, 0.86f, 1f),
                BodyTextSizeMultiplier = 1f,
                PanelTintColor = new ThemeColor(0.07f, 0.08f, 0.09f, 0.95f),
                PortraitFrameColor = new ThemeColor(0.12f, 0.14f, 0.17f, 0.9f),
                ChoiceNormalColor = new ThemeColor(0.12f, 0.14f, 0.17f, 0.95f),
                ChoiceHighlightedColor = new ThemeColor(0.18f, 0.22f, 0.27f, 1f),
                ChoicePressedColor = new ThemeColor(0.10f, 0.12f, 0.15f, 1f),
                ChoiceDisabledColor = new ThemeColor(0.09f, 0.10f, 0.12f, 0.6f),
                ChoiceTextColor = new ThemeColor(0.96f, 0.97f, 0.98f, 1f),
                ContinueIndicatorText = "▼",
                ContinueIndicatorColor = new ThemeColor(0.56f, 0.64f, 0.68f, 0.85f)
            };
        }

        /// <summary>Creates the built-in Fantasy Parchment theme preset.</summary>
        public static ThemeStyleData CreateFantasyParchment()
        {
            return new ThemeStyleData
            {
                ThemeName = "Fantasy Parchment",
                SpeakerNameColor = new ThemeColor(0.36f, 0.17f, 0.09f, 1f),
                SpeakerNameSizeMultiplier = 1.05f,
                BodyTextColor = new ThemeColor(0.17f, 0.12f, 0.08f, 1f),
                BodyTextSizeMultiplier = 1f,
                PanelTintColor = new ThemeColor(0.96f, 0.91f, 0.76f, 0.96f),
                PortraitFrameColor = new ThemeColor(0.85f, 0.78f, 0.60f, 0.9f),
                ChoiceNormalColor = new ThemeColor(0.92f, 0.84f, 0.66f, 0.95f),
                ChoiceHighlightedColor = new ThemeColor(0.83f, 0.74f, 0.51f, 1f),
                ChoicePressedColor = new ThemeColor(0.75f, 0.65f, 0.44f, 1f),
                ChoiceDisabledColor = new ThemeColor(0.80f, 0.75f, 0.65f, 0.5f),
                ChoiceTextColor = new ThemeColor(0.17f, 0.12f, 0.08f, 1f),
                ContinueIndicatorText = "▼",
                ContinueIndicatorColor = new ThemeColor(0.55f, 0.27f, 0.07f, 0.9f)
            };
        }

        /// <summary>Creates the built-in Retro 8-Bit Pixel theme preset.</summary>
        public static ThemeStyleData CreateRetro8Bit()
        {
            return new ThemeStyleData
            {
                ThemeName = "Retro 8-Bit Pixel",
                SpeakerNameColor = new ThemeColor(0f, 1f, 0f, 1f),
                SpeakerNameSizeMultiplier = 1f,
                BodyTextColor = new ThemeColor(1f, 1f, 1f, 1f),
                BodyTextSizeMultiplier = 1f,
                PanelTintColor = new ThemeColor(0f, 0f, 0f, 0.98f),
                PortraitFrameColor = new ThemeColor(0.1f, 0.1f, 0.1f, 1f),
                ChoiceNormalColor = new ThemeColor(0.07f, 0.07f, 0.07f, 1f),
                ChoiceHighlightedColor = new ThemeColor(0.18f, 0.18f, 0.18f, 1f),
                ChoicePressedColor = new ThemeColor(0.04f, 0.04f, 0.04f, 1f),
                ChoiceDisabledColor = new ThemeColor(0.12f, 0.12f, 0.12f, 0.5f),
                ChoiceTextColor = new ThemeColor(1f, 1f, 0f, 1f),
                ContinueIndicatorText = ">",
                ContinueIndicatorColor = new ThemeColor(0f, 1f, 0f, 1f)
            };
        }

        /// <summary>Creates the built-in Cyber Gold theme preset.</summary>
        public static ThemeStyleData CreateCyberGold()
        {
            return new ThemeStyleData
            {
                ThemeName = "Cyber Gold",
                SpeakerNameColor = new ThemeColor(1f, 0.84f, 0f, 1f),
                SpeakerNameSizeMultiplier = 1.05f,
                BodyTextColor = new ThemeColor(0.89f, 0.91f, 0.94f, 1f),
                BodyTextSizeMultiplier = 1f,
                PanelTintColor = new ThemeColor(0.05f, 0.05f, 0.07f, 0.97f),
                PortraitFrameColor = new ThemeColor(0.15f, 0.14f, 0.08f, 0.9f),
                ChoiceNormalColor = new ThemeColor(0.10f, 0.10f, 0.14f, 0.95f),
                ChoiceHighlightedColor = new ThemeColor(0.25f, 0.22f, 0.08f, 1f),
                ChoicePressedColor = new ThemeColor(1f, 0.84f, 0f, 1f),
                ChoiceDisabledColor = new ThemeColor(0.10f, 0.10f, 0.12f, 0.5f),
                ChoiceTextColor = new ThemeColor(1f, 0.84f, 0f, 1f),
                ContinueIndicatorText = "▼",
                ContinueIndicatorColor = new ThemeColor(1f, 0.84f, 0f, 1f)
            };
        }

        /// <summary>Creates the built-in Clean Minimal White theme preset.</summary>
        public static ThemeStyleData CreateMinimalWhite()
        {
            return new ThemeStyleData
            {
                ThemeName = "Clean Minimal White",
                SpeakerNameColor = new ThemeColor(0.10f, 0.12f, 0.18f, 1f),
                SpeakerNameSizeMultiplier = 1f,
                BodyTextColor = new ThemeColor(0.14f, 0.14f, 0.18f, 1f),
                BodyTextSizeMultiplier = 1f,
                PanelTintColor = new ThemeColor(0.98f, 0.98f, 0.98f, 0.96f),
                PortraitFrameColor = new ThemeColor(0.90f, 0.92f, 0.95f, 0.9f),
                ChoiceNormalColor = new ThemeColor(0.92f, 0.93f, 0.96f, 1f),
                ChoiceHighlightedColor = new ThemeColor(0.82f, 0.88f, 0.98f, 1f),
                ChoicePressedColor = new ThemeColor(0.75f, 0.80f, 0.92f, 1f),
                ChoiceDisabledColor = new ThemeColor(0.85f, 0.85f, 0.88f, 0.6f),
                ChoiceTextColor = new ThemeColor(0.10f, 0.12f, 0.18f, 1f),
                ContinueIndicatorText = "▼",
                ContinueIndicatorColor = new ThemeColor(0.20f, 0.45f, 0.85f, 1f)
            };
        }

        /// <summary>Alias for <see cref="CreateMinimalWhite"/>.</summary>
        public static ThemeStyleData CreateCleanMinimalWhite() => CreateMinimalWhite();

        /// <summary>
        /// Creates the built-in High Contrast accessibility preset: opaque black panel, white text,
        /// larger body type, and a saturated blue choice highlight that keeps white labels readable.
        /// </summary>
        public static ThemeStyleData CreateHighContrast()
        {
            return new ThemeStyleData
            {
                ThemeName = "High Contrast",
                SpeakerNameColor = new ThemeColor(1f, 0.90f, 0f, 1f),
                SpeakerNameSizeMultiplier = 1.15f,
                BodyTextColor = new ThemeColor(1f, 1f, 1f, 1f),
                BodyTextSizeMultiplier = 1.15f,
                PanelTintColor = new ThemeColor(0f, 0f, 0f, 1f),
                PortraitFrameColor = new ThemeColor(1f, 1f, 1f, 1f),
                ChoiceNormalColor = new ThemeColor(0.08f, 0.08f, 0.08f, 1f),
                ChoiceHighlightedColor = new ThemeColor(0f, 0.27f, 0.80f, 1f),
                ChoicePressedColor = new ThemeColor(0f, 0.20f, 0.60f, 1f),
                ChoiceDisabledColor = new ThemeColor(0.25f, 0.25f, 0.25f, 0.8f),
                ChoiceTextColor = new ThemeColor(1f, 1f, 1f, 1f),
                ContinueIndicatorText = "▼",
                ContinueIndicatorColor = new ThemeColor(1f, 0.90f, 0f, 1f)
            };
        }
    }
}
