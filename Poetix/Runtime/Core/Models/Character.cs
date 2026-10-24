using System.Text.Json.Serialization;

namespace PoetixSDK.Core
{

    /// <summary>Represents a character that can speak dialogue lines.</summary>
    public class Character
    {
        /// <summary>Gets or sets the unique character identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the display name of the character.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets an optional text description of the character.</summary>
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets a URI to the character's avatar image.</summary>
        [JsonPropertyName("img")]
        public string Img { get; set; } = string.Empty;
    }
}
