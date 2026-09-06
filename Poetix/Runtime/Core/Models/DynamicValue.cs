using System.Text.Json;
using System.Text.Json.Serialization;

namespace Poetix.Core
{

    public class DynamicValue
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = "string";

        [JsonPropertyName("value")]
        public JsonElement Value { get; set; }
    }
}
