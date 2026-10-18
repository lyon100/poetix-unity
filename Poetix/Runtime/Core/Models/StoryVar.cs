using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Poetix.Core
{

    /// <summary>
    /// Represents a declared story variable definition parsed from story JSON.
    /// </summary>
    [JsonConverter(typeof(StoryVarJsonConverter))]
    public class StoryVar
    {
        private string? _type;
        private StoryValue _value;
        private bool _hasExplicitValue;

        /// <summary>The unique variable identifier (e.g. "player_gold").</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>The human-readable name of the variable.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>The declared variable type ("number", "boolean", or "string").</summary>
        [JsonPropertyName("type")]
        public string Type
        {
            get
            {
                if (_type != null) return _type;
                if (_hasExplicitValue)
                {
                    return _value.Type switch
                    {
                        StoryVarType.Number => "number",
                        StoryVarType.Boolean => "boolean",
                        _ => "string"
                    };
                }
                return "string";
            }
            set => _type = value;
        }

        /// <summary>The initial value of the variable.</summary>
        [JsonPropertyName("value")]
        public StoryValue Value
        {
            get
            {
                if (_hasExplicitValue) return _value;
                if (EnumHelpers.TryParseStoryVarType(_type, out var parsedType))
                {
                    return parsedType switch
                    {
                        StoryVarType.Number => new StoryValue(0.0),
                        StoryVarType.Boolean => new StoryValue(false),
                        _ => new StoryValue(string.Empty)
                    };
                }
                return _value;
            }
            set
            {
                _value = value;
                _hasExplicitValue = true;
            }
        }

        internal bool HasExplicitValue => _hasExplicitValue;
        internal bool HasInvalidRawValue { get; set; }
    }

    /// <summary>
    /// Custom <see cref="JsonConverter{T}"/> for <see cref="StoryVar"/> that reads the flat
    /// <c>{ id, name, type, value }</c> representation and validates that the JSON token type
    /// of <c>value</c> matches <c>type</c>.
    /// </summary>
    public class StoryVarJsonConverter : JsonConverter<StoryVar>
    {
        /// <inheritdoc/>
        public override StoryVar Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var doc = JsonDocument.ParseValue(ref reader);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new JsonException($"Expected JSON object for StoryVar, got {root.ValueKind}.");
            }

            string id = string.Empty;
            string name = string.Empty;
            string? typeStr = null;
            JsonElement? valueElement = null;

            foreach (var prop in root.EnumerateObject())
            {
                if (string.Equals(prop.Name, "id", StringComparison.OrdinalIgnoreCase))
                {
                    id = prop.Value.GetString() ?? string.Empty;
                }
                else if (string.Equals(prop.Name, "name", StringComparison.OrdinalIgnoreCase))
                {
                    name = prop.Value.GetString() ?? string.Empty;
                }
                else if (string.Equals(prop.Name, "type", StringComparison.OrdinalIgnoreCase))
                {
                    typeStr = prop.Value.GetString();
                }
                else if (string.Equals(prop.Name, "value", StringComparison.OrdinalIgnoreCase))
                {
                    valueElement = prop.Value.Clone();
                }
            }

            if (!EnumHelpers.TryParseStoryVarType(typeStr, out var expectedType))
            {
                throw new JsonException($"Invalid or missing StoryVar type '{typeStr}' for variable '{name}' ({id}).");
            }

            StoryValue parsedValue;
            if (valueElement.HasValue)
            {
                var elem = valueElement.Value;
                bool matchesType = expectedType switch
                {
                    StoryVarType.Number => elem.ValueKind == JsonValueKind.Number && elem.TryGetDouble(out _),
                    StoryVarType.Boolean => elem.ValueKind == JsonValueKind.True || elem.ValueKind == JsonValueKind.False,
                    StoryVarType.String => elem.ValueKind == JsonValueKind.String,
                    _ => false
                };

                if (!matchesType)
                {
                    throw new JsonException($"StoryVar '{name}' ({id}) has type '{typeStr}', but its value '{elem.GetRawText()}' is {elem.ValueKind}.");
                }

                parsedValue = StoryValue.FromJsonElement(elem);
            }
            else
            {
                parsedValue = expectedType switch
                {
                    StoryVarType.Number => new StoryValue(0.0),
                    StoryVarType.Boolean => new StoryValue(false),
                    _ => new StoryValue(string.Empty)
                };
            }

            return new StoryVar
            {
                Id = id,
                Name = name,
                Type = typeStr!,
                Value = parsedValue
            };
        }

        /// <inheritdoc/>
        public override void Write(Utf8JsonWriter writer, StoryVar value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteString("id", value.Id);
            writer.WriteString("name", value.Name);
            writer.WriteString("type", value.Type);
            writer.WritePropertyName("value");
            JsonSerializer.Serialize(writer, value.Value, options);
            writer.WriteEndObject();
        }
    }
}
