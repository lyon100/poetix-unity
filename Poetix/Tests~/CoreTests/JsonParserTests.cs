using System;
using System.IO;
using System.Text.Json;

using PoetixSDK.Core;

using Xunit;

namespace PoetixSDK.Tests
{
    public class JsonParserTests
    {
        [Fact]
        public void Parse_ValidExportEnvelope_ReturnsStoryObject()
        {
            string json = @"
            {
                ""formatVersion"": 1,
                ""story"": {
                    ""_id"": ""story_1"",
                    ""title"": ""Test""
                },
                ""beats"": [
                    { ""_id"": ""beat_1"", ""name"": ""Intro"" }
                ]
            }";

            Story result = JsonParser.ParseStory(json);

            Assert.NotNull(result);
            Assert.Equal("story_1", result.Id);
            Assert.Equal("Test", result.Title);
            Assert.Single(result.Beats);
            Assert.Equal("beat_1", result.Beats[0].Id);
        }

        [Fact]
        public void Parse_TwoStringOverload_CombinesStoryAndBeats()
        {
            string storyJson = @"{ ""_id"": ""story_split"", ""title"": ""Split Story"", ""blackboard"": [ { ""id"": ""v1"", ""name"": ""Gold"", ""type"": ""number"", ""value"": 25 } ] }";
            string beatsJson = @"[ { ""_id"": ""beat_1"", ""name"": ""Intro"", ""lines"": [ { ""id"": ""l1"", ""order"": ""a0"", ""txt"": ""Hi"" } ] } ]";

            Story result = JsonParser.ParseStory(storyJson, beatsJson);

            Assert.Equal("story_split", result.Id);
            Assert.Equal("Split Story", result.Title);
            Assert.Single(result.Blackboard);
            Assert.Equal("v1", result.Blackboard[0].Id);
            Assert.Equal("number", result.Blackboard[0].Type);
            Assert.Equal(25.0, result.Blackboard[0].Value.NumberValue);
            Assert.Single(result.Beats);
            Assert.Equal("beat_1", result.Beats[0].Id);
        }

        [Theory]
        [InlineData(2)]
        [InlineData(99)]
        [InlineData(0)]
        public void Parse_UnsupportedFormatVersion_ThrowsNotSupportedException(int version)
        {
            string json = $@"{{ ""formatVersion"": {version}, ""story"": {{ ""_id"": ""s1"", ""title"": ""Future"" }}, ""beats"": [] }}";

            Assert.Throws<NotSupportedException>(() => JsonParser.ParseStory(json));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Parse_NullOrWhitespace_ThrowsArgumentException(string? invalidJson)
        {
            var ex = Assert.Throws<ArgumentException>(() => JsonParser.ParseStory(invalidJson!));
            Assert.Contains("cannot be null or empty", ex.Message);
        }

        [Fact]
        public void Parse_StandardWebAppSchemaKeys_DeserializesCorrectly()
        {
            string json = @"
            {
                ""formatVersion"": 1,
                ""story"": {
                    ""_id"": ""story_primary"",
                    ""title"": ""Standard Primary Schema"",
                    ""characters"": [
                        { ""id"": ""char_standard"", ""name"": ""Standard Char"" }
                    ],
                    ""scenes"": [
                        { ""id"": ""scene_standard"", ""name"": ""Standard Scene"" }
                    ],
                    ""blackboard"": [
                        { ""id"": ""var_num"", ""name"": ""karma"", ""type"": ""number"", ""value"": 5 },
                        { ""id"": ""var_bool"", ""name"": ""flag"", ""type"": ""boolean"", ""value"": true },
                        { ""id"": ""var_str"", ""name"": ""title"", ""type"": ""string"", ""value"": ""Knight"" }
                    ]
                },
                ""beats"": [
                    {
                        ""_id"": ""beat_primary"",
                        ""name"": ""Primary Beat"",
                        ""choices"": [
                            {
                                ""id"": ""choice_standard"",
                                ""order"": ""a0"",
                                ""txt"": ""Go Next"",
                                ""nextBeatId"": ""target_beat"",
                                ""conditions"": [
                                    { ""storyVarId"": ""var_num"", ""operator"": "">="", ""value"": 5 }
                                ],
                                ""results"": [
                                    { ""storyVarId"": ""var_bool"", ""action"": ""set"", ""value"": false }
                                ]
                            }
                        ]
                    }
                ]
            }";

            Story result = JsonParser.ParseStory(json);
            Assert.Equal("story_primary", result.Id);
            Assert.Single(result.Characters);
            Assert.Equal("char_standard", result.Characters[0].Id);
            Assert.Single(result.Scenes);
            Assert.Equal("scene_standard", result.Scenes[0].Id);
            Assert.Equal(3, result.Blackboard.Count);
            Assert.Equal(5.0, result.Blackboard[0].Value.NumberValue);
            Assert.True(result.Blackboard[1].Value.BoolValue);
            Assert.Equal("Knight", result.Blackboard[2].Value.StringValue);
            Assert.Single(result.Beats);
            Assert.Equal("beat_primary", result.Beats[0].Id);
            Assert.Single(result.Beats[0].Choices);
            Assert.Equal("choice_standard", result.Beats[0].Choices[0].Id);
            Assert.Equal(StoryVarType.Number, result.Beats[0].Choices[0].Conditions[0].Value.Type);
            Assert.Equal(5.0, result.Beats[0].Choices[0].Conditions[0].Value.NumberValue);
            Assert.Equal(StoryVarType.Boolean, result.Beats[0].Choices[0].Results[0].Value.Type);
            Assert.False(result.Beats[0].Choices[0].Results[0].Value.BoolValue);
        }

        [Fact]
        public void Parse_StoryVarValueMismatchWithDeclaredType_ThrowsJsonException()
        {
            string json = @"
            {
                ""formatVersion"": 1,
                ""story"": {
                    ""_id"": ""s1"",
                    ""title"": ""Mismatch"",
                    ""blackboard"": [
                        { ""id"": ""v1"", ""name"": ""Gold"", ""type"": ""number"", ""value"": ""not_a_number"" }
                    ]
                },
                ""beats"": []
            }";

            Assert.Throws<JsonException>(() => JsonParser.ParseStory(json));
        }

        [Fact]
        public void Parse_LinesAndChoicesOutOfOrder_SortsByOrderAndBreaksTiesById()
        {
            string json = @"
            {
                ""formatVersion"": 1,
                ""story"": {
                    ""_id"": ""story_order"",
                    ""title"": ""Order Test""
                },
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

        [Fact]
        public void Parse_RubensDaggerFixture_LoadsAndValidatesWithZeroErrors()
        {
            string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Fixtures", "rubens_dagger.poetix"));
            Assert.True(File.Exists(path), $"Fixture must exist at {path}");

            Story story = JsonParser.ParseStory(File.ReadAllText(path));
            Assert.Equal("Ruben's Dagger", story.Title);
            Assert.NotEmpty(story.Beats);
            Assert.NotEmpty(story.Blackboard);

            var report = StoryValidator.Validate(story);
            Assert.True(report.IsValid, $"Expected Ruben's Dagger to be valid, but got errors: {string.Join("; ", report.Errors)}");
        }

        [Fact]
        public void Parse_HigherFormatVersion_ThrowsNotSupportedException()
        {
            string json = @"
            {
                ""formatVersion"": 99,
                ""story"": {
                    ""_id"": ""story_future"",
                    ""title"": ""Future Story""
                },
                ""beats"": [
                    { ""_id"": ""beat_1"", ""name"": ""Intro"" }
                ]
            }";

            var ex = Assert.Throws<NotSupportedException>(() => JsonParser.ParseStory(json));
            Assert.Contains("99", ex.Message);
            Assert.Contains("formatVersion", ex.Message);
        }

        [Fact]
        public void Parse_MissingBeatsProperty_ThrowsJsonException()
        {
            string json = @"
            {
                ""formatVersion"": 1,
                ""story"": {
                    ""_id"": ""story_no_beats"",
                    ""title"": ""No Beats""
                }
            }";

            Assert.Throws<JsonException>(() => JsonParser.ParseStory(json));
        }

        [Fact]
        public void Parse_NonArrayBeatsProperty_ThrowsJsonException()
        {
            string json = @"
            {
                ""formatVersion"": 1,
                ""story"": {
                    ""_id"": ""story_bad_beats"",
                    ""title"": ""Bad Beats""
                },
                ""beats"": ""not_an_array""
            }";

            Assert.Throws<JsonException>(() => JsonParser.ParseStory(json));
        }
    }
}
