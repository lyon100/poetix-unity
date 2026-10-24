using System;
using System.Collections.Generic;

using PoetixSDK.Core;

using Xunit;

namespace PoetixSDK.Tests
{
    public class EnumHelpersTests
    {
        [Theory]
        [InlineData(ConditionOperator.Equals, "==")]
        [InlineData(ConditionOperator.NotEquals, "!=")]
        [InlineData(ConditionOperator.GreaterThan, ">")]
        [InlineData(ConditionOperator.GreaterThanOrEquals, ">=")]
        [InlineData(ConditionOperator.LessThan, "<")]
        [InlineData(ConditionOperator.LessThanOrEquals, "<=")]
        public void Symbol_ValidOperators_ReturnsExpectedString(ConditionOperator op, string expected)
        {
            Assert.Equal(expected, op.Symbol());
        }

        [Fact]
        public void Symbol_InvalidOperator_ThrowsArgumentOutOfRangeException()
        {
            var invalidOp = (ConditionOperator)999;
            var ex = Assert.Throws<ArgumentOutOfRangeException>(() => invalidOp.Symbol());
            Assert.Contains("Unsupported ConditionOperator", ex.Message);
        }

        [Theory]
        [InlineData("number", StoryVarType.Number)]
        [InlineData("boolean", StoryVarType.Boolean)]
        [InlineData("string", StoryVarType.String)]
        [InlineData("NUMBER", StoryVarType.Number)]
        public void TryParseStoryVarType_Valid_ReturnsTrue(string input, StoryVarType expected)
        {
            Assert.True(EnumHelpers.TryParseStoryVarType(input, out var result));
            Assert.Equal(expected, result);
        }

        [Fact]
        public void TryParseStoryVarType_Invalid_ReturnsFalse()
        {
            Assert.False(EnumHelpers.TryParseStoryVarType("invalid_type", out var result));
            Assert.Equal(default, result);
        }

        [Theory]
        [InlineData("set", ResultAction.Set)]
        [InlineData("increment", ResultAction.Increment)]
        [InlineData("decrement", ResultAction.Decrement)]
        public void TryParseResultAction_Valid_ReturnsTrue(string input, ResultAction expected)
        {
            Assert.True(EnumHelpers.TryParseResultAction(input, out var result));
            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData("multiply")]
        [InlineData("add")]
        [InlineData("subtract")]
        public void TryParseResultAction_Invalid_ReturnsFalse(string input)
        {
            Assert.False(EnumHelpers.TryParseResultAction(input, out var result));
            Assert.Equal(default, result);
        }

        [Theory]
        [InlineData(ResultAction.Set, "set")]
        [InlineData(ResultAction.Increment, "increment")]
        [InlineData(ResultAction.Decrement, "decrement")]
        public void Symbol_ValidResultActions_ReturnsExpectedString(ResultAction action, string expected)
        {
            Assert.Equal(expected, action.Symbol());
        }

        [Fact]
        public void NonStrictMode_InvalidConditionOperator_LogsDiagnosticAndFallsBack()
        {
            var diagnostics = new List<SimulatorDiagnostic>();
            var options = new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            };

            var story = new Story
            {
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "Beat 1",
                        Lines = new List<Line>
                        {
                            new()
                            {
                                Id = "l1",
                                Txt = "Hello",
                                Conditions = new List<Condition>
                                {
                                    new()
                                    {
                                        StoryVarId = "v1",
                                        Operator = "invalid_op",
                                        Value = 10
                                    }
                                }
                            }
                        }
                    }
                },
                Blackboard = new List<StoryVar>
                {
                    new()
                    {
                        Id = "v1",
                        Name = "Score",
                        Type = "number",
                        Value = 10
                    }
                }
            };

            var sim = new SceneSimulatorManager(story, "Beat 1", options: options);
            var line = sim.GetNextLineAndApplyResults();

            Assert.NotNull(line);
            Assert.Single(diagnostics);
            Assert.Equal(DiagnosticLevel.Error, diagnostics[0].Level);
            Assert.Contains("Error parsing condition operator", diagnostics[0].Message);
        }

        [Fact]
        public void ParseStoryVarType_Valid_ReturnsEnum()
        {
            Assert.Equal(StoryVarType.Number, EnumHelpers.ParseStoryVarType("number"));
            Assert.Equal(StoryVarType.Boolean, EnumHelpers.ParseStoryVarType("boolean"));
            Assert.Equal(StoryVarType.String, EnumHelpers.ParseStoryVarType("string"));
        }

        [Fact]
        public void ParseStoryVarType_Invalid_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => EnumHelpers.ParseStoryVarType("not_a_type"));
            Assert.Throws<FormatException>(() => EnumHelpers.ParseStoryVarType(null));
        }

        [Fact]
        public void ParseConditionOperator_Valid_ReturnsEnum()
        {
            Assert.Equal(ConditionOperator.Equals, EnumHelpers.ParseConditionOperator("=="));
            Assert.Equal(ConditionOperator.NotEquals, EnumHelpers.ParseConditionOperator("!="));
            Assert.Equal(ConditionOperator.GreaterThan, EnumHelpers.ParseConditionOperator(">"));
            Assert.Equal(ConditionOperator.GreaterThanOrEquals, EnumHelpers.ParseConditionOperator(">="));
            Assert.Equal(ConditionOperator.LessThan, EnumHelpers.ParseConditionOperator("<"));
            Assert.Equal(ConditionOperator.LessThanOrEquals, EnumHelpers.ParseConditionOperator("<="));
        }

        [Fact]
        public void ParseConditionOperator_Invalid_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => EnumHelpers.ParseConditionOperator("~="));
            Assert.Throws<FormatException>(() => EnumHelpers.ParseConditionOperator(null));
        }

        [Fact]
        public void ParseResultAction_Valid_ReturnsEnum()
        {
            Assert.Equal(ResultAction.Set, EnumHelpers.ParseResultAction("set"));
            Assert.Equal(ResultAction.Increment, EnumHelpers.ParseResultAction("increment"));
            Assert.Equal(ResultAction.Decrement, EnumHelpers.ParseResultAction("decrement"));
        }

        [Fact]
        public void ParseResultAction_Invalid_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => EnumHelpers.ParseResultAction("multiply"));
            Assert.Throws<FormatException>(() => EnumHelpers.ParseResultAction("add"));
            Assert.Throws<FormatException>(() => EnumHelpers.ParseResultAction("subtract"));
            Assert.Throws<FormatException>(() => EnumHelpers.ParseResultAction(null));
        }

        [Fact]
        public void ParseConditionLogic_Valid_ReturnsEnum()
        {
            Assert.Equal(ConditionLogic.And, EnumHelpers.ParseConditionLogic("&&"));
            Assert.Equal(ConditionLogic.Or, EnumHelpers.ParseConditionLogic("||"));
        }

        [Fact]
        public void ParseConditionLogic_Invalid_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => EnumHelpers.ParseConditionLogic("XOR"));
            Assert.Throws<FormatException>(() => EnumHelpers.ParseConditionLogic(null));
        }

        [Fact]
        public void Symbol_InvalidResultAction_ThrowsArgumentOutOfRangeException()
        {
            var invalidAction = (ResultAction)999;
            var ex = Assert.Throws<ArgumentOutOfRangeException>(() => invalidAction.Symbol());
            Assert.Contains("Unsupported ResultAction", ex.Message);
        }
    }
}
