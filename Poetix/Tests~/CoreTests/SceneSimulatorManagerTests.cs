using System;
using System.Collections.Generic;

using Poetix.Core;

using Xunit;

namespace Poetix.Tests
{
    public class SceneSimulatorManagerTests
    {
        [Fact]
        public void FullSimulation_ExecutesLinesAndNavigatesBeats()
        {
            var story = new Story
            {
                Id = "story_1",
                Title = "Adventure",
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "gold", Name = "Gold", Value = new DynamicValue { Type = "number" } },
                    new() { Id = "questDone", Name = "Quest Done", Value = new DynamicValue { Type = "boolean" } }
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
                            Results = new List<Result> { new() { StoryVarId = "gold", Action = "increment", Value = "100" } }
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
                            Conditions = new List<Condition> { new() { StoryVarId = "gold", Operator = ">=", Value = "100" } }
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
                            Results = new List<Result> { new() { StoryVarId = "questDone", Action = "set", Value = "true" } }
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

            var simulator = new SceneSimulatorManager(story, beats, "b_start");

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

            var simulator = new SceneSimulatorManager(new Story(), beats, "root_1");
            var roots = simulator.FindRootBeats();

            Assert.Equal(2, roots.Count);
            Assert.Contains(roots, r => r.Id == "root_1");
            Assert.Contains(roots, r => r.Id == "root_2");
            Assert.DoesNotContain(roots, r => r.Id == "child_1");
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
                    Lines = new List<Line> { new() { Id = "l1", Txt = "One" } },
                    Choices = new List<Choice>()
                }
            };

            var sim = new SceneSimulatorManager(story, beats, "b1");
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
                    new() { Id = "strVar", Name = "String Var", Value = new DynamicValue { Type = "string" } }
                }
            };

            var beats = new List<Beat>
            {
                new()
                {
                    Id = "b1",
                    Lines = new List<Line>
                    {
                        new()
                        {
                            Id = "l1",
                            Results = new List<Result> { new() { StoryVarId = "strVar", Action = "increment", Value = "5" } }
                        }
                    },
                    Choices = new List<Choice>()
                }
            };

            var sim = new SceneSimulatorManager(story, beats, "b1", options: options);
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
                    new() { Id = "gold", Name = "Gold", Value = new DynamicValue { Type = "number" } },
                    new() { Id = "sword", Name = "Sword Upgraded", Value = new DynamicValue { Type = "boolean" } }
                }
            };

            var beats = new List<Beat>
            {
                new() { Id = "b1", Name = "Intro", Lines = new List<Line> { new() { Id = "l1", Txt = "Hello" } } }
            };

            int varChangedCallCount = 0;
            int traceMutationCallCount = 0;

            var sim = new SceneSimulatorManager(story, beats, "b1", onVarChanged: _ => varChangedCallCount++);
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
        public void ImportState_DoesNotFireOnVarChangedOrTrace()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new() { Id = "gold", Name = "Gold", Value = new DynamicValue { Type = "number" } }
                }
            };

            var beats = new List<Beat>
            {
                new() { Id = "b1", Name = "Intro", Lines = new List<Line> { new() { Id = "l1", Txt = "Hello" } } }
            };

            int varChangedCallCount = 0;
            int traceMutationCallCount = 0;

            var sim = new SceneSimulatorManager(story, beats, "b1", onVarChanged: _ => varChangedCallCount++);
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
                    new() { Id = "isFlag", Name = "IsFlag", Value = new DynamicValue { Type = "boolean" } }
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
                                new() { StoryVarId = "isFlag", Operator = ">", Value = "true" }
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

            var sim = new SceneSimulatorManager(story, beats, "b1", options: options);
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
                    new() { Id = "name", Name = "Name", Value = new DynamicValue { Type = "string" } }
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

            var sim = new SceneSimulatorManager(story, beats, "b1", options: options);
            Assert.Throws<InvalidOperationException>(() => sim.GetNextLineAndApplyResults());
        }
    }
}
