using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Poetix.Core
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
            using var doc = JsonDocument.ParseValue(ref reader);
            return StoryValue.FromJsonElement(doc.RootElement);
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
