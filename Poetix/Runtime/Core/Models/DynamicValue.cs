using System.Text.Json;
using System.Text.Json.Serialization;

namespace Poetix.Core
{

    /// <summary>
    /// Represents a polymorphic value element within a story condition or result,
    /// holding raw JSON data along with its intended story variable type name.
    /// </summary>
    public class DynamicValue
    {
        /// <summary>The type name string (e.g. "string", "number", "boolean").</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = "string";

        /// <summary>The raw JSON element representing the value.</summary>
        [JsonPropertyName("value")]
        public JsonElement Value { get; set; }
    }
}
