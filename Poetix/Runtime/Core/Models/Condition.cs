using System.Text.Json.Serialization;

namespace Poetix.Core
{

    public class Condition
    {
        [JsonPropertyName("storyVarId")]
        public string StoryVarId { get; set; } = string.Empty;

        [JsonPropertyName("operator")]
        public string Operator { get; set; } = "==";

        [JsonPropertyName("value")]
        public string Value { get; set; } = string.Empty;
    }
}
