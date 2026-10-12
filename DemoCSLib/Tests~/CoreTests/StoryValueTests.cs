using DialogueSystem.Core;
using System;
using Xunit;

namespace DialogueSystem.Tests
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
        public void FromRaw_InvalidNumberString_StrictThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => StoryValue.FromRaw("invalid_number", StoryVarType.Number, strict: true));
        }

        [Fact]
        public void FromRaw_InvalidNumberString_LenientFallsBackToZero()
        {
            var val = StoryValue.FromRaw("invalid_number", StoryVarType.Number, strict: false);

            Assert.Equal(StoryVarType.Number, val.Type);
            Assert.Equal(0.0, val.NumberValue);
        }

        [Fact]
        public void Equals_SameValues_ReturnsTrue()
        {
            var a = StoryValue.FromNumber(100.0);
            var b = StoryValue.FromNumber(100.0);

            Assert.True(a == b);
            Assert.True(a.Equals(b));
        }
    }
}
