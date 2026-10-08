using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Poetix.Core
{

    /// <summary>Represents a single beat (node) in the story graph.</summary>
    public class Beat
    {
        /// <summary>Gets or sets the unique beat identifier.</summary>
        [JsonPropertyName("_id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Fallback property to support JSON payloads using "id" instead of "_id".</summary>
        [JsonPropertyName("id")]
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

        /// <summary>Gets or sets the human-readable beat name.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the beat automatically selects
        /// the first valid choice when all lines have been shown.
        /// </summary>
        [JsonPropertyName("autoChoice")]
        public bool AutoChoice { get; set; }

        /// <summary>Gets or sets the ID of the story this beat belongs to.</summary>
        [JsonPropertyName("storyId")]
        public string StoryId { get; set; } = string.Empty;

        /// <summary>Gets or sets the ID of the scene this beat belongs to.</summary>
        [JsonPropertyName("sceneId")]
        public string SceneId { get; set; } = string.Empty;

        /// <summary>Gets or sets the canvas position of this beat in the editor.</summary>
        [JsonPropertyName("coords")]
        public Coords Coords { get; set; } = new();

        /// <summary>Gets or sets the canvas size of this beat in the editor.</summary>
        [JsonPropertyName("size")]
        public Size Size { get; set; } = new();

        /// <summary>Gets or sets the ordered list of dialogue lines in this beat.</summary>
        [JsonPropertyName("lines")]
        public List<Line> Lines { get; set; } = new();

        /// <summary>Gets or sets the list of choices available at the end of the beat.</summary>
        [JsonPropertyName("choices")]
        public List<Choice> Choices { get; set; } = new();



        /// <summary>Gets or sets the Unix timestamp (ms) when this beat was created.</summary>
        [JsonPropertyName("createdAt")]
        public long CreatedAt { get; set; }

        /// <summary>Gets or sets the Unix timestamp (ms) of the last update.</summary>
        [JsonPropertyName("updatedAt")]
        public long UpdatedAt { get; set; }

        /// <summary>Gets or sets the Unix timestamp (ms) when this beat was soft-deleted, or <see langword="null"/> if active.</summary>
        [JsonPropertyName("deletedAt")]
        public long? DeletedAt { get; set; }
    }
}
