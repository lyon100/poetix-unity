using System;
using System.IO;
using Xunit;
using DialogueSystem.Core;

namespace DialogueSystem.Tests.CoreTests
{
    public class StoryConstantsGeneratorTests
    {
        [Fact]
        public void SanitizeIdentifier_TransformsStringsToPascalCaseIdentifiers()
        {
            Assert.Equal("Gold", StoryConstantsGenerator.SanitizeIdentifier("Gold"));
            Assert.Equal("SwordUpgraded", StoryConstantsGenerator.SanitizeIdentifier("Sword Upgraded"));
            Assert.Equal("KaelCampfireGreeting", StoryConstantsGenerator.SanitizeIdentifier("Kael - Campfire Greeting"));
            Assert.Equal("_123Stage", StoryConstantsGenerator.SanitizeIdentifier("123 Stage"));
            Assert.Equal("Class", StoryConstantsGenerator.SanitizeIdentifier("class"));
        }

        [Fact]
        public void GenerateSource_HandlesCollisionsGracefully()
        {
            var story = new Story
            {
                Blackboard = new System.Collections.Generic.List<StoryVar>
                {
                    new StoryVar { Name = "Gold" },
                    new StoryVar { Name = "gold" },
                    new StoryVar { Name = "GOLD" }
                },
                Beats = new System.Collections.Generic.List<Beat>
                {
                    new Beat { Name = "Intro Beat" },
                    new Beat { Name = "Intro-Beat" }
                }
            };

            string code = StoryConstantsGenerator.GenerateSource(story);
            Assert.Contains("public const string Gold = \"Gold\";", code);
            Assert.Contains("public const string Gold_2 = \"gold\";", code);
            Assert.Contains("public const string Gold_3 = \"GOLD\";", code);
            Assert.Contains("public const string IntroBeat = \"Intro Beat\";", code);
            Assert.Contains("public const string IntroBeat_2 = \"Intro-Beat\";", code);
        }

        [Fact]
        public void GenerateSource_GeneratesExpectedConstants_FromSampleStory()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string storyPath = Path.Combine(baseDir, "..", "..", "..", "..", "..", "SampleGame2D", "Assets", "Story", "sample_adventure.story");
            if (!File.Exists(storyPath))
            {
                string dir = Directory.GetCurrentDirectory();
                storyPath = Path.Combine(dir, "..", "SampleGame2D", "Assets", "Story", "sample_adventure.story");
            }

            Assert.True(File.Exists(storyPath), $"Could not find story at {storyPath}");
            string json = File.ReadAllText(storyPath);
            var story = JsonParser.ParseStory(json);

            string generated = StoryConstantsGenerator.GenerateSource(story);

            Assert.Contains("public static class StoryVariables", generated);
            Assert.Contains("public const string Gold = \"Gold\";", generated);
            Assert.Contains("public const string SwordUpgraded = \"Sword Upgraded\";", generated);
            Assert.Contains("public static class StoryBeats", generated);
            Assert.Contains("public const string KaelCampfireGreeting = \"Kael - Campfire Greeting\";", generated);
            Assert.Contains("public static class StoryCharacters", generated);
            Assert.Contains("public const string OldHunterKael = \"66d02001a1b2c3d4e5f60001\";", generated);

            string targetDir = Path.Combine(Path.GetDirectoryName(storyPath)!, "..", "Scripts", "Generated");
            Directory.CreateDirectory(targetDir);
            File.WriteAllText(Path.Combine(targetDir, "StoryConstants.cs"), generated);
        }
    }
}
