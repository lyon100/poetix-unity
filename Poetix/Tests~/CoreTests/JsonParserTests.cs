using System;

using Poetix.Core;

using Xunit;

namespace Poetix.Tests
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

        [Fact]
        public void Parse_ModelsWithAlternateIdKey_DeserializesCorrectly()
        {
            // Test 1: Story & Beat using "id" instead of "_id", Character, StoryVar, Scene, Choice using "_id" instead of "id"
            string jsonWithSwappedKeys = @"
            {
                ""id"": ""story_custom_id"",
                ""title"": ""Schema Flexibility Test"",
                ""characters"": [
                    { ""_id"": ""char_und"", ""name"": ""Underscore Character"" }
                ],
                ""scenes"": [
                    { ""_id"": ""scene_und"", ""name"": ""Scene Underscore"" }
                ],
                ""blackboard"": [
                    { ""_id"": ""var_und"", ""name"": ""gold"", ""value"": { ""type"": ""number"", ""value"": 100 } }
                ],
                ""beats"": [
                    {
                        ""id"": ""beat_id_prop"",
                        ""name"": ""Beat With Id"",
                        ""choices"": [
                            { ""_id"": ""choice_und"", ""text"": ""Choose Me"", ""target"": ""next_beat"" }
                        ]
                    }
                ]
            }";

            Story result1 = JsonParser.ParseStory(jsonWithSwappedKeys);
            Assert.Equal("story_custom_id", result1.Id);
            Assert.Single(result1.Characters);
            Assert.Equal("char_und", result1.Characters[0].Id);
            Assert.Single(result1.Scenes);
            Assert.Equal("scene_und", result1.Scenes[0].Id);
            Assert.Single(result1.Blackboard);
            Assert.Equal("var_und", result1.Blackboard[0].Id);
            Assert.Single(result1.Beats);
            Assert.Equal("beat_id_prop", result1.Beats[0].Id);
            Assert.Single(result1.Beats[0].Choices);
            Assert.Equal("choice_und", result1.Beats[0].Choices[0].Id);

            // Test 2: Standard primary keys (Story & Beat use "_id", Character, StoryVar, Scene, Choice use "id")
            string jsonWithStandardKeys = @"
            {
                ""_id"": ""story_primary"",
                ""title"": ""Standard Primary Schema"",
                ""characters"": [
                    { ""id"": ""char_standard"", ""name"": ""Standard Char"" }
                ],
                ""scenes"": [
                    { ""id"": ""scene_standard"", ""name"": ""Standard Scene"" }
                ],
                ""blackboard"": [
                    { ""id"": ""var_standard"", ""name"": ""karma"", ""value"": { ""type"": ""number"", ""value"": 5 } }
                ],
                ""beats"": [
                    {
                        ""_id"": ""beat_primary"",
                        ""name"": ""Primary Beat"",
                        ""choices"": [
                            { ""id"": ""choice_standard"", ""text"": ""Go Next"", ""target"": ""target_beat"" }
                        ]
                    }
                ]
            }";

            Story result2 = JsonParser.ParseStory(jsonWithStandardKeys);
            Assert.Equal("story_primary", result2.Id);
            Assert.Single(result2.Characters);
            Assert.Equal("char_standard", result2.Characters[0].Id);
            Assert.Single(result2.Scenes);
            Assert.Equal("scene_standard", result2.Scenes[0].Id);
            Assert.Single(result2.Blackboard);
            Assert.Equal("var_standard", result2.Blackboard[0].Id);
            Assert.Single(result2.Beats);
            Assert.Equal("beat_primary", result2.Beats[0].Id);
            Assert.Single(result2.Beats[0].Choices);
            Assert.Equal("choice_standard", result2.Beats[0].Choices[0].Id);
        }

        [Fact]
        public void Parse_LinesAndChoicesOutOfOrder_SortsByOrderAndBreaksTiesById()
        {
            string json = @"
            {
                ""_id"": ""story_order"",
                ""title"": ""Order Test"",
                ""beats"": [
                    {
                        ""_id"": ""beat_1"",
                        ""name"": ""Intro"",
                        ""lines"": [
                            { ""id"": ""line_c"", ""order"": ""a2"", ""txt"": ""Third"" },
                            { ""id"": ""line_b"", ""order"": ""a0"", ""txt"": ""Second (tie-break)"" },
                            { ""id"": ""line_a"", ""order"": ""a0"", ""txt"": ""First (tie-break)"" }
                        ],
                        ""choices"": [
                            { ""id"": ""ch_2"", ""order"": ""a1"", ""txt"": ""Choice 2"", ""nextBeatId"": ""beat_1"" },
                            { ""id"": ""ch_3"", ""order"": ""a0"", ""txt"": ""Choice 1B (tie-break)"", ""nextBeatId"": ""beat_1"" },
                            { ""id"": ""ch_1"", ""order"": ""a0"", ""txt"": ""Choice 1A (tie-break)"", ""nextBeatId"": ""beat_1"" }
                        ]
                    }
                ]
            }";

            Story story = JsonParser.ParseStory(json);
            Beat beat = story.Beats[0];

            Assert.Equal(new[] { "line_a", "line_b", "line_c" }, new[] { beat.Lines[0].Id, beat.Lines[1].Id, beat.Lines[2].Id });
            Assert.Equal(new[] { "ch_1", "ch_3", "ch_2" }, new[] { beat.Choices[0].Id, beat.Choices[1].Id, beat.Choices[2].Id });
        }
    }
}
