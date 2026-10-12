using System;
using System.Collections.Generic;
using Xunit;
using DialogueSystem.Core;

namespace DialogueSystem.Tests
{
    public class StarvationTests
    {
        [Fact]
        public void ResolveNextChoice_ThrowsInvalidOperationException_WhenAutoChoiceHasNoValidOptions()
        {
            // Arrange
            var story = new Story { Blackboard = new List<StoryVar> { new StoryVar { Id = "var1", Value = new DynamicValue { Type = "number", Value = default } } } };
            var beat = new Beat
            {
                Id = "beat1",
                AutoChoice = true,
                Lines = new List<Line> { new Line { Txt = "Hello" } },
                Choices = new List<Choice>
                {
                    new Choice 
                    { 
                        NextBeatId = "beat2", 
                        Conditions = new List<Condition> { new Condition { StoryVarId = "var1", Operator = "==", Value = "1.0" } } 
                    }
                }
            };
            var beat2 = new Beat { Id = "beat2", Lines = new List<Line> { new Line { Txt = "Beat 2" } } };

            var simulator = new SceneSimulatorManager(story, new List<Beat> { beat, beat2 }, "beat1");
            simulator.GetNextLineAndApplyResults(); // Reaches end of beat1

            // Act & Assert
            var ex = Assert.Throws<InvalidOperationException>(() => simulator.GoToNextBeatAndApplyResults());
            Assert.Equal("CHOICE_STARVATION", ex.Message);
        }
    }
}
