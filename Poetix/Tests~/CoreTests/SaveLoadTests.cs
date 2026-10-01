using System.Collections.Generic;

using Poetix.Core;

using Xunit;

namespace Poetix.Tests
{
    public class SaveLoadTests
    {
        [Fact]
        public void ImportState_RestoresCorrectly_AndConsumeRestoredLineDoesNotReapplyResults()
        {
            // Arrange
            var story = new Story { Blackboard = new List<StoryVar> { new StoryVar { Id = "var1", Value = new DynamicValue { Type = "number", Value = default } } } };
            var beat = new Beat
            {
                Id = "beat1",
                Name = "Beat 1",
                Lines = new List<Line>
                {
                    new Line { Id = "l1", Txt = "Line 1", Results = new List<Result> { new Result { StoryVarId = "var1", Action = "add", Value = "1.0" } } },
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
