using System.IO;
using Xunit;
using DialogueSystem.Core;

namespace DialogueSystem.Tests
{
    public class ExampleJsonParseTests
    {
        [Fact]
        public void ParseStory_LoadsExampleJson_Successfully()
        {
            // Arrange
            // Since this test runs in bin/Debug/net8.0, we traverse up to find the project root example.json
            string jsonPath = Path.Combine("..", "..", "..", "..", "example.json");
            string json = File.ReadAllText(jsonPath);

            // Act
            Story story = JsonParser.ParseStory(json);

            // Assert
            Assert.NotNull(story);
            Assert.Equal("Untitled", story.Title);
            
            // It has characters?
            Assert.Single(story.Characters);
            Assert.Equal("1f769b90-abb7-4aeb-a110-fc2f4e48552f", story.Characters[0].Id);
            Assert.Equal("New Character", story.Characters[0].Name);

            // It has scenes?
            Assert.Single(story.Scenes);
            Assert.Equal("5041f077-d3e9-4734-acfa-f7f94f9ff55a", story.Scenes[0].Id);

            // It has beats?
            Assert.Equal(4, story.Beats.Count);
            
            var firstBeat = story.Beats[0];
            Assert.Equal("68eab32a23ec4c70b304bdfa", firstBeat.Id);
            Assert.Equal("fgfgdfg", firstBeat.Name);
            Assert.False(firstBeat.AutoChoice);

            // Check lines in first beat
            Assert.Equal(3, firstBeat.Lines.Count);
            Assert.Equal("treterter ret\nterter\ntretr\nt", firstBeat.Lines[1].Txt);

            // Check conditions in 3rd line
            Assert.Equal(2, firstBeat.Lines[2].Conditions.Count);
            Assert.Equal("&&", firstBeat.Lines[2].Logic);

            // Check choices in first beat
            Assert.Equal(2, firstBeat.Choices.Count);
        }

        [Fact]
        public void ParseStory_LoadsSampleAdventureStory_Successfully()
        {
            string jsonPath = Path.Combine("..", "..", "..", "..", "sample_adventure.story");
            string json = File.ReadAllText(jsonPath);

            Story story = JsonParser.ParseStory(json);

            Assert.NotNull(story);
            Assert.Equal("The Forsaken Outpost", story.Title);
            Assert.Equal(3, story.Characters.Count);
            Assert.Equal(7, story.Blackboard.Count);
            Assert.Equal(3, story.Scenes.Count);
            Assert.Equal(13, story.Beats.Count);
        }
    }
}
