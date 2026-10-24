namespace PoetixSDK.Core
{
    /// <summary>
    /// Why <see cref="SceneSimulatorManager.GoToNextBeatAndApplyResults"/> ended the current dialogue path
    /// instead of moving to a new beat. A story holds many separate paths, so ending one is not the end of the story.
    /// </summary>
    public enum EndReason
    {
        /// <summary>The selected (or auto-matched) choice has no target beat. Its results were still applied.</summary>
        ChoiceWithoutTarget,

        /// <summary>No auto choice condition passed, so there was nowhere to go and no results were applied.</summary>
        NoValidAutoChoice
    }
}
