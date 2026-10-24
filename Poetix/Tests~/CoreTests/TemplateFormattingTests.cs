using System;
using System.Collections.Generic;

using PoetixSDK.Core;

using Xunit;

namespace PoetixSDK.Tests
{
    public class TemplateFormattingTests
    {
        [Fact]
        public void InterpolateText_ReturnsPlainTextUnchanged()
        {
            var vars = new List<StoryVar>
            {
                new() { Id = "var-1", Name = "PlayerName", Type = "string", Value = "Ada" }
            };

            var blackboard = new RuntimeBlackboard(vars);
            var result = blackboard.InterpolateText("Hello there.");

            Assert.Equal("Hello there.", result.Text);
            Assert.Empty(result.Issues);
        }

        [Fact]
        public void InterpolateText_InterpolatesMultipleVariablesAcrossSupportedTypes()
        {
            var vars = new List<StoryVar>
            {
                new() { Id = "var-1", Name = "PlayerName", Type = "string", Value = "Ada" },
                new() { Id = "var-2", Name = "Gold", Type = "number", Value = 12 },
                new() { Id = "var-3", Name = "HasKey", Type = "boolean", Value = true }
            };

            var blackboard = new RuntimeBlackboard(vars);
            var result = blackboard.InterpolateText("Hello {{PlayerName}}, gold={{Gold}}, key={{HasKey}}, again={{PlayerName}}.");

            Assert.Equal("Hello Ada, gold=12, key=true, again=Ada.", result.Text);
            Assert.Empty(result.Issues);
        }

        [Fact]
        public void InterpolateText_TrimsWhitespaceAroundVariableNames()
        {
            var vars = new List<StoryVar>
            {
                new() { Id = "var-1", Name = "PlayerName", Type = "string", Value = "Ada" }
            };

            var blackboard = new RuntimeBlackboard(vars);
            var result = blackboard.InterpolateText("Hello {{  PlayerName  }}.");

            Assert.Equal("Hello Ada.", result.Text);
            Assert.Empty(result.Issues);
        }

        [Fact]
        public void InterpolateText_IsCaseSensitive_DoesNotMatchDifferentCasing()
        {
            var vars = new List<StoryVar>
            {
                new() { Id = "var-1", Name = "Gold", Type = "number", Value = 50 }
            };

            var blackboard = new RuntimeBlackboard(vars);
            var result = blackboard.InterpolateText("Coins: {{  gold  }} and {{   Gold   }}!");

            Assert.Equal("Coins: {{  gold  }} and 50!", result.Text);
            Assert.Single(result.Issues);
            Assert.Equal(InterpolationIssue.MissingVariable, result.Issues[0].Type);
            Assert.Equal("gold", result.Issues[0].VariableName);
        }

        [Fact]
        public void InterpolateText_PreservesMissingVariablePlaceholders_AndDeduplicatesIssues()
        {
            var vars = new List<StoryVar>
            {
                new() { Id = "var-1", Name = "PlayerName", Type = "string", Value = "Ada" }
            };

            var blackboard = new RuntimeBlackboard(vars);
            var result = blackboard.InterpolateText("Hello {{MissingName}} and {{ MissingName }}.");

            Assert.Equal("Hello {{MissingName}} and {{ MissingName }}.", result.Text);
            Assert.Single(result.Issues);
            Assert.Equal(InterpolationIssue.MissingVariable, result.Issues[0].Type);
            Assert.Equal("MissingName", result.Issues[0].VariableName);
        }

        [Fact]
        public void InterpolateText_PreservesMalformedAndEmptyPlaceholdersWithoutCrashing()
        {
            var vars = new List<StoryVar>
            {
                new() { Id = "var-1", Name = "PlayerName", Type = "string", Value = "Ada" }
            };

            var blackboard = new RuntimeBlackboard(vars);
            var result = blackboard.InterpolateText("Hello {{}} {{   }} {{PlayerName} and {{PlayerName}}.");

            Assert.Equal("Hello {{}} {{   }} {{PlayerName} and Ada.", result.Text);
            Assert.Empty(result.Issues);
        }

        [Fact]
        public void InterpolateText_PreservesAmbiguousDuplicateVariableNames_AndReportsIssue()
        {
            var vars = new List<StoryVar>
            {
                new() { Id = "var-1", Name = "Score", Type = "number", Value = 1 },
                new() { Id = "var-2", Name = "Score", Type = "number", Value = 2 }
            };

            var blackboard = new RuntimeBlackboard(vars);
            var result = blackboard.InterpolateText("Score: {{Score}}");

            Assert.Equal("Score: {{Score}}", result.Text);
            Assert.Single(result.Issues);
            Assert.Equal(InterpolationIssue.AmbiguousVariable, result.Issues[0].Type);
            Assert.Equal("Score", result.Issues[0].VariableName);
        }

        [Fact]
        public void FormatTemplateText_StrictMode_NeverThrowsOnUnknownOrAmbiguousVariables()
        {
            var vars = new List<StoryVar>
            {
                new() { Id = "var-1", Name = "Score", Type = "number", Value = 1 },
                new() { Id = "var-2", Name = "Score", Type = "number", Value = 2 }
            };
            var blackboard = new RuntimeBlackboard(vars, new SimulatorOptions { StrictMode = true });

            string result = blackboard.FormatTemplateText("Unknown: {{ MissingVar }}, Ambiguous: {{Score}}");
            Assert.Equal("Unknown: {{ MissingVar }}, Ambiguous: {{Score}}", result);
        }

        [Fact]
        public void SceneSimulatorManager_PopulatesInterpolationIssues_OnSimLineAndSimChoice()
        {
            var story = new Story
            {
                Id = "s1",
                Title = "Test",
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
                            new() { Id = "l1", Txt = "Line with {{MissingLineVar}} and {{Dup}}" }
                        },
                        Choices = new List<Choice>
                        {
                            new() { Id = "c1", Txt = "Choice with {{MissingChoiceVar}}", NextBeatId = "b1" }
                        }
                    }
                }
            };

            var sim = new SceneSimulatorManager(story, "Start");
            SimLine line = sim.GetNextLineAndApplyResults();

            Assert.Equal("Line with {{MissingLineVar}} and {{Dup}}", line.Text);
            Assert.Equal(2, line.InterpolationIssues.Count);
            Assert.Equal(InterpolationIssue.MissingVariable, line.InterpolationIssues[0].Type);
            Assert.Equal("MissingLineVar", line.InterpolationIssues[0].VariableName);
            Assert.Equal(InterpolationIssue.AmbiguousVariable, line.InterpolationIssues[1].Type);
            Assert.Equal("Dup", line.InterpolationIssues[1].VariableName);

            Assert.Single(line.Choices);
            Assert.Equal("Choice with {{MissingChoiceVar}}", line.Choices[0].Text);
            Assert.Single(line.Choices[0].InterpolationIssues);
            Assert.Equal(InterpolationIssue.MissingVariable, line.Choices[0].InterpolationIssues[0].Type);
            Assert.Equal("MissingChoiceVar", line.Choices[0].InterpolationIssues[0].VariableName);
        }

        [Fact]
        public void SceneSimulatorManager_FormatsDialogueLines_AndChoices_InLiveSimulation()
        {
            Story story = TestStoryFixture.LoadSampleStory();

            var simulator = new SceneSimulatorManager(story, "Kael - Campfire Greeting");

            // Line 1: "Greetings, {{Player Name}}. Warm your hands by the embers."
            SimLine line1 = simulator.GetNextLineAndApplyResults();
            Assert.Equal("Greetings, Vagrant. Warm your hands by the embers.", line1.Text);
            Assert.Empty(line1.InterpolationIssues);

            // Line 2: "Few dare venture into this hollow anymore. You still carry {{Gold}} gold pieces with you."
            SimLine line2 = simulator.GetNextLineAndApplyResults();
            Assert.Equal("Few dare venture into this hollow anymore. You still carry 40 gold pieces with you.", line2.Text);
            Assert.True(line2.IsLastLine);

            // Select choice 2 (Take 10 gold for hospitality -> subtracts 10 gold, gold becomes 30)
            simulator.GoToNextBeatAndApplyResults("66d06001a1b2c3d4e5f60002");

            // Next beat Line 1: "Such generosity is rare in these dark lands! You now have {{Gold}} gold left."
            SimLine giftLine1 = simulator.GetNextLineAndApplyResults();
            Assert.Equal("Such generosity is rare in these dark lands! You now have 30 gold left.", giftLine1.Text);
        }
    }
}
