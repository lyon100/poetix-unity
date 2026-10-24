using System.Text.Json.Serialization;

namespace PoetixSDK.Core
{

    /// <summary>
    /// Represents a state mutation applied to a story blackboard variable.
    /// </summary>
    public class Result
    {
        /// <summary>The identifier of the story variable to modify.</summary>
        [JsonPropertyName("storyVarId")]
        public string StoryVarId { get; set; } = string.Empty;

        /// <summary>The mutation action name ("set", "increment", "decrement").</summary>
        [JsonPropertyName("action")]
        public string Action { get; set; } = "set";

        /// <summary>The value operand to apply.</summary>
        [JsonPropertyName("value")]
        public StoryValue Value { get; set; } = new(string.Empty);
    }
}
