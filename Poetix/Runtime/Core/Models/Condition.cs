using System.Text.Json.Serialization;

namespace Poetix.Core
{

    /// <summary>
    /// Represents an atomic condition requirement against a story blackboard variable.
    /// </summary>
    public class Condition
    {
        /// <summary>The identifier of the story variable being inspected.</summary>
        [JsonPropertyName("storyVarId")]
        public string StoryVarId { get; set; } = string.Empty;

        /// <summary>The comparison operator symbol (e.g. "==", "!=", "&gt;", "&lt;", "&gt;=", "&lt;=").</summary>
        [JsonPropertyName("operator")]
        public string Operator { get; set; } = "==";

        /// <summary>The expected value to compare against, represented as a string.</summary>
        [JsonPropertyName("value")]
        public string Value { get; set; } = string.Empty;
    }
}
