using System.Text.Json.Serialization;

namespace Poetix.Core
{

    /// <summary>A scene that groups a related set of beats together.</summary>
    public class Scene
    {
        /// <summary>Gets or sets the unique scene identifier.</summary>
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

        /// <summary>Gets or sets the human-readable scene name.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }
}
