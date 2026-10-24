using System.Collections.Generic;
using System.IO;

using PoetixSDK.Core;

using Xunit;

namespace PoetixSDK.Tests
{
    public class SampleStoryFeatureTests
    {
        private Story LoadSampleStory()
        {
            return TestStoryFixture.LoadSampleStory();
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
            var simulator = new SceneSimulatorManager(story, "Guardian - The Catacombs Gate");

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
            var simulator = new SceneSimulatorManager(story, "Guardian - The Catacombs Gate");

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
            var simulator = new SceneSimulatorManager(story, "Guardian - The Catacombs Gate");
            simulator.OnTrace += traces.Add;

            simulator.Blackboard.SetValue("66d03001a1b2c3d4e5f60003", StoryValue.FromBool(true));

            simulator.GetNextLineAndApplyResults();
            simulator.GoToNextBeatAndApplyResults("66d06001a1b2c3d4e5f60011");

            simulator.GetNextLineAndApplyResults();
            simulator.GoToNextBeatAndApplyResults(null);

            var autoTrace = traces.Find(t => t.Type == SimulatorTraceType.AutoChoiceSelected);
            Assert.NotNull(autoTrace);
            Assert.Equal("Guardian - Seal Assessment", autoTrace.BeatName);
            Assert.Contains("Guardian - Relic Path Victory", autoTrace.Message);
            Assert.Contains("(Seal Dissolves)", autoTrace.Message);
            Assert.Contains("Has Ancient Relic (true) == true", autoTrace.Reason);
        }

        [Fact]
        public void AutoChoice_AssessmentBeat_AutoSelects_RelicOrBlade_WhenOnlyBladeHeld()
        {
            var story = LoadSampleStory();
            var simulator = new SceneSimulatorManager(story, "Guardian - The Catacombs Gate");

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
            var simulator = new SceneSimulatorManager(story, "Guardian - The Catacombs Gate");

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
            var sim1 = new SceneSimulatorManager(story, "Kael - Campfire Greeting");
            sim1.OnTrace += traces.Add;

            var line1 = sim1.GetNextLineAndApplyResults();
            Assert.Equal("Greetings, Vagrant. Warm your hands by the embers.", line1.Text);

            var line2 = sim1.GetNextLineAndApplyResults();
            Assert.Equal("Few dare venture into this hollow anymore. You still carry 40 gold pieces with you.", line2.Text);
            Assert.Contains(traces, t => t.Type == SimulatorTraceType.LineSkipped);

            // Run 2: Karma = 2 -> Karma line presented
            var sim2 = new SceneSimulatorManager(story, "Kael - Campfire Greeting");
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
            var simDefault = new SceneSimulatorManager(story, "Guardian - The Catacombs Gate");
            var lineVagrant = simDefault.GetNextLineAndApplyResults();
            Assert.Equal("Mortal wanderer... Vagrant... what business brings you to the Gate of Shadows?", lineVagrant.Text);

            // Renamed: Player Name != "Vagrant" (Dawnseeker)
            var simNamed = new SceneSimulatorManager(story, "Guardian - The Catacombs Gate");
            simNamed.Blackboard.SetValue("66d03001a1b2c3d4e5f60001", StoryValue.FromString("Dawnseeker"));
            var lineNamed = simNamed.GetNextLineAndApplyResults();
            Assert.Equal("The whispering winds foretold a dawnbearer... Welcome, Dawnseeker.", lineNamed.Text);
        }

        [Fact]
        public void ChoiceTemplating_InterpolatesVariablesInChoiceLabels()
        {
            var story = LoadSampleStory();

            var simKael = new SceneSimulatorManager(story, "Kael - Campfire Greeting");
            simKael.GetNextLineAndApplyResults();
            var lastLineKael = simKael.GetNextLineAndApplyResults();

            Assert.Contains(lastLineKael.Choices, c => c.Text == "Take 10 gold for your hospitality, old man.");

            var simVarek = new SceneSimulatorManager(story, "Varek - Forge Greeting");
            simVarek.GetNextLineAndApplyResults();
            var lastLineVarek = simVarek.GetNextLineAndApplyResults();

            Assert.Contains(lastLineVarek.Choices, c => c.Text == "[Pay 30 Gold] Reforge my blade, Varek.");
        }

        [Fact]
        public void SilentLine_FastForwardsAutomatically_InVarekReforged()
        {
            var story = LoadSampleStory();
            var simulator = new SceneSimulatorManager(story, "Varek - Blade Reforged");

            // Line 1 is silent ("") - should fast-forward directly to line 2
            var line = simulator.GetNextLineAndApplyResults();
            Assert.Equal("*The furnace blazes as Varek strikes the anvil.* There! Tempered in dragon-oil.", line.Text);
        }

        [Fact]
        public void VariableMutated_TraceEvents_EmittedWithReadableDetails_WhenChoiceResultsExecuted()
        {
            var story = LoadSampleStory();
            var traces = new List<SimulatorTraceEvent>();
            var simulator = new SceneSimulatorManager(story, "Kael - Campfire Greeting");
            simulator.OnTrace += traces.Add;

            simulator.GetNextLineAndApplyResults();
            simulator.GetNextLineAndApplyResults();
            simulator.GoToNextBeatAndApplyResults("66d06001a1b2c3d4e5f60002");

            var varTraces = traces.FindAll(t => t.Type == SimulatorTraceType.VariableMutated);
            Assert.Equal(2, varTraces.Count);

            var goldTrace = varTraces.Find(t => t.Message.Contains("Gold"));
            Assert.NotNull(goldTrace);
            Assert.Contains("40 → 30", goldTrace.Message);
            Assert.Equal("Kael - Campfire Greeting", goldTrace.BeatName);
            Assert.Contains("decrement Gold by 10", goldTrace.Reason);

            var karmaTrace = varTraces.Find(t => t.Message.Contains("Karma"));
            Assert.NotNull(karmaTrace);
            Assert.Contains("0 → 2", karmaTrace.Message);
            Assert.Contains("increment Karma by 2", karmaTrace.Reason);
        }

        [Fact]
        public void VariableMutated_TraceEvent_EmittedOnDirectBlackboardMutation()
        {
            var story = LoadSampleStory();
            var traces = new List<SimulatorTraceEvent>();
            var simulator = new SceneSimulatorManager(story, "Kael - Campfire Greeting");
            simulator.OnTrace += traces.Add;

            simulator.Blackboard.SetValue("66d03001a1b2c3d4e5f60005", StoryValue.FromNumber(5.0));

            var varTrace = traces.Find(t => t.Type == SimulatorTraceType.VariableMutated);
            Assert.NotNull(varTrace);
            Assert.Contains("Karma", varTrace.Message);
            Assert.Contains("0 → 5", varTrace.Message);
            Assert.Equal("Set from code or the Debug Menu", varTrace.Reason);
        }

        [Fact]
        public void StartingBeat_ResolvesByExactIdOrUniqueName_CaseSensitive()
        {
            var story = LoadSampleStory();

            // Resolve using exact name
            var simKael = new SceneSimulatorManager(story, "Kael - Campfire Greeting");
            Assert.Equal("Kael - Campfire Greeting", simKael.CurrentBeat.Name);

            // Resolve using exact ID
            var simVarek = new SceneSimulatorManager(story, "66d04001a1b2c3d4e5f60004");
            Assert.Equal("Varek - Forge Greeting", simVarek.CurrentBeat.Name);

            // Case-mismatched name throws KeyNotFoundException
            Assert.Throws<KeyNotFoundException>(() => new SceneSimulatorManager(story, "varek - forge greeting"));

            // Passing null or empty starting beat name throws ArgumentException
            Assert.Throws<ArgumentException>(() => new SceneSimulatorManager(story, ""));
            Assert.Throws<ArgumentException>(() => new SceneSimulatorManager(story, (string)null!));
        }

        [Fact]
        public void RuntimeBlackboard_AccessByVariableName_ReadsAndMutatesCleanly()
        {
            var story = LoadSampleStory();
            var simulator = new SceneSimulatorManager(story, "Kael - Campfire Greeting");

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

        [Fact]
        public void NarratorLine_InKaelExplainingTheSeal_HasEmptyCharacterId_AndRendersAtmosphericDialogue()
        {
            var story = LoadSampleStory();
            var simulator = new SceneSimulatorManager(story, "Kael - Explaining the Seal");

            // Line 1: Spoken by Kael
            var l1 = simulator.GetNextLineAndApplyResults();
            Assert.Equal("66d02001a1b2c3d4e5f60001", l1.CharacterId);
            Assert.False(l1.IsLastLine);

            // Line 2: Spoken by Kael
            var l2 = simulator.GetNextLineAndApplyResults();
            Assert.Equal("66d02001a1b2c3d4e5f60001", l2.CharacterId);
            Assert.False(l2.IsLastLine);

            // Line 3: Narrator / Speakerless line
            var l3 = simulator.GetNextLineAndApplyResults();
            Assert.Equal(string.Empty, l3.CharacterId);
            Assert.Contains("bitter mountain wind", l3.Text);
            Assert.True(l3.IsLastLine);
            Assert.Single(l3.Choices);
            Assert.Equal("66d06001a1b2c3d4e5f60004", l3.Choices[0].Id);

            // Choice ends dialogue naturally, returning control to player in 2D world
            simulator.GoToNextBeatAndApplyResults("66d06001a1b2c3d4e5f60004");
            Assert.True(simulator.HasEnded);
        }

        [Fact]
        public void LineLevelResult_InVarekReforged_MutatesBlackboardStateWhenDelivered()
        {
            var story = LoadSampleStory();
            var simulator = new SceneSimulatorManager(story, "Varek - Blade Reforged");

            // Initial state: Sword Upgraded is false
            Assert.False(simulator.Blackboard.GetValue("66d03001a1b2c3d4e5f60004").BoolValue);

            // Line 1 is silent ("") - fast-forwards directly to line 2, which has a line-level result: set Sword Upgraded = true
            var line = simulator.GetNextLineAndApplyResults();
            Assert.Contains("Tempered in dragon-oil", line.Text);

            // Verify blackboard mutated immediately upon delivering line 2
            Assert.True(simulator.Blackboard.GetValue("66d03001a1b2c3d4e5f60004").BoolValue);
            Assert.True(simulator.Blackboard.GetValue("Sword Upgraded").BoolValue);
        }

        [Fact]
        public void MultiConditionLine_InVarekCatacombsLore_EvaluatesConjunctiveConditions()
        {
            var story = LoadSampleStory();

            // Case A: Karma = 0, Relic = false -> Line 2 skipped
            var tracesA = new List<SimulatorTraceEvent>();
            var simA = new SceneSimulatorManager(story, "Varek - Catacombs Lore");
            simA.OnTrace += tracesA.Add;
            var l1A = simA.GetNextLineAndApplyResults();
            Assert.Contains("The Guardian is not evil", l1A.Text);
            Assert.False(l1A.IsLastLine);

            var l2A = simA.GetNextLineAndApplyResults();
            Assert.Equal(string.Empty, l2A.Text);
            Assert.True(l2A.IsLastLine);
            Assert.Contains(tracesA, t => t.Type == SimulatorTraceType.LineSkipped);

            // Case B: Karma = 2, Relic = false -> Line 2 skipped (only 1 condition met of &&)
            var tracesB = new List<SimulatorTraceEvent>();
            var simB = new SceneSimulatorManager(story, "Varek - Catacombs Lore");
            simB.OnTrace += tracesB.Add;
            simB.Blackboard.SetValue("66d03001a1b2c3d4e5f60005", StoryValue.FromNumber(2.0));
            simB.GetNextLineAndApplyResults();
            var l2B = simB.GetNextLineAndApplyResults();
            Assert.Equal(string.Empty, l2B.Text);
            Assert.True(l2B.IsLastLine);
            Assert.Contains(tracesB, t => t.Type == SimulatorTraceType.LineSkipped);

            // Case C: Karma = 2, Relic = true -> Both conditions met, Line 2 delivered!
            var simC = new SceneSimulatorManager(story, "Varek - Catacombs Lore");
            simC.Blackboard.SetValue("66d03001a1b2c3d4e5f60005", StoryValue.FromNumber(2.0));
            simC.Blackboard.SetValue("66d03001a1b2c3d4e5f60003", StoryValue.FromBool(true));
            var l1C = simC.GetNextLineAndApplyResults();
            Assert.False(l1C.IsLastLine);
            var l2C = simC.GetNextLineAndApplyResults();
            Assert.Contains("I see the ancient relic at your hip and the kindness in your eyes", l2C.Text);
            Assert.True(l2C.IsLastLine);
        }

        [Fact]
        public void ZeroLineDecisionJunction_GuardianGateRunes_PresentsChoicesWithoutDialogueLines()
        {
            var story = LoadSampleStory();
            var simulator = new SceneSimulatorManager(story, "Guardian - Gate Runes Inspection");

            // In a 0-line router beat, GetNextLine returns an empty line holding the choices
            var line = simulator.GetNextLineAndApplyResults();
            Assert.NotNull(line);
            Assert.Equal(string.Empty, line.Text);
            Assert.True(line.IsLastLine);
            Assert.Equal(3, line.Choices.Count);
            Assert.Equal("[Channel Steel] Test your tempered blade against the runic barrier.", line.Choices[0].Text);
            Assert.Equal("[Channel Spirit] Petition the ancient spirits to weigh your soul.", line.Choices[1].Text);
            Assert.Equal("[Step back from the archway]", line.Choices[2].Text);

            // Route to Seal Assessment via Steel
            simulator.GoToNextBeatAndApplyResults(line.Choices[0].Id);
            Assert.Equal("66d04001a1b2c3d4e5f60012", simulator.CurrentBeat.Id);
            Assert.Equal("Guardian - Seal Assessment", simulator.CurrentBeat.Name);
        }

        [Fact]
        public void ChainedAutoChoiceHops_FromCatacombsGate_TraversesMultipleAutoBeatsToVictory()
        {
            var story = LoadSampleStory();
            var traces = new List<SimulatorTraceEvent>();
            var simulator = new SceneSimulatorManager(story, "Guardian - The Catacombs Gate");
            simulator.OnTrace += traces.Add;

            // Set up worthy soul: Karma = 2, Relic = true
            simulator.Blackboard.SetValue("66d03001a1b2c3d4e5f60005", StoryValue.FromNumber(2.0));
            simulator.Blackboard.SetValue("66d03001a1b2c3d4e5f60003", StoryValue.FromBool(true));

            // Line at Gate
            simulator.GetNextLineAndApplyResults();

            // Choose: [Inspect Inscription] -> leads to Gate Runes Inspection
            simulator.GoToNextBeatAndApplyResults("66d06001a1b2c3d4e5f60027");
            Assert.Equal("Guardian - Gate Runes Inspection", simulator.CurrentBeat.Name);

            // Inspect runes (0-line junction) and choose [Channel Spirit]
            var runesLine = simulator.GetNextLineAndApplyResults();
            Assert.Equal(3, runesLine.Choices.Count);
            simulator.GoToNextBeatAndApplyResults("66d06001a1b2c3d4e5f60020");

            Assert.Equal("Guardian - Trial Judgment", simulator.CurrentBeat.Name);
            Assert.True(simulator.CurrentBeatHasAutoChoice);

            // Read Judgment line, then auto-hop 1
            simulator.GetNextLineAndApplyResults();
            simulator.GoToNextBeatAndApplyResults(null);

            // Should have auto-hopped to Beat 16: Guardian - Trial Ascendance
            Assert.Equal("Guardian - Trial Ascendance", simulator.CurrentBeat.Name);
            Assert.True(simulator.CurrentBeatHasAutoChoice);

            // Read Ascendance line, then auto-hop 2
            simulator.GetNextLineAndApplyResults();
            simulator.GoToNextBeatAndApplyResults(null);

            // Should have chained directly into Ascended Light Victory!
            Assert.Equal("66d04001a1b2c3d4e5f60013", simulator.CurrentBeat.Id);
            Assert.Equal("Guardian - Ascended Light Victory", simulator.CurrentBeat.Name);

            // Traces confirm both auto-choice selections were recorded
            var autoTraces = traces.FindAll(t => t.Type == SimulatorTraceType.AutoChoiceSelected);
            Assert.True(autoTraces.Count >= 2);
            Assert.Contains(autoTraces, t => t.BeatName == "Guardian - Trial Judgment" || t.Message.Contains("Guardian - Trial Judgment"));
            Assert.Contains(autoTraces, t => t.BeatName == "Guardian - Trial Ascendance" || t.Message.Contains("Guardian - Trial Ascendance"));
        }
    }
}
