using System;
using System.Collections.Generic;

using Poetix.Core;

using Xunit;

namespace Poetix.Tests
{
    public class RuntimeBlackboardErrorTests
    {
        private Story CreateSampleStory()
        {
            return new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new()
                    {
                        Id = "var_gold",
                        Name = "Gold",
                        Value = new DynamicValue { Type = "number", Value = System.Text.Json.JsonDocument.Parse("100").RootElement.Clone() }
                    },
                    new()
                    {
                        Id = "var_sword",
                        Name = "Sword Upgraded",
                        Value = new DynamicValue { Type = "boolean", Value = System.Text.Json.JsonDocument.Parse("false").RootElement.Clone() }
                    }
                }
            };
        }

        [Fact]
        public void GetVarType_ExistingVariable_ReturnsType()
        {
            var story = CreateSampleStory();
            var bb = new RuntimeBlackboard(story.Blackboard);

            Assert.Equal(StoryVarType.Number, bb.GetVarType("var_gold"));
            Assert.Equal(StoryVarType.Number, bb.GetVarType("Gold"));
            Assert.Equal(StoryVarType.Boolean, bb.GetVarType("var_sword"));
        }

        [Fact]
        public void GetVarType_MissingVariable_StrictMode_ThrowsKeyNotFoundException()
        {
            var story = CreateSampleStory();
            var bb = new RuntimeBlackboard(story.Blackboard, new SimulatorOptions { StrictMode = true });

            Assert.Throws<KeyNotFoundException>(() => bb.GetVarType("unknown_var"));
        }

        [Fact]
        public void GetVarType_MissingVariable_NonStrictMode_LogsDiagnosticAndReturnsString()
        {
            var story = CreateSampleStory();
            var diagnostics = new List<SimulatorDiagnostic>();
            var bb = new RuntimeBlackboard(story.Blackboard, new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });

            var type = bb.GetVarType("unknown_var");

            Assert.Equal(StoryVarType.String, type);
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("not found"));
        }

        [Fact]
        public void GetVarName_MissingVariable_StrictMode_ThrowsKeyNotFoundException()
        {
            var story = CreateSampleStory();
            var bb = new RuntimeBlackboard(story.Blackboard, new SimulatorOptions { StrictMode = true });

            Assert.Throws<KeyNotFoundException>(() => bb.GetVarName("missing_id"));
        }

        [Fact]
        public void GetVarName_MissingVariable_NonStrictMode_ReturnsInputAndLogs()
        {
            var story = CreateSampleStory();
            var diagnostics = new List<SimulatorDiagnostic>();
            var bb = new RuntimeBlackboard(story.Blackboard, new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });

            var name = bb.GetVarName("missing_id");

            Assert.Equal("missing_id", name);
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("not found"));
        }

        [Fact]
        public void SetValue_UnknownVariable_StrictMode_ThrowsKeyNotFoundException()
        {
            var story = CreateSampleStory();
            var bb = new RuntimeBlackboard(story.Blackboard, new SimulatorOptions { StrictMode = true });

            Assert.Throws<KeyNotFoundException>(() => bb.SetValue("unknown_id", StoryValue.FromNumber(50)));
        }

        [Fact]
        public void SetValue_UnknownVariable_NonStrictMode_LogsDiagnostic()
        {
            var story = CreateSampleStory();
            var diagnostics = new List<SimulatorDiagnostic>();
            var bb = new RuntimeBlackboard(story.Blackboard, new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });

            bb.SetValue("unknown_id", StoryValue.FromNumber(50));

            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("unknown variable"));
        }

        [Fact]
        public void SetValue_TypeMismatch_StrictMode_ThrowsInvalidOperationException()
        {
            var story = CreateSampleStory();
            var bb = new RuntimeBlackboard(story.Blackboard, new SimulatorOptions { StrictMode = true });

            // Assigning boolean to numeric variable "Gold"
            Assert.Throws<InvalidOperationException>(() => bb.SetValue("var_gold", StoryValue.FromBool(true)));
        }

        [Fact]
        public void SetValue_TypeMismatch_NonStrictMode_LogsDiagnosticAndDoesNotChange()
        {
            var story = CreateSampleStory();
            var diagnostics = new List<SimulatorDiagnostic>();
            var bb = new RuntimeBlackboard(story.Blackboard, new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });

            bb.SetValue("var_gold", StoryValue.FromBool(true));

            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("Type mismatch"));
            Assert.Equal(100.0, bb.GetValue("var_gold").NumberValue);
        }

        [Fact]
        public void SetValue_NumericFromString_InvalidNumber_StrictMode_ThrowsInvalidOperationException()
        {
            var story = CreateSampleStory();
            var bb = new RuntimeBlackboard(story.Blackboard, new SimulatorOptions { StrictMode = true });

            Assert.Throws<InvalidOperationException>(() => bb.SetValue("var_gold", StoryValue.FromString("not_a_number")));
        }

        [Fact]
        public void SetValue_NumericFromString_InvalidNumber_NonStrictMode_LogsDiagnosticAndFallsBack()
        {
            var story = CreateSampleStory();
            var diagnostics = new List<SimulatorDiagnostic>();
            var bb = new RuntimeBlackboard(story.Blackboard, new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });

            bb.SetValue("var_gold", StoryValue.FromString("not_a_number"));

            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("Cannot assign string"));
            Assert.Equal(0.0, bb.GetValue("var_gold").NumberValue);
        }

        [Fact]
        public void SetValue_NumericFromString_ValidNumber_CoercesSuccessfully()
        {
            var story = CreateSampleStory();
            var bb = new RuntimeBlackboard(story.Blackboard);

            bb.SetValue("var_gold", StoryValue.FromString("250.75"));

            Assert.Equal(250.75, bb.GetValue("var_gold").NumberValue);
        }

        [Fact]
        public void Constructor_MissingId_LogsWarning()
        {
            var rawVars = new List<StoryVar>
            {
                new() { Id = "", Name = "EmptyId" }
            };

            var diagnostics = new List<SimulatorDiagnostic>();
            var bb = new RuntimeBlackboard(rawVars, new SimulatorOptions
            {
                DiagnosticLogger = diagnostics.Add
            });

            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Warning && d.Message.Contains("missing ID"));
        }

        [Fact]
        public void Constructor_InvalidStoryVarType_StrictMode_ThrowsFormatException()
        {
            var rawVars = new List<StoryVar>
            {
                new() { Id = "v1", Name = "BadType", Value = new DynamicValue { Type = "invalid_type" } }
            };

            Assert.Throws<FormatException>(() => new RuntimeBlackboard(rawVars, new SimulatorOptions { StrictMode = true }));
        }

        [Fact]
        public void Constructor_InvalidStoryVarType_NonStrictMode_LogsErrorAndFallsBack()
        {
            var rawVars = new List<StoryVar>
            {
                new() { Id = "v1", Name = "BadType", Value = new DynamicValue { Type = "invalid_type" } }
            };

            var diagnostics = new List<SimulatorDiagnostic>();
            var bb = new RuntimeBlackboard(rawVars, new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });

            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("StoryVarType"));
            Assert.Equal(StoryVarType.String, bb.GetVarType("v1"));
        }

        [Fact]
        public void SetValueRaw_MissingVariable_StrictMode_ThrowsKeyNotFoundException()
        {
            var story = CreateSampleStory();
            var bb = new RuntimeBlackboard(story.Blackboard, new SimulatorOptions { StrictMode = true });

            Assert.Throws<KeyNotFoundException>(() => bb.SetValueRaw("nonexistent_var", 42));
        }

        [Fact]
        public void SetValueRaw_MissingVariable_NonStrictMode_LogsDiagnosticAndDoesNotThrow()
        {
            var story = CreateSampleStory();
            var diagnostics = new List<SimulatorDiagnostic>();
            var bb = new RuntimeBlackboard(story.Blackboard, new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });

            bb.SetValueRaw("nonexistent_var", 42);

            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("unknown variable"));
        }

        [Fact]
        public void SetValueRaw_ConversionFailure_StrictMode_ThrowsFormatException()
        {
            var story = CreateSampleStory();
            var bb = new RuntimeBlackboard(story.Blackboard, new SimulatorOptions { StrictMode = true });

            // "not_a_number" cannot convert to Number type
            Assert.Throws<FormatException>(() => bb.SetValueRaw("var_gold", "not_a_number"));
        }

        [Fact]
        public void SetValueRaw_ConversionFailure_NonStrictMode_LogsDiagnosticAndDoesNotChange()
        {
            var story = CreateSampleStory();
            var diagnostics = new List<SimulatorDiagnostic>();
            var bb = new RuntimeBlackboard(story.Blackboard, new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = diagnostics.Add
            });

            bb.SetValueRaw("var_gold", "not_a_number");

            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("Failed converting raw value"));
            Assert.Equal(100.0, bb.GetValue("var_gold").NumberValue);
        }

        [Fact]
        public void SetValueRaw_ValidRawValue_UpdatesSuccessfully()
        {
            var story = CreateSampleStory();
            var bb = new RuntimeBlackboard(story.Blackboard);

            bb.SetValueRaw("var_gold", 500);
            Assert.Equal(500.0, bb.GetValue("var_gold").NumberValue);

            bb.SetValueRaw("var_sword", "true");
            Assert.True(bb.GetValue("var_sword").BoolValue);
        }
    }
}
