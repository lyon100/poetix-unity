using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PoetixSDK.Core
{

    /// <summary>
    /// Custom <see cref="JsonConverter{T}"/> that serialises and deserialises
    /// <see cref="StoryValue"/> as a native JSON number, boolean, or string.
    /// </summary>
    public class StoryValueJsonConverter : JsonConverter<StoryValue>
    {
        /// <inheritdoc/>
        public override StoryValue Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                throw new JsonException("StoryValue cannot be null. Expected number, boolean, or string.");
            }

            if (reader.TokenType == JsonTokenType.StartObject || reader.TokenType == JsonTokenType.StartArray)
            {
                throw new JsonException($"StoryValue does not support complex JSON token '{reader.TokenType}'. Expected number, boolean, or string.");
            }

            using var doc = JsonDocument.ParseValue(ref reader);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Null || root.ValueKind == JsonValueKind.Object || root.ValueKind == JsonValueKind.Array)
            {
                throw new JsonException($"StoryValue does not support JSON value kind '{root.ValueKind}'. Expected number, boolean, or string.");
            }

            if (StoryValue.TryFromJsonElement(root, null, out var sv))
            {
                return sv;
            }

            throw new JsonException($"Failed to deserialize StoryValue from JSON '{root.GetRawText()}'.");
        }

        /// <inheritdoc/>
        public override void Write(Utf8JsonWriter writer, StoryValue value, JsonSerializerOptions options)
        {
            switch (value.Type)
            {
                case StoryVarType.Number:
                    writer.WriteNumberValue(value.NumberValue);
                    break;
                case StoryVarType.Boolean:
                    writer.WriteBooleanValue(value.BoolValue);
                    break;
                case StoryVarType.String:
                    writer.WriteStringValue(value.StringValue);
                    break;
            }
        }
    }
}
