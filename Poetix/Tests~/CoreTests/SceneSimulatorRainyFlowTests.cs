using System;
using System.Collections.Generic;

using PoetixSDK.Core;

using Xunit;

namespace PoetixSDK.Tests
{
    public class SceneSimulatorRainyFlowTests
    {
        private Story CreateBaseStory()
        {
            return new Story
            {
                Characters = new List<Character>
                {
                    new() { Id = "hero", Name = "Hero" }
                },
                Blackboard = new List<StoryVar>
                {
                    new()
                    {
                        Id = "var_name",
                        Name = "PlayerName",
                        Type = "string",
                        Value = "Alex"
                    },
                    new()
                    {
                        Id = "var_gold",
                        Name = "Gold",
                        Type = "number",
                        Value = 100
                    }
                },
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "Start",
                        Lines = new List<Line>
                        {
                            new() { Id = "l1", Txt = "Start line" }
                        }
                    }
                }
            };
        }

        [Fact]
        public void ApplyArithmetic_OnNonNumericVariable_StrictMode_ThrowsInvalidOperationException()
        {
            var story = CreateBaseStory();
            story.Beats[0].Lines[0].Results = new List<Result>
            {
                new() { StoryVarId = "var_name", Action = "increment", Value = 5 }
            };

            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions { StrictMode = true });
            Assert.Throws<InvalidOperationException>(() => sim.GetNextLineAndApplyResults());
        }

        [Fact]
        public void ApplyArithmetic_OnNonNumericVariable_NonStrictMode_LogsDiagnostic()
        {
            var story = CreateBaseStory();
            story.Beats[0].Lines[0].Results = new List<Result>
            {
                new() { StoryVarId = "var_name", Action = "increment", Value = 5 }
            };

            var diagnostics = new List<SimulatorDiagnostic>();
            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });

            var line = sim.GetNextLineAndApplyResults();
            Assert.NotNull(line);
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("Cannot perform arithmetic on non-numeric variable"));
        }

        [Fact]
        public void ApplyArithmetic_UnparseableStepValue_StrictMode_ThrowsInvalidOperationException()
        {
            var story = CreateBaseStory();
            story.Beats[0].Lines[0].Results = new List<Result>
            {
                new() { StoryVarId = "var_gold", Action = "increment", Value = "five_gold" }
            };

            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions { StrictMode = true });
            Assert.Throws<InvalidOperationException>(() => sim.GetNextLineAndApplyResults());
        }

        [Fact]
        public void ApplyArithmetic_UnparseableStepValue_NonStrictMode_LogsDiagnostic()
        {
            var story = CreateBaseStory();
            story.Beats[0].Lines[0].Results = new List<Result>
            {
                new() { StoryVarId = "var_gold", Action = "increment", Value = "five_gold" }
            };

            var diagnostics = new List<SimulatorDiagnostic>();
            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });

            var line = sim.GetNextLineAndApplyResults();
            Assert.NotNull(line);
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("is not a number step"));
            Assert.Equal(100.0, sim.Blackboard.GetValue("var_gold").NumberValue);
        }

        [Fact]
        public void ImportState_NonExistentBeat_ThrowsKeyNotFoundException()
        {
            var story = CreateBaseStory();
            var sim = new SceneSimulatorManager(story, "Start");

            var state = new SimulatorStateDTO
            {
                CurrentBeatId = "non_existent_beat_id",
                NextLineIndex = 0,
                BlackboardState = new List<StoryVarSnapshot>()
            };

            Assert.Throws<KeyNotFoundException>(() => sim.ImportState(state));
        }

        [Fact]
        public void EvaluateNumberCondition_UnparseableTarget_StrictMode_ThrowsInvalidOperationException()
        {
            var story = CreateBaseStory();
            story.Beats[0].Lines[0].Conditions = new List<Condition>
            {
                new() { StoryVarId = "var_gold", Operator = ">", Value = "unparseable_target" }
            };

            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions { StrictMode = true });
            Assert.Throws<InvalidOperationException>(() => sim.GetNextLineAndApplyResults());
        }

        [Fact]
        public void EvaluateNumberCondition_UnparseableTarget_NonStrictMode_LogsDiagnosticAndEvaluates()
        {
            var story = CreateBaseStory();
            story.Beats[0].Lines[0].Conditions = new List<Condition>
            {
                new() { StoryVarId = "var_gold", Operator = ">", Value = "unparseable_target" }
            };

            var diagnostics = new List<SimulatorDiagnostic>();
            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });

            var line = sim.GetNextLineAndApplyResults();
            Assert.NotNull(line);
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("cannot be compared as a number"));
        }

        [Fact]
        public void ParseLogic_InvalidLogicString_StrictMode_ThrowsFormatException()
        {
            var story = CreateBaseStory();
            story.Beats[0].Lines[0].Logic = "INVALID_LOGIC";
            story.Beats[0].Lines[0].Conditions = new List<Condition>
            {
                new() { StoryVarId = "var_gold", Operator = "==", Value = 100 }
            };

            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions { StrictMode = true });
            Assert.Throws<FormatException>(() => sim.GetNextLineAndApplyResults());
        }

        [Fact]
        public void ParseLogic_InvalidLogicString_NonStrictMode_LogsDiagnosticAndDefaultsToAnd()
        {
            var story = CreateBaseStory();
            story.Beats[0].Lines[0].Logic = "INVALID_LOGIC";
            story.Beats[0].Lines[0].Conditions = new List<Condition>
            {
                new() { StoryVarId = "var_gold", Operator = "==", Value = 100 }
            };

            var diagnostics = new List<SimulatorDiagnostic>();
            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });

            var line = sim.GetNextLineAndApplyResults();
            Assert.NotNull(line);
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("condition logic"));
        }

        [Fact]
        public void SimulatorTraceEvent_ToString_FormatsCorrectly()
        {
            var trace1 = new SimulatorTraceEvent
            {
                Type = SimulatorTraceType.LineExecuted,
                BeatName = "Campfire",
                LineId = "l1",
                Message = "Hello Traveler",
                Reason = "Next line in sequence"
            };

            string str1 = trace1.ToString();
            Assert.Contains("[Campfire]", str1);
            Assert.Contains("[LineExecuted]", str1);
            Assert.Contains("Hello Traveler", str1);
            Assert.Contains("Next line in sequence", str1);

            var trace2 = new SimulatorTraceEvent
            {
                Type = SimulatorTraceType.VariableMutated,
                Message = "Gold +10"
            };

            string str2 = trace2.ToString();
            Assert.Contains("[VariableMutated]", str2);
            Assert.Contains("Gold +10", str2);
        }

        [Fact]
        public void JsonParser_DeserializeState_InvalidInputs_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => JsonParser.DeserializeState(""));
            Assert.Throws<ArgumentException>(() => JsonParser.DeserializeState("   "));
            Assert.Throws<ArgumentException>(() => JsonParser.DeserializeState(null!));
        }

        [Fact]
        public void StoryValidator_DuplicateCharacterAndVariableIds_ProducesWarningAndError()
        {
            var story = new Story
            {
                Characters = new List<Character>
                {
                    new() { Id = "c1", Name = "Kael" },
                    new() { Id = "c1", Name = "Kael Clone" }
                },
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "v1", Name = "Gold", Type = "number", Value = 0 },
                    new() { Id = "v1", Name = "Gold Clone", Type = "number", Value = 0 }
                },
                Beats = new List<Beat>
                {
                    new() { Id = "b1", Name = "Intro", Lines = new List<Line> { new() { Id = "l1", Txt = "Hi" } } }
                }
            };

            var report = StoryValidator.Validate(story);

            Assert.False(report.IsValid);
            Assert.Contains(report.Warnings, w => w.Message == "Character 'Kael Clone' has the same ID as another character.");
            Assert.Contains(report.Errors, e => e.Message == "Variable 'Gold Clone' has the same ID as another variable.");
        }

        [Fact]
        public void StoryConstantsGenerator_SanitizeIdentifier_EdgeCases()
        {
            // Single-letter words
            Assert.Equal("ABC", StoryConstantsGenerator.SanitizeIdentifier("a b c"));

            // Leading digit
            Assert.Equal("_1stPlace", StoryConstantsGenerator.SanitizeIdentifier("1st place"));

            // Special characters only
            Assert.Equal("_", StoryConstantsGenerator.SanitizeIdentifier("!@#$%^&*()"));

            // Null or whitespace
            Assert.Equal("_", StoryConstantsGenerator.SanitizeIdentifier(""));
            Assert.Equal("_", StoryConstantsGenerator.SanitizeIdentifier(null!));
        }

        private Story CreateMultiBeatStory()
        {
            return new Story
            {
                Characters = new List<Character>
                {
                    new() { Id = "hero", Name = "Hero" }
                },
                Blackboard = new List<StoryVar>
                {
                    new()
                    {
                        Id = "var_gold",
                        Name = "Gold",
                        Type = "number",
                        Value = 100
                    },
                    new()
                    {
                        Id = "var_sword",
                        Name = "HasSword",
                        Type = "boolean",
                        Value = true
                    },
                    new()
                    {
                        Id = "var_name",
                        Name = "HeroName",
                        Type = "string",
                        Value = "Arthur"
                    }
                },
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "Start",
                        Lines = new List<Line>
                        {
                            new() { Id = "l1", Txt = "First line" },
                            new() { Id = "l2", Txt = "Second line" }
                        },
                        Choices = new List<Choice>
                        {
                            new() { Id = "c1", Txt = "Go to End", NextBeatId = "b2" }
                        }
                    },
                    new()
                    {
                        Id = "b2",
                        Name = "End",
                        Lines = new List<Line>
                        {
                            new() { Id = "l3", Txt = "Final line" }
                        },
                        Choices = new List<Choice>()
                    }
                }
            };
        }

        [Fact]
        public void Constructor_InvalidStartingBeat_ThrowsKeyNotFoundException()
        {
            var story = CreateMultiBeatStory();
            Assert.Throws<KeyNotFoundException>(() => new SceneSimulatorManager(story, "NonExistentBeat"));
        }

        [Fact]
        public void Constructor_BeatWithEmptyId_LogsWarning()
        {
            var story = CreateMultiBeatStory();
            story.Beats.Add(new Beat { Id = "", Name = "EmptyIdBeat" });

            var diagnostics = new List<SimulatorDiagnostic>();
            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions
            {
                DiagnosticLogger = diagnostics.Add
            });

            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Warning && d.Message.Contains("missing or empty ID"));
        }

        [Fact]
        public void AccessorsAndEventSubscription_WorkCorrectly()
        {
            var story = CreateMultiBeatStory();
            var sim = new SceneSimulatorManager(story, "Start");

            Assert.Same(story, sim.Story);
            Assert.False(sim.CurrentBeatHasAutoChoice);
            Assert.False(sim.HasEnded);

            void DummyHandler(OnVarChangedDetails _) { }
            sim.OnVarChanged += DummyHandler;
            sim.OnVarChanged -= DummyHandler;
        }

        [Fact]
        public void GoToNextBeat_NotAtLastLine_ThrowsInvalidOperationException()
        {
            var story = CreateMultiBeatStory();
            var sim = new SceneSimulatorManager(story, "Start");

            // Line 1 of 2 not consumed yet
            Assert.Throws<InvalidOperationException>(() => sim.GoToNextBeatAndApplyResults("c1"));
        }

        [Fact]
        public void GoToNextBeat_LastBeatNoChoices_ThrowsInvalidOperationException()
        {
            var story = CreateMultiBeatStory();
            var sim = new SceneSimulatorManager(story, "Start");

            // Consume lines in b1
            sim.GetNextLineAndApplyResults();
            sim.GetNextLineAndApplyResults();
            sim.GoToNextBeatAndApplyResults("c1");

            // In b2 (End beat, no choices)
            sim.GetNextLineAndApplyResults();
            Assert.True(sim.IsLastBeat());

            Assert.Throws<InvalidOperationException>(() => sim.GoToNextBeatAndApplyResults());
        }

        [Fact]
        public void GoToNextBeat_AutoChoiceBeat_WithChoiceId_StrictMode_ThrowsArgumentException()
        {
            var story = CreateMultiBeatStory();
            story.Beats[0].AutoChoice = true;
            story.Beats[0].Choices[0].NextBeatId = "b2";

            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions { StrictMode = true });
            sim.GetNextLineAndApplyResults();
            sim.GetNextLineAndApplyResults();

            Assert.Throws<ArgumentException>(() => sim.GoToNextBeatAndApplyResults("c1"));
        }

        [Fact]
        public void GoToNextBeat_AutoChoiceBeat_WithChoiceId_NonStrictMode_LogsWarningAndProceeds()
        {
            var story = CreateMultiBeatStory();
            story.Beats[0].AutoChoice = true;
            story.Beats[0].Choices[0].NextBeatId = "b2";

            var diagnostics = new List<SimulatorDiagnostic>();
            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });

            sim.GetNextLineAndApplyResults();
            sim.GetNextLineAndApplyResults();
            sim.GoToNextBeatAndApplyResults("c1");

            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Warning && d.Message.Contains("should not be passed to auto-choice beat"));
            Assert.Equal("End", sim.CurrentBeat.Name);
        }

        [Fact]
        public void ResolveNextChoice_AutoChoice_MultipleValidChoices_StrictMode_ThrowsInvalidOperationException()
        {
            var story = CreateMultiBeatStory();
            story.Beats[0].AutoChoice = true;
            story.Beats[0].Choices.Add(new Choice { Id = "c2", Txt = "Alternative", NextBeatId = "b2" });

            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions { StrictMode = true });
            sim.GetNextLineAndApplyResults();
            sim.GetNextLineAndApplyResults();

            Assert.Throws<InvalidOperationException>(() => sim.GoToNextBeatAndApplyResults());
        }

        [Fact]
        public void ResolveNextChoice_AutoChoice_MultipleValidChoices_NonStrictMode_ThrowsInvalidOperationExceptionAndLogsError()
        {
            var story = CreateMultiBeatStory();
            story.Beats[0].AutoChoice = true;
            story.Beats[0].Choices.Add(new Choice { Id = "c2", Txt = "Alternative", NextBeatId = "b2" });

            var diagnostics = new List<SimulatorDiagnostic>();
            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });

            sim.GetNextLineAndApplyResults();
            sim.GetNextLineAndApplyResults();
            var ex = Assert.Throws<InvalidOperationException>(() => sim.GoToNextBeatAndApplyResults());

            Assert.Contains("more than 1 valid auto choice", ex.Message);
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("more than 1 valid auto choice"));
        }

        [Fact]
        public void ResolveNextChoice_ManualChoice_NullChoiceId_ThrowsArgumentNullException()
        {
            var story = CreateMultiBeatStory();
            var sim = new SceneSimulatorManager(story, "Start");

            sim.GetNextLineAndApplyResults();
            sim.GetNextLineAndApplyResults();

            Assert.Throws<ArgumentNullException>(() => sim.GoToNextBeatAndApplyResults(null));
        }

        [Fact]
        public void ResolveNextChoice_ManualChoice_UnmetCondition_StrictMode_ThrowsNoValidChoice()
        {
            var story = CreateMultiBeatStory();
            story.Beats[0].Choices[0].Conditions = new List<Condition>
            {
                new() { StoryVarId = "var_gold", Operator = "==", Value = 9999 }
            };

            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions { StrictMode = true });
            sim.GetNextLineAndApplyResults();
            sim.GetNextLineAndApplyResults();

            var ex = Assert.Throws<InvalidOperationException>(() => sim.GoToNextBeatAndApplyResults("c1"));
            Assert.Contains("has no valid choice with id 'c1'", ex.Message);
        }

        [Fact]
        public void ResolveNextChoice_ManualChoice_UnmetCondition_NonStrictMode_ThrowsNoValidChoiceAndLogsError()
        {
            var story = CreateMultiBeatStory();
            story.Beats[0].Choices[0].Conditions = new List<Condition>
            {
                new() { StoryVarId = "var_gold", Operator = "==", Value = 9999 }
            };

            var diagnostics = new List<SimulatorDiagnostic>();
            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });

            sim.GetNextLineAndApplyResults();
            sim.GetNextLineAndApplyResults();
            var ex = Assert.Throws<InvalidOperationException>(() => sim.GoToNextBeatAndApplyResults("c1"));
            Assert.Contains("has no valid choice with id 'c1'", ex.Message);

            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("has no valid choice with id 'c1'"));
        }

        [Fact]
        public void ResolveNextChoice_ManualChoice_DuplicateChoiceIds_NonStrict_LogsErrorAndUsesFirst()
        {
            var story = CreateMultiBeatStory();
            story.Beats[0].Choices.Add(new Choice { Id = "c1", Txt = "Duplicate C1", NextBeatId = "b2" });

            var diagnostics = new List<SimulatorDiagnostic>();
            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });

            sim.GetNextLineAndApplyResults();
            sim.GetNextLineAndApplyResults();
            sim.GoToNextBeatAndApplyResults("c1");

            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("has more than 1 valid choices with id 'c1'"));
            Assert.Equal("b2", sim.CurrentBeat.Id);
        }

        [Fact]
        public void ResolveNextChoice_ManualChoice_DuplicateChoiceIds_StrictMode_Throws()
        {
            // Matches Web App manager.ts, which throws when more than one valid choice shares the id
            var story = CreateMultiBeatStory();
            story.Beats[0].Choices.Add(new Choice { Id = "c1", Txt = "Duplicate C1", NextBeatId = "b2" });

            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions { StrictMode = true });
            sim.GetNextLineAndApplyResults();
            sim.GetNextLineAndApplyResults();

            var ex = Assert.Throws<InvalidOperationException>(() => sim.GoToNextBeatAndApplyResults("c1"));
            Assert.Contains("has more than 1 valid choices with id 'c1'", ex.Message);
        }

        [Fact]
        public void GetNextLine_AllLinesSkippedByConditions_ReturnsFallbackEmptyLine()
        {
            var story = CreateMultiBeatStory();
            story.Beats[0].Lines[0].Conditions = new List<Condition> { new() { StoryVarId = "var_gold", Operator = "==", Value = 9999 } };
            story.Beats[0].Lines[1].Conditions = new List<Condition> { new() { StoryVarId = "var_gold", Operator = "==", Value = 9999 } };

            var sim = new SceneSimulatorManager(story, "Start");
            var line = sim.GetNextLineAndApplyResults();

            Assert.NotNull(line);
            Assert.Equal(string.Empty, line.Text);
        }

        [Theory]
        [InlineData("<", 150.0, true)]
        [InlineData("<", 50.0, false)]
        [InlineData("<=", 100.0, true)]
        [InlineData("<=", 50.0, false)]
        public void EvaluateNumberCondition_RelationalOperators_WorkCorrectly(string op, double target, bool expected)
        {
            var story = CreateMultiBeatStory();
            story.Beats[0].Lines[0].Conditions = new List<Condition>
            {
                new() { StoryVarId = "var_gold", Operator = op, Value = target }
            };

            var sim = new SceneSimulatorManager(story, "Start");
            var line = sim.GetNextLineAndApplyResults();

            if (expected)
            {
                Assert.Equal("First line", line.Text);
            }
            else
            {
                Assert.Equal("Second line", line.Text);
            }
        }

        [Fact]
        public void EvaluateBooleanCondition_RelationalOperator_StrictMode_ThrowsInvalidOperationException()
        {
            var story = CreateMultiBeatStory();
            story.Beats[0].Lines[0].Conditions = new List<Condition>
            {
                new() { StoryVarId = "var_sword", Operator = ">", Value = false }
            };

            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions { StrictMode = true });
            Assert.Throws<InvalidOperationException>(() => sim.GetNextLineAndApplyResults());
        }

        [Fact]
        public void EvaluateStringCondition_RelationalOperator_StrictMode_ThrowsInvalidOperationException()
        {
            var story = CreateMultiBeatStory();
            story.Beats[0].Lines[0].Conditions = new List<Condition>
            {
                new() { StoryVarId = "var_name", Operator = ">", Value = "Arthur" }
            };

            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions { StrictMode = true });
            Assert.Throws<InvalidOperationException>(() => sim.GetNextLineAndApplyResults());
        }

        [Fact]
        public void ApplyResult_InvalidAction_StrictMode_ThrowsFormatException()
        {
            var story = CreateMultiBeatStory();
            story.Beats[0].Lines[0].Results = new List<Result>
            {
                new() { StoryVarId = "var_gold", Action = "invalid_action", Value = 50 }
            };

            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions { StrictMode = true });
            Assert.Throws<FormatException>(() => sim.GetNextLineAndApplyResults());
        }

        [Fact]
        public void ApplyResult_InvalidAction_NonStrictMode_LogsErrorAndSkips()
        {
            var story = CreateMultiBeatStory();
            story.Beats[0].Lines[0].Results = new List<Result>
            {
                new() { StoryVarId = "var_gold", Action = "invalid_action", Value = 50 }
            };

            var diagnostics = new List<SimulatorDiagnostic>();
            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });

            sim.GetNextLineAndApplyResults();
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("result action"));
        }

        [Fact]
        public void ApplyResult_Decrement_DecreasesNumericVariable()
        {
            var story = CreateMultiBeatStory();
            story.Beats[0].Lines[0].Results = new List<Result>
            {
                new() { StoryVarId = "var_gold", Action = "decrement", Value = 25 }
            };

            var sim = new SceneSimulatorManager(story, "Start");
            sim.GetNextLineAndApplyResults();

            Assert.Equal(75.0, sim.Blackboard.GetValue("var_gold").NumberValue);
        }

        [Fact]
        public void TerminalChoice_WithoutNextBeatId_EndsPath()
        {
            var story = CreateMultiBeatStory();
            story.Beats[0].Choices[0].NextBeatId = string.Empty;

            var sim = new SceneSimulatorManager(story, "Start");
            sim.GetNextLineAndApplyResults();
            sim.GetNextLineAndApplyResults();
            var endReason = sim.GoToNextBeatAndApplyResults("c1");

            Assert.Equal(EndReason.ChoiceWithoutTarget, endReason);
            Assert.Equal(EndReason.ChoiceWithoutTarget, sim.EndReason);
            Assert.True(sim.HasEnded);
            Assert.Equal("b1", sim.CurrentBeat.Id);
        }

        [Fact]
        public void GoToNextBeat_DestinationBeatNotFound_ThrowsKeyNotFoundException()
        {
            var story = CreateMultiBeatStory();
            story.Beats[0].Choices[0].NextBeatId = "nonexistent_destination";

            var sim = new SceneSimulatorManager(story, "Start");
            sim.GetNextLineAndApplyResults();
            sim.GetNextLineAndApplyResults();

            Assert.Throws<KeyNotFoundException>(() => sim.GoToNextBeatAndApplyResults("c1"));
        }

        [Fact]
        public void EvaluateNumberCondition_NotEquals_WorksCorrectly()
        {
            var story = CreateMultiBeatStory();
            story.Beats[0].Lines[0].Conditions = new List<Condition>
            {
                new() { StoryVarId = "var_gold", Operator = "!=", Value = 99 }
            };

            var sim = new SceneSimulatorManager(story, "Start");
            var line = sim.GetNextLineAndApplyResults();

            Assert.Equal("First line", line.Text);
        }

        [Fact]
        public void EvaluateNumberCondition_EqualsAndNotEqualsStringMismatch_UsesStrictTypeEquality()
        {
            var story = CreateMultiBeatStory();
            story.Beats[0].Lines[0].Conditions = new List<Condition>
            {
                new() { StoryVarId = "var_gold", Operator = "==", Value = "100" }
            };
            story.Beats[0].Lines[1].Conditions = new List<Condition>
            {
                new() { StoryVarId = "var_gold", Operator = "!=", Value = "100" }
            };

            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions { StrictMode = true });
            var line = sim.GetNextLineAndApplyResults();

            // Line 1 (100 == "100") is false; Line 2 (100 != "100") is true
            Assert.Equal("Second line", line.Text);
        }

        [Fact]
        public void ParseOperator_InvalidOperator_StrictMode_ThrowsFormatException()
        {
            var story = CreateMultiBeatStory();
            story.Beats[0].Lines[0].Conditions = new List<Condition>
            {
                new() { StoryVarId = "var_gold", Operator = "INVALID_OPERATOR", Value = 100 }
            };

            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions { StrictMode = true });
            Assert.Throws<FormatException>(() => sim.GetNextLineAndApplyResults());
        }

        [Fact]
        public void EvaluateStringCondition_RelationalOperator_NonStrictMode_LogsError()
        {
            var story = CreateMultiBeatStory();
            story.Beats[0].Lines[0].Conditions = new List<Condition>
            {
                new() { StoryVarId = "var_name", Operator = ">", Value = "Arthur" }
            };

            var diagnostics = new List<SimulatorDiagnostic>();
            var sim = new SceneSimulatorManager(story, "Start", options: new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });

            sim.GetNextLineAndApplyResults();
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("invalid for string variable"));
        }
    }
}
