using System;
using System.Collections.Generic;

using PoetixSDK.Core;

using Xunit;

namespace PoetixSDK.Tests
{
    public class SceneSimulatorManagerTests
    {
        [Fact]
        public void Lines_CarryTheSpeakersName_AndNeverTheCharacterId()
        {
            var story = new Story
            {
                Characters = new List<Character> { new() { Id = "c_kael", Name = "Kael" } },
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "B1",
                        Lines = new List<Line>
                        {
                            new() { Id = "l1", Order = "a0", CharacterId = "C_KAEL", Txt = "Hello." },
                            new() { Id = "l2", Order = "a1", CharacterId = "", Txt = "The wind howls." },
                            new() { Id = "l3", Order = "a2", CharacterId = "c_deleted", Txt = "Who said that?" },
                        }
                    }
                }
            };
            var simulator = new SceneSimulatorManager(story, "B1");

            Assert.Equal("Kael", simulator.GetNextLineAndApplyResults().SpeakerName);
            Assert.Equal(string.Empty, simulator.GetNextLineAndApplyResults().SpeakerName);
            Assert.Equal(string.Empty, simulator.GetNextLineAndApplyResults().SpeakerName);
        }

        [Fact]
        public void Constructor_ThrowsArgumentNullException_WhenStoryBeatsIsNull()
        {
            var story = new Story { Beats = null! };

            var ex = Assert.Throws<ArgumentNullException>(() => new SceneSimulatorManager(story, "Intro"));
            Assert.Equal("Beats", ex.ParamName);
        }

        [Fact]
        public void FullSimulation_ExecutesLinesAndNavigatesBeats()
        {
            var story = new Story
            {
                Id = "story_1",
                Title = "Adventure",
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "gold", Name = "Gold", Type = "number", Value = 0 },
                    new() { Id = "questDone", Name = "Quest Done", Type = "boolean", Value = false }
                }
            };

            var beats = new List<Beat>
            {
                new()
                {
                    Id = "b_start",
                    Name = "Start Beat",
                    AutoChoice = false,
                    Lines = new List<Line>
                    {
                        new()
                        {
                            Id = "l1",
                            Txt = "Collect 100 gold.",
                            Results = new List<Result> { new() { StoryVarId = "gold", Action = "increment", Value = 100 } }
                        },
                        new()
                        {
                            Id = "l2",
                            Txt = "Ready to proceed?"
                        }
                    },
                    Choices = new List<Choice>
                    {
                        new()
                        {
                            Id = "c_go",
                            Txt = "Enter Castle",
                            NextBeatId = "b_auto",
                            Conditions = new List<Condition> { new() { StoryVarId = "gold", Operator = ">=", Value = 100 } }
                        }
                    }
                },
                new()
                {
                    Id = "b_auto",
                    Name = "Auto Bridge",
                    AutoChoice = true,
                    Lines = new List<Line>
                    {
                        new() { Id = "l_auto", Txt = "Crossing auto bridge..." }
                    },
                    Choices = new List<Choice>
                    {
                        new()
                        {
                            Id = "c_finish",
                            Txt = "Auto Finish",
                            NextBeatId = "b_end",
                            Results = new List<Result> { new() { StoryVarId = "questDone", Action = "set", Value = true } }
                        }
                    }
                },
                new()
                {
                    Id = "b_end",
                    Name = "End Beat",
                    AutoChoice = false,
                    Lines = new List<Line> { new() { Id = "l_end", Txt = "You Win!" } },
                    Choices = new List<Choice>()
                }
            };

            story.Beats = beats;
            var simulator = new SceneSimulatorManager(story, "Start Beat");

            // Line 1
            var line1 = simulator.GetNextLineAndApplyResults();
            Assert.Equal("Collect 100 gold.", line1.Text);
            Assert.False(line1.IsLastLine);

            var goldSnap = simulator.GetCopyOfStateVars().Find(v => v.Id == "gold");
            Assert.Equal(100.0, goldSnap!.Value.NumberValue);

            // Line 2 (Last line of first beat)
            var line2 = simulator.GetNextLineAndApplyResults();
            Assert.True(line2.IsLastLine);
            Assert.Single(line2.Choices);
            Assert.True(line2.Choices[0].ConditionEval?.Result);

            // Transition to auto beat
            simulator.GoToNextBeatAndApplyResults("c_go");
            var autoLine = simulator.GetNextLineAndApplyResults();
            Assert.Equal("Crossing auto bridge...", autoLine.Text);
            Assert.True(autoLine.IsLastLine);

            // Auto-transition to end beat
            simulator.GoToNextBeatAndApplyResults();
            var endLine = simulator.GetNextLineAndApplyResults();
            Assert.Equal("You Win!", endLine.Text);
            Assert.True(simulator.IsLastBeat());

            var questSnap = simulator.GetCopyOfStateVars().Find(v => v.Id == "questDone");
            Assert.True(questSnap!.Value.BoolValue);
        }

        [Fact]
        public void FindRootBeats_ReturnsOnlyBeatsWithoutIncomingTransitions()
        {
            var beats = new List<Beat>
            {
                new() { Id = "root_1", Name = "Root 1", Choices = new List<Choice> { new() { NextBeatId = "child_1" } } },
                new() { Id = "root_2", Name = "Root 2", Choices = new List<Choice>() },
                new() { Id = "child_1", Name = "Child 1", Choices = new List<Choice>() }
            };

            var simulator = new SceneSimulatorManager(new Story { Beats = beats }, "Root 1");
            var roots = simulator.FindRootBeats();

            Assert.Equal(2, roots.Count);
            Assert.Contains(roots, r => r.Id == "root_1");
            Assert.Contains(roots, r => r.Id == "root_2");
            Assert.DoesNotContain(roots, r => r.Id == "child_1");
        }

        [Fact]
        public void FindRootBeats_Static_KeepsStoryOrderAndSkipsDeletedAndNullBeats()
        {
            var beats = new List<Beat?>
            {
                new() { Id = "deleted", Name = "Deleted", DeletedAt = 1700000000000L, Choices = new List<Choice>() },
                null,
                new() { Id = "intro", Name = "Intro", Choices = new List<Choice> { new() { NextBeatId = "child" } } },
                new() { Id = "child", Name = "Child", Choices = new List<Choice>() },
                new() { Id = "tavern", Name = "Tavern", Choices = null! }
            };

            var roots = SceneSimulatorManager.FindRootBeats(beats);

            Assert.Equal(new[] { "intro", "tavern" }, roots.ConvertAll(r => r.Id));
        }

        [Fact]
        public void FindRootBeats_Static_EveryBeatInALoop_ReturnsEmpty()
        {
            var beats = new List<Beat>
            {
                new() { Id = "a", Name = "A", Choices = new List<Choice> { new() { NextBeatId = "b" } } },
                new() { Id = "b", Name = "B", Choices = new List<Choice> { new() { NextBeatId = "a" } } }
            };

            Assert.Empty(SceneSimulatorManager.FindRootBeats(beats));
            Assert.Empty(SceneSimulatorManager.FindRootBeats(null));
        }

        [Fact]
        public void StrictMode_LineOverflow_ThrowsInvalidOperationException()
        {
            var story = new Story();
            var beats = new List<Beat>
            {
                new()
                {
                    Id = "b1",
                    Name = "Beat 1",
                    Lines = new List<Line> { new() { Id = "l1", Txt = "One" } },
                    Choices = new List<Choice>()
                }
            };

            story.Beats = beats;
            var sim = new SceneSimulatorManager(story, "Beat 1");
            sim.GetNextLineAndApplyResults();

            Assert.Throws<InvalidOperationException>(() => sim.GetNextLineAndApplyResults());
        }

        [Fact]
        public void LenientMode_LogsDiagnosticInsteadOfThrowing()
        {
            var diagnostics = new List<SimulatorDiagnostic>();
            var options = new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = d => diagnostics.Add(d)
            };

            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "strVar", Name = "String Var", Type = "string", Value = "" }
                }
            };

            var beats = new List<Beat>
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
                            Results = new List<Result> { new() { StoryVarId = "strVar", Action = "increment", Value = 5 } }
                        }
                    },
                    Choices = new List<Choice>()
                }
            };

            story.Beats = beats;
            var sim = new SceneSimulatorManager(story, "Beat 1", options: options);
            var line = sim.GetNextLineAndApplyResults(); // Does not throw in lenient mode

            Assert.NotNull(line);
            Assert.NotEmpty(diagnostics);
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error);
        }

        [Fact]
        public void RestoreBlackboard_DoesNotFireOnVarChangedOrTrace()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "gold", Name = "Gold", Type = "number", Value = 0 },
                    new() { Id = "sword", Name = "Sword Upgraded", Type = "boolean", Value = false }
                }
            };

            var beats = new List<Beat>
            {
                new() { Id = "b1", Name = "Intro", Lines = new List<Line> { new() { Id = "l1", Txt = "Hello" } } }
            };

            int varChangedCallCount = 0;
            int traceMutationCallCount = 0;

            story.Beats = beats;
            var sim = new SceneSimulatorManager(story, "Intro", onVarChanged: _ => varChangedCallCount++);
            sim.OnVarChanged += _ => varChangedCallCount++;
            sim.OnTrace += t =>
            {
                if (t.Type == SimulatorTraceType.VariableMutated) traceMutationCallCount++;
            };

            var restoreSnapshots = new List<StoryVarSnapshot>
            {
                new() { Id = "gold", Name = "Gold", Type = StoryVarType.Number, Value = StoryValue.FromNumber(100.0) },
                new() { Id = "sword", Name = "Sword Upgraded", Type = StoryVarType.Boolean, Value = StoryValue.FromBool(true) }
            };

            sim.RestoreBlackboard(restoreSnapshots);

            Assert.Equal(100.0, sim.Blackboard.GetValue("gold").NumberValue);
            Assert.True(sim.Blackboard.GetValue("sword").BoolValue);
            Assert.Equal(0, varChangedCallCount);
            Assert.Equal(0, traceMutationCallCount);

            // Verify constructor onVarChanged delegate fires during normal modification
            sim.Blackboard.SetValue("gold", StoryValue.FromNumber(200.0));
            Assert.Equal(2, varChangedCallCount);
            Assert.Equal(1, traceMutationCallCount);
        }

        [Fact]
        public void RestoreBlackboard_NullSnapshots_ThrowsArgumentNullException()
        {
            var story = new Story { Beats = new List<Beat> { new() { Id = "b1", Name = "Intro" } } };
            var sim = new SceneSimulatorManager(story, "Intro");

            Assert.Throws<ArgumentNullException>(() => sim.RestoreBlackboard(null!));
        }

        [Fact]
        public void RestoreBlackboard_UnknownVariable_StrictMode_ThrowsKeyNotFoundException()
        {
            var story = new Story { Beats = new List<Beat> { new() { Id = "b1", Name = "Intro" } } };
            var sim = new SceneSimulatorManager(story, "Intro", options: new SimulatorOptions { StrictMode = true });

            var snapshots = new List<StoryVarSnapshot>
            {
                new() { Id = "nonExistentVar", Name = "Missing", Type = StoryVarType.Number, Value = StoryValue.FromNumber(10) }
            };

            Assert.Throws<KeyNotFoundException>(() => sim.RestoreBlackboard(snapshots));
        }

        [Fact]
        public void RestoreBlackboard_UnknownVariable_LenientMode_LogsDiagnosticError()
        {
            var diagnostics = new List<SimulatorDiagnostic>();
            var story = new Story { Beats = new List<Beat> { new() { Id = "b1", Name = "Intro" } } };
            var sim = new SceneSimulatorManager(story, "Intro", options: new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });

            var snapshots = new List<StoryVarSnapshot>
            {
                new() { Id = "nonExistentVar", Name = "Missing", Type = StoryVarType.Number, Value = StoryValue.FromNumber(10) }
            };

            sim.RestoreBlackboard(snapshots);

            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("Cannot set value for unknown variable 'nonExistentVar'"));
        }

        [Fact]
        public void ImportState_DoesNotFireOnVarChangedOrTrace()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "gold", Name = "Gold", Type = "number", Value = 0 }
                }
            };

            var beats = new List<Beat>
            {
                new() { Id = "b1", Name = "Intro", Lines = new List<Line> { new() { Id = "l1", Txt = "Hello" } } }
            };

            int varChangedCallCount = 0;
            int traceMutationCallCount = 0;

            story.Beats = beats;
            var sim = new SceneSimulatorManager(story, "Intro", onVarChanged: _ => varChangedCallCount++);
            sim.OnVarChanged += _ => varChangedCallCount++;
            sim.OnTrace += t =>
            {
                if (t.Type == SimulatorTraceType.VariableMutated) traceMutationCallCount++;
            };

            var state = new SimulatorStateDTO
            {
                CurrentBeatId = "b1",
                NextLineIndex = 0,
                BlackboardState = new List<StoryVarSnapshot>
                {
                    new() { Id = "gold", Name = "Gold", Type = StoryVarType.Number, Value = StoryValue.FromNumber(500.0) }
                }
            };

            sim.ImportState(state);

            Assert.Equal(500.0, sim.Blackboard.GetValue("gold").NumberValue);
            Assert.Equal(0, varChangedCallCount);
            Assert.Equal(0, traceMutationCallCount);
        }

        [Fact]
        public void ConditionEvaluation_InvalidRelationalOperatorOnBoolean_EmitsDiagnostic()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "isFlag", Name = "IsFlag", Type = "boolean", Value = false }
                }
            };

            var beats = new List<Beat>
            {
                new()
                {
                    Id = "b1",
                    Name = "Intro",
                    Lines = new List<Line>
                    {
                        new()
                        {
                            Id = "l1",
                            Txt = "Hello",
                            Conditions = new List<Condition>
                            {
                                new() { StoryVarId = "isFlag", Operator = ">", Value = true }
                            }
                        }
                    }
                }
            };

            var diagnostics = new List<SimulatorDiagnostic>();
            var options = new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = d => diagnostics.Add(d)
            };

            story.Beats = beats;
            var sim = new SceneSimulatorManager(story, "Intro", options: options);
            var line = sim.GetNextLineAndApplyResults();

            Assert.NotNull(line);
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("invalid for boolean variable"));
        }

        [Fact]
        public void ConditionEvaluation_InvalidRelationalOperatorOnString_ThrowsInStrictMode()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "name", Name = "Name", Type = "string", Value = "" }
                }
            };

            var beats = new List<Beat>
            {
                new()
                {
                    Id = "b1",
                    Name = "Intro",
                    Lines = new List<Line>
                    {
                        new()
                        {
                            Id = "l1",
                            Txt = "Hello",
                            Conditions = new List<Condition>
                            {
                                new() { StoryVarId = "name", Operator = "<", Value = "Hero" }
                            }
                        }
                    }
                }
            };

            var options = new SimulatorOptions
            {
                StrictMode = true
            };

            story.Beats = beats;
            var sim = new SceneSimulatorManager(story, "Intro", options: options);
            Assert.Throws<InvalidOperationException>(() => sim.GetNextLineAndApplyResults());
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData("   ")]
        [InlineData("\t")]
        [InlineData("\r\n")]
        public void Constructor_StartingBeatNameNullOrWhitespace_ThrowsArgumentExceptionAndLogsDiagnostic(string? invalidName)
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>(),
                Beats = new List<Beat> { new() { Id = "b1", Name = "Intro" } }
            };
            var diagnostics = new List<SimulatorDiagnostic>();
            var options = new SimulatorOptions { DiagnosticLogger = d => diagnostics.Add(d) };

            var ex = Assert.Throws<ArgumentException>(() => new SceneSimulatorManager(story, invalidName!, options: options));

            Assert.Equal("startingBeatName", ex.ParamName);
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("Starting beat name cannot be null, empty, or whitespace"));
        }

        [Fact]
        public void Constructor_NullStory_LogsDiagnosticBeforeThrowing()
        {
            var diagnostics = new List<SimulatorDiagnostic>();
            var options = new SimulatorOptions { DiagnosticLogger = d => diagnostics.Add(d) };

            var ex = Assert.Throws<ArgumentNullException>(() => new SceneSimulatorManager(null!, "Intro", options: options));

            Assert.Equal("story", ex.ParamName);
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("Story cannot be null"));
        }

        [Fact]
        public void Constructor_NullBeats_LogsDiagnosticBeforeThrowing()
        {
            var story = new Story { Blackboard = new List<StoryVar>(), Beats = null! };
            var diagnostics = new List<SimulatorDiagnostic>();
            var options = new SimulatorOptions { DiagnosticLogger = d => diagnostics.Add(d) };

            var ex = Assert.Throws<ArgumentNullException>(() => new SceneSimulatorManager(story, "Intro", options: options));

            Assert.Equal("Beats", ex.ParamName);
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("Beats collection cannot be null"));
        }

        [Fact]
        public void Constructor_StartingBeatNotFound_ThrowsKeyNotFoundExceptionAndLogsDiagnostic()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>(),
                Beats = new List<Beat> { new() { Id = "b1", Name = "Intro" } }
            };
            var diagnostics = new List<SimulatorDiagnostic>();
            var options = new SimulatorOptions { DiagnosticLogger = d => diagnostics.Add(d) };

            var ex = Assert.Throws<KeyNotFoundException>(() => new SceneSimulatorManager(story, "NonExistentBeat", options: options));

            Assert.Contains("NonExistentBeat", ex.Message);
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("NonExistentBeat"));
        }

        [Fact]
        public void Constructor_EmptyBeatsList_ThrowsKeyNotFoundException()
        {
            var story = new Story { Blackboard = new List<StoryVar>(), Beats = new List<Beat>() };

            Assert.Throws<KeyNotFoundException>(() => new SceneSimulatorManager(story, "Intro"));
        }

        [Fact]
        public void Constructor_StartingBeatName_RequiresExactOrdinalMatch()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>(),
                Beats = new List<Beat>
                {
                    new() { Id = "b1", Name = "Intro" }
                }
            };

            var sim = new SceneSimulatorManager(story, "Intro");
            Assert.Equal("b1", sim.CurrentBeat.Id);

            Assert.Throws<KeyNotFoundException>(() => new SceneSimulatorManager(story, "intro"));
            Assert.Throws<KeyNotFoundException>(() => new SceneSimulatorManager(story, "INTRO"));
        }

        [Fact]
        public void Constructor_DuplicateBeatName_ThrowsInvalidOperationExceptionWhenResolvedByName_SucceedsById()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>(),
                Beats = new List<Beat>
                {
                    new() { Id = "b1", Name = "Shared Name" },
                    new() { Id = "b2", Name = "Shared Name" }
                }
            };

            // Resolving by ambiguous Name throws InvalidOperationException:
            Assert.Throws<InvalidOperationException>(() => new SceneSimulatorManager(story, "Shared Name"));

            // Resolving by exact Beat ID succeeds even when Name is shared:
            var sim = new SceneSimulatorManager(story, "b2");
            Assert.Equal("b2", sim.CurrentBeat.Id);
        }

        [Fact]
        public void Constructor_StartingBeatName_SelectsCorrectBeatAmongMultiple()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>(),
                Beats = new List<Beat>
                {
                    new() { Id = "b1", Name = "First Beat" },
                    new() { Id = "b2", Name = "Second Beat" },
                    new() { Id = "b3", Name = "Third Beat" }
                }
            };

            var sim = new SceneSimulatorManager(story, "Second Beat");

            Assert.Equal("b2", sim.CurrentBeat.Id);
            Assert.Equal("Second Beat", sim.CurrentBeat.Name);
        }

        [Fact]
        public void Constructor_BeatsContainNullOrEmptyNames_ResolvesTargetWithoutThrowingNullReference()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>(),
                Beats = new List<Beat>
                {
                    new() { Id = "b1", Name = null! },
                    new() { Id = "b2", Name = "" },
                    new() { Id = "b3", Name = "Target Beat" }
                }
            };

            var sim = new SceneSimulatorManager(story, "Target Beat");

            Assert.Equal("b3", sim.CurrentBeat.Id);
            Assert.Equal("Target Beat", sim.CurrentBeat.Name);
        }

        [Fact]
        public void Constructor_UntrimmedStartingBeatName_ThrowsKeyNotFoundExceptionWhenNoExactMatch()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>(),
                Beats = new List<Beat>
                {
                    new() { Id = "b1", Name = "Intro" }
                }
            };

            Assert.Throws<KeyNotFoundException>(() => new SceneSimulatorManager(story, "  Intro  "));
        }

        [Fact]
        public void ImportState_NullState_LogsDiagnosticBeforeThrowing()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>(),
                Beats = new List<Beat> { new() { Id = "b1", Name = "Intro" } }
            };
            var diagnostics = new List<SimulatorDiagnostic>();
            var options = new SimulatorOptions { DiagnosticLogger = d => diagnostics.Add(d) };
            var sim = new SceneSimulatorManager(story, "Intro", options: options);

            var ex = Assert.Throws<ArgumentNullException>(() => sim.ImportState(null!));

            Assert.Equal("state", ex.ParamName);
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("State cannot be null"));
        }

        [Fact]
        public void ConsumeRestoredLine_FormatsTemplateText()
        {
            var beat = new Beat
            {
                Id = "b1",
                Name = "Intro",
                Lines = new List<Line>
                {
                    new() { Id = "l1", Txt = "Hello {{Player Name}}, welcome!" }
                }
            };
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "name", Name = "Player Name", Type = "string", Value = "" }
                },
                Beats = new List<Beat> { beat }
            };

            var sim = new SceneSimulatorManager(story, "Intro");
            sim.Blackboard.SetValue("name", new StoryValue("Arthur"));
            sim.GetNextLineAndApplyResults();
            var state = sim.ExportState();

            var sim2 = new SceneSimulatorManager(story, "Intro");
            sim2.ImportState(state);
            var restored = sim2.ConsumeRestoredLine();

            Assert.Equal("Hello Arthur, welcome!", restored.Text);
        }

        [Fact]
        public void EvaluateBooleanCondition_MismatchedStringType_EvaluatesToFalseOnEqualsAndTrueOnNotEquals()
        {
            var beat = new Beat
            {
                Id = "b1",
                Name = "Intro",
                Lines = new List<Line>
                {
                    new()
                    {
                        Id = "l1",
                        Txt = "Skipped",
                        Conditions = new List<Condition>
                        {
                            new() { StoryVarId = "flag", Operator = "==", Value = "true" }
                        }
                    },
                    new()
                    {
                        Id = "l2",
                        Txt = "Matched",
                        Conditions = new List<Condition>
                        {
                            new() { StoryVarId = "flag", Operator = "!=", Value = "true" }
                        }
                    }
                }
            };
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "flag", Name = "Flag", Type = "boolean", Value = true }
                },
                Beats = new List<Beat> { beat }
            };

            var sim = new SceneSimulatorManager(story, "Intro", options: new SimulatorOptions { StrictMode = true });
            var line = sim.GetNextLineAndApplyResults();
            Assert.Equal("Matched", line.Text);
        }

        [Fact]
        public void ApplySetResult_BooleanVariableWithStringValue_NonStrict_LogsErrorAndPreservesValue()
        {
            var beat = new Beat
            {
                Id = "b1",
                Name = "Intro",
                Lines = new List<Line>
                {
                    new()
                    {
                        Id = "l1",
                        Txt = "Hi",
                        Results = new List<Result>
                        {
                            new() { StoryVarId = "flag", Action = "set", Value = "invalid_bool" }
                        }
                    }
                }
            };
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "flag", Name = "Flag", Type = "boolean", Value = true }
                },
                Beats = new List<Beat> { beat }
            };
            var diagnostics = new List<SimulatorDiagnostic>();
            var options = new SimulatorOptions { StrictMode = false, DiagnosticLogger = d => diagnostics.Add(d) };

            var sim = new SceneSimulatorManager(story, "Intro", options: options);
            var line = sim.GetNextLineAndApplyResults();

            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("Type mismatch"));
            Assert.True(sim.Blackboard.GetValue("flag").BoolValue);
        }

        [Fact]
        public void EmptyNextBeatId_EndsPath_AndGuardsAgainstAdvancing()
        {
            var beat = new Beat
            {
                Id = "b_end",
                Name = "Ending",
                Lines = new List<Line> { new() { Id = "l1", Txt = "The End." } },
                Choices = new List<Choice>
                {
                    new() { Id = "c_finish", Txt = "Finish", NextBeatId = "" }
                }
            };
            var story = new Story
            {
                Blackboard = new List<StoryVar>(),
                Beats = new List<Beat> { beat }
            };

            // Matches Web App manager.ts: a choice with no target beat ends the path, it is not an error
            var sim = new SceneSimulatorManager(story, "Ending");
            sim.GetNextLineAndApplyResults();
            var endReason = sim.GoToNextBeatAndApplyResults("c_finish");

            Assert.Equal(EndReason.ChoiceWithoutTarget, endReason);
            Assert.True(sim.HasEnded);
            Assert.Throws<InvalidOperationException>(() => sim.GoToNextBeatAndApplyResults("c_finish"));
            Assert.Throws<InvalidOperationException>(() => sim.GetNextLineAndApplyResults());
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(5)]
        public void ImportState_InvalidNextLineIndex_ThrowsArgumentOutOfRangeException(int invalidIndex)
        {
            var beat = new Beat
            {
                Id = "b1",
                Name = "Intro",
                Lines = new List<Line> { new() { Id = "l1", Txt = "Line 1" } }
            };
            var story = new Story
            {
                Blackboard = new List<StoryVar>(),
                Beats = new List<Beat> { beat }
            };

            var sim = new SceneSimulatorManager(story, "Intro");
            var state = new SimulatorStateDTO
            {
                CurrentBeatId = "b1",
                NextLineIndex = invalidIndex,
                BlackboardState = new List<StoryVarSnapshot>()
            };

            Assert.Throws<ArgumentOutOfRangeException>(() => sim.ImportState(state));
        }

        [Fact]
        public void IndexBeats_DuplicateBeatIds_ThrowsInvalidOperationExceptionAndLogsError()
        {
            var beats = new List<Beat>
            {
                new() { Id = "b_dup", Name = "First Definition" },
                new() { Id = "b_dup", Name = "Second Definition" }
            };
            var story = new Story
            {
                Blackboard = new List<StoryVar>(),
                Beats = beats
            };
            var diagnostics = new List<SimulatorDiagnostic>();
            var options = new SimulatorOptions { DiagnosticLogger = d => diagnostics.Add(d) };

            var ex = Assert.Throws<InvalidOperationException>(() => new SceneSimulatorManager(story, "First Definition", options: options));

            Assert.Contains("b_dup", ex.Message);
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("b_dup"));
        }

        [Fact]
        public void RuntimeBlackboard_DuplicateVariableIds_ThrowsInvalidOperationException()
        {
            var vars = new List<StoryVar>
            {
                new() { Id = "v_dup", Name = "First", Type = "number", Value = 1 },
                new() { Id = "v_dup", Name = "Second", Type = "number", Value = 2 }
            };

            var diagnostics = new List<SimulatorDiagnostic>();
            var options = new SimulatorOptions { DiagnosticLogger = d => diagnostics.Add(d) };

            var ex = Assert.Throws<InvalidOperationException>(() => new RuntimeBlackboard(vars, options));
            Assert.Contains("v_dup", ex.Message);
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("v_dup"));
        }

        [Fact]
        public void InitVars_OverridesValuesWithoutFiringOnVarChanged()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "gold", Name = "Gold", Type = "number", Value = 10 },
                    new() { Id = "name", Name = "Name", Type = "string", Value = "Ada" }
                },
                Beats = new List<Beat>
                {
                    new() { Id = "b1", Name = "Start", Lines = new List<Line> { new() { Id = "l1", Txt = "Hi {{Name}}, gold={{Gold}}" } } }
                }
            };

            int changeCount = 0;
            var sim = new SceneSimulatorManager(story, "b1", onVarChanged: _ => changeCount++);

            sim.InitVars(new List<StoryVar>
            {
                new() { Id = "gold", Value = 99 },
                new() { Id = "name", Value = "Bram" }
            });

            Assert.Equal(0, changeCount);
            var line = sim.GetNextLineAndApplyResults();
            Assert.Equal("Hi Bram, gold=99", line.Text);
        }

        [Fact]
        public void EmptyStoryVarId_InConditionOrResult_ThrowsInStrictModeAndLogsErrorInLenientMode()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "gold", Name = "Gold", Type = "number", Value = 10 }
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
                                Txt = "Line 1",
                                Conditions = new List<Condition> { new() { StoryVarId = "", Operator = "==", Value = 10 } }
                            },
                            new()
                            {
                                Id = "l2",
                                Txt = "Line 2",
                                Results = new List<Result> { new() { StoryVarId = "", Action = "set", Value = 20 } }
                            }
                        }
                    }
                }
            };

            var strictSim = new SceneSimulatorManager(story, "b1", options: new SimulatorOptions { StrictMode = true });
            var condEx = Assert.Throws<InvalidOperationException>(() => strictSim.GetNextLineAndApplyResults());
            Assert.Contains("condition has no variable selected", condEx.Message);

            var diagnostics = new List<SimulatorDiagnostic>();
            var lenientSim = new SceneSimulatorManager(story, "b1", options: new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });
            var line = lenientSim.GetNextLineAndApplyResults();
            Assert.Equal("Line 2", line.Text);
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("Condition has no variable selected"));
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("Result has no variable selected"));
        }

        [Fact]
        public void StringifyResult_CaseInsensitiveSet_UsesToConjunction()
        {
            var beat = new Beat
            {
                Id = "b1",
                Name = "Intro",
                Lines = new List<Line>
                {
                    new()
                    {
                        Id = "l1",
                        Txt = "L1",
                        Results = new List<Result> { new() { StoryVarId = "gold", Action = "Set", Value = 50 } }
                    }
                }
            };
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "gold", Name = "Gold", Type = "number", Value = 0 }
                },
                Beats = new List<Beat> { beat }
            };

            var sim = new SceneSimulatorManager(story, "Intro");
            var line = sim.GetNextLineAndApplyResults();

            Assert.Single(line.ResultsExpressions);
            Assert.Equal("Set Gold to 50", line.ResultsExpressions[0]);
        }

        [Fact]
        public void SyntheticEmptyLine_ConditionEvalIsNull()
        {
            var beat = new Beat
            {
                Id = "b1",
                Name = "Intro",
                Lines = new List<Line>
                {
                    new()
                    {
                        Id = "l1",
                        Txt = "Only for rich",
                        Conditions = new List<Condition>
                        {
                            new() { StoryVarId = "gold", Operator = ">", Value = 100 }
                        }
                    }
                },
                Choices = new List<Choice>
                {
                    new() { Id = "c1", Txt = "Leave", NextBeatId = "" }
                }
            };
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "gold", Name = "Gold", Type = "number", Value = 0 }
                },
                Beats = new List<Beat> { beat }
            };

            var sim = new SceneSimulatorManager(story, "Intro");
            var line = sim.GetNextLineAndApplyResults();

            Assert.Equal(string.Empty, line.Text);
            Assert.True(line.IsLastLine);
            Assert.Null(line.ConditionEval);
        }

        [Fact]
        public void GoToNextBeat_ManualChoice_InvalidChoiceId_NonStrictMode_ThrowsChoiceStarvationWithoutFallback()
        {
            var beat = new Beat
            {
                Id = "b1",
                Name = "Intro",
                Lines = new List<Line> { new() { Id = "l1", Txt = "Hello" } },
                Choices = new List<Choice>
                {
                    new() { Id = "c_valid", Txt = "Valid", NextBeatId = "" }
                }
            };
            var story = new Story
            {
                Beats = new List<Beat> { beat }
            };

            var diagnostics = new List<SimulatorDiagnostic>();
            var sim = new SceneSimulatorManager(story, "Intro", options: new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });

            sim.GetNextLineAndApplyResults();

            var ex = Assert.Throws<InvalidOperationException>(() => sim.GoToNextBeatAndApplyResults("non_existent_choice"));
            Assert.Contains("has no valid choice with id 'non_existent_choice'", ex.Message);
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("has no valid choice with id 'non_existent_choice'"));
        }

        [Fact]
        public void SimLine_ExposesLineId_AcrossSimulationAndRestoredStates()
        {
            var beat = new Beat
            {
                Id = "b1",
                Name = "Intro",
                Lines = new List<Line>
                {
                    new() { Id = "line_greeting_001", CharacterId = "npc_bob", Txt = "Hello adventurer!" },
                    new() { Id = "line_greeting_002", CharacterId = "npc_bob", Txt = "Take this sword." }
                },
                Choices = new List<Choice>
                {
                    new() { Id = "c1", Txt = "Thanks", NextBeatId = "b_router" }
                }
            };
            var routerBeat = new Beat
            {
                Id = "b_router",
                Name = "Router",
                Lines = new List<Line>(),
                Choices = new List<Choice>()
            };
            var story = new Story
            {
                Beats = new List<Beat> { beat, routerBeat }
            };

            var sim = new SceneSimulatorManager(story, "Intro");

            // Line 1
            var line1 = sim.GetNextLineAndApplyResults();
            Assert.Equal("line_greeting_001", line1.LineId);
            Assert.Equal("npc_bob", line1.CharacterId);
            Assert.Equal("Hello adventurer!", line1.Text);

            // Export and restore to test ConsumeRestoredLine
            var state = sim.ExportState();
            var simRestored = new SceneSimulatorManager(story, "Intro");
            simRestored.ImportState(state);
            var restoredLine1 = simRestored.ConsumeRestoredLine();
            Assert.Equal("line_greeting_001", restoredLine1.LineId);
            Assert.Equal("npc_bob", restoredLine1.CharacterId);
            Assert.Equal("Hello adventurer!", restoredLine1.Text);

            // Line 2
            var line2 = sim.GetNextLineAndApplyResults();
            Assert.Equal("line_greeting_002", line2.LineId);

            // Router beat (0 lines)
            sim.GoToNextBeatAndApplyResults("c1");
            var routerLine = sim.GetNextLineAndApplyResults();
            Assert.Equal(string.Empty, routerLine.LineId);
            Assert.True(routerLine.IsLastLine);

            // Export and restore on 0-line router beat
            var routerState = sim.ExportState();
            var simRestoredRouter = new SceneSimulatorManager(story, "Intro");
            simRestoredRouter.ImportState(routerState);
            var restoredRouterLine = simRestoredRouter.ConsumeRestoredLine();
            Assert.Equal(string.Empty, restoredRouterLine.LineId);
            Assert.True(restoredRouterLine.IsLastLine);
        }

        [Fact]
        public void SimLine_ExposesLineId_WithConditionalSkippingAndEmptyLineFastForward()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "has_key", Type = "boolean", Value = false }
                },
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "BranchTest",
                        Lines = new List<Line>
                        {
                            // Skipped line (condition false)
                            new()
                            {
                                Id = "line_skipped_001",
                                CharacterId = "hero",
                                Txt = "I have the key!",
                                Conditions = new List<Condition>
                                {
                                    new() { StoryVarId = "has_key", Operator = "==", Value = true }
                                }
                            },
                            // Fast-forwarded empty line with mutation
                            new()
                            {
                                Id = "line_mutation_002",
                                CharacterId = "hero",
                                Txt = "",
                                Results = new List<Result>
                                {
                                    new() { StoryVarId = "has_key", Action = "set", Value = true }
                                }
                            },
                            // Displayed line
                            new()
                            {
                                Id = "line_final_003",
                                CharacterId = "hero",
                                Txt = "Key is now acquired!"
                            }
                        }
                    }
                }
            };

            var sim = new SceneSimulatorManager(story, "BranchTest");
            var presentedLine = sim.GetNextLineAndApplyResults();

            Assert.Equal("line_final_003", presentedLine.LineId);
            Assert.Equal("Key is now acquired!", presentedLine.Text);
            Assert.True(sim.GetCopyOfStateVars().Find(v => v.Id == "has_key")!.Value.BoolValue);
        }
        [Fact]
        public void Constructor_StartingBeatById_Succeeds()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>(),
                Beats = new List<Beat>
                {
                    new Beat { Id = "beat_root_id", Name = "Intro Dialogue" },
                    new Beat { Id = "beat_other_id", Name = "Branch Beat" }
                }
            };

            var sim = new SceneSimulatorManager(story, "beat_root_id");
            Assert.Equal("beat_root_id", sim.CurrentBeat.Id);
            Assert.Equal("Intro Dialogue", sim.CurrentBeat.Name);
        }

        [Fact]
        public void StructuredTraceModels_ConditionClause_Logic_SimResult_And_NextBeatId_ArePopulated()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "v_gold", Name = "Gold", Type = "number", Value = 10 },
                    new() { Id = "v_key", Name = "Has Key", Type = "boolean", Value = true }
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
                                CharacterId = "npc",
                                Txt = "Welcome!",
                                Logic = "||",
                                Conditions = new List<Condition>
                                {
                                    new() { StoryVarId = "v_gold", Operator = ">=", Value = 50 },
                                    new() { StoryVarId = "v_key", Operator = "==", Value = true }
                                },
                                Results = new List<Result>
                                {
                                    new() { StoryVarId = "v_gold", Action = "increment", Value = 5 }
                                }
                            }
                        },
                        Choices = new List<Choice>
                        {
                            new()
                            {
                                Id = "c1",
                                Txt = "Buy potion",
                                NextBeatId = "b2",
                                Logic = "&&",
                                Conditions = new List<Condition>
                                {
                                    new() { StoryVarId = "v_gold", Operator = ">=", Value = 15 }
                                },
                                Results = new List<Result>
                                {
                                    new() { StoryVarId = "v_gold", Action = "decrement", Value = 15 }
                                }
                            }
                        }
                    },
                    new() { Id = "b2", Name = "End" }
                }
            };

            var sim = new SceneSimulatorManager(story, "b1");
            var line = sim.GetNextLineAndApplyResults();

            Assert.NotNull(line.ConditionEval);
            Assert.True(line.ConditionEval!.Result);
            Assert.Equal("||", line.ConditionEval.Logic);
            Assert.Equal(2, line.ConditionEval.Clauses.Count);

            Assert.Equal("Gold", line.ConditionEval.Clauses[0].VarName);
            Assert.Equal(10, line.ConditionEval.Clauses[0].CurrentValue.NumberValue);
            Assert.Equal(">=", line.ConditionEval.Clauses[0].Operator);
            Assert.Equal(50, line.ConditionEval.Clauses[0].Value.NumberValue);
            Assert.False(line.ConditionEval.Clauses[0].Result);

            Assert.Equal("Has Key", line.ConditionEval.Clauses[1].VarName);
            Assert.True(line.ConditionEval.Clauses[1].CurrentValue.BoolValue);
            Assert.Equal("==", line.ConditionEval.Clauses[1].Operator);
            Assert.True(line.ConditionEval.Clauses[1].Value.BoolValue);
            Assert.True(line.ConditionEval.Clauses[1].Result);

            Assert.Single(line.Results);
            Assert.Equal("v_gold", line.Results[0].VarId);
            Assert.Equal("Gold", line.Results[0].VarName);
            Assert.Equal("increment", line.Results[0].Action);
            Assert.Equal(5, line.Results[0].Value.NumberValue);

            Assert.Single(line.Choices);
            var choice = line.Choices[0];
            Assert.Equal("b2", choice.NextBeatId);
            Assert.NotNull(choice.ConditionEval);
            Assert.True(choice.ConditionEval!.Result);
            Assert.Equal("&&", choice.ConditionEval.Logic);
            Assert.Single(choice.ConditionEval.Clauses);
            Assert.Equal(15, choice.ConditionEval.Clauses[0].CurrentValue.NumberValue);
            Assert.True(choice.ConditionEval.Clauses[0].Result);

            Assert.Single(choice.Results);
            Assert.Equal("v_gold", choice.Results[0].VarId);
            Assert.Equal("Gold", choice.Results[0].VarName);
            Assert.Equal("decrement", choice.Results[0].Action);
            Assert.Equal(15, choice.Results[0].Value.NumberValue);
        }

        [Fact]
        public void StartSimulator_ByBeatId_SucceedsWhenMultipleBeatsShareSameName()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>(),
                Beats = new List<Beat>
                {
                    new() { Id = "b_unique_1", Name = "Common Beat Name", Lines = new List<Line> { new() { Id = "l1", Txt = "Hello from Beat 1" } } },
                    new() { Id = "b_unique_2", Name = "Common Beat Name", Lines = new List<Line> { new() { Id = "l2", Txt = "Hello from Beat 2" } } }
                }
            };

            // Starting by non-unique name throws
            Assert.Throws<InvalidOperationException>(() => new SceneSimulatorManager(story, "Common Beat Name"));

            // Starting by exact ID succeeds unambiguously
            var sim1 = new SceneSimulatorManager(story, "b_unique_1");
            Assert.Equal("b_unique_1", sim1.CurrentBeat.Id);
            Assert.Equal("Common Beat Name", sim1.CurrentBeat.Name);

            var sim2 = new SceneSimulatorManager(story, "b_unique_2");
            Assert.Equal("b_unique_2", sim2.CurrentBeat.Id);
            Assert.Equal("Common Beat Name", sim2.CurrentBeat.Name);
        }
    }
}
