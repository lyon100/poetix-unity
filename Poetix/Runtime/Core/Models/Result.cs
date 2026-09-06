using System.Text.Json.Serialization;

namespace Poetix.Core
{

    public class Result
    {
        [JsonPropertyName("storyVarId")]
        public string StoryVarId { get; set; } = string.Empty;

        [JsonPropertyName("action")]
        public string Action { get; set; } = "set";

        [JsonPropertyName("value")]
        public string Value { get; set; } = string.Empty;
    }
}
