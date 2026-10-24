using System.Collections.Generic;

using PoetixSDK.Core;

using Xunit;

namespace PoetixSDK.Tests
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
                    new() { Id = "gold", Name = "Gold", Type = "number", Value = 0 }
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
                                    new() { StoryVarId = "gold", Operator = ">", Value = 0 }
                                },
                                Results = new List<Result>
                                {
                                    new() { StoryVarId = "gold", Action = "increment", Value = 10 }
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
                                    new() { StoryVarId = "gold", Operator = ">", Value = 5 }
                                },
                                Results = new List<Result>
                                {
                                    new() { StoryVarId = "gold", Action = "decrement", Value = 5 }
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

            Assert.Contains(report.Errors, e => e.Message == "Line 1 in '(unnamed beat)' is spoken by a character that doesn't exist." && e.LineId == "l1");
            Assert.Contains(report.Errors, e => e.StoryVarId == "missing_var_1" && e.LineId == "l1");
            Assert.Contains(report.Errors, e => e.StoryVarId == "missing_var_2" && e.LineId == "l1");
            Assert.Contains(report.Errors, e => e.ChoiceId == "c1" && e.Message == "Choice 1 in '(unnamed beat)' leads to a beat that doesn't exist.");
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
            Assert.Equal("Beat 'Duplicate Beat 1' has the same ID as another beat.", report.Errors[0].Message);
        }

        [Fact]
        public void Validate_BeatMissingId_ReportsError()
        {
            var story = new Story
            {
                Beats = new List<Beat>
                {
                    new() { Id = "", Name = "Nameless Beat" }
                }
            };

            var report = StoryValidator.Validate(story);
            Assert.False(report.IsValid);
            Assert.Contains(report.Errors, e => e.Message == "Beat 'Nameless Beat' has no ID.");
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
            string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Samples~", "Quickstart Demo", "quickstart_adventure.poetix"));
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
            Assert.Equal("Two beats are named 'Intro'. Dialogues are started by beat name, so it's unclear which one starts.", report.Warnings[0].Message);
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
                    new() { Id = "v1", Name = "Gold", Type = "number", Value = 0 },
                    new() { Id = "v2", Name = "Gold", Type = "number", Value = 0 }
                }
            };

            var report = StoryValidator.Validate(story);
            Assert.True(report.IsValid);
            Assert.Single(report.Warnings);
            Assert.Equal("Two variables are named 'Gold'.", report.Warnings[0].Message);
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
            Assert.Equal("Beat 'Start' belongs to a scene that doesn't exist.", report.Errors[0].Message);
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
            Assert.Equal("Scene 'Act 1 Duplicate' has the same ID as another scene.", report.Warnings[0].Message);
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

        [Fact]
        public void Validate_RubensDaggerStory_HasZeroErrors()
        {
            string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Fixtures", "rubens_dagger.poetix"));
            Assert.True(System.IO.File.Exists(path), $"Story file must exist at {path}");
            string json = System.IO.File.ReadAllText(path);
            var story = JsonParser.ParseStory(json);
            Assert.NotNull(story);

            var report = StoryValidator.Validate(story);
            Assert.True(report.IsValid, $"rubens_dagger.poetix should have 0 validation errors. Errors: {string.Join("; ", report.Errors)}");
            Assert.Empty(report.Errors);
        }

        [Fact]
        public void Validate_SoftDeletedBeats_AreSkipped()
        {
            var story = new Story
            {
                Beats = new List<Beat>
                {
                    new() { Id = "b1", Name = "Active Beat" },
                    new()
                    {
                        Id = "b_deleted",
                        Name = "Deleted Beat",
                        DeletedAt = 1700000000L,
                        Choices = new List<Choice>
                        {
                            new() { Id = "c_del", NextBeatId = "nonexistent" }
                        }
                    }
                }
            };

            var report = StoryValidator.Validate(story);
            Assert.True(report.IsValid);
            Assert.Empty(report.Errors);
        }

        [Fact]
        public void Validate_EmptyStoryVarId_EmptyNextBeatId_And_TypeMismatches_ReportErrors()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "v_flag", Name = "Flag", Type = "boolean", Value = false }
                },
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "Start",
                        Lines = new List<Line>
                        {
                            new()
                            {
                                Id = "l1",
                                Conditions = new List<Condition>
                                {
                                    new() { StoryVarId = "", Operator = "==", Value = true },
                                    new() { StoryVarId = "v_flag", Operator = ">", Value = 5 }
                                },
                                Results = new List<Result>
                                {
                                    new() { StoryVarId = "", Action = "set", Value = true },
                                    new() { StoryVarId = "v_flag", Action = "increment", Value = 1 }
                                }
                            }
                        },
                        Choices = new List<Choice>
                        {
                            new() { Id = "c1", NextBeatId = "" }
                        }
                    }
                }
            };

            var report = StoryValidator.Validate(story, allowEmptyNextBeatId: false);
            Assert.False(report.IsValid);
            Assert.Equal(5, report.Errors.Count);
            Assert.Contains(report.Errors, e => e.Message == "A condition on line 1 in 'Start' has no variable selected.");
            Assert.Contains(report.Errors, e => e.Message == "A condition on line 1 in 'Start' uses '>' on 'Flag', which isn't a number.");
            Assert.Contains(report.Errors, e => e.Message == "A result on line 1 in 'Start' has no variable selected.");
            Assert.Contains(report.Errors, e => e.Message == "A result on line 1 in 'Start' uses increment on 'Flag', which isn't a number.");
            Assert.Contains(report.Errors, e => e.Message == "Choice 1 in 'Start' has no target beat.");
        }

        [Fact]
        public void Validate_MissingAndAmbiguousTemplateTokens_ReportWarnings()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "v1", Name = "Dup", Type = "number", Value = 1 },
                    new() { Id = "v2", Name = "Dup", Type = "number", Value = 2 }
                },
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "Start",
                        Lines = new List<Line>
                        {
                            new() { Id = "l1", Txt = "Hello {{MissingVar}} and {{Dup}}!" }
                        },
                        Choices = new List<Choice>
                        {
                            new() { Id = "c1", Txt = "Go {{ChoiceMissing}}", NextBeatId = "b1" }
                        }
                    }
                }
            };

            var report = StoryValidator.Validate(story);
            Assert.True(report.IsValid);
            Assert.Contains(report.Warnings, w => w.LineId == "l1" && w.Message == "Variable 'MissingVar' used in line 1 of 'Start' does not exist.");
            Assert.Contains(report.Warnings, w => w.LineId == "l1" && w.Message == "Variable 'Dup' used in line 1 of 'Start' matches multiple variables.");
            Assert.Contains(report.Warnings, w => w.ChoiceId == "c1" && w.Message == "Variable 'ChoiceMissing' used in choice 1 of 'Start' does not exist.");
        }

        [Fact]
        public void Validate_AutoBeatWithSeveralUnconditionalChoices_ReportsWarning()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "v1", Name = "Gold", Type = "number", Value = 0 }
                },
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "Router",
                        AutoChoice = true,
                        Choices = new List<Choice>
                        {
                            new() { Id = "c1", NextBeatId = "b2" },
                            new() { Id = "c2", NextBeatId = "b2" },
                            new()
                            {
                                Id = "c3",
                                NextBeatId = "b2",
                                Conditions = new List<Condition> { new() { StoryVarId = "v1", Operator = ">", Value = 5 } }
                            }
                        }
                    },
                    new() { Id = "b2", Name = "End" }
                }
            };

            var report = StoryValidator.Validate(story);
            Assert.True(report.IsValid);
            var warning = Assert.Single(report.Warnings);
            Assert.Equal("b1", warning.BeatId);
            Assert.Equal("Beat 'Router' is set to Auto, but 2 of its choices have no conditions. Only one choice can pass in an Auto beat, so reaching it stops the dialogue with an error.", warning.Message);
        }

        [Fact]
        public void Validate_AutoBeatWithOneUnconditionalChoice_IsClean()
        {
            var story = new Story
            {
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "Redirect",
                        AutoChoice = true,
                        Choices = new List<Choice> { new() { Id = "c1", NextBeatId = "b2" } }
                    },
                    new() { Id = "b2", Name = "End" }
                }
            };

            var report = StoryValidator.Validate(story);
            Assert.Empty(report.Errors);
            Assert.Empty(report.Warnings);
        }

        [Fact]
        public void Validate_ChoiceWithoutTextInPlayerBeat_ReportsWarning()
        {
            var story = new Story
            {
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "Crossroads",
                        Choices = new List<Choice>
                        {
                            new() { Id = "c1", Txt = "Go left", NextBeatId = "b1" },
                            new() { Id = "c2", Txt = "  ", NextBeatId = "b1" }
                        }
                    }
                }
            };

            var report = StoryValidator.Validate(story);
            Assert.True(report.IsValid);
            var warning = Assert.Single(report.Warnings);
            Assert.Equal("c2", warning.ChoiceId);
            Assert.Equal("Choice 2 in 'Crossroads' has no text.", warning.Message);
        }

        [Fact]
        public void FindCleanup_NullStory_ReturnsEmpty()
        {
            Assert.Empty(StoryValidator.FindCleanup(null));
        }

        [Fact]
        public void FindCleanup_ReportsUnusedVariablesSilentCharactersAndEmptyLines()
        {
            var story = new Story
            {
                Logline = "A tale about {{Hero}}",
                Characters = new List<Character>
                {
                    new() { Id = "ch1", Name = "Kael" },
                    new() { Id = "ch2", Name = "Bram" }
                },
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "v_cond", Name = "Gold", Type = "number", Value = 0 },
                    new() { Id = "v_result", Name = "Trust", Type = "number", Value = 0 },
                    new() { Id = "v_text", Name = "Mood", Type = "string", Value = "calm" },
                    new() { Id = "v_logline", Name = "Hero", Type = "string", Value = "Mira" },
                    new() { Id = "v_unused", Name = "Unused", Type = "boolean", Value = false }
                },
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "Tavern",
                        Lines = new List<Line>
                        {
                            new() { Id = "l1", CharacterId = "ch1", Txt = "I feel {{ Mood }}." },
                            new() { Id = "l2", Txt = "", Results = new List<Result> { new() { StoryVarId = "v_result", Action = "increment", Value = 1 } } },
                            new() { Id = "l3", Txt = "   " }
                        },
                        Choices = new List<Choice>
                        {
                            new()
                            {
                                Id = "c1",
                                Txt = "Pay",
                                NextBeatId = "b1",
                                Conditions = new List<Condition> { new() { StoryVarId = "v_cond", Operator = ">=", Value = 1 } }
                            }
                        }
                    },
                    // Deleted beats don't count as using anything.
                    new()
                    {
                        Id = "b_deleted",
                        Name = "Old",
                        DeletedAt = 1,
                        Lines = new List<Line> { new() { Id = "l_old", CharacterId = "ch2", Txt = "{{Unused}}" } }
                    }
                }
            };

            var hints = StoryValidator.FindCleanup(story);

            Assert.Equal(3, hints.Count);
            Assert.All(hints, h => Assert.Equal(DiagnosticLevel.Warning, h.Level));
            Assert.Contains(hints, h => h.StoryVarId == "v_unused" && h.Message == "Variable 'Unused' isn't used by any line or choice. Your game code may still use it.");
            Assert.Contains(hints, h => h.Message == "Character 'Bram' has no lines.");
            Assert.Contains(hints, h => h.LineId == "l3" && h.BeatId == "b1" && h.Message == "Line 3 in 'Tavern' is empty and changes no variables.");
        }
    }
}
