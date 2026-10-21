using System;
using System.Collections.Generic;
using System.Linq;

using Poetix.Core;

using Xunit;

namespace Poetix.Tests
{
    /// <summary>
    /// Mirrors the Web App's "graceful endings" tests in manager.test.ts: the ways a dialogue path can end
    /// without it being an error.
    /// </summary>
    public class PathEndingTests
    {
        private readonly List<SimulatorDiagnostic> _diagnostics = new();

        private SceneSimulatorManager NewEndingSimulator(bool autoChoice, Action<Choice>? overrideChoice = null, bool strictMode = true)
        {
            var choice = new Choice
            {
                Id = "the end",
                Txt = "The end",
                NextBeatId = "next",
                Results = new List<Result> { new() { StoryVarId = "gold", Action = "increment", Value = 1 } }
            };
            overrideChoice?.Invoke(choice);

            var story = new Story
            {
                Blackboard = new List<StoryVar> { new() { Id = "gold", Name = "Gold", Type = "number", Value = 0 } },
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "start",
                        Name = "start",
                        AutoChoice = autoChoice,
                        Lines = new List<Line> { new() { Id = "l1", Txt = "Line" } },
                        Choices = new List<Choice> { choice }
                    },
                    new()
                    {
                        Id = "next",
                        Name = "next",
                        Lines = new List<Line> { new() { Id = "l2", Txt = "Next" } }
                    }
                }
            };

            var simulator = new SceneSimulatorManager(story, "start", options: new SimulatorOptions
            {
                StrictMode = strictMode,
                DiagnosticLogger = _diagnostics.Add
            });
            simulator.GetNextLineAndApplyResults();
            return simulator;
        }

        private static double Gold(SceneSimulatorManager simulator) => simulator.Blackboard.GetValue("gold").NumberValue;

        private SimulatorDiagnostic SingleWarning()
        {
            var diagnostic = Assert.Single(_diagnostics);
            Assert.Equal(DiagnosticLevel.Warning, diagnostic.Level);
            return diagnostic;
        }

        [Fact]
        public void ChoiceWithoutTarget_EndsPath_AndAppliesItsResults()
        {
            var simulator = NewEndingSimulator(false, c => c.NextBeatId = string.Empty);

            Assert.Equal(EndReason.ChoiceWithoutTarget, simulator.GoToNextBeatAndApplyResults("the end"));
            Assert.Equal(EndReason.ChoiceWithoutTarget, simulator.EndReason);
            Assert.True(simulator.HasEnded);
            Assert.Equal("start", simulator.CurrentBeat.Id);
            Assert.Equal(1.0, Gold(simulator));
            Assert.Equal("The choice 'The end' in 'start' has no target beat, so this path ends here.", SingleWarning().Message);
        }

        [Fact]
        public void AutoChoiceWithoutTarget_EndsPath_AndAppliesItsResults()
        {
            var simulator = NewEndingSimulator(true, c => c.NextBeatId = string.Empty);

            Assert.Equal(EndReason.ChoiceWithoutTarget, simulator.GoToNextBeatAndApplyResults());
            Assert.True(simulator.HasEnded);
            Assert.Equal(1.0, Gold(simulator));
            Assert.Equal("The auto choice in 'start' has no target beat, so this path ends here.", SingleWarning().Message);
        }

        [Fact]
        public void AutoChoiceBeat_WithNoMatchingChoice_EndsPath_WithoutApplyingResults()
        {
            var simulator = NewEndingSimulator(true, c => c.Conditions = new List<Condition>
            {
                new() { StoryVarId = "gold", Operator = ">", Value = 100 }
            });

            Assert.Equal(EndReason.NoValidAutoChoice, simulator.GoToNextBeatAndApplyResults());
            Assert.Equal(EndReason.NoValidAutoChoice, simulator.EndReason);
            Assert.True(simulator.HasEnded);
            Assert.Equal("start", simulator.CurrentBeat.Id);
            Assert.Equal(0.0, Gold(simulator));
            Assert.Equal("No auto choice in 'start' matched, so this path ends here.", SingleWarning().Message);
        }

        [Fact]
        public void MovingToABeat_ReturnsNull()
        {
            var simulator = NewEndingSimulator(false);

            Assert.Null(simulator.GoToNextBeatAndApplyResults("the end"));
            Assert.Null(simulator.EndReason);
            Assert.False(simulator.HasEnded);
            Assert.Equal("next", simulator.CurrentBeat.Id);
            Assert.Empty(_diagnostics);
        }

        [Fact]
        public void ChoicePointingAtAMissingBeat_StillThrows()
        {
            var simulator = NewEndingSimulator(false, c => c.NextBeatId = "missing");

            var ex = Assert.Throws<KeyNotFoundException>(() => simulator.GoToNextBeatAndApplyResults("the end"));
            Assert.Equal("Couldn't find the next beat with id 'missing'", ex.Message);
            Assert.Null(simulator.EndReason);
        }

        [Fact]
        public void MoreThanOneValidAutoChoice_StillThrows()
        {
            var simulator = NewEndingSimulator(true);
            simulator.CurrentBeat.Choices.Add(new Choice { Id = "also", NextBeatId = "next" });

            var ex = Assert.Throws<InvalidOperationException>(() => simulator.GoToNextBeatAndApplyResults());
            Assert.Contains("has more than 1 valid auto choice", ex.Message);
        }

        [Fact]
        public void EndingAPath_IsNeverAnError_InNonStrictMode()
        {
            var simulator = NewEndingSimulator(true, c => c.NextBeatId = string.Empty, strictMode: false);

            Assert.Equal(EndReason.ChoiceWithoutTarget, simulator.GoToNextBeatAndApplyResults());
            Assert.DoesNotContain(_diagnostics, d => d.Level == DiagnosticLevel.Error);
        }

        [Fact]
        public void AfterThePathEnds_AdvancingThrows()
        {
            var simulator = NewEndingSimulator(false, c => c.NextBeatId = string.Empty);
            simulator.GoToNextBeatAndApplyResults("the end");

            Assert.Throws<InvalidOperationException>(() => simulator.GoToNextBeatAndApplyResults("the end"));
            Assert.Throws<InvalidOperationException>(() => simulator.GetNextLineAndApplyResults());
        }

        [Fact]
        public void ImportState_ClearsTheEndReason()
        {
            var simulator = NewEndingSimulator(false, c => c.NextBeatId = string.Empty);
            var state = simulator.ExportState();
            simulator.GoToNextBeatAndApplyResults("the end");

            simulator.ImportState(state);

            Assert.False(simulator.HasEnded);
            Assert.Null(simulator.EndReason);
        }

        [Fact]
        public void ObsoleteAllowEmptyNextBeatIdOption_HasNoEffect()
        {
            var story = new Story
            {
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "B1",
                        Lines = new List<Line> { new() { Id = "l1", Txt = "Bye" } },
                        Choices = new List<Choice> { new() { Id = "c1", Txt = "Leave", NextBeatId = "" } }
                    }
                }
            };
#pragma warning disable CS0618 // Verifying the obsolete option is ignored
            var options = new SimulatorOptions { AllowEmptyNextBeatIdToEndStory = false };
#pragma warning restore CS0618
            var simulator = new SceneSimulatorManager(story, "B1", options: options);
            simulator.GetNextLineAndApplyResults();

            Assert.Equal(EndReason.ChoiceWithoutTarget, simulator.GoToNextBeatAndApplyResults("c1"));
        }

        [Fact]
        public void EveryManualChoiceDisabled_ReturnsDisabledChoices_AndWarnsThatThePathEnds()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar> { new() { Id = "gold", Name = "Gold", Type = "number", Value = 0 } },
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "shop",
                        Name = "shop",
                        Lines = new List<Line> { new() { Id = "l1", Txt = "What will it be?" } },
                        Choices = new List<Choice>
                        {
                            new() { Id = "buy", Txt = "Buy", NextBeatId = "shop", Conditions = new List<Condition> { new() { StoryVarId = "gold", Operator = ">=", Value = 10 } } },
                            new() { Id = "sell", Txt = "Sell", NextBeatId = "shop", Conditions = new List<Condition> { new() { StoryVarId = "gold", Operator = "<", Value = 0 } } }
                        }
                    }
                }
            };
            var simulator = new SceneSimulatorManager(story, "shop", options: new SimulatorOptions { DiagnosticLogger = _diagnostics.Add });

            var line = simulator.GetNextLineAndApplyResults();

            Assert.True(line.IsLastLine);
            Assert.Equal(2, line.Choices.Count);
            Assert.All(line.Choices, c => Assert.False(c.ConditionEval?.Result));
            Assert.False(line.HasValidChoices);
            Assert.Equal("None of the choices in 'shop' are available, so this path ends here.", SingleWarning().Message);
        }

        [Fact]
        public void LastLineSkippedByCondition_WithEveryChoiceDisabled_EndsWithAWarningOnly()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar> { new() { Id = "gold", Name = "Gold", Type = "number", Value = 0 } },
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "Gate",
                        Lines = new List<Line>
                        {
                            new() { Id = "l1", Txt = "The gate is shut." },
                            new() { Id = "l2", Txt = "You could pay.", Conditions = new List<Condition> { new() { StoryVarId = "gold", Operator = ">", Value = 0 } } }
                        },
                        Choices = new List<Choice>
                        {
                            new() { Id = "pay", Txt = "Pay", NextBeatId = "b1", Conditions = new List<Condition> { new() { StoryVarId = "gold", Operator = ">", Value = 0 } } }
                        }
                    }
                }
            };

            foreach (bool stepSingleLine in new[] { false, true })
            {
                _diagnostics.Clear();
                var simulator = new SceneSimulatorManager(story, "Gate", options: new SimulatorOptions
                {
                    StepSingleLine = stepSingleLine,
                    DiagnosticLogger = _diagnostics.Add
                });

                Assert.False(simulator.GetNextLineAndApplyResults().IsLastLine);
                var last = simulator.GetNextLineAndApplyResults();

                Assert.True(last.IsLastLine);
                Assert.False(last.HasValidChoices);
                Assert.Equal("None of the choices in 'Gate' are available, so this path ends here.", SingleWarning().Message);
            }
        }

        [Fact]
        public void TransitionBeat_WithEveryChoiceDisabled_WarnsThatThePathEnds()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar> { new() { Id = "gold", Name = "Gold", Type = "number", Value = 0 } },
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "router",
                        Name = "router",
                        Choices = new List<Choice>
                        {
                            new() { Id = "rich", Txt = "Rich", NextBeatId = "router", Conditions = new List<Condition> { new() { StoryVarId = "gold", Operator = ">", Value = 0 } } }
                        }
                    }
                }
            };
            var simulator = new SceneSimulatorManager(story, "router", options: new SimulatorOptions { DiagnosticLogger = _diagnostics.Add });

            var choices = simulator.GetChoicesForCurrentBeat();

            Assert.False(choices.Single().ConditionEval?.Result);
            Assert.Equal("None of the choices in 'router' are available, so this path ends here.", SingleWarning().Message);
        }
    }
}
