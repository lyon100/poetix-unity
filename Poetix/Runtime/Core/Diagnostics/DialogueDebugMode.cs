namespace PoetixSDK.Core.Diagnostics
{
    /// <summary>
    /// Controls whether developer diagnostics, debug hotkeys, HUD overlays, and internal condition expressions
    /// are active or suppressed across the dialogue system.
    /// </summary>
    public enum DialogueDebugMode
    {
        /// <summary>
        /// Automatically enabled in Unity Editor and Development Builds; strictly suppressed in Release builds.
        /// </summary>
        AutoDetect = 0,

        /// <summary>
        /// Always enabled regardless of build configuration (use for QA testing and internal playtests).
        /// </summary>
        AlwaysOn = 1,

        /// <summary>
        /// Always disabled. All debug hotkeys, HUD overlays, and internal condition expressions are suppressed.
        /// </summary>
        AlwaysOff = 2
    }
}
