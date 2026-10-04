using System.Collections.Generic;

using Poetix.Core;

using Xunit;

namespace Poetix.Tests
{
    public class StoryValidatorTests
    {
        [Fact]
        public void Validate_NullStory_ReturnsError()
        {
            var report = StoryValidator.Validate(null);
            Assert.False(report.IsValid);
            Assert.Single(report.Errors);
            Assert.Contains("null", report.Errors[0].Message);
        }

        [Fact]
        public void Validate_ValidStory_ReturnsSuccess()
        {
            var story = new Story
            {
                Characters = new List<Character>
                {
                    new() { Id = "hero", Name = "Hero" }
                },
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "gold", Name = "Gold", Value = new DynamicValue { Type = "number" } }
                },
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "Beat 1",
                        Lines = new List<Line>
                        {
                            new()
                            {
                                Id = "l1",
                                CharacterId = "hero",
                                Conditions = new List<Condition>
                                {
                                    new() { StoryVarId = "gold", Operator = ">", Value = "0" }
                                },
                                Results = new List<Result>
                                {
                                    new() { StoryVarId = "gold", Action = "+=", Value = "10" }
                                }
                            }
                        },
                        Choices = new List<Choice>
                        {
                            new()
                            {
                                Id = "c1",
                                NextBeatId = "b2",
                                Conditions = new List<Condition>
                                {
                                    new() { StoryVarId = "gold", Operator = ">", Value = "5" }
                                },
                                Results = new List<Result>
                                {
                                    new() { StoryVarId = "gold", Action = "-=", Value = "5" }
                                }
                            }
                        }
                    },
                    new()
                    {
                        Id = "b2",
                        Name = "Beat 2"
                    }
                }
            };

            var report = StoryValidator.Validate(story);
            Assert.True(report.IsValid);
            Assert.Empty(report.Errors);
        }

        [Fact]
        public void Validate_MissingReferences_AggregatesAllErrors()
        {
            var story = new Story
            {
                Characters = new List<Character>(), // No characters
                Blackboard = new List<StoryVar>(),  // No variables
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Lines = new List<Line>
                        {
                            new()
                            {
                                Id = "l1",
                                CharacterId = "ghost_npc", // Missing character
                                Conditions = new List<Condition>
                                {
                                    new() { StoryVarId = "missing_var_1" } // Missing variable
                                },
                                Results = new List<Result>
                                {
                                    new() { StoryVarId = "missing_var_2" } // Missing variable
                                }
                            }
                        },
                        Choices = new List<Choice>
                        {
                            new()
                            {
                                Id = "c1",
                                NextBeatId = "nonexistent_beat", // Missing next beat
                                Conditions = new List<Condition>
                                {
                                    new() { StoryVarId = "missing_var_3" }
                                },
                                Results = new List<Result>
                                {
                                    new() { StoryVarId = "missing_var_4" }
                                }
                            }
                        }
                    }
                }
            };

            var report = StoryValidator.Validate(story);
            Assert.False(report.IsValid);
            // Expecting 6 distinct errors aggregated together:
            // 1) missing character ghost_npc
            // 2) missing line condition var missing_var_1
            // 3) missing line result var missing_var_2
            // 4) missing choice next beat nonexistent_beat
            // 5) missing choice condition var missing_var_3
            // 6) missing choice result var missing_var_4
            Assert.Equal(6, report.Errors.Count);

            Assert.Contains(report.Errors, e => e.Message.Contains("ghost_npc") && e.LineId == "l1");
            Assert.Contains(report.Errors, e => e.StoryVarId == "missing_var_1" && e.LineId == "l1");
            Assert.Contains(report.Errors, e => e.StoryVarId == "missing_var_2" && e.LineId == "l1");
            Assert.Contains(report.Errors, e => e.ChoiceId == "c1" && e.Message.Contains("nonexistent_beat"));
            Assert.Contains(report.Errors, e => e.StoryVarId == "missing_var_3" && e.ChoiceId == "c1");
            Assert.Contains(report.Errors, e => e.StoryVarId == "missing_var_4" && e.ChoiceId == "c1");
        }

        [Fact]
        public void Validate_DuplicateBeatIds_ReportsError()
        {
            var story = new Story
            {
                Beats = new List<Beat>
                {
                    new() { Id = "b1", Name = "Beat 1" },
                    new() { Id = "b1", Name = "Duplicate Beat 1" }
                }
            };

            var report = StoryValidator.Validate(story);
            Assert.False(report.IsValid);
            Assert.Single(report.Errors);
            Assert.Contains("Duplicate beat ID", report.Errors[0].Message);
        }

        [Fact]
        public void Validate_ErrorsIncludeHumanReadableBeatName()
        {
            var story = new Story
            {
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "Kael Campfire",
                        Choices = new List<Choice>
                        {
                            new() { Id = "c1", NextBeatId = "nonexistent" }
                        }
                    }
                }
            };

            var report = StoryValidator.Validate(story);
            Assert.False(report.IsValid);
            Assert.Single(report.Errors);

            var error = report.Errors[0];
            Assert.Equal("Kael Campfire", error.BeatName);
            Assert.Equal("b1", error.BeatId);
            Assert.Contains("[Beat: Kael Campfire]", error.ToString());
        }

        [Fact]
        public void Validate_QuickstartAdventureStory_HasZeroErrorsAndWarnings()
        {
            string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Samples~", "Quickstart Demo", "quickstart_adventure.story"));
            Assert.True(System.IO.File.Exists(path), $"Story file must exist at {path}");
            string json = System.IO.File.ReadAllText(path);
            var story = JsonParser.ParseStory(json);
            Assert.NotNull(story);

            var report = StoryValidator.Validate(story);
            Assert.True(report.IsValid, $"Quickstart story should be valid. Errors: {string.Join("; ", report.Errors)}");
            Assert.Empty(report.Errors);
            Assert.Empty(report.Warnings);
        }

        [Fact]
        public void Validate_DuplicateBeatNames_ReportsWarning()
        {
            var story = new Story
            {
                Beats = new List<Beat>
                {
                    new() { Id = "b1", Name = "Intro" },
                    new() { Id = "b2", Name = "Intro" }
                }
            };

            var report = StoryValidator.Validate(story);
            Assert.True(report.IsValid); // Still valid (not an error)
            Assert.Single(report.Warnings);
            Assert.Contains("Duplicate beat name", report.Warnings[0].Message);
            Assert.Equal("Intro", report.Warnings[0].BeatName);
            Assert.Equal("b2", report.Warnings[0].BeatId);
        }

        [Fact]
        public void Validate_DuplicateVariableNames_ReportsWarning()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "v1", Name = "Gold", Value = new DynamicValue { Type = "number" } },
                    new() { Id = "v2", Name = "Gold", Value = new DynamicValue { Type = "number" } }
                }
            };

            var report = StoryValidator.Validate(story);
            Assert.True(report.IsValid);
            Assert.Single(report.Warnings);
            Assert.Contains("Duplicate blackboard variable name", report.Warnings[0].Message);
            Assert.Equal("v2", report.Warnings[0].StoryVarId);
        }

        [Fact]
        public void Validate_BeatWithValidSceneId_ReturnsValid()
        {
            var story = new Story
            {
                Scenes = new List<Scene>
                {
                    new() { Id = "scene_prologue", Name = "Prologue" }
                },
                Beats = new List<Beat>
                {
                    new() { Id = "b1", Name = "Start", SceneId = "scene_prologue" }
                }
            };

            var report = StoryValidator.Validate(story);
            Assert.True(report.IsValid);
            Assert.Empty(report.Errors);
        }

        [Fact]
        public void Validate_BeatWithUndefinedSceneId_ReturnsError()
        {
            var story = new Story
            {
                Scenes = new List<Scene>
                {
                    new() { Id = "scene_prologue", Name = "Prologue" }
                },
                Beats = new List<Beat>
                {
                    new() { Id = "b1", Name = "Start", SceneId = "scene_nonexistent" }
                }
            };

            var report = StoryValidator.Validate(story);
            Assert.False(report.IsValid);
            Assert.Single(report.Errors);
            Assert.Contains("references undefined Scene 'scene_nonexistent'", report.Errors[0].Message);
            Assert.Equal("b1", report.Errors[0].BeatId);
        }

        [Fact]
        public void Validate_DuplicateSceneId_ReportsWarning()
        {
            var story = new Story
            {
                Scenes = new List<Scene>
                {
                    new() { Id = "s1", Name = "Act 1" },
                    new() { Id = "s1", Name = "Act 1 Duplicate" }
                }
            };

            var report = StoryValidator.Validate(story);
            Assert.True(report.IsValid);
            Assert.Single(report.Warnings);
            Assert.Contains("Duplicate scene ID declared: 's1'", report.Warnings[0].Message);
        }

        [Fact]
        public void Validate_BeatWithEmptySceneId_WhenScenesDeclared_IsValid()
        {
            var story = new Story
            {
                Scenes = new List<Scene>
                {
                    new() { Id = "s1", Name = "Act 1" }
                },
                Beats = new List<Beat>
                {
                    new() { Id = "b1", Name = "Start", SceneId = "" },
                    new() { Id = "b2", Name = "Next", SceneId = null! }
                }
            };

            var report = StoryValidator.Validate(story);
            Assert.True(report.IsValid);
            Assert.Empty(report.Errors);
        }

        [Fact]
        public void Validate_ScenesWithNullEntries_HandledGracefully()
        {
            var story = new Story
            {
                Scenes = new List<Scene>
                {
                    null!,
                    new() { Id = "", Name = "Empty ID Scene" },
                    new() { Id = "s1", Name = "Valid Scene" }
                },
                Beats = new List<Beat>
                {
                    new() { Id = "b1", Name = "Start", SceneId = "s1" }
                }
            };

            var report = StoryValidator.Validate(story);
            Assert.True(report.IsValid);
            Assert.Empty(report.Errors);
        }
    }
}
