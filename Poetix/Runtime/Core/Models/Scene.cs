using System.Text.Json.Serialization;

namespace PoetixSDK.Core
{

    /// <summary>A scene that groups a related set of beats together.</summary>
    public class Scene
    {
        /// <summary>Gets or sets the unique scene identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the human-readable scene name.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }
}
