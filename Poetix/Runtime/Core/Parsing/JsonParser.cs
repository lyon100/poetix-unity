#nullable enable
using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Poetix.Core
{

    /// <summary>
    /// Deserialises a story JSON payload into a <see cref="Story"/> object graph,
    /// and provides serialization/deserialization for save-state DTOs.
    /// </summary>
    public static class JsonParser
    {
        private static readonly JsonSerializerOptions DefaultOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            Converters = { new JsonStringEnumConverter(), new StoryValueJsonConverter() },
            WriteIndented = true
        };

        /// <summary>
        /// Parses a JSON string into a <see cref="Story"/> object.
        /// </summary>
        /// <param name="jsonString">The raw JSON payload.</param>
        /// <returns>The deserialised <see cref="Story"/>.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="jsonString"/> is null or whitespace.</exception>
        /// <exception cref="InvalidOperationException">Thrown when deserialisation returns <see langword="null"/>.</exception>
        public static Story ParseStory(string jsonString)
        {
            if (string.IsNullOrWhiteSpace(jsonString))
            {
                throw new ArgumentException("JSON string cannot be null or empty.", nameof(jsonString));
            }

            Story? story = JsonSerializer.Deserialize<Story>(jsonString, DefaultOptions);
            return story ?? throw new InvalidOperationException("Failed to deserialize story JSON payload.");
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
    }
}
