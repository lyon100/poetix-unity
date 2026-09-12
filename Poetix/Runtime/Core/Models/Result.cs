using System.Text.Json.Serialization;

namespace Poetix.Core
{

    /// <summary>
    /// Represents a state mutation applied to a story blackboard variable.
    /// </summary>
    public class Result
    {
        /// <summary>The identifier of the story variable to modify.</summary>
        [JsonPropertyName("storyVarId")]
        public string StoryVarId { get; set; } = string.Empty;

        /// <summary>The mutation action name (e.g. "set", "add", "subtract").</summary>
        [JsonPropertyName("action")]
        public string Action { get; set; } = "set";

        /// <summary>The value operand to apply, represented as a string.</summary>
        [JsonPropertyName("value")]
        public string Value { get; set; } = string.Empty;
    }
}
