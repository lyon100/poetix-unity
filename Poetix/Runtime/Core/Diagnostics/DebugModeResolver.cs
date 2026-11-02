namespace PoetixSDK.Core.Diagnostics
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
        /// Determines whether the Developer Debug HUD and its toggle key should be active.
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
