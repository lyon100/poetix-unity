using System;

using PoetixSDK.Core;

using Xunit;

namespace PoetixSDK.Tests
{
    public class StoryValueTests
    {
        [Fact]
        public void FromNumber_CreatesValidNumberStoryValue()
        {
            var val = StoryValue.FromNumber(42.5);

            Assert.Equal(StoryVarType.Number, val.Type);
            Assert.Equal(42.5, val.NumberValue);
            Assert.Equal("42.5", val.ToString());
        }

        [Fact]
        public void FromString_CreatesValidStringStoryValue()
        {
            var val = StoryValue.FromString("Warrior");

            Assert.Equal(StoryVarType.String, val.Type);
            Assert.Equal("Warrior", val.StringValue);
            Assert.Equal("Warrior", val.ToString());
        }

        [Fact]
        public void FromBool_CreatesValidBooleanStoryValue()
        {
            var val = StoryValue.FromBool(true);

            Assert.Equal(StoryVarType.Boolean, val.Type);
            Assert.True(val.BoolValue);
            Assert.Equal("true", val.ToString());
        }

        [Theory]
        [InlineData("123.456", 123.456)]
        [InlineData("0", 0.0)]
        [InlineData("-50.25", -50.25)]
        public void FromRaw_ValidNumberString_ParsesCorrectly(string raw, double expected)
        {
            var val = StoryValue.FromRaw(raw, StoryVarType.Number);

            Assert.Equal(StoryVarType.Number, val.Type);
            Assert.Equal(expected, val.NumberValue, 5);
        }

        [Fact]
        public void FromRaw_InvalidNumberString_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => StoryValue.FromRaw("invalid_number", StoryVarType.Number));
        }

        [Fact]
        public void TryFromRaw_InvalidNumberString_ReturnsFalse()
        {
            bool success = StoryValue.TryFromRaw("invalid_number", StoryVarType.Number, out var val);
            Assert.False(success);
            Assert.Equal(default, val);
        }

        [Fact]
        public void TryFromJsonElement_InvalidNumber_ReturnsFalse()
        {
            using var doc = System.Text.Json.JsonDocument.Parse("\"not_a_number\"");
            bool success = StoryValue.TryFromJsonElement(doc.RootElement, StoryVarType.Number, out var val);
            Assert.False(success);
            Assert.Equal(default, val);
        }

        [Fact]
        public void Equals_SameValues_ReturnsTrue()
        {
            var a = StoryValue.FromNumber(100.0);
            var b = StoryValue.FromNumber(100.0);

            Assert.True(a == b);
            Assert.True(a.Equals(b));
        }

        [Theory]
        [InlineData("null")]
        [InlineData("{}")]
        [InlineData("[]")]
        [InlineData("{\"nested\": 1}")]
        public void StoryValueJsonConverter_ComplexOrNullTokens_ThrowsJsonException(string rawJson)
        {
            var options = new System.Text.Json.JsonSerializerOptions
            {
                Converters = { new StoryValueJsonConverter() }
            };
            Assert.Throws<System.Text.Json.JsonException>(() =>
                System.Text.Json.JsonSerializer.Deserialize<StoryValue>(rawJson, options));
        }
    }
}
