using System;
using System.Collections.Generic;

using Poetix.Core;

using Xunit;

namespace Poetix.Tests
{
    public class RuntimeBlackboardTests
    {
        [Fact]
        public void SetValue_ValidType_UpdatesValueAndFiresEvent()
        {
            var initialVars = new List<StoryVar>
            {
                new() { Id = "gold", Name = "Gold", Value = new DynamicValue { Type = "number" } }
            };

            var bb = new RuntimeBlackboard(initialVars);
            OnVarChangedDetails? receivedDetails = null;
            bb.OnVarChanged += details => receivedDetails = details;

            bb.SetValue("gold", StoryValue.FromNumber(250.0));

            Assert.Equal(250.0, bb.GetValue("gold").NumberValue);
            Assert.NotNull(receivedDetails);
            Assert.Equal("gold", receivedDetails.Id);
            Assert.Equal(250.0, receivedDetails.NewValue.NumberValue);
        }

        [Fact]
        public void SetValue_TypeMismatch_StrictThrowsInvalidOperationException()
        {
            var initialVars = new List<StoryVar>
            {
                new() { Id = "gold", Name = "Gold", Value = new DynamicValue { Type = "number" } }
            };

            var bb = new RuntimeBlackboard(initialVars, new SimulatorOptions { StrictMode = true });

            Assert.Throws<InvalidOperationException>(() => bb.SetValue("gold", StoryValue.FromString("One Hundred")));
        }

        [Fact]
        public void GetValue_UnknownVariable_StrictThrowsKeyNotFoundException()
        {
            var bb = new RuntimeBlackboard(new List<StoryVar>(), new SimulatorOptions { StrictMode = true });

            Assert.Throws<KeyNotFoundException>(() => bb.GetValue("missing_var"));
        }

        [Fact]
        public void GetSnapshots_ReturnsAllCurrentStateValues()
        {
            var initialVars = new List<StoryVar>
            {
                new() { Id = "hp", Name = "HP", Value = new DynamicValue { Type = "number" } },
                new() { Id = "name", Name = "Name", Value = new DynamicValue { Type = "string" } }
            };

            var bb = new RuntimeBlackboard(initialVars);
            bb.SetValue("hp", StoryValue.FromNumber(99));
            bb.SetValue("name", StoryValue.FromString("Lancelot"));

            var snapshots = bb.GetSnapshots();

            Assert.Equal(2, snapshots.Count);
            Assert.Contains(snapshots, s => s.Id == "hp" && s.Value.NumberValue == 99);
            Assert.Contains(snapshots, s => s.Id == "name" && s.Value.StringValue == "Lancelot");
        }

        [Fact]
        public void SetValue_NotifyFalse_UpdatesValueWithoutFiringEvent()
        {
            var initialVars = new List<StoryVar>
            {
                new() { Id = "gold", Name = "Gold", Value = new DynamicValue { Type = "number" } }
            };

            var bb = new RuntimeBlackboard(initialVars);
            bool eventFired = false;
            bb.OnVarChanged += _ => eventFired = true;

            bb.SetValue("gold", StoryValue.FromNumber(100.0), notify: false);

            Assert.Equal(100.0, bb.GetValue("gold").NumberValue);
            Assert.False(eventFired, "OnVarChanged must NOT fire when notify is false.");
        }

        [Fact]
        public void NonStrictMode_InvalidDefaultValue_LogsDiagnosticAndFallsBack()
        {
            using var invalidJson = System.Text.Json.JsonDocument.Parse("\"not_a_number\"");
            var initialVars = new List<StoryVar>
            {
                new() { Id = "gold", Name = "Gold", Value = new DynamicValue { Type = "number", Value = invalidJson.RootElement } }
            };

            var diagnostics = new List<SimulatorDiagnostic>();
            var options = new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = d => diagnostics.Add(d)
            };

            var bb = new RuntimeBlackboard(initialVars, options);

            Assert.Single(diagnostics);
            Assert.Equal(DiagnosticLevel.Error, diagnostics[0].Level);
            Assert.Contains("Error parsing default value for var 'Gold'", diagnostics[0].Message);
            Assert.Equal(0.0, bb.GetValue("gold").NumberValue);
        }

        [Fact]
        public void StrictMode_InvalidDefaultValue_ThrowsFormatException()
        {
            using var invalidJson = System.Text.Json.JsonDocument.Parse("\"not_a_number\"");
            var initialVars = new List<StoryVar>
            {
                new() { Id = "gold", Name = "Gold", Value = new DynamicValue { Type = "number", Value = invalidJson.RootElement } }
            };

            var options = new SimulatorOptions { StrictMode = true };

            Assert.Throws<FormatException>(() => new RuntimeBlackboard(initialVars, options));
        }

        [Fact]
        public void NonStrictMode_SetValueRaw_InvalidType_LogsDiagnosticAndSkipsMutation()
        {
            var initialVars = new List<StoryVar>
            {
                new() { Id = "gold", Name = "Gold", Value = new DynamicValue { Type = "number" } }
            };

            var diagnostics = new List<SimulatorDiagnostic>();
            var options = new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = d => diagnostics.Add(d)
            };

            var bb = new RuntimeBlackboard(initialVars, options);
            bb.SetValue("gold", StoryValue.FromNumber(50.0));

            bb.SetValueRaw("gold", "unparseable_text");

            Assert.Single(diagnostics);
            Assert.Equal(DiagnosticLevel.Error, diagnostics[0].Level);
            Assert.Contains("Failed converting raw value", diagnostics[0].Message);
            Assert.Equal(50.0, bb.GetValue("gold").NumberValue);
        }

        [Fact]
        public void DuplicateVariableName_LogsWarningDiagnostic()
        {
            var initialVars = new List<StoryVar>
            {
                new() { Id = "v1", Name = "Gold", Value = new DynamicValue { Type = "number" } },
                new() { Id = "v2", Name = "Gold", Value = new DynamicValue { Type = "number" } }
            };

            var diagnostics = new List<SimulatorDiagnostic>();
            var options = new SimulatorOptions
            {
                DiagnosticLogger = d => diagnostics.Add(d)
            };

            var bb = new RuntimeBlackboard(initialVars, options);

            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Warning && d.Message.Contains("Duplicate blackboard variable name"));
            Assert.Equal("v2", bb.ResolveVarId("Gold"));
        }

        [Fact]
        public void FormatTemplateText_WithVariableId_ResolvesCorrectly()
        {
            var initialVars = new List<StoryVar>
            {
                new() { Id = "var_gold_123", Name = "Player Gold", Value = new DynamicValue { Type = "number" } }
            };

            var bb = new RuntimeBlackboard(initialVars);
            bb.SetValue("var_gold_123", StoryValue.FromNumber(77));

            // Format using human name:
            Assert.Equal("Coins: 77", bb.FormatTemplateText("Coins: {{Player Gold}}"));

            // Format using variable ID:
            Assert.Equal("Coins: 77", bb.FormatTemplateText("Coins: {{var_gold_123}}"));
        }

        [Fact]
        public void TryGetValue_ByIdAndByName_ReturnsTrueAndCorrectValue()
        {
            var initialVars = new List<StoryVar>
            {
                new() { Id = "var_gold_123", Name = "Player Gold", Value = new DynamicValue { Type = "number" } }
            };

            var bb = new RuntimeBlackboard(initialVars);
            bb.SetValue("var_gold_123", StoryValue.FromNumber(42));

            Assert.True(bb.TryGetValue("var_gold_123", out var valById));
            Assert.Equal(42.0, valById.NumberValue);

            Assert.True(bb.TryGetValue("Player Gold", out var valByName));
            Assert.Equal(42.0, valByName.NumberValue);

            Assert.False(bb.TryGetValue("NonExistent", out _));
            Assert.False(bb.TryGetValue("", out _));
            Assert.False(bb.TryGetValue(null!, out _));
        }
    }
}
