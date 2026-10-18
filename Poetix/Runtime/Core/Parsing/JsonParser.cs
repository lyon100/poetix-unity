#nullable enable
using System;
using System.Collections.Generic;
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
            if (story == null)
            {
                throw new InvalidOperationException("Failed to deserialize story JSON payload.");
            }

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
    }
}
