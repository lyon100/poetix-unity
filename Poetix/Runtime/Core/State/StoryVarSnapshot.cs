namespace PoetixSDK.Core
{

    /// <summary>
    /// An immutable snapshot of a single blackboard variable at a given point in time,
    /// as returned by <see cref="SceneSimulatorManager.GetCopyOfStateVars"/>.
    /// </summary>
    public class StoryVarSnapshot
    {
        /// <summary>Gets or sets the variable identifier.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the human-readable variable name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the declared type of the variable.</summary>
        public StoryVarType Type { get; set; }

        /// <summary>Gets or sets the current value of the variable.</summary>
        public StoryValue Value { get; set; }
    }
}
