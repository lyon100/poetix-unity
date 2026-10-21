using System;
using Poetix.Core.Themes;

using Xunit;

namespace Poetix.Tests.CoreTests
{
    public class ThemeFallbackResolverTests
    {
        [Fact]
        public void Resolve_NullTheme_ReturnsModernMinimalFallback()
        {
            var resolved = ThemeFallbackResolver.Resolve(null);

            Assert.NotNull(resolved);
            Assert.Equal("Modern Minimal Dark/Silver", resolved.ThemeName);
            Assert.Equal("▼", resolved.ContinueIndicatorText);
            Assert.True(resolved.SpeakerNameSizeMultiplier > 0f);
            Assert.True(resolved.BodyTextSizeMultiplier > 0f);
        }

        [Fact]
        public void Resolve_ZeroAlphaColors_FallBackToDefaults()
        {
            var invalidTheme = new ThemeStyleData
            {
                ThemeName = "Transparent Test",
                SpeakerNameColor = new ThemeColor(1f, 0f, 0f, 0f), // 0 alpha!
                ContinueIndicatorColor = new ThemeColor(0f, 1f, 0f, 0f) // 0 alpha!
            };

            var resolved = ThemeFallbackResolver.Resolve(invalidTheme);

            // Must fall back to valid colors with alpha > 0
            Assert.True(resolved.SpeakerNameColor.A > 0.5f);
            Assert.True(resolved.ContinueIndicatorColor.A > 0.5f);
        }

        [Theory]
        [InlineData(-1f)]
        [InlineData(0f)]
        [InlineData(-0.5f)]
        public void Resolve_InvalidSizeMultipliers_FallBackToOne(float invalidMultiplier)
        {
            var theme = new ThemeStyleData
            {
                SpeakerNameSizeMultiplier = invalidMultiplier,
                BodyTextSizeMultiplier = invalidMultiplier
            };

            var resolved = ThemeFallbackResolver.Resolve(theme);

            Assert.Equal(1f, resolved.SpeakerNameSizeMultiplier);
            Assert.Equal(1f, resolved.BodyTextSizeMultiplier);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Resolve_MissingIndicatorText_FallsBackToDefault(string? missingText)
        {
            var theme = new ThemeStyleData
            {
                ContinueIndicatorText = missingText!
            };

            var resolved = ThemeFallbackResolver.Resolve(theme);

            Assert.Equal("▼", resolved.ContinueIndicatorText);
        }

        [Fact]
        public void BuiltInPresets_AreAllValidAndDistinct()
        {
            var minimal = ThemeFallbackResolver.CreateModernMinimal();
            var fantasy = ThemeFallbackResolver.CreateFantasyParchment();
            var retro = ThemeFallbackResolver.CreateRetro8Bit();
            var cyber = ThemeFallbackResolver.CreateCyberGold();
            var minimalWhite = ThemeFallbackResolver.CreateMinimalWhite();

            Assert.Equal("Modern Minimal Dark/Silver", minimal.ThemeName);
            Assert.Equal("Fantasy Parchment", fantasy.ThemeName);
            Assert.Equal("Retro 8-Bit Pixel", retro.ThemeName);
            Assert.Equal("Cyber Gold", cyber.ThemeName);
            Assert.Equal("Clean Minimal White", minimalWhite.ThemeName);

            // Indicators
            Assert.Equal("▼", minimal.ContinueIndicatorText);
            Assert.Equal("▼", fantasy.ContinueIndicatorText);
            Assert.Equal(">", retro.ContinueIndicatorText);
            Assert.Equal("▼", cyber.ContinueIndicatorText);
            Assert.Equal("▼", minimalWhite.ContinueIndicatorText);

            // Alphas are solid
            Assert.True(minimal.PanelTintColor.A > 0.8f);
            Assert.True(fantasy.PanelTintColor.A > 0.8f);
            Assert.True(retro.PanelTintColor.A > 0.8f);
            Assert.True(cyber.PanelTintColor.A > 0.8f);
            Assert.True(minimalWhite.PanelTintColor.A > 0.8f);
        }

        [Fact]
        public void CreateMinimalWhite_ProducesExpectedColorsAndStyling()
        {
            var white = ThemeFallbackResolver.CreateMinimalWhite();
            var whiteAlias = ThemeFallbackResolver.CreateCleanMinimalWhite();

            Assert.Equal("Clean Minimal White", white.ThemeName);
            Assert.Equal(white.ThemeName, whiteAlias.ThemeName);

            // Panel
            Assert.Equal(0.98f, white.PanelTintColor.R, 2);
            Assert.Equal(0.98f, white.PanelTintColor.G, 2);
            Assert.Equal(0.98f, white.PanelTintColor.B, 2);
            Assert.Equal(0.96f, white.PanelTintColor.A, 2);

            // Speaker Name
            Assert.Equal(0.10f, white.SpeakerNameColor.R, 2);
            Assert.Equal(0.12f, white.SpeakerNameColor.G, 2);
            Assert.Equal(0.18f, white.SpeakerNameColor.B, 2);
            Assert.Equal(1f, white.SpeakerNameColor.A, 2);

            // Body Text
            Assert.Equal(0.14f, white.BodyTextColor.R, 2);
            Assert.Equal(0.14f, white.BodyTextColor.G, 2);
            Assert.Equal(0.18f, white.BodyTextColor.B, 2);
            Assert.Equal(1f, white.BodyTextColor.A, 2);

            // Choice Buttons
            Assert.Equal(0.92f, white.ChoiceNormalColor.R, 2);
            Assert.Equal(0.93f, white.ChoiceNormalColor.G, 2);
            Assert.Equal(0.96f, white.ChoiceNormalColor.B, 2);

            Assert.Equal(0.82f, white.ChoiceHighlightedColor.R, 2);
            Assert.Equal(0.88f, white.ChoiceHighlightedColor.G, 2);
            Assert.Equal(0.98f, white.ChoiceHighlightedColor.B, 2);

            Assert.Equal(0.75f, white.ChoicePressedColor.R, 2);
            Assert.Equal(0.80f, white.ChoicePressedColor.G, 2);
            Assert.Equal(0.92f, white.ChoicePressedColor.B, 2);

            Assert.Equal(0.85f, white.ChoiceDisabledColor.R, 2);
            Assert.Equal(0.85f, white.ChoiceDisabledColor.G, 2);
            Assert.Equal(0.88f, white.ChoiceDisabledColor.B, 2);
            Assert.Equal(0.6f, white.ChoiceDisabledColor.A, 2);

            Assert.Equal(0.10f, white.ChoiceTextColor.R, 2);
            Assert.Equal(0.12f, white.ChoiceTextColor.G, 2);
            Assert.Equal(0.18f, white.ChoiceTextColor.B, 2);

            // Continue Indicator
            Assert.Equal("▼", white.ContinueIndicatorText);
            Assert.Equal(0.20f, white.ContinueIndicatorColor.R, 2);
            Assert.Equal(0.45f, white.ContinueIndicatorColor.G, 2);
            Assert.Equal(0.85f, white.ContinueIndicatorColor.B, 2);
        }

        [Fact]
        public void Resolve_MinimalWhiteTheme_PreservesAllPropertiesWithoutFallback()
        {
            var white = ThemeFallbackResolver.CreateMinimalWhite();
            var resolved = ThemeFallbackResolver.Resolve(white);

            Assert.Equal("Clean Minimal White", resolved.ThemeName);
            Assert.Equal(white.PanelTintColor, resolved.PanelTintColor);
            Assert.Equal(white.SpeakerNameColor, resolved.SpeakerNameColor);
            Assert.Equal(white.BodyTextColor, resolved.BodyTextColor);
            Assert.Equal(white.ChoiceNormalColor, resolved.ChoiceNormalColor);
            Assert.Equal(white.ChoiceHighlightedColor, resolved.ChoiceHighlightedColor);
            Assert.Equal(white.ChoicePressedColor, resolved.ChoicePressedColor);
            Assert.Equal(white.ChoiceDisabledColor, resolved.ChoiceDisabledColor);
            Assert.Equal(white.ChoiceTextColor, resolved.ChoiceTextColor);
            Assert.Equal(white.ContinueIndicatorColor, resolved.ContinueIndicatorColor);
            Assert.Equal(white.ContinueIndicatorText, resolved.ContinueIndicatorText);
        }

        [Fact]
        public void Presets_UseFontSafeIndicatorGlyphs()
        {
            var minimal = ThemeFallbackResolver.CreateModernMinimal();
            var fantasy = ThemeFallbackResolver.CreateFantasyParchment();
            var retro = ThemeFallbackResolver.CreateRetro8Bit();
            var cyber = ThemeFallbackResolver.CreateCyberGold();
            var white = ThemeFallbackResolver.CreateMinimalWhite();

            // All presets must use font-safe glyphs supported in standard font assets
            Assert.Contains(retro.ContinueIndicatorText, new[] { ">", "▼", "v" });
            Assert.Contains(cyber.ContinueIndicatorText, new[] { ">", "▼", "v" });
            Assert.DoesNotContain("▶", retro.ContinueIndicatorText);
            Assert.DoesNotContain("◆", cyber.ContinueIndicatorText);
        }

        [Fact]
        public void CreateHighContrast_MeetsContrastExpectations()
        {
            var contrast = ThemeFallbackResolver.CreateHighContrast();

            Assert.Equal("High Contrast", contrast.ThemeName);
            Assert.Equal(1f, contrast.PanelTintColor.A, 2);
            Assert.True(contrast.BodyTextSizeMultiplier > 1f);
            // White labels must stay readable on every interactive choice state (WCAG AA: 4.5:1).
            Assert.True(ContrastRatio(contrast.ChoiceTextColor, contrast.ChoiceNormalColor) >= 4.5);
            Assert.True(ContrastRatio(contrast.ChoiceTextColor, contrast.ChoiceHighlightedColor) >= 4.5);
            Assert.True(ContrastRatio(contrast.ChoiceTextColor, contrast.ChoicePressedColor) >= 4.5);
            Assert.True(ContrastRatio(contrast.BodyTextColor, contrast.PanelTintColor) >= 7.0);
            Assert.True(ContrastRatio(contrast.SpeakerNameColor, contrast.PanelTintColor) >= 7.0);
            Assert.Equal(contrast.PanelTintColor, ThemeFallbackResolver.Resolve(contrast).PanelTintColor);
        }

        private static double ContrastRatio(ThemeColor a, ThemeColor b)
        {
            static double Channel(float c) => c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
            static double Luminance(ThemeColor c) => 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
            double la = Luminance(a), lb = Luminance(b);
            return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
        }
    }
}
