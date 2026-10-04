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

            Assert.Equal("Modern Minimal Dark/Silver", minimal.ThemeName);
            Assert.Equal("Fantasy Parchment", fantasy.ThemeName);
            Assert.Equal("Retro 8-Bit Pixel", retro.ThemeName);
            Assert.Equal("Cyber Gold", cyber.ThemeName);

            // Indicators
            Assert.Equal("▼", minimal.ContinueIndicatorText);
            Assert.Equal("▼", fantasy.ContinueIndicatorText);
            Assert.Equal("▶", retro.ContinueIndicatorText);
            Assert.Equal("◆", cyber.ContinueIndicatorText);

            // Alphas are solid
            Assert.True(minimal.PanelTintColor.A > 0.8f);
            Assert.True(fantasy.PanelTintColor.A > 0.8f);
            Assert.True(retro.PanelTintColor.A > 0.8f);
            Assert.True(cyber.PanelTintColor.A > 0.8f);
        }
    }
}
