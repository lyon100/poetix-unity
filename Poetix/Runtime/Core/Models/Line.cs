using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Poetix.Core
{

    /// <summary>
    /// A single dialogue line belonging to a <see cref="Beat"/>,
    /// optionally gated by conditions and capable of applying variable mutations.
    /// </summary>
    public class Line : Conditional
    {
        /// <summary>Gets or sets the unique line identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the fractional-indexing order string defining line sequence.</summary>
        [JsonPropertyName("order")]
        public string Order { get; set; } = string.Empty;

        /// <summary>Gets or sets the dialogue text displayed to the player.</summary>
        [JsonPropertyName("txt")]
        public string Txt { get; set; } = string.Empty;

        /// <summary>Gets or sets the ID of the character speaking this line.</summary>
        [JsonPropertyName("characterId")]
        public string CharacterId { get; set; } = string.Empty;

        /// <summary>Fallback property to support JSON payloads using "charId" instead of "characterId".</summary>
        [JsonPropertyName("charId")]
        public string FallbackCharId
        {
            get => CharacterId;
            set
            {
                if (string.IsNullOrEmpty(CharacterId))
                {
                    CharacterId = value;
                }
            }
        }

        /// <summary>Gets or sets the variable mutations applied when this line is shown.</summary>
        [JsonPropertyName("results")]
        public List<Result> Results { get; set; } = new();
    }
}
