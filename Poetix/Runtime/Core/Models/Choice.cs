using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Poetix.Core
{

    /// <summary>
    /// Represents a player choice presented at the end of a <see cref="Beat"/>,
    /// optionally gated by conditions.
    /// </summary>
    public class Choice : Conditional
    {
        /// <summary>Gets or sets the unique choice identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the fractional-indexing order string defining choice sequence.</summary>
        [JsonPropertyName("order")]
        public string Order { get; set; } = string.Empty;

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

        /// <summary>Gets or sets the display text shown to the player.</summary>
        [JsonPropertyName("txt")]
        public string Txt { get; set; } = string.Empty;

        /// <summary>Gets or sets the ID of the beat this choice transitions to.</summary>
        [JsonPropertyName("nextBeatId")]
        public string NextBeatId { get; set; } = string.Empty;

        /// <summary>Gets or sets the variable mutations applied when this choice is selected.</summary>
        [JsonPropertyName("results")]
        public List<Result> Results { get; set; } = new();
    }
}
