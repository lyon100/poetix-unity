using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Poetix.Core
{

    /// <summary>Immutable metadata for a story: title, characters, scenes, and the variable blackboard.</summary>
    public class Story
    {
        /// <summary>Gets or sets the unique story identifier.</summary>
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

        /// <summary>Gets or sets the story title.</summary>
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets a brief logline summarising the story.</summary>
        [JsonPropertyName("logline")]
        public string Logline { get; set; } = string.Empty;

        /// <summary>Gets or sets a longer synopsis.</summary>
        [JsonPropertyName("synopsis")]
        public string Synopsis { get; set; } = string.Empty;

        /// <summary>Gets or sets an elevator-pitch description.</summary>
        [JsonPropertyName("elevatorPitch")]
        public string ElevatorPitch { get; set; } = string.Empty;

        /// <summary>Gets or sets a URI to the story's thumbnail image.</summary>
        [JsonPropertyName("thumbnail")]
        public string Thumbnail { get; set; } = string.Empty;

        /// <summary>Gets or sets the cast of characters appearing in this story.</summary>
        [JsonPropertyName("characters")]
        public List<Character> Characters { get; set; } = new();

        /// <summary>Gets or sets the initial blackboard variable definitions.</summary>
        [JsonPropertyName("blackboard")]
        public List<StoryVar> Blackboard { get; set; } = new();

        /// <summary>Gets or sets the scenes that group beats together.</summary>
        [JsonPropertyName("scenes")]
        public List<Scene> Scenes { get; set; } = new();

        /// <summary>Gets or sets all beats (nodes) in the story graph.</summary>
        [JsonPropertyName("beats")]
        public List<Beat> Beats { get; set; } = new();

        /// <summary>Gets or sets a value indicating whether the drawer UI panel is enabled.</summary>
        [JsonPropertyName("drawer")]
        public bool Drawer { get; set; }

        /// <summary>Gets or sets a value indicating whether voiceover is enabled.</summary>
        [JsonPropertyName("enableVoiceover")]
        public bool EnableVoiceover { get; set; }

        /// <summary>Gets or sets a value indicating whether characters are displayed.</summary>
        [JsonPropertyName("enableCharacters")]
        public bool EnableCharacters { get; set; }

        /// <summary>Gets or sets a value indicating whether internationalisation is enabled.</summary>
        [JsonPropertyName("enableI18n")]
        public bool EnableI18n { get; set; }

        /// <summary>Gets or sets the Unix timestamp (ms) when the story was created.</summary>
        [JsonPropertyName("createdAt")]
        public long CreatedAt { get; set; }

        /// <summary>Gets or sets the Unix timestamp (ms) of the last update.</summary>
        [JsonPropertyName("updatedAt")]
        public long UpdatedAt { get; set; }

        /// <summary>Gets or sets the Unix timestamp (ms) when the story was soft-deleted, or <see langword="null"/> if active.</summary>
        [JsonPropertyName("deletedAt")]
        public long? DeletedAt { get; set; }
    }
}
