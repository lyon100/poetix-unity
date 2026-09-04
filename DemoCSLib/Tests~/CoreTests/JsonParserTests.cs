using System;
using Xunit;
using DialogueSystem.Core;

namespace DialogueSystem.Tests
{
    public class JsonParserTests
    {
        [Fact]
        public void Parse_ValidJsonString_ReturnsStoryObject()
        {
            // Arrange
            string json = @"{ ""title"": ""Test"", ""beats"": [ { ""_id"": ""beat_1"", ""name"": ""Intro"" } ] }";

            // Act
            Story result = JsonParser.ParseStory(json);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Test", result.Title);
            Assert.Single(result.Beats);
            Assert.Equal("beat_1", result.Beats[0].Id);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Parse_NullOrWhitespace_ThrowsArgumentException(string? invalidJson)
        {
            // Act & Assert
            var ex = Assert.Throws<ArgumentException>(() => JsonParser.ParseStory(invalidJson!));
            Assert.Contains("cannot be null or empty", ex.Message);
        }
    }
}
