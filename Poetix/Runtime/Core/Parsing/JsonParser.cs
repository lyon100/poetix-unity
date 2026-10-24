#nullable enable
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PoetixSDK.Core
{

    /// <summary>
    /// Deserialises a story JSON export payload into a <see cref="Story"/> object graph,
    /// and provides serialization/deserialization for save-state DTOs.
    /// </summary>
    public static class JsonParser
    {
        /// <summary>The highest story export <c>formatVersion</c> supported by this SDK.</summary>
        public const int CurrentFormatVersion = 1;

        internal static readonly JsonSerializerOptions DefaultOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            Converters = { new JsonStringEnumConverter(), new StoryValueJsonConverter() },
            WriteIndented = true
        };

        /// <summary>
        /// Parses a JSON export string (<c>{ formatVersion, story, beats }</c>) into a <see cref="Story"/> object.
        /// </summary>
        /// <param name="jsonString">The raw JSON payload.</param>
        /// <returns>The deserialised <see cref="Story"/>.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="jsonString"/> is null or whitespace.</exception>
        /// <exception cref="NotSupportedException">Thrown when <c>formatVersion</c> is greater than <see cref="CurrentFormatVersion"/>.</exception>
        /// <exception cref="InvalidOperationException">Thrown when deserialisation returns <see langword="null"/>.</exception>
        public static Story ParseStory(string jsonString)
        {
            if (string.IsNullOrWhiteSpace(jsonString))
            {
                throw new ArgumentException("JSON string cannot be null or empty.", nameof(jsonString));
            }

            using var doc = JsonDocument.Parse(jsonString, new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            });

            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Null)
            {
                throw new InvalidOperationException("Failed to deserialize story JSON payload.");
            }

            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new JsonException($"Expected root JSON object for story export, got {root.ValueKind}.");
            }

            if (root.TryGetProperty("formatVersion", out var versionProp))
            {
                if (versionProp.ValueKind != JsonValueKind.Number || !versionProp.TryGetInt32(out int formatVersion))
                {
                    throw new JsonException($"Invalid formatVersion '{versionProp.GetRawText()}'. Expected an integer.");
                }

                if (formatVersion > CurrentFormatVersion || formatVersion < 1)
                {
                    throw new NotSupportedException(
                        $"Story export formatVersion {formatVersion} is not supported by this SDK (supported formatVersion is {CurrentFormatVersion}).");
                }
            }

            JsonElement storyElement;
            JsonElement? beatsElement = null;

            if (root.TryGetProperty("story", out var sProp) && sProp.ValueKind == JsonValueKind.Object)
            {
                storyElement = sProp;
                if (root.TryGetProperty("beats", out var bProp) && bProp.ValueKind == JsonValueKind.Array)
                {
                    beatsElement = bProp;
                }
            }
            else if (root.TryGetProperty("snapshot", out var snapProp) &&
                     snapProp.ValueKind == JsonValueKind.Object &&
                     snapProp.TryGetProperty("story", out var snapStoryProp) &&
                     snapStoryProp.ValueKind == JsonValueKind.Object)
            {
                storyElement = snapStoryProp;
                if (snapProp.TryGetProperty("beats", out var snapBeatsProp) && snapBeatsProp.ValueKind == JsonValueKind.Array)
                {
                    beatsElement = snapBeatsProp;
                }
            }
            else
            {
                throw new JsonException("Invalid story export format: root object must contain 'story' and 'beats'.");
            }

            if (!beatsElement.HasValue)
            {
                throw new JsonException("Invalid story export format: root object must contain 'story' and 'beats'.");
            }

            Story? story = JsonSerializer.Deserialize<Story>(storyElement.GetRawText(), DefaultOptions);
            if (story == null)
            {
                throw new InvalidOperationException("Failed to deserialize story JSON payload.");
            }

            if (beatsElement.HasValue)
            {
                var beats = JsonSerializer.Deserialize<List<Beat>>(beatsElement.Value.GetRawText(), DefaultOptions);
                story.Beats = beats ?? new List<Beat>();
            }

            SortBeatElementsByOrder(story.Beats);
            return story;
        }

        /// <summary>
        /// Parses separate <c>story.json</c> and <c>beats.json</c> payloads into a single <see cref="Story"/> object.
        /// </summary>
        /// <param name="storyJson">The raw JSON string for the Story metadata and blackboard.</param>
        /// <param name="beatsJson">The raw JSON string for the Beat array.</param>
        /// <returns>The combined and sorted <see cref="Story"/>.</returns>
        public static Story ParseStory(string storyJson, string beatsJson)
        {
            if (string.IsNullOrWhiteSpace(storyJson))
            {
                throw new ArgumentException("Story JSON string cannot be null or empty.", nameof(storyJson));
            }
            if (string.IsNullOrWhiteSpace(beatsJson))
            {
                throw new ArgumentException("Beats JSON string cannot be null or empty.", nameof(beatsJson));
            }

            Story? story = JsonSerializer.Deserialize<Story>(storyJson, DefaultOptions)
                ?? throw new InvalidOperationException("Failed to deserialize story JSON payload.");
            List<Beat>? beats = JsonSerializer.Deserialize<List<Beat>>(beatsJson, DefaultOptions)
                ?? throw new InvalidOperationException("Failed to deserialize beats JSON payload.");

            story.Beats = beats;
            SortBeatElementsByOrder(story.Beats);
            return story;
        }

        internal static void SortBeatElementsByOrder(IEnumerable<Beat>? beats)
        {
            if (beats == null) return;
            foreach (var beat in beats)
            {
                if (beat == null) continue;
                if (beat.Lines != null && beat.Lines.Count > 1 &&
                    beat.Lines.Exists(l => l != null && !string.IsNullOrEmpty(l.Order)))
                {
                    beat.Lines.Sort((a, b) => CompareByOrder(a?.Order, a?.Id, b?.Order, b?.Id));
                }

                if (beat.Choices != null && beat.Choices.Count > 1 &&
                    beat.Choices.Exists(c => c != null && !string.IsNullOrEmpty(c.Order)))
                {
                    beat.Choices.Sort((a, b) => CompareByOrder(a?.Order, a?.Id, b?.Order, b?.Id));
                }
            }
        }

        internal static int CompareByOrder(string? orderA, string? idA, string? orderB, string? idB)
        {
            int cmp = string.CompareOrdinal(orderA ?? string.Empty, orderB ?? string.Empty);
            return cmp != 0 ? cmp : string.CompareOrdinal(idA ?? string.Empty, idB ?? string.Empty);
        }

        /// <summary>
        /// Serializes a <see cref="SimulatorStateDTO"/> into a formatted JSON string for save-game persistence.
        /// </summary>
        public static string SerializeState(SimulatorStateDTO state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            return JsonSerializer.Serialize(state, DefaultOptions);
        }

        /// <summary>
        /// Deserializes a JSON string into a <see cref="SimulatorStateDTO"/> for save-game restoration.
        /// </summary>
        public static SimulatorStateDTO DeserializeState(string jsonString)
        {
            if (string.IsNullOrWhiteSpace(jsonString))
            {
                throw new ArgumentException("JSON string cannot be null or empty.", nameof(jsonString));
            }

            SimulatorStateDTO? state = JsonSerializer.Deserialize<SimulatorStateDTO>(jsonString, DefaultOptions);
            return state ?? throw new InvalidOperationException("Failed to deserialize SimulatorStateDTO.");
        }

        /// <summary>Serializes a <see cref="SavedGameState"/> (every story's variables and the conversation) to JSON.</summary>
        public static string SerializeGameState(SavedGameState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            return JsonSerializer.Serialize(state, DefaultOptions);
        }

        /// <summary>Deserializes a <see cref="SavedGameState"/> written by <see cref="SerializeGameState"/>.</summary>
        public static SavedGameState DeserializeGameState(string jsonString)
        {
            if (string.IsNullOrWhiteSpace(jsonString))
            {
                throw new ArgumentException("JSON string cannot be null or empty.", nameof(jsonString));
            }

            SavedGameState? state = JsonSerializer.Deserialize<SavedGameState>(jsonString, DefaultOptions);
            return state ?? throw new InvalidOperationException("Failed to deserialize SavedGameState.");
        }
    }
}
