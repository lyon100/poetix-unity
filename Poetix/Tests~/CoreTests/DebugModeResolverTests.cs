using PoetixSDK.Core.Diagnostics;

using Xunit;

namespace PoetixSDK.Tests.CoreTests
{
    public class DebugModeResolverTests
    {
        [Theory]
        [InlineData(DialogueDebugMode.AutoDetect, true, true)]
        [InlineData(DialogueDebugMode.AutoDetect, false, false)]
        [InlineData(DialogueDebugMode.AlwaysOn, true, true)]
        [InlineData(DialogueDebugMode.AlwaysOn, false, true)]
        [InlineData(DialogueDebugMode.AlwaysOff, true, false)]
        [InlineData(DialogueDebugMode.AlwaysOff, false, false)]
        public void IsDebugActive_ResolvesCorrectlyAcrossModesAndEnvironments(DialogueDebugMode mode, bool isEditorOrDebug, bool expected)
        {
            bool actual = DebugModeResolver.IsDebugActive(mode, isEditorOrDebug);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void ShouldShowLockedChoiceReasons_SuppressesInReleaseUnderAutoDetect()
        {
            // In release build, AutoDetect must NEVER reveal internal condition expressions
            bool releaseReasons = DebugModeResolver.ShouldShowLockedChoiceReasons(DialogueDebugMode.AutoDetect, isEditorOrDebugBuild: false);
            Assert.False(releaseReasons);

            // In editor or debug build, AutoDetect permits failure expressions
            bool debugReasons = DebugModeResolver.ShouldShowLockedChoiceReasons(DialogueDebugMode.AutoDetect, isEditorOrDebugBuild: true);
            Assert.True(debugReasons);
        }

        [Fact]
        public void ShouldShowLockedChoiceReasons_AlwaysOff_NeverRevealsReasons()
        {
            Assert.False(DebugModeResolver.ShouldShowLockedChoiceReasons(DialogueDebugMode.AlwaysOff, isEditorOrDebugBuild: true));
            Assert.False(DebugModeResolver.ShouldShowLockedChoiceReasons(DialogueDebugMode.AlwaysOff, isEditorOrDebugBuild: false));
        }

        [Fact]
        public void ShouldEnableDebugHUD_SuppressedInReleaseUnderAutoDetect()
        {
            // Production players must never get HUD cheats
            bool hudInRelease = DebugModeResolver.ShouldEnableDebugHUD(DialogueDebugMode.AutoDetect, isEditorOrDebugBuild: false);
            Assert.False(hudInRelease);

            // Permitted in editor / debug
            bool hudInDebug = DebugModeResolver.ShouldEnableDebugHUD(DialogueDebugMode.AutoDetect, isEditorOrDebugBuild: true);
            Assert.True(hudInDebug);
        }

        [Fact]
        public void ShouldEnableDebugHUD_AlwaysOn_AllowsInReleaseForInternalPlaytests()
        {
            bool hudAlwaysOn = DebugModeResolver.ShouldEnableDebugHUD(DialogueDebugMode.AlwaysOn, isEditorOrDebugBuild: false);
            Assert.True(hudAlwaysOn);
        }

        [Fact]
        public void ShouldEnableDebugHUD_AlwaysOff_BlocksEvenInEditor()
        {
            bool hudAlwaysOff = DebugModeResolver.ShouldEnableDebugHUD(DialogueDebugMode.AlwaysOff, isEditorOrDebugBuild: true);
            Assert.False(hudAlwaysOff);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, true)]
        public void ShouldShowLockedChoices_RespectsUserSetting(bool userSetting, bool expected)
        {
            bool actual = DebugModeResolver.ShouldShowLockedChoices(DialogueDebugMode.AutoDetect, isEditorOrDebugBuild: true, userSetting);
            Assert.Equal(expected, actual);
        }
    }
}
