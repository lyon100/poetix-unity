using DialogueSystem.Core;
using System;
using System.Collections.Generic;
using Xunit;

namespace DialogueSystem.Tests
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
    }
}
