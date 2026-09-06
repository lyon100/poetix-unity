namespace Poetix.Core
{

    /// <summary>
    /// A simple pairing of a variable ID and its initial runtime value,
    /// used to seed the <see cref="RuntimeBlackboard"/> with externally-provided state
    /// (e.g. save-game data).
    /// </summary>
    public class StateVarIdAndValue
    {
        /// <summary>Gets or sets the ID of the blackboard variable to initialise.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the initial value; may be a primitive, a <see cref="StoryValue"/>, or <see langword="null"/>.</summary>
        public object? Value { get; set; }
    }
}
