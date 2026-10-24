using System;
using System.Collections.Generic;

using PoetixSDK.Core;

using Xunit;

namespace PoetixSDK.Tests
{
    public class EmptyLineFastForwardTests
    {
        [Fact]
        public void GetNextLine_FastForwardsThroughEmptyLines_UntilTextIsFound_AndAccumulatesResultsExpressions()
        {
            // Arrange (Bug 5A)
            var story = new Story { Blackboard = new List<StoryVar> { new StoryVar { Id = "var1", Name = "Counter", Type = "number", Value = 0 } } };
            var beat = new Beat
            {
                Id = "beat1",
                Name = "Beat 1",
                Lines = new List<Line>
                {
                    new Line { Id = "l1", Txt = "", Results = new List<Result> { new Result { StoryVarId = "var1", Action = "increment", Value = 1.0 } } },
                    new Line { Id = "l2", Txt = "", Results = new List<Result> { new Result { StoryVarId = "var1", Action = "increment", Value = 2.0 } } },
                    new Line { Id = "l3", Txt = "Hello world!", Results = new List<Result> { new Result { StoryVarId = "var1", Action = "increment", Value = 3.0 } } }
                }
            };

            story.Beats = new List<Beat> { beat };
            var simulator = new SceneSimulatorManager(story, "Beat 1");

            // Act
            var simLine = simulator.GetNextLineAndApplyResults();

            // Assert
            Assert.Equal("Hello world!", simLine.Text);
            Assert.Equal(6.0, simulator.GetCopyOfStateVars()[0].Value.NumberValue);
            Assert.Equal(3, simLine.ResultsExpressions.Count);
            Assert.Equal("increment Counter by 1", simLine.ResultsExpressions[0]);
            Assert.Equal("increment Counter by 2", simLine.ResultsExpressions[1]);
            Assert.Equal("increment Counter by 3", simLine.ResultsExpressions[2]);
        }

        [Fact]
        public void GetNextLine_WhenAllLinesSkipped_ClearsLineIdAndCharacterId()
        {
            // Arrange (Bug 5B)
            var story = new Story { Blackboard = new List<StoryVar> { new StoryVar { Id = "var1", Name = "Flag", Type = "boolean", Value = false } } };
            var beat = new Beat
            {
                Id = "beat1",
                Name = "Beat 1",
                Lines = new List<Line>
                {
                    new Line
                    {
                        Id = "skipped_line_id",
                        CharacterId = "skipped_char_id",
                        Txt = "Never shown",
                        Conditions = new List<Condition> { new Condition { StoryVarId = "var1", Operator = "==", Value = true } }
                    }
                }
            };

            story.Beats = new List<Beat> { beat };
            var simulator = new SceneSimulatorManager(story, "Beat 1");

            // Act
            var simLine = simulator.GetNextLineAndApplyResults();

            // Assert
            Assert.Equal(string.Empty, simLine.LineId);
            Assert.Equal(string.Empty, simLine.CharacterId);
            Assert.Equal(string.Empty, simLine.Text);
            Assert.Null(simLine.ConditionEval);
            Assert.True(simLine.IsLastLine);
        }

        [Fact]
        public void StepSingleLine_StepsOneLineAtATime_ReturningUnmetAndEmptyLinesRaw()
        {
            // Arrange (Bug 5C / Web App manager.ts parity mode)
            var story = new Story { Blackboard = new List<StoryVar> { new StoryVar { Id = "var1", Name = "Counter", Type = "number", Value = 0 } } };
            var beat = new Beat
            {
                Id = "beat1",
                Name = "Beat 1",
                Lines = new List<Line>
                {
                    new Line
                    {
                        Id = "l_unmet",
                        CharacterId = "char_a",
                        Txt = "Unmet line",
                        Conditions = new List<Condition> { new Condition { StoryVarId = "var1", Operator = "==", Value = 99 } },
                        Results = new List<Result> { new Result { StoryVarId = "var1", Action = "set", Value = 500 } }
                    },
                    new Line
                    {
                        Id = "l_empty",
                        CharacterId = "char_b",
                        Txt = "",
                        Results = new List<Result> { new Result { StoryVarId = "var1", Action = "increment", Value = 5 } }
                    },
                    new Line
                    {
                        Id = "l_spoken",
                        CharacterId = "char_c",
                        Txt = "Count is {{Counter}}"
                    }
                }
            };

            story.Beats = new List<Beat> { beat };
            var simulator = new SceneSimulatorManager(story, "Beat 1", options: new SimulatorOptions { StepSingleLine = true });
            Assert.False(simulator.Options.SkipEmptyAndUnmetLines);

            // Step 1: unmet line is returned directly, results are NOT applied
            var line1 = simulator.GetNextLineAndApplyResults();
            Assert.Equal("l_unmet", line1.LineId);
            Assert.Equal("Unmet line", line1.Text);
            Assert.NotNull(line1.ConditionEval);
            Assert.False(line1.ConditionEval!.Result);
            Assert.Equal(0.0, simulator.GetCopyOfStateVars()[0].Value.NumberValue);

            // Step 2: empty line is returned directly without fast-forwarding, results ARE applied
            var line2 = simulator.GetNextLineAndApplyResults();
            Assert.Equal("l_empty", line2.LineId);
            Assert.Equal(string.Empty, line2.Text);
            Assert.Equal(5.0, simulator.GetCopyOfStateVars()[0].Value.NumberValue);

            // Step 3: spoken line
            var line3 = simulator.GetNextLineAndApplyResults();
            Assert.Equal("l_spoken", line3.LineId);
            Assert.Equal("Count is 5", line3.Text);
            Assert.True(line3.IsLastLine);

            Assert.Throws<InvalidOperationException>(() => simulator.GetNextLineAndApplyResults());
        }

        [Fact]
        public void SimLine_HasValidChoices_ReturnsFalseWhenAllManualChoicesFailConditions()
        {
            // Arrange (Bug 5D)
            var story = new Story { Blackboard = new List<StoryVar> { new StoryVar { Id = "gold", Name = "Gold", Type = "number", Value = 0 } } };
            var beat = new Beat
            {
                Id = "b1",
                Name = "Locked Choices Beat",
                AutoChoice = false,
                Lines = new List<Line> { new Line { Id = "l1", Txt = "Pay the toll." } },
                Choices = new List<Choice>
                {
                    new Choice
                    {
                        Id = "c1",
                        Txt = "Pay 50 gold",
                        NextBeatId = "b1",
                        Conditions = new List<Condition> { new Condition { StoryVarId = "gold", Operator = ">=", Value = 50 } }
                    }
                }
            };

            story.Beats = new List<Beat> { beat };
            var sim = new SceneSimulatorManager(story, "b1");
            var line = sim.GetNextLineAndApplyResults();

            Assert.Single(line.Choices);
            Assert.False(line.HasValidChoices);
        }
    }
}
