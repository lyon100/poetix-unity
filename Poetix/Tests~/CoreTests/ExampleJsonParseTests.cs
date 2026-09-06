using System.IO;
using Xunit;
using Poetix.Core;

namespace Poetix.Tests
{
    public class ExampleJsonParseTests
    {
        [Fact]
        public void ParseStory_ValidatesSampleAdventureStructure_Successfully()
        {
            // Act
            Story story = TestStoryFixture.LoadSampleStory();

            // Assert
            Assert.NotNull(story);
            Assert.Equal("The Forsaken Outpost", story.Title);
            
            // Characters
            Assert.Equal(3, story.Characters.Count);
            Assert.Equal("66d02001a1b2c3d4e5f60001", story.Characters[0].Id);
            Assert.Equal("Old Hunter Kael", story.Characters[0].Name);

            // Scenes
            Assert.Equal(3, story.Scenes.Count);
            Assert.Equal("66d01001a1b2c3d4e5f60001", story.Scenes[0].Id);
            Assert.Equal("Campfire Outpost", story.Scenes[0].Name);

            // Beats
            Assert.Equal(13, story.Beats.Count);
            var firstBeat = story.Beats[0];
            Assert.Equal("66d04001a1b2c3d4e5f60001", firstBeat.Id);
            Assert.Equal("Kael - Campfire Greeting", firstBeat.Name);
            Assert.False(firstBeat.AutoChoice);

            // Lines in first beat
            Assert.Equal(3, firstBeat.Lines.Count);
            Assert.Contains("Greetings, {{Player Name}}", firstBeat.Lines[0].Txt);

            // Choices in first beat
            Assert.Equal(4, firstBeat.Choices.Count);
            Assert.Equal("66d06001a1b2c3d4e5f60001", firstBeat.Choices[0].Id);

            // Blackboard variables
            Assert.Equal(7, story.Blackboard.Count);
            Assert.Contains(story.Blackboard, v => v.Name == "Gold" && v.Value.Type == "number");
            Assert.Contains(story.Blackboard, v => v.Name == "Karma" && v.Value.Type == "number");
        }

        [Fact]
        public void ParseStory_LoadsSampleAdventureStory_Successfully()
        {
            Story story = TestStoryFixture.LoadSampleStory();

            Assert.NotNull(story);
            Assert.Equal("The Forsaken Outpost", story.Title);
            Assert.Equal(3, story.Characters.Count);
            Assert.Equal(7, story.Blackboard.Count);
            Assert.Equal(3, story.Scenes.Count);
            Assert.Equal(13, story.Beats.Count);
        }
    }
}
