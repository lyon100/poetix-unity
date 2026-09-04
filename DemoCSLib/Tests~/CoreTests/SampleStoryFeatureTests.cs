using System.Collections.Generic;
using System.IO;
using Xunit;
using DialogueSystem.Core;

namespace DialogueSystem.Tests
{
    public class SampleStoryFeatureTests
    {
        private Story LoadSampleStory()
        {
            string jsonPath = Path.Combine("..", "..", "..", "..", "sample_adventure.story");
            string json = File.ReadAllText(jsonPath);
            return JsonParser.ParseStory(json);
        }

        [Fact]
        public void StoryValidator_Validates_ExpandedSampleStory_WithoutErrorsOrWarnings()
        {
            var story = LoadSampleStory();
            var report = StoryValidator.Validate(story);

            Assert.True(report.IsValid, $"Validation failed with errors: {string.Join(", ", report.Errors)}");
            Assert.Empty(report.Errors);
            Assert.Empty(report.Warnings);
        }

        [Fact]
        public void Karma_Choice_UnlocksAscendedVictory_WhenKarmaIs2()
        {
            var story = LoadSampleStory();
            var simulator = new SceneSimulatorManager(story, story.Beats, "66d04001a1b2c3d4e5f60007");

            // Set Karma to 2 (e.g. from donating to Kael)
            simulator.Blackboard.SetValue("66d03001a1b2c3d4e5f60005", StoryValue.FromNumber(2.0));

            // Line 1 in Guardian Gate
            var line = simulator.GetNextLineAndApplyResults();
            Assert.NotNull(line);
            Assert.Contains(line.Choices, c => c.Id == "66d06001a1b2c3d4e5f60016" && c.ConditionEval?.Result == true);

            // Select Seek Sanctuary (Choice 2)
            simulator.GoToNextBeatAndApplyResults("66d06001a1b2c3d4e5f60016");

            // Beat 13: Guardian - Ascended Light Victory
            Assert.Equal("66d04001a1b2c3d4e5f60013", simulator.CurrentBeat.Id);
            var victoryLine = simulator.GetNextLineAndApplyResults();
            Assert.Contains("soul purified by selfless compassion", victoryLine.Text);
        }

        [Fact]
        public void AutoChoice_AssessmentBeat_AutoSelects_RelicOrBlade_WhenOnlyRelicHeld()
        {
            var story = LoadSampleStory();
            var simulator = new SceneSimulatorManager(story, story.Beats, "66d04001a1b2c3d4e5f60007");

            // Karma = 0, Relic = true, Blade = false
            simulator.Blackboard.SetValue("66d03001a1b2c3d4e5f60005", StoryValue.FromNumber(0.0));
            simulator.Blackboard.SetValue("66d03001a1b2c3d4e5f60003", StoryValue.FromBool(true));
            simulator.Blackboard.SetValue("66d03001a1b2c3d4e5f60004", StoryValue.FromBool(false));

            simulator.GetNextLineAndApplyResults();
            simulator.GoToNextBeatAndApplyResults("66d06001a1b2c3d4e5f60011");

            simulator.GetNextLineAndApplyResults();
            simulator.GoToNextBeatAndApplyResults(null);

            // Should take the || choice to Relic Path Victory (66d04001a1b2c3d4e5f60008)
            Assert.Equal("66d04001a1b2c3d4e5f60008", simulator.CurrentBeat.Id);
        }

        [Fact]
        public void AutoChoice_TraceEvent_HasHumanReadableBeatNames_AndConditionExpression()
        {
            var story = LoadSampleStory();
            var traces = new List<SimulatorTraceEvent>();
            var simulator = new SceneSimulatorManager(story, story.Beats, "66d04001a1b2c3d4e5f60007");
            simulator.OnTrace += traces.Add;

            simulator.Blackboard.SetValue("66d03001a1b2c3d4e5f60003", StoryValue.FromBool(true));

            simulator.GetNextLineAndApplyResults();
            simulator.GoToNextBeatAndApplyResults("66d06001a1b2c3d4e5f60011");

            simulator.GetNextLineAndApplyResults();
            simulator.GoToNextBeatAndApplyResults(null);

            var autoTrace = traces.Find(t => t.Type == SimulatorTraceType.AutoChoiceSelected);
            Assert.NotNull(autoTrace);
            Assert.Contains("Guardian - Seal Assessment", autoTrace.Message);
            Assert.Contains("Guardian - Relic Path Victory", autoTrace.Message);
            Assert.Contains("(Seal Dissolves)", autoTrace.Message);
            Assert.Contains("Has Ancient Relic (true) == true", autoTrace.Reason);
        }

        [Fact]
        public void AutoChoice_AssessmentBeat_AutoSelects_RelicOrBlade_WhenOnlyBladeHeld()
        {
            var story = LoadSampleStory();
            var simulator = new SceneSimulatorManager(story, story.Beats, "66d04001a1b2c3d4e5f60007");

            // Karma = 0, Relic = false, Blade = true
            simulator.Blackboard.SetValue("66d03001a1b2c3d4e5f60005", StoryValue.FromNumber(0.0));
            simulator.Blackboard.SetValue("66d03001a1b2c3d4e5f60003", StoryValue.FromBool(false));
            simulator.Blackboard.SetValue("66d03001a1b2c3d4e5f60004", StoryValue.FromBool(true));

            simulator.GetNextLineAndApplyResults();
            simulator.GoToNextBeatAndApplyResults("66d06001a1b2c3d4e5f60011");

            simulator.GetNextLineAndApplyResults();
            simulator.GoToNextBeatAndApplyResults(null);

            // Disjunctive || logic succeeds with blade!
            Assert.Equal("66d04001a1b2c3d4e5f60008", simulator.CurrentBeat.Id);
        }

        [Fact]
        public void AutoChoice_AssessmentBeat_FallsBackToTurnedBack_WhenUnprepared()
        {
            var story = LoadSampleStory();
            var simulator = new SceneSimulatorManager(story, story.Beats, "66d04001a1b2c3d4e5f60007");

            // Karma = 0, Relic = false, Blade = false
            simulator.Blackboard.SetValue("66d03001a1b2c3d4e5f60005", StoryValue.FromNumber(0.0));
            simulator.Blackboard.SetValue("66d03001a1b2c3d4e5f60003", StoryValue.FromBool(false));
            simulator.Blackboard.SetValue("66d03001a1b2c3d4e5f60004", StoryValue.FromBool(false));

            simulator.GetNextLineAndApplyResults();
            simulator.GoToNextBeatAndApplyResults("66d06001a1b2c3d4e5f60011");

            simulator.GetNextLineAndApplyResults();
            simulator.GoToNextBeatAndApplyResults(null);

            // Fallback choice: Turned Back (66d04001a1b2c3d4e5f60010)
            Assert.Equal("66d04001a1b2c3d4e5f60010", simulator.CurrentBeat.Id);
        }

        [Fact]
        public void LineConditions_KaelGreeting_SkipsKarmaLine_WhenKarmaZero_AndShowsWhenPositive()
        {
            var story = LoadSampleStory();

            // Run 1: Karma = 0 -> Karma line skipped
            var traces = new List<SimulatorTraceEvent>();
            var sim1 = new SceneSimulatorManager(story, story.Beats, "66d04001a1b2c3d4e5f60001");
            sim1.OnTrace += traces.Add;

            var line1 = sim1.GetNextLineAndApplyResults();
            Assert.Equal("Greetings, Vagrant. Warm your hands by the embers.", line1.Text);

            var line2 = sim1.GetNextLineAndApplyResults();
            Assert.Equal("Few dare venture into this hollow anymore. You still carry 40 gold pieces with you.", line2.Text);
            Assert.Contains(traces, t => t.Type == SimulatorTraceType.LineSkipped);

            // Run 2: Karma = 2 -> Karma line presented
            var sim2 = new SceneSimulatorManager(story, story.Beats, "66d04001a1b2c3d4e5f60001");
            sim2.Blackboard.SetValue("66d03001a1b2c3d4e5f60005", StoryValue.FromNumber(2.0));

            var l1 = sim2.GetNextLineAndApplyResults();
            var l2 = sim2.GetNextLineAndApplyResults();
            Assert.Equal("The embers burn with quiet warmth when a generous soul draws near.", l2.Text);
        }

        [Fact]
        public void StringCondition_GuardianGate_ReactsToRenamedPlayer()
        {
            var story = LoadSampleStory();

            // Initial: Name is "Vagrant"
            var simDefault = new SceneSimulatorManager(story, story.Beats, "66d04001a1b2c3d4e5f60007");
            var lineVagrant = simDefault.GetNextLineAndApplyResults();
            Assert.Equal("Mortal wanderer... Vagrant... what business brings you to the Gate of Shadows?", lineVagrant.Text);

            // Renamed: Player Name != "Vagrant" (Dawnseeker)
            var simNamed = new SceneSimulatorManager(story, story.Beats, "66d04001a1b2c3d4e5f60007");
            simNamed.Blackboard.SetValue("66d03001a1b2c3d4e5f60001", StoryValue.FromString("Dawnseeker"));
            var lineNamed = simNamed.GetNextLineAndApplyResults();
            Assert.Equal("The whispering winds foretold a dawnbearer... Welcome, Dawnseeker.", lineNamed.Text);
        }

        [Fact]
        public void ChoiceTemplating_InterpolatesVariablesInChoiceLabels()
        {
            var story = LoadSampleStory();

            var simKael = new SceneSimulatorManager(story, story.Beats, "66d04001a1b2c3d4e5f60001");
            simKael.GetNextLineAndApplyResults();
            var lastLineKael = simKael.GetNextLineAndApplyResults();

            Assert.Contains(lastLineKael.Choices, c => c.Text == "Take 10 gold for your hospitality, old man.");

            var simVarek = new SceneSimulatorManager(story, story.Beats, "66d04001a1b2c3d4e5f60004");
            simVarek.GetNextLineAndApplyResults();
            var lastLineVarek = simVarek.GetNextLineAndApplyResults();

            Assert.Contains(lastLineVarek.Choices, c => c.Text == "[Pay 30 Gold] Reforge my blade, Varek.");
        }

        [Fact]
        public void SilentLine_FastForwardsAutomatically_InVarekReforged()
        {
            var story = LoadSampleStory();
            var simulator = new SceneSimulatorManager(story, story.Beats, "66d04001a1b2c3d4e5f60005");

            // Line 1 is silent ("") - should fast-forward directly to line 2
            var line = simulator.GetNextLineAndApplyResults();
            Assert.Equal("*The furnace blazes as Varek strikes the anvil.* There! Tempered in dragon-oil.", line.Text);
        }

        [Fact]
        public void VariableMutated_TraceEvents_EmittedWithReadableDetails_WhenChoiceResultsExecuted()
        {
            var story = LoadSampleStory();
            var traces = new List<SimulatorTraceEvent>();
            var simulator = new SceneSimulatorManager(story, story.Beats, "66d04001a1b2c3d4e5f60001");
            simulator.OnTrace += traces.Add;

            simulator.GetNextLineAndApplyResults();
            simulator.GetNextLineAndApplyResults();
            simulator.GoToNextBeatAndApplyResults("66d06001a1b2c3d4e5f60002");

            var varTraces = traces.FindAll(t => t.Type == SimulatorTraceType.VariableMutated);
            Assert.Equal(2, varTraces.Count);

            var goldTrace = varTraces.Find(t => t.Message.Contains("Gold"));
            Assert.NotNull(goldTrace);
            Assert.Contains("40 ➔ 30", goldTrace.Message);
            Assert.Contains("Kael - Campfire Greeting", goldTrace.Message);
            Assert.Contains("subtract Gold by 10", goldTrace.Reason);

            var karmaTrace = varTraces.Find(t => t.Message.Contains("Karma"));
            Assert.NotNull(karmaTrace);
            Assert.Contains("0 ➔ 2", karmaTrace.Message);
            Assert.Contains("add Karma by 2", karmaTrace.Reason);
        }

        [Fact]
        public void VariableMutated_TraceEvent_EmittedOnDirectBlackboardMutation()
        {
            var story = LoadSampleStory();
            var traces = new List<SimulatorTraceEvent>();
            var simulator = new SceneSimulatorManager(story, story.Beats, "66d04001a1b2c3d4e5f60001");
            simulator.OnTrace += traces.Add;

            simulator.Blackboard.SetValue("66d03001a1b2c3d4e5f60005", StoryValue.FromNumber(5.0));

            var varTrace = traces.Find(t => t.Type == SimulatorTraceType.VariableMutated);
            Assert.NotNull(varTrace);
            Assert.Contains("Karma", varTrace.Message);
            Assert.Contains("0 ➔ 5", varTrace.Message);
            Assert.Equal("Variable value modified", varTrace.Reason);
        }

        [Fact]
        public void StartingBeat_ResolvesByHumanReadableName_CaseInsensitive()
        {
            var story = LoadSampleStory();
            
            // Resolve using exact name
            var simKael = new SceneSimulatorManager(story, story.Beats, "Kael - Campfire Greeting");
            Assert.Equal("Kael - Campfire Greeting", simKael.CurrentBeat.Name);

            // Resolve case-insensitively
            var simVarek = new SceneSimulatorManager(story, story.Beats, "varek - forge greeting");
            Assert.Equal("Varek - Forge Greeting", simVarek.CurrentBeat.Name);

            // Resolve with null/empty defaults to root beat
            var simDefault = new SceneSimulatorManager(story, story.Beats, "");
            Assert.Equal("Kael - Campfire Greeting", simDefault.CurrentBeat.Name);
        }

        [Fact]
        public void RuntimeBlackboard_AccessByVariableName_ReadsAndMutatesCleanly()
        {
            var story = LoadSampleStory();
            var simulator = new SceneSimulatorManager(story, story.Beats, "Kael - Campfire Greeting");

            // Read by name
            Assert.True(simulator.Blackboard.Contains("Gold"));
            Assert.Equal(40.0, simulator.Blackboard.GetValue("Gold").NumberValue);

            // Set by name
            simulator.Blackboard.SetValue("Gold", StoryValue.FromNumber(75.0));
            Assert.Equal(75.0, simulator.Blackboard.GetValue("Gold").NumberValue);

            // Set boolean by name
            simulator.Blackboard.SetValue("Sword Upgraded", StoryValue.FromBool(true));
            Assert.True(simulator.Blackboard.GetValue("Sword Upgraded").BoolValue);
        }
    }
}
