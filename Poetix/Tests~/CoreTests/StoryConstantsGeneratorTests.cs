using System;
using System.IO;

using PoetixSDK.Core;

using Xunit;

namespace PoetixSDK.Tests.CoreTests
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
            var story = TestStoryFixture.LoadSampleStory();

            string generated = StoryConstantsGenerator.GenerateSource(story);

            Assert.Contains("public static class StoryVariables", generated);
            Assert.Contains("public const string Gold = \"Gold\";", generated);
            Assert.Contains("public const string SwordUpgraded = \"Sword Upgraded\";", generated);
            Assert.Contains("public static class StoryBeats", generated);
            Assert.Contains("public const string KaelCampfireGreeting = \"Kael - Campfire Greeting\";", generated);
            Assert.Contains("public static class StoryCharacters", generated);
            Assert.Contains("public const string OldHunterKael = \"66d02001a1b2c3d4e5f60001\";", generated);

            string tempDir = Path.Combine(Path.GetTempPath(), "PoetixTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                string filePath = Path.Combine(tempDir, "StoryConstants.cs");
                File.WriteAllText(filePath, generated);
                Assert.True(File.Exists(filePath));
                Assert.True(new FileInfo(filePath).Length > 0);
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }

        [Fact]
        public void GenerateSource_GeneratesStoryScenes_WhenScenesDeclared()
        {
            var story = new Story
            {
                Scenes = new System.Collections.Generic.List<Scene>
                {
                    new Scene { Id = "scene_001", Name = "The Whispering Campfire" },
                    new Scene { Id = "scene_002", Name = "Catacombs Entrance" }
                }
            };

            string code = StoryConstantsGenerator.GenerateSource(story);
            Assert.Contains("public static class StoryScenes", code);
            Assert.Contains("public const string TheWhisperingCampfire = \"scene_001\";", code);
            Assert.Contains("public const string CatacombsEntrance = \"scene_002\";", code);
        }

        [Fact]
        public void GenerateSource_HandlesSpecialCharactersAndDuplicateSceneNames()
        {
            var story = new Story
            {
                Scenes = new System.Collections.Generic.List<Scene>
                {
                    new Scene { Id = "scene_01", Name = "Forest & Ruins!" },
                    new Scene { Id = "scene_02", Name = "Forest & Ruins!" },
                    new Scene { Id = "scene_03", Name = "" }
                }
            };

            string code = StoryConstantsGenerator.GenerateSource(story);
            Assert.Contains("public static class StoryScenes", code);
            Assert.Contains("public const string ForestRuins = \"scene_01\";", code);
            Assert.Contains("public const string ForestRuins_2 = \"scene_02\";", code);
            Assert.Contains("public const string Scene03 = \"scene_03\";", code);
        }
        [Fact]
        public void SanitizeIdentifier_PreservesCamelCaseAndPascalCase()
        {
            Assert.Equal("HasAncientKey", StoryConstantsGenerator.SanitizeIdentifier("hasAncientKey"));
            Assert.Equal("IsPlayerAlive", StoryConstantsGenerator.SanitizeIdentifier("isPlayerAlive"));
            Assert.Equal("MaxHealth", StoryConstantsGenerator.SanitizeIdentifier("maxHealth"));
            Assert.Equal("HasAncientKeyAndShield", StoryConstantsGenerator.SanitizeIdentifier("hasAncientKey_and_shield"));
        }

        [Fact]
        public void EscapeStringLiteral_EscapesSpecialCharactersCorrectly()
        {
            Assert.Equal("Hello\\nWorld", StoryConstantsGenerator.EscapeStringLiteral("Hello\nWorld"));
            Assert.Equal("Line1\\r\\nLine2", StoryConstantsGenerator.EscapeStringLiteral("Line1\r\nLine2"));
            Assert.Equal("Col1\\tCol2", StoryConstantsGenerator.EscapeStringLiteral("Col1\tCol2"));
            Assert.Equal("He said: \\\"Quote\\\"", StoryConstantsGenerator.EscapeStringLiteral("He said: \"Quote\""));
            Assert.Equal("C:\\\\Folder\\\\Sub", StoryConstantsGenerator.EscapeStringLiteral("C:\\Folder\\Sub"));
            Assert.Equal("", StoryConstantsGenerator.EscapeStringLiteral(null!));
        }

        [Fact]
        public void GenerateSource_SkipsSoftDeletedBeats()
        {
            var story = new Story
            {
                Beats = new System.Collections.Generic.List<Beat>
                {
                    new Beat { Id = "b1", Name = "Active Beat", DeletedAt = null },
                    new Beat { Id = "b2", Name = "Deleted Beat", DeletedAt = 1700000000L }
                }
            };

            string code = StoryConstantsGenerator.GenerateSource(story);
            Assert.Contains("ActiveBeat", code);
            Assert.DoesNotContain("DeletedBeat", code);
        }
    }
}
