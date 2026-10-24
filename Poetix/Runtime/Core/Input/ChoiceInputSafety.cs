using System;

namespace PoetixSDK.Core.Input
{
    /// <summary>
    /// Evaluates input safety guards for dialogue branching choices, preventing
    /// accidental selection caused by rapid button mashing during dialogue line skipping.
    /// </summary>
    public static class ChoiceInputSafety
    {
        /// <summary>
        /// Evaluates whether a choice submit action (Space, Enter, Gamepad South) should be accepted or suppressed.
        /// </summary>
        /// <param name="timeSinceChoicesShown">Elapsed time in seconds since choices were presented.</param>
        /// <param name="inputDelay">Grace period duration in seconds (e.g. 0.25s) before submit inputs are accepted.</param>
        /// <param name="isSpaceKey">True if the submit attempt was triggered specifically by the Space key.</param>
        /// <param name="allowSpaceToSubmit">When false, Space key presses are never accepted as choice submissions.</param>
        /// <param name="hasUserNavigated">True if the player has navigated (via arrow keys, WASD, Tab, or pointer hover).</param>
        /// <param name="requireNavigationBeforeSubmit">When true, choices cannot be submitted until explicit navigation has occurred.</param>
        /// <param name="currentFrame">Current engine frame count.</param>
        /// <param name="choicesDisplayedFrame">Frame count when choices were presented.</param>
        /// <returns>True if the submit action is valid and should be processed; false if it must be suppressed.</returns>
        public static bool ShouldAcceptSubmit(
            float timeSinceChoicesShown,
            float inputDelay,
            bool isSpaceKey,
            bool allowSpaceToSubmit,
            bool hasUserNavigated,
            bool requireNavigationBeforeSubmit,
            int currentFrame,
            int choicesDisplayedFrame)
        {
            // 1. Same-frame guard (never allow submission on the exact frame choices were instantiated)
            if (currentFrame >= 0 && choicesDisplayedFrame >= 0 && currentFrame <= choicesDisplayedFrame)
            {
                return false;
            }

            // 2. Space key permission guard (if Space is disabled for choices, ignore all Space presses)
            if (isSpaceKey && !allowSpaceToSubmit)
            {
                return false;
            }

            // 3. Grace period buffer window (prevent rapid mashing skips)
            if (inputDelay > 0f && timeSinceChoicesShown < inputDelay)
            {
                return false;
            }

            // 4. Deliberate navigation guard (if developer requires the player to navigate before confirming)
            if (requireNavigationBeforeSubmit && !hasUserNavigated)
            {
                return false;
            }

            return true;
        }
    }
}
