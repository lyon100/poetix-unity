using System;
using System.Collections.Generic;
using System.Text.Json;

using PoetixSDK.Core;

using Xunit;

namespace PoetixSDK.Tests
{
    public class BranchCoverageTests
    {
        [Fact]
        public void SimulatorDiagnostic_ToString_CoversAllFieldBranches()
        {
            // 1. All fields set with BeatName
            var d1 = new SimulatorDiagnostic(DiagnosticLevel.Error, "Message 1", beatName: "Intro", lineId: "l1", choiceId: "c1", storyVarId: "v1");
            var s1 = d1.ToString();
            Assert.Contains("[ERROR]", s1);
            Assert.Contains("[Beat: Intro]", s1);
            Assert.Contains("[Line: l1]", s1);
            Assert.Contains("[Choice: c1]", s1);
            Assert.Contains("[Var: v1]", s1);
            Assert.Contains("Message 1", s1);

            // 2. BeatName null, BeatId set, other fields null
            var d2 = new SimulatorDiagnostic(DiagnosticLevel.Warning, "Message 2", beatId: "b_intro");
            var s2 = d2.ToString();
            Assert.Contains("[WARNING]", s2);
            Assert.Contains("[Beat: b_intro]", s2);
            Assert.DoesNotContain("[Line:", s2);
            Assert.DoesNotContain("[Choice:", s2);
            Assert.DoesNotContain("[Var:", s2);

            // 3. All context fields null / empty
            var d3 = new SimulatorDiagnostic(DiagnosticLevel.Warning, "Message 3");
            var s3 = d3.ToString();
            Assert.Equal("[WARNING] Message 3", s3);
        }

        [Fact]
        public void SimulatorTraceEvent_ToString_CoversAllBeatAndReasonBranches()
        {
            // 1. BeatName empty, BeatId set, Reason empty
            var t1 = new SimulatorTraceEvent
            {
                Type = SimulatorTraceType.LineSkipped,
                BeatName = "",
                BeatId = "beat_raw_id",
                Message = "Skipped"
            };
            var s1 = t1.ToString();
            Assert.Contains("[beat_raw_id]", s1);
            Assert.DoesNotContain("| Reason:", s1);

            // 2. Both BeatName and BeatId empty
            var t2 = new SimulatorTraceEvent
            {
                Type = SimulatorTraceType.VariableMutated,
                BeatName = "",
                BeatId = "",
                Message = "Var changed"
            };
            var s2 = t2.ToString();
            Assert.DoesNotContain("[beat_", s2);
        }

        [Fact]
        public void DialogueHistoryEntry_Constructors_CoversAllFallbackBranches()
        {
            // 1. characterId null, speakerName null, text null, timestamp null
            var e1 = new DialogueHistoryEntry(null!, null!, null!, null);
            Assert.Equal(string.Empty, e1.CharacterId);
            Assert.Equal(string.Empty, e1.SpeakerName);
            Assert.Equal(string.Empty, e1.Text);
            Assert.True(e1.Timestamp <= DateTime.UtcNow);

            // 2. characterId non-empty, speakerName null
            var e2 = new DialogueHistoryEntry("char_alex", null!, "Hello", new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc));
            Assert.Equal("char_alex", e2.CharacterId);
            Assert.Equal(string.Empty, e2.SpeakerName); // never the character ID
            Assert.Equal("Hello", e2.Text);
            Assert.Equal("[12:00:00] Hello", e2.ToString());

            // 3. a picked choice
            var e3 = new DialogueHistoryEntry("", "", "Leave", new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc), "Intro", isChoice: true);
            Assert.True(e3.IsChoice);
            Assert.Equal("Intro", e3.BeatName);
            Assert.Equal("[12:00:00] > Leave", e3.ToString());
        }

        [Fact]
        public void JsonParser_NullDeserialization_ThrowsInvalidOperationException()
        {
            // Passing JSON literal "null" deserializes to null reference
            Assert.Throws<InvalidOperationException>(() => JsonParser.ParseStory("null"));
            Assert.Throws<InvalidOperationException>(() => JsonParser.DeserializeState("null"));
            Assert.Throws<ArgumentNullException>(() => JsonParser.SerializeState(null!));
        }

        [Fact]
        public void StoryConstantsGenerator_NullStoryAndOptionBranches()
        {
            Assert.Throws<ArgumentNullException>(() => StoryConstantsGenerator.GenerateSource(null!));

            var story = new Story
            {
                Characters = new List<Character> { new() { Id = "c1", Name = "Hero" } },
                Blackboard = new List<StoryVar> { new() { Id = "v1", Name = "Gold", Type = "number", Value = 0 } },
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "Intro",
                        Lines = new List<Line>
                        {
                            // CharacterId empty
                            new() { Id = "l1", CharacterId = "", Txt = "Narrator speaks" },
                            // CharacterId whitespace
                            new() { Id = "l2", CharacterId = "   ", Txt = "More narrator" }
                        }
                    }
                }
            };

            // options == null triggers default initialization
            var codeDefault = StoryConstantsGenerator.GenerateSource(story, null);
            Assert.Contains("namespace PoetixSDK.Generated", codeDefault);

            // custom options
            var codeCustom = StoryConstantsGenerator.GenerateSource(story, new StoryConstantsGeneratorOptions
            {
                Namespace = "Custom.Game",
                ClassPrefix = "Game"
            });
            Assert.Contains("namespace Custom.Game", codeCustom);
            Assert.Contains("public static class GameVariables", codeCustom);
        }

        [Fact]
        public void StoryValidator_NullCollections_HandledGracefully()
        {
            var story = new Story
            {
                Characters = null!,
                Blackboard = null!,
                Beats = null!
            };

            var report = StoryValidator.Validate(story);
            Assert.True(report.IsValid);
        }

        [Fact]
        public void StoryValue_TryFromRaw_NumericTypeBranchesWithTargetType()
        {
            // Exercises lines 106-113 in StoryValue: rawValue is double, float, int, long, short, byte, decimal, bool
            Assert.True(StoryValue.TryFromRaw((double)1.5, StoryVarType.Number, out var vDouble));
            Assert.Equal(1.5, vDouble.NumberValue);

            Assert.True(StoryValue.TryFromRaw((float)2.5f, StoryVarType.Number, out var vFloat));
            Assert.Equal(2.5, vFloat.NumberValue);

            Assert.True(StoryValue.TryFromRaw((int)3, StoryVarType.Number, out var vInt));
            Assert.Equal(3.0, vInt.NumberValue);

            Assert.True(StoryValue.TryFromRaw((long)4L, StoryVarType.Number, out var vLong));
            Assert.Equal(4.0, vLong.NumberValue);

            Assert.True(StoryValue.TryFromRaw((short)5, StoryVarType.Number, out var vShort));
            Assert.Equal(5.0, vShort.NumberValue);

            Assert.True(StoryValue.TryFromRaw((byte)6, StoryVarType.Number, out var vByte));
            Assert.Equal(6.0, vByte.NumberValue);

            Assert.True(StoryValue.TryFromRaw((decimal)7.5m, StoryVarType.Number, out var vDecimal));
            Assert.Equal(7.5, vDecimal.NumberValue);

            Assert.True(StoryValue.TryFromRaw(true, StoryVarType.Boolean, out var vBool));
            Assert.True(vBool.BoolValue);

            Assert.True(StoryValue.TryFromRaw(false, StoryVarType.Boolean, out var vBoolFalse));
            Assert.False(vBoolFalse.BoolValue);

            Assert.True(StoryValue.TryFromRaw(12345, StoryVarType.String, out var vStr));
            Assert.Equal("12345", vStr.StringValue);
        }

        [Fact]
        public void StoryValue_TryFromJsonElement_RawTextBranches()
        {
            using var doc = JsonDocument.Parse("{\"nullVal\": null, \"num\": 55, \"obj\": {}}");
            var root = doc.RootElement;

            // Target string with non-string json element uses GetRawText()
            Assert.True(StoryValue.TryFromJsonElement(root.GetProperty("num"), StoryVarType.String, out var strVal));
            Assert.Equal("55", strVal.StringValue);

            // Null JSON element coerces to default
            Assert.True(StoryValue.TryFromJsonElement(root.GetProperty("nullVal"), StoryVarType.Number, out var vNullNum));
            Assert.Equal(0.0, vNullNum.NumberValue);

            // Unsupported complex object returns false
            Assert.False(StoryValue.TryFromJsonElement(root.GetProperty("obj"), StoryVarType.Number, out _));
        }

        [Fact]
        public void SceneSimulatorManager_Constructor_NullArguments()
        {
            var story = new Story { Beats = new List<Beat>() };
            Assert.Throws<ArgumentNullException>(() => new SceneSimulatorManager(null!, "Start"));
            Assert.Throws<ArgumentNullException>(() => new SceneSimulatorManager(new Story { Beats = null! }, "Start"));
            Assert.Throws<ArgumentException>(() => new SceneSimulatorManager(story, (string)null!));
            Assert.Throws<ArgumentException>(() => new SceneSimulatorManager(story, ""));
            Assert.Throws<ArgumentException>(() => new SceneSimulatorManager(story, "   "));
        }

        [Fact]
        public void SceneSimulatorManager_SpeakerName_Fallbacks()
        {
            var story = new Story
            {
                Characters = new List<Character>
                {
                    new() { Id = "c1", Name = "Alex" },
                    new() { Id = "c2", Name = "" } // Empty name
                },
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "Intro",
                        Lines = new List<Line>
                        {
                            new() { Id = "l1", CharacterId = "", Txt = "Narrator line" },
                            new() { Id = "l2", CharacterId = "unknown_speaker", Txt = "Unknown speaker line" },
                            new() { Id = "l3", CharacterId = "c2", Txt = "Empty name speaker line" },
                            new() { Id = "l4", CharacterId = "c1", Txt = "Alex line" }
                        },
                        Choices = new List<Choice>
                        {
                            new() { Id = "c1", Txt = "", NextBeatId = "" } // Empty choice text and empty NextBeatId
                        }
                    }
                }
            };

            var traces = new List<SimulatorTraceEvent>();
            var evals = new List<ConditionEval>();
            var sim = new SceneSimulatorManager(story, "Intro");
            sim.OnTrace += traces.Add;
            sim.OnConditionEvaluated += evals.Add;

            var l1 = sim.GetNextLineAndApplyResults();
            Assert.Equal(string.Empty, l1.CharacterId);

            var l2 = sim.GetNextLineAndApplyResults();
            Assert.Equal("unknown_speaker", l2.CharacterId);

            var l3 = sim.GetNextLineAndApplyResults();
            Assert.Equal("c2", l3.CharacterId);

            var l4 = sim.GetNextLineAndApplyResults();
            Assert.Equal("c1", l4.CharacterId);

            // Verify trace messages resolved the speakers correctly
            Assert.Equal("\"Narrator line\"", traces[0].Message);
            Assert.Equal("unknown_speaker: \"Unknown speaker line\"", traces[1].Message);
            Assert.Equal("c2: \"Empty name speaker line\"", traces[2].Message);
            Assert.Equal("Alex: \"Alex line\"", traces[3].Message);

            // Empty choice text advance
            sim.GoToNextBeatAndApplyResults("c1");
            Assert.True(sim.HasEnded);
            Assert.NotEmpty(traces);
        }

        [Fact]
        public void SceneSimulatorManager_FindRootBeats_CircularLoop_ReturnsEmptyList()
        {
            var b1 = new Beat { Id = "b1", Name = "Beat1", Lines = new List<Line>() };
            var b2 = new Beat { Id = "b2", Name = "Beat2", Lines = new List<Line>() };
            b1.Choices = new List<Choice> { new() { Id = "c1", NextBeatId = "b2" } };
            b2.Choices = new List<Choice> { new() { Id = "c2", NextBeatId = "b1" } }; // Circular loop: no root beats!

            var story = new Story { Beats = new List<Beat> { b1, b2 } };
            var sim = new SceneSimulatorManager(story, "Beat1");

            Assert.Empty(sim.FindRootBeats());
        }

        [Fact]
        public void RuntimeBlackboard_EmptyVarName_HandledSafely()
        {
            var bbStrict = new RuntimeBlackboard(new List<StoryVar>(), new SimulatorOptions { StrictMode = true });
            Assert.Throws<KeyNotFoundException>(() => bbStrict.GetVarName(""));
            Assert.Equal("", bbStrict.FormatTemplateText(""));

            var bbNonStrict = new RuntimeBlackboard(new List<StoryVar>(), new SimulatorOptions { StrictMode = false });
            Assert.Equal("", bbNonStrict.GetVarName(""));
        }

        [Fact]
        public void SceneSimulatorManager_ImportState_NullState_ThrowsArgumentNullException()
        {
            var story = new Story { Beats = new List<Beat> { new() { Id = "b1", Name = "B1" } } };
            var sim = new SceneSimulatorManager(story, "B1");
            Assert.Throws<ArgumentNullException>(() => sim.ImportState(null!));
        }

        [Fact]
        public void SceneSimulatorManager_ConsumeRestoredLine_AtZero_ThrowsInvalidOperationException()
        {
            var story = new Story { Beats = new List<Beat> { new() { Id = "b1", Name = "B1", Lines = new List<Line> { new() { Id = "l1" } } } } };
            var sim = new SceneSimulatorManager(story, "B1");
            Assert.Throws<InvalidOperationException>(() => sim.ConsumeRestoredLine());
        }

        [Fact]
        public void StoryValue_StringConstructor_Null_FallsBackToEmptyString()
        {
            var sv = new StoryValue((string)null!);
            Assert.Equal(string.Empty, sv.StringValue);
            Assert.Equal(string.Empty, sv.ToString());
            Assert.Equal(string.Empty, sv.AsObject());
        }

        [Fact]
        public void SceneSimulatorManager_NullResultsList_HandledSafely()
        {
            var story = new Story
            {
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "B1",
                        Lines = new List<Line>
                        {
                            new() { Id = "l1", Txt = "Hello", Results = null! }
                        }
                    }
                }
            };
            var sim = new SceneSimulatorManager(story, "B1");
            var line = sim.GetNextLineAndApplyResults();
            Assert.Equal("Hello", line.Text);
        }

        [Fact]
        public void SceneSimulatorManager_ResolveNextChoice_UnknownChoiceId_ThrowsNoValidChoice()
        {
            var story = new Story
            {
                Beats = new List<Beat>
                {
                    new() { Id = "b1", Name = "B1", Choices = new List<Choice>() }
                }
            };
            var sim = new SceneSimulatorManager(story, "B1", options: new SimulatorOptions { StrictMode = false });
            var method = typeof(SceneSimulatorManager).GetMethod("ResolveNextChoice", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            var ex = Assert.Throws<System.Reflection.TargetInvocationException>(() => method.Invoke(sim, new object?[] { "c1" }));
            Assert.IsType<InvalidOperationException>(ex.InnerException);
            Assert.Equal("Beat 'B1' has no valid choice with id 'c1'.", ex.InnerException.Message);
        }
    }
}
