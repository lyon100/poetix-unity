namespace Poetix.Core.Diagnostics
{
    /// <summary>
    /// Pure C# resolver for production safety and debug mode resolution across standard dialogue UI and debug tooling.
    /// </summary>
    public static class DebugModeResolver
    {
        /// <summary>
        /// Determines whether developer debug features are active given the configured mode and build environment.
        /// </summary>
        /// <param name="mode">The configured debug mode.</param>
        /// <param name="isEditorOrDebugBuild">True if running inside the Editor or in a development/debug build.</param>
        /// <returns>True if debug features should be active; otherwise false.</returns>
        public static bool IsDebugActive(DialogueDebugMode mode, bool isEditorOrDebugBuild)
        {
            return mode switch
            {
                DialogueDebugMode.AlwaysOn => true,
                DialogueDebugMode.AlwaysOff => false,
                DialogueDebugMode.AutoDetect => isEditorOrDebugBuild,
                _ => false
            };
        }

        /// <summary>
        /// Determines whether internal condition failure expressions (e.g. variable comparisons) should be revealed to players.
        /// </summary>
        /// <param name="mode">The configured debug mode.</param>
        /// <param name="isEditorOrDebugBuild">True if running inside the Editor or in a development/debug build.</param>
        /// <returns>True if locked choice failure reasons may be displayed; otherwise false.</returns>
        public static bool ShouldShowLockedChoiceReasons(DialogueDebugMode mode, bool isEditorOrDebugBuild)
        {
            return IsDebugActive(mode, isEditorOrDebugBuild);
        }

        /// <summary>
        /// Determines whether locked (unmet) choices should be visible in the dialogue UI.
        /// </summary>
        /// <param name="mode">The configured debug mode.</param>
        /// <param name="isEditorOrDebugBuild">True if running inside the Editor or in a development/debug build.</param>
        /// <param name="showLockedChoicesSetting">The inspector setting for showing locked choices.</param>
        /// <returns>True if locked choices should be rendered; otherwise false.</returns>
        public static bool ShouldShowLockedChoices(DialogueDebugMode mode, bool isEditorOrDebugBuild, bool showLockedChoicesSetting)
        {
            if (!showLockedChoicesSetting)
            {
                return false;
            }

            // In AutoDetect or AlwaysOff release environments, locked choices can still be displayed
            // if configured by design, but reasons are suppressed via ShouldShowLockedChoiceReasons.
            return true;
        }

        /// <summary>
        /// Determines whether the Developer Debug HUD and its keyboard shortcuts (F1/Tab/~, F5/F9) should be active.
        /// </summary>
        /// <param name="mode">The configured debug mode.</param>
        /// <param name="isEditorOrDebugBuild">True if running inside the Editor or in a development/debug build.</param>
        /// <returns>True if the Developer Debug HUD should be operational.</returns>
        public static bool ShouldEnableDebugHUD(DialogueDebugMode mode, bool isEditorOrDebugBuild)
        {
            return IsDebugActive(mode, isEditorOrDebugBuild);
        }
    }
}
