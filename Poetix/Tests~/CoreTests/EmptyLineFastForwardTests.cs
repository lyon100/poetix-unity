using System.Collections.Generic;

using Poetix.Core;

using Xunit;

namespace Poetix.Tests
{
    public class EmptyLineFastForwardTests
    {
        [Fact]
        public void GetNextLine_FastForwardsThroughEmptyLines_UntilTextIsFound()
        {
            // Arrange
            var story = new Story { Blackboard = new List<StoryVar> { new StoryVar { Id = "var1", Value = new DynamicValue { Type = "number", Value = default } } } };
            var beat = new Beat
            {
                Id = "beat1",
                Name = "Beat 1",
                Lines = new List<Line>
                {
                    new Line { Id = "l1", Txt = "", Results = new List<Result> { new Result { StoryVarId = "var1", Action = "add", Value = "1.0" } } },
                    new Line { Id = "l2", Txt = "", Results = new List<Result> { new Result { StoryVarId = "var1", Action = "add", Value = "1.0" } } },
                    new Line { Id = "l3", Txt = "Hello world!" }
                }
            };

            story.Beats = new List<Beat> { beat };
            var simulator = new SceneSimulatorManager(story, "Beat 1");

            // Act
            var simLine = simulator.GetNextLineAndApplyResults();

            // Assert
            Assert.Equal("Hello world!", simLine.Text);
            Assert.Equal(2.0, simulator.GetCopyOfStateVars()[0].Value.NumberValue);
        }
    }
}
