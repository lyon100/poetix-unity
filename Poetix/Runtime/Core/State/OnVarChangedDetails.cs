namespace PoetixSDK.Core
{

    /// <summary>
    /// Event payload delivered when a blackboard variable changes value during simulation.
    /// </summary>
    public class OnVarChangedDetails
    {
        /// <summary>Gets or sets the ID of the variable that changed.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the human-readable name of the variable that changed.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the value of the variable after the change.</summary>
        public StoryValue NewValue { get; set; }

        /// <summary>Gets or sets the value of the variable before the change.</summary>
        public StoryValue PrevValue { get; set; }
    }
}
