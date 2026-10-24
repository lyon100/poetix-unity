using System.Collections.Generic;

using PoetixSDK.Core;

using Xunit;

namespace PoetixSDK.Tests
{
    public class SaveLoadTests
    {
        private static StoryVarSnapshot Var(string id, string name, StoryValue value) =>
            new() { Id = id, Name = name, Type = value.Type, Value = value };

        [Fact]
        public void GameState_RoundTrips_EveryStoryAndTheConversation()
        {
            var state = new SavedGameState
            {
                Stories =
                {
                    ["story_a"] = new List<StoryVarSnapshot> { Var("v_gold", "Gold", StoryValue.FromNumber(12)) },
                    ["story_b"] = new List<StoryVarSnapshot> { Var("v_met", "Met Kael", StoryValue.FromBool(true)) },
                },
                ConversationStoryId = "story_a",
                Conversation = new SimulatorStateDTO { CurrentBeatId = "b1", NextLineIndex = 2 },
            };

            var restored = JsonParser.DeserializeGameState(JsonParser.SerializeGameState(state));

            Assert.Equal(SavedGameState.CurrentFormatVersion, restored.FormatVersion);
            Assert.Equal(12, restored.Stories["story_a"][0].Value.NumberValue);
            Assert.True(restored.Stories["story_b"][0].Value.BoolValue);
            Assert.Equal("story_a", restored.ConversationStoryId);
            Assert.Equal("b1", restored.Conversation!.CurrentBeatId);
            Assert.Equal(2, restored.Conversation.NextLineIndex);
        }

        [Fact]
        public void KeepKnown_CarriesSavedValues_IntoAStoryThatChanged()
        {
            var storyNow = new List<StoryVarSnapshot>
            {
                Var("v_gold", "Gold", StoryValue.FromNumber(0)),            // unchanged
                Var("v_name_new", "Player Name", StoryValue.FromString("")), // deleted and created again
                Var("v_karma", "Karma", StoryValue.FromString("")),          // was a number, now text
                Var("v_silver", "Silver", StoryValue.FromNumber(0)),         // new since the save
            };
            var saved = new List<StoryVarSnapshot>
            {
                Var("v_gold", "Gold", StoryValue.FromNumber(40)),
                Var("v_name_old", "Player Name", StoryValue.FromString("Ada")),
                Var("v_karma", "Karma", StoryValue.FromNumber(3)),
                Var("v_relic", "Has Relic", StoryValue.FromBool(true)),     // deleted from the story
            };
            var dropped = new List<string>();

            var kept = SavedVariables.KeepKnown(storyNow, saved, dropped);

            Assert.Equal(2, kept.Count);
            Assert.Equal(40, kept.Find(v => v.Id == "v_gold")!.Value.NumberValue);
            Assert.Equal("Ada", kept.Find(v => v.Id == "v_name_new")!.Value.StringValue);
            Assert.Equal(new[] { "Karma", "Has Relic" }, dropped);
        }

        [Fact]
        public void SavedVariables_Copy_SharesNoObjects()
        {
            var original = new List<StoryVarSnapshot> { Var("v_gold", "Gold", StoryValue.FromNumber(1)) };
            var copy = SavedVariables.Copy(original);
            copy[0].Value = StoryValue.FromNumber(2);
            Assert.Equal(1, original[0].Value.NumberValue);
        }

        [Fact]
        public void ImportState_RestoresCorrectly_AndConsumeRestoredLineDoesNotReapplyResults()
        {
            // Arrange
            var story = new Story { Blackboard = new List<StoryVar> { new StoryVar { Id = "var1", Type = "number", Value = 0 } } };
            var beat = new Beat
            {
                Id = "beat1",
                Name = "Beat 1",
                Lines = new List<Line>
                {
                    new Line { Id = "l1", Txt = "Line 1", Results = new List<Result> { new Result { StoryVarId = "var1", Action = "increment", Value = 1.0 } } },
                    new Line { Id = "l2", Txt = "Line 2" }
                }
            };

            story.Beats = new List<Beat> { beat };
            var simulator = new SceneSimulatorManager(story, "Beat 1");
            simulator.GetNextLineAndApplyResults(); // Applies +1

            var state = simulator.ExportState();

            // Re-instantiate to simulate loading
            var simulator2 = new SceneSimulatorManager(story, "Beat 1");
            simulator2.ImportState(state);

            // Act
            var restoredLine = simulator2.ConsumeRestoredLine();

            // Assert
            Assert.Equal("Line 1", restoredLine.Text);
            Assert.Equal(1.0, simulator2.GetCopyOfStateVars()[0].Value.NumberValue); // Did not double-apply!
        }

        [Fact]
        public void JsonParser_SerializeAndDeserializeState_PreservesStateAccurately()
        {
            // Arrange
            var state = new SimulatorStateDTO
            {
                CurrentBeatId = "beat_intro",
                NextLineIndex = 2,
                BlackboardState = new List<StoryVarSnapshot>
                {
                    new StoryVarSnapshot { Id = "var_gold", Name = "Gold", Type = StoryVarType.Number, Value = new StoryValue(75.0) },
                    new StoryVarSnapshot { Id = "var_sword", Name = "Sword Upgraded", Type = StoryVarType.Boolean, Value = new StoryValue(true) },
                    new StoryVarSnapshot { Id = "var_name", Name = "Player Name", Type = StoryVarType.String, Value = new StoryValue("Arthur") }
                }
            };

            // Act
            string json = JsonParser.SerializeState(state);
            var restored = JsonParser.DeserializeState(json);

            // Assert
            Assert.NotNull(restored);
            Assert.Equal("beat_intro", restored.CurrentBeatId);
            Assert.Equal(2, restored.NextLineIndex);
            Assert.Equal(3, restored.BlackboardState.Count);
            Assert.Equal(75.0, restored.BlackboardState[0].Value.NumberValue);
            Assert.True(restored.BlackboardState[1].Value.BoolValue);
            Assert.Equal("Arthur", restored.BlackboardState[2].Value.StringValue);
        }
    }
}
