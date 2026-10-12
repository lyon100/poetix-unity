using System;
using System.Collections.Generic;
using System.IO;
using Xunit;
using DialogueSystem.Core;

namespace DialogueSystem.Tests
{
    public class TemplateFormattingTests
    {
        [Fact]
        public void FormatTemplateText_Interpolates_NumberStringBoolean_Successfully()
        {
            var vars = new List<StoryVar>
            {
                new() { Id = "66d03001a1b2c3d4e5f60001", Name = "Player Name", Value = new DynamicValue { Type = "string", Value = System.Text.Json.JsonSerializer.SerializeToElement("Arthur") } },
                new() { Id = "66d03001a1b2c3d4e5f60002", Name = "Gold", Value = new DynamicValue { Type = "number", Value = System.Text.Json.JsonSerializer.SerializeToElement(125.5) } },
                new() { Id = "66d03001a1b2c3d4e5f60003", Name = "Is Blessed", Value = new DynamicValue { Type = "boolean", Value = System.Text.Json.JsonSerializer.SerializeToElement(true) } }
            };

            var blackboard = new RuntimeBlackboard(vars);

            string template = "Hail {{Player Name}}! You carry {{Gold}} gold. Blessed status: {{Is Blessed}}.";
            string result = blackboard.FormatTemplateText(template);

            Assert.Equal("Hail Arthur! You carry 125.5 gold. Blessed status: true.", result);
        }

        [Fact]
        public void FormatTemplateText_Handles_SpacesInsideBrackets_AndCaseInsensitivity()
        {
            var vars = new List<StoryVar>
            {
                new() { Id = "66d03001a1b2c3d4e5f60001", Name = "Gold", Value = new DynamicValue { Type = "number", Value = System.Text.Json.JsonSerializer.SerializeToElement(50) } }
            };

            var blackboard = new RuntimeBlackboard(vars);

            string template = "Coins: {{  gold  }} and {{   GOLD   }}!";
            string result = blackboard.FormatTemplateText(template);

            Assert.Equal("Coins: 50 and 50!", result);
        }

        [Fact]
        public void FormatTemplateText_NonStrictMode_PreservesUnknownVariablePlaceholder()
        {
            var blackboard = new RuntimeBlackboard(new List<StoryVar>(), new SimulatorOptions { StrictMode = false });

            string template = "Unknown: {{ MissingVar }}";
            string result = blackboard.FormatTemplateText(template);

            Assert.Equal("Unknown: {{ MissingVar }}", result);
        }

        [Fact]
        public void FormatTemplateText_StrictMode_ThrowsKeyNotFoundException_OnUnknownVariable()
        {
            var blackboard = new RuntimeBlackboard(new List<StoryVar>(), new SimulatorOptions { StrictMode = true });

            string template = "Unknown: {{ MissingVar }}";
            Assert.Throws<KeyNotFoundException>(() => blackboard.FormatTemplateText(template));
        }

        [Fact]
        public void SceneSimulatorManager_FormatsDialogueLines_AndChoices_InLiveSimulation()
        {
            string jsonPath = Path.Combine("..", "..", "..", "..", "sample_adventure.story");
            string json = File.ReadAllText(jsonPath);
            Story story = JsonParser.ParseStory(json);

            var simulator = new SceneSimulatorManager(story, story.Beats, "66d04001a1b2c3d4e5f60001");

            // Line 1: "Greetings, {{Player Name}}. Warm your hands by the embers."
            SimLine line1 = simulator.GetNextLineAndApplyResults();
            Assert.Equal("Greetings, Vagrant. Warm your hands by the embers.", line1.Text);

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
