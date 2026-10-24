using PoetixSDK.Core.Input;

using Xunit;

namespace PoetixSDK.Tests
{
    public class ChoiceInputSafetyTests
    {
        [Fact]
        public void ShouldAcceptSubmit_SameFrameAsDisplayed_ReturnsFalse()
        {
            bool result = ChoiceInputSafety.ShouldAcceptSubmit(
                timeSinceChoicesShown: 0.5f,
                inputDelay: 0.25f,
                isSpaceKey: false,
                allowSpaceToSubmit: true,
                hasUserNavigated: true,
                requireNavigationBeforeSubmit: false,
                currentFrame: 100,
                choicesDisplayedFrame: 100);

            Assert.False(result);
        }

        [Fact]
        public void ShouldAcceptSubmit_WithinInputDelayBuffer_ReturnsFalse()
        {
            // Rapid space mashing occurring 0.1s after choices presented (grace period is 0.25s)
            bool result = ChoiceInputSafety.ShouldAcceptSubmit(
                timeSinceChoicesShown: 0.1f,
                inputDelay: 0.25f,
                isSpaceKey: true,
                allowSpaceToSubmit: true,
                hasUserNavigated: false,
                requireNavigationBeforeSubmit: false,
                currentFrame: 105,
                choicesDisplayedFrame: 100);

            Assert.False(result);
        }

        [Fact]
        public void ShouldAcceptSubmit_AfterInputDelayBuffer_ReturnsTrue()
        {
            // Legitimate space press occurring 0.3s after choices presented
            bool result = ChoiceInputSafety.ShouldAcceptSubmit(
                timeSinceChoicesShown: 0.3f,
                inputDelay: 0.25f,
                isSpaceKey: true,
                allowSpaceToSubmit: true,
                hasUserNavigated: false,
                requireNavigationBeforeSubmit: false,
                currentFrame: 120,
                choicesDisplayedFrame: 100);

            Assert.True(result);
        }

        [Fact]
        public void ShouldAcceptSubmit_SpaceWhenSpaceDisabled_ReturnsFalse()
        {
            // Space pressed when allowSpaceToSubmit is false
            bool result = ChoiceInputSafety.ShouldAcceptSubmit(
                timeSinceChoicesShown: 1.0f,
                inputDelay: 0.25f,
                isSpaceKey: true,
                allowSpaceToSubmit: false,
                hasUserNavigated: true,
                requireNavigationBeforeSubmit: false,
                currentFrame: 200,
                choicesDisplayedFrame: 100);

            Assert.False(result);
        }

        [Fact]
        public void ShouldAcceptSubmit_EnterWhenSpaceDisabled_ReturnsTrue()
        {
            // Enter/Submit pressed when allowSpaceToSubmit is false (key separation mode)
            bool result = ChoiceInputSafety.ShouldAcceptSubmit(
                timeSinceChoicesShown: 1.0f,
                inputDelay: 0.25f,
                isSpaceKey: false,
                allowSpaceToSubmit: false,
                hasUserNavigated: true,
                requireNavigationBeforeSubmit: false,
                currentFrame: 200,
                choicesDisplayedFrame: 100);

            Assert.True(result);
        }

        [Fact]
        public void ShouldAcceptSubmit_RequireNavigationBeforeSubmit_WithoutNavigation_ReturnsFalse()
        {
            bool result = ChoiceInputSafety.ShouldAcceptSubmit(
                timeSinceChoicesShown: 1.0f,
                inputDelay: 0.25f,
                isSpaceKey: true,
                allowSpaceToSubmit: true,
                hasUserNavigated: false,
                requireNavigationBeforeSubmit: true,
                currentFrame: 200,
                choicesDisplayedFrame: 100);

            Assert.False(result);
        }

        [Fact]
        public void ShouldAcceptSubmit_RequireNavigationBeforeSubmit_WithNavigation_ReturnsTrue()
        {
            bool result = ChoiceInputSafety.ShouldAcceptSubmit(
                timeSinceChoicesShown: 1.0f,
                inputDelay: 0.25f,
                isSpaceKey: true,
                allowSpaceToSubmit: true,
                hasUserNavigated: true,
                requireNavigationBeforeSubmit: true,
                currentFrame: 200,
                choicesDisplayedFrame: 100);

            Assert.True(result);
        }

        [Fact]
        public void ShouldAcceptSubmit_ZeroDelay_ReturnsTrueIfDifferentFrame()
        {
            bool result = ChoiceInputSafety.ShouldAcceptSubmit(
                timeSinceChoicesShown: 0.001f,
                inputDelay: 0f,
                isSpaceKey: true,
                allowSpaceToSubmit: true,
                hasUserNavigated: false,
                requireNavigationBeforeSubmit: false,
                currentFrame: 101,
                choicesDisplayedFrame: 100);

            Assert.True(result);
        }
    }
}
