using System.Text.Json.Serialization;

namespace Poetix.Core
{

    /// <summary>
    /// Represents a declared story variable definition parsed from story JSON.
    /// </summary>
    public class StoryVar
    {
        /// <summary>The unique variable identifier (e.g. "player_gold").</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Fallback property to support JSON payloads using "_id" instead of "id".</summary>
        [JsonPropertyName("_id")]
        public string FallbackId
        {
            get => Id;
            set
            {
                if (string.IsNullOrEmpty(Id))
                {
                    Id = value;
                }
            }
        }

        /// <summary>The human-readable name of the variable.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>The initial value and type specification.</summary>
        [JsonPropertyName("value")]
        public DynamicValue Value { get; set; } = new();
    }
}
