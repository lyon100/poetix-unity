using System;
using System.Collections.Generic;
using System.Text.Json;

using PoetixSDK.Core;
using PoetixSDK.Core.Diagnostics;
using PoetixSDK.Core.Themes;
using PoetixSDK.Core.Typewriter;

using Xunit;

namespace PoetixSDK.Tests.CoreTests
{
    public class EdgeCaseAndBranchCoverageTests
    {
        private static readonly JsonSerializerOptions s_testOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter(), new StoryValueJsonConverter() }
        };

        // -------------------------------------------------------------
        // 1. StoryVar and StoryVarJsonConverter
        // -------------------------------------------------------------

        [Fact]
        public void StoryVar_SerializeAndDeserialize_RoundTripsAccurately()
        {
            var original = new StoryVar
            {
                Id = "v_gold",
                Name = "Gold",
                Type = "number",
                Value = 150.0
            };

            string json = JsonSerializer.Serialize(original, s_testOptions);
            Assert.Contains("\"id\":\"v_gold\"", json);
            Assert.Contains("\"name\":\"Gold\"", json);
            Assert.Contains("\"type\":\"number\"", json);
            Assert.Contains("\"value\":150", json);

            var deserialized = JsonSerializer.Deserialize<StoryVar>(json, s_testOptions);
            Assert.NotNull(deserialized);
            Assert.Equal(original.Id, deserialized!.Id);
            Assert.Equal(original.Name, deserialized.Name);
            Assert.Equal(original.Type, deserialized.Type);
            Assert.Equal(StoryVarType.Number, deserialized.Value.Type);
            Assert.Equal(150.0, deserialized.Value.NumberValue);
        }

        [Fact]
        public void StoryVar_PropertyDefaults_BehaveConsistently()
        {
            // Case A: Only Value is set
            var varWithOnlyValue = new StoryVar { Value = true };
            Assert.Equal("boolean", varWithOnlyValue.Type);
            Assert.True(varWithOnlyValue.Value.BoolValue);

            var varWithNumVal = new StoryVar { Value = 42.0 };
            Assert.Equal("number", varWithNumVal.Type);
            Assert.Equal(42.0, varWithNumVal.Value.NumberValue);

            var varWithStringVal = new StoryVar { Value = "hello" };
            Assert.Equal("string", varWithStringVal.Type);

            // Case B: Only Type is set
            var numVar = new StoryVar { Type = "number" };
            Assert.Equal(StoryVarType.Number, numVar.Value.Type);
            Assert.Equal(0.0, numVar.Value.NumberValue);

            var boolVar = new StoryVar { Type = "boolean" };
            Assert.Equal(StoryVarType.Boolean, boolVar.Value.Type);
            Assert.False(boolVar.Value.BoolValue);

            var strVar = new StoryVar { Type = "string" };
            Assert.Equal(StoryVarType.String, strVar.Value.Type);
            Assert.Equal(string.Empty, strVar.Value.StringValue);

            // Case C: Neither Type nor Value is set
            var emptyVar = new StoryVar();
            Assert.Equal("string", emptyVar.Type);
            Assert.Equal(StoryVarType.Number, emptyVar.Value.Type);
            Assert.Equal(0.0, emptyVar.Value.NumberValue);
        }

        [Fact]
        public void StoryVarJsonConverter_OmittedValue_DefaultsByDeclaredType()
        {
            var vNum = JsonSerializer.Deserialize<StoryVar>("{\"id\": \"v1\", \"name\": \"N\", \"type\": \"number\"}", s_testOptions);
            Assert.NotNull(vNum);
            Assert.Equal(0.0, vNum!.Value.NumberValue);

            var vBool = JsonSerializer.Deserialize<StoryVar>("{\"id\": \"v2\", \"name\": \"B\", \"type\": \"boolean\"}", s_testOptions);
            Assert.NotNull(vBool);
            Assert.False(vBool!.Value.BoolValue);

            var vStr = JsonSerializer.Deserialize<StoryVar>("{\"id\": \"v3\", \"name\": \"S\", \"type\": \"string\"}", s_testOptions);
            Assert.NotNull(vStr);
            Assert.Equal(string.Empty, vStr!.Value.StringValue);

            var vStrWithVal = JsonSerializer.Deserialize<StoryVar>("{\"id\": \"v4\", \"name\": \"S2\", \"type\": \"string\", \"value\": \"text\"}", s_testOptions);
            Assert.NotNull(vStrWithVal);
            Assert.Equal("text", vStrWithVal!.Value.StringValue);
        }

        [Fact]
        public void StoryVarJsonConverter_InvalidPayloads_ThrowsJsonException()
        {
            // Root is not an object
            Assert.Throws<JsonException>(() =>
                JsonSerializer.Deserialize<StoryVar>("\"just a string\"", s_testOptions));

            // Missing or invalid type
            Assert.Throws<JsonException>(() =>
                JsonSerializer.Deserialize<StoryVar>("{\"id\": \"v1\", \"name\": \"X\", \"type\": \"invalid\"}", s_testOptions));

            // Value token kind mismatches declared type
            Assert.Throws<JsonException>(() =>
                JsonSerializer.Deserialize<StoryVar>("{\"id\": \"v1\", \"name\": \"X\", \"type\": \"number\", \"value\": \"not_a_number\"}", s_testOptions));

            Assert.Throws<JsonException>(() =>
                JsonSerializer.Deserialize<StoryVar>("{\"id\": \"v2\", \"name\": \"Y\", \"type\": \"boolean\", \"value\": 123}", s_testOptions));

            Assert.Throws<JsonException>(() =>
                JsonSerializer.Deserialize<StoryVar>("{\"id\": \"v3\", \"name\": \"Z\", \"type\": \"string\", \"value\": true}", s_testOptions));
        }

        // -------------------------------------------------------------
        // 2. StoryValidator Edge Cases
        // -------------------------------------------------------------

        [Fact]
        public void StoryValidator_BlackboardTypeAndValueMismatches_ReportsErrors()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    // Declared number but initialized with string value in C# code
                    new StoryVar { Id = "v_mismatch", Name = "Bad Value", Type = "number", Value = "text" },
                    // Invalid declared type string
                    new StoryVar { Id = "v_invalid_type", Name = "Bad Type", Type = "not_a_type", Value = 1 }
                },
                Beats = new List<Beat>
                {
                    new Beat { Id = "b1", Name = "Start" }
                }
            };

            var report = StoryValidator.Validate(story);
            Assert.False(report.IsValid);
            Assert.Contains(report.Errors, e => e.Message == "Variable 'Bad Value' has a starting value that doesn't match its type (number).");
            Assert.Contains(report.Errors, e => e.Message == "Variable 'Bad Type' has an unknown type 'not_a_type'.");
        }

        [Fact]
        public void StoryValidator_ConditionAndResultOperatorActionMismatches_ReportsDiagnostics()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new StoryVar { Id = "v_str", Name = "Player Name", Type = "string", Value = "Hero" },
                    new StoryVar { Id = "v_num", Name = "Gold", Type = "number", Value = 50 }
                },
                Beats = new List<Beat>
                {
                    new Beat
                    {
                        Id = "b1",
                        Name = "Start",
                        Lines = new List<Line>
                        {
                            new Line
                            {
                                Id = "l1",
                                Conditions = new List<Condition>
                                {
                                    // Invalid operator string
                                    new Condition { StoryVarId = "v_num", Operator = "INVALID_OP", Value = 10 },
                                    // Equality comparison with mismatched type generates a warning
                                    new Condition { StoryVarId = "v_str", Operator = "==", Value = true }
                                },
                                Results = new List<Result>
                                {
                                    // Invalid action string
                                    new Result { StoryVarId = "v_num", Action = "INVALID_ACTION", Value = 10 },
                                    // Set action with mismatched non-empty value type generates an error
                                    new Result { StoryVarId = "v_num", Action = "set", Value = true }
                                }
                            }
                        }
                    }
                }
            };

            var report = StoryValidator.Validate(story);
            Assert.False(report.IsValid);

            Assert.Contains(report.Errors, e => e.Message == "A condition on line 1 in 'Start' has an unknown comparison 'INVALID_OP'.");
            Assert.Contains(report.Warnings, w => w.Message == "A condition on line 1 in 'Start' compares 'Player Name' (string) with a boolean value.");
            Assert.Contains(report.Errors, e => e.Message == "A result on line 1 in 'Start' has an unknown action 'INVALID_ACTION'.");
            Assert.Contains(report.Errors, e => e.Message == "A result on line 1 in 'Start' sets 'Gold' (number) to a boolean value.");
        }

        // -------------------------------------------------------------
        // 3. JsonParser Edge Cases
        // -------------------------------------------------------------

        [Theory]
        [InlineData("[1, 2, 3]")]
        [InlineData("\"just a string\"")]
        [InlineData("123")]
        [InlineData("true")]
        public void JsonParser_NonObjectRoot_ThrowsJsonException(string nonObjectJson)
        {
            Assert.Throws<JsonException>(() => JsonParser.ParseStory(nonObjectJson));
        }

        [Fact]
        public void JsonParser_NonIntegerFormatVersion_ThrowsJsonException()
        {
            string json = @"
            {
                ""formatVersion"": ""1.0"",
                ""story"": { ""_id"": ""s1"", ""title"": ""Test"" },
                ""beats"": []
            }";

            Assert.Throws<JsonException>(() => JsonParser.ParseStory(json));
        }

        [Fact]
        public void JsonParser_MissingStoryOrSnapshot_ThrowsJsonException()
        {
            string json = @"
            {
                ""formatVersion"": 1,
                ""unrelated_field"": 42
            }";

            var ex = Assert.Throws<JsonException>(() => JsonParser.ParseStory(json));
            Assert.Contains("must contain 'story' and 'beats'", ex.Message);
        }

        [Fact]
        public void JsonParser_SnapshotEnvelope_ParsesStoryAndBeats()
        {
            string json = @"
            {
                ""formatVersion"": 1,
                ""snapshot"": {
                    ""story"": {
                        ""_id"": ""story_snap"",
                        ""title"": ""Snapshot Story""
                    },
                    ""beats"": [
                        { ""_id"": ""beat_snap"", ""name"": ""Snapshot Beat"" }
                    ]
                }
            }";

            var story = JsonParser.ParseStory(json);
            Assert.NotNull(story);
            Assert.Equal("story_snap", story.Id);
            Assert.Equal("Snapshot Story", story.Title);
            Assert.Single(story.Beats);
            Assert.Equal("beat_snap", story.Beats[0].Id);
        }

        [Theory]
        [InlineData(null, "[]")]
        [InlineData("", "[]")]
        [InlineData("   ", "[]")]
        [InlineData("{}", null)]
        [InlineData("{}", "")]
        [InlineData("{}", "   ")]
        public void JsonParser_ParseStorySplit_InvalidArguments_ThrowsArgumentException(string? storyJson, string? beatsJson)
        {
            Assert.Throws<ArgumentException>(() => JsonParser.ParseStory(storyJson!, beatsJson!));
        }

        // -------------------------------------------------------------
        // 4. SceneSimulatorManager Edge Cases
        // -------------------------------------------------------------

        [Fact]
        public void SceneSimulatorManager_StepNextLineRaw_WhenEnded_ThrowsInvalidOperationException()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>(),
                Beats = new List<Beat>
                {
                    new Beat
                    {
                        Id = "b1",
                        Name = "Ending Beat",
                        Lines = new List<Line> { new Line { Id = "l1", Txt = "Done" } },
                        Choices = new List<Choice> { new Choice { Id = "c_exit", NextBeatId = "" } }
                    }
                }
            };

            var sim = new SceneSimulatorManager(story, "b1");
            var line = sim.StepNextLineRaw();
            Assert.True(line.IsLastLine);

            sim.GoToNextBeatAndApplyResults("c_exit");
            Assert.True(sim.HasEnded);

            Assert.Throws<InvalidOperationException>(() => sim.StepNextLineRaw());
        }

        [Fact]
        public void SceneSimulatorManager_StepNextLineRaw_WhenPastLines_ThrowsInvalidOperationException()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>(),
                Beats = new List<Beat>
                {
                    new Beat
                    {
                        Id = "b1",
                        Name = "One Line Beat",
                        Lines = new List<Line> { new Line { Id = "l1", Txt = "Hello" } },
                        Choices = new List<Choice> { new Choice { Id = "c1", NextBeatId = "b1" } }
                    }
                }
            };

            var sim = new SceneSimulatorManager(story, "b1");
            sim.StepNextLineRaw();

            // Calling it again on the same beat throws
            Assert.Throws<InvalidOperationException>(() => sim.StepNextLineRaw());
        }

        [Fact]
        public void SceneSimulatorManager_ApplyResult_WithEmptyStoryVarId_ThrowsInStrictMode()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>(),
                Beats = new List<Beat>
                {
                    new Beat
                    {
                        Id = "b1",
                        Name = "Start",
                        Lines = new List<Line>
                        {
                            new Line
                            {
                                Id = "l1",
                                Txt = "Action",
                                Results = new List<Result>
                                {
                                    new Result { StoryVarId = "", Action = "set", Value = 1 }
                                }
                            }
                        }
                    }
                }
            };

            var sim = new SceneSimulatorManager(story, "b1", options: new SimulatorOptions { StrictMode = true });
            Assert.Throws<InvalidOperationException>(() => sim.GetNextLineAndApplyResults());
        }

        [Fact]
        public void SceneSimulatorManager_StringifyResult_NonStrictDiagnostics()
        {
            var story = new Story
            {
                Blackboard = new List<StoryVar>
                {
                    new StoryVar { Id = "v1", Name = "Gold", Type = "number", Value = 10 }
                },
                Beats = new List<Beat>
                {
                    new Beat
                    {
                        Id = "b1",
                        Name = "Start",
                        Lines = new List<Line>
                        {
                            new Line
                            {
                                Id = "l1",
                                Txt = "Action",
                                Results = new List<Result>
                                {
                                    new Result { StoryVarId = "", Action = "set", Value = 1 },
                                    new Result { StoryVarId = "v1", Action = "INVALID_ACTION", Value = 1 }
                                }
                            }
                        }
                    }
                }
            };

            var diagnostics = new List<SimulatorDiagnostic>();
            var sim = new SceneSimulatorManager(story, "b1", options: new SimulatorOptions
            {
                StrictMode = false,
                DiagnosticLogger = d => diagnostics.Add(d)
            });

            var line = sim.GetNextLineAndApplyResults();
            Assert.NotNull(line);
            Assert.Contains(diagnostics, d => d.Message.Contains("Result has no variable selected"));
            Assert.Contains(diagnostics, d => d.Message.Contains("Error parsing result action"));
        }

        // -------------------------------------------------------------
        // 5. RuntimeBlackboard and InterpolationIssue
        // -------------------------------------------------------------

        [Fact]
        public void RuntimeBlackboard_TryGetValueByName_RetrievesValueCorrectly()
        {
            var bb = new RuntimeBlackboard(new[]
            {
                new StoryVar { Id = "v_gold", Name = "Gold", Type = "number", Value = 75 }
            });

            Assert.True(bb.TryGetValueByName("Gold", out var val));
            Assert.Equal(75.0, val.NumberValue);

            Assert.True(bb.TryGetValueByName("gold", out var valCase));
            Assert.Equal(75.0, valCase.NumberValue);

            Assert.False(bb.TryGetValueByName("Silver", out var missing));
            Assert.Equal(default, missing);
        }

        [Fact]
        public void InterpolationIssue_EqualityAndHashCode_WorkAccurately()
        {
            var issue1 = new InterpolationIssue { Type = InterpolationIssue.MissingVariable, VariableName = "Gold" };
            var issue2 = new InterpolationIssue { Type = InterpolationIssue.MissingVariable, VariableName = "Gold" };
            var issueDiffType = new InterpolationIssue { Type = InterpolationIssue.AmbiguousVariable, VariableName = "Gold" };
            var issueDiffName = new InterpolationIssue { Type = InterpolationIssue.MissingVariable, VariableName = "Karma" };

            Assert.True(issue1.Equals(issue2));
            Assert.True(issue1.Equals((object)issue2));
            Assert.Equal(issue1.GetHashCode(), issue2.GetHashCode());

            Assert.False(issue1.Equals(issueDiffType));
            Assert.False(issue1.Equals(issueDiffName));
            Assert.False(issue1.Equals(null));
            Assert.False(issue1.Equals("not an issue"));
        }

        // -------------------------------------------------------------
        // 6. StoryValue Conversions
        // -------------------------------------------------------------

        public enum TestQuestStage
        {
            NotStarted = 0,
            InProgress = 1,
            Completed = 2
        }

        [Fact]
        public void StoryValue_ConvertToPrimitivesAndEnums_ConvertsAccurately()
        {
            var numVal = StoryValue.FromNumber(42.0);
            Assert.Equal(42, numVal.ConvertTo<int>());
            Assert.Equal(42U, numVal.ConvertTo<uint>());
            Assert.Equal(42f, numVal.ConvertTo<float>());
            Assert.Equal(42.0, numVal.ConvertTo<double>());
            Assert.Equal(42L, numVal.ConvertTo<long>());
            Assert.Equal(42UL, numVal.ConvertTo<ulong>());
            Assert.Equal((short)42, numVal.ConvertTo<short>());
            Assert.Equal((ushort)42, numVal.ConvertTo<ushort>());
            Assert.Equal((byte)42, numVal.ConvertTo<byte>());
            Assert.Equal((sbyte)42, numVal.ConvertTo<sbyte>());
            Assert.Equal(42m, numVal.ConvertTo<decimal>());
            Assert.True(numVal.ConvertTo<bool>());
            Assert.Equal("42", numVal.ConvertTo<string>());

            // Conversions from Boolean
            var boolTrueVal = StoryValue.FromBool(true);
            Assert.Equal(1, boolTrueVal.ConvertTo<int>());
            Assert.Equal(1.0, boolTrueVal.ConvertTo<double>());
            Assert.Equal(1L, boolTrueVal.ConvertTo<long>());
            Assert.True(boolTrueVal.ConvertTo<bool>());

            var boolFalseVal = StoryValue.FromBool(false);
            Assert.Equal(0, boolFalseVal.ConvertTo<int>());
            Assert.Equal(0.0, boolFalseVal.ConvertTo<double>());
            Assert.Equal(0L, boolFalseVal.ConvertTo<long>());
            Assert.False(boolFalseVal.ConvertTo<bool>());

            // Conversions from String
            var strIntVal = StoryValue.FromString("100");
            Assert.Equal(100, strIntVal.ConvertTo<int>());
            Assert.Equal(100.0, strIntVal.ConvertTo<double>());
            Assert.Equal(100L, strIntVal.ConvertTo<long>());
            Assert.Equal((short)100, strIntVal.ConvertTo<short>());
            Assert.Equal(100m, strIntVal.ConvertTo<decimal>());

            var strFloatVal = StoryValue.FromString("3.14");
            Assert.Equal(3, strFloatVal.ConvertTo<int>());
            Assert.Equal(3.14, strFloatVal.ConvertTo<double>());
            Assert.Equal(3L, strFloatVal.ConvertTo<long>());

            // Boolean from String variants
            Assert.True(StoryValue.FromString("true").ConvertTo<bool>());
            Assert.False(StoryValue.FromString("false").ConvertTo<bool>());
            Assert.True(StoryValue.FromString("1").ConvertTo<bool>());
            Assert.False(StoryValue.FromString("0").ConvertTo<bool>());
            Assert.False(StoryValue.FromString("invalid_bool").ConvertTo<bool>());

            // Enum conversion by numeric value and by string name
            var stageNumVal = StoryValue.FromNumber(2.0);
            Assert.Equal(TestQuestStage.Completed, stageNumVal.ConvertTo<TestQuestStage>());

            var stageStrVal = StoryValue.FromString("InProgress");
            Assert.Equal(TestQuestStage.InProgress, stageStrVal.ConvertTo<TestQuestStage>());

            // Invalid enum fallback
            var invalidStageVal = StoryValue.FromString("NoSuchStage");
            Assert.Equal(TestQuestStage.NotStarted, invalidStageVal.ConvertTo<TestQuestStage>(TestQuestStage.NotStarted));
        }

        [Fact]
        public void StoryValue_TryFromJsonElement_HandlesNullAndBooleanCoercion()
        {
            using var nullDoc = JsonDocument.Parse("null");
            Assert.True(StoryValue.TryFromJsonElement(nullDoc.RootElement, StoryVarType.Boolean, out var boolNull));
            Assert.False(boolNull.BoolValue);

            Assert.True(StoryValue.TryFromJsonElement(nullDoc.RootElement, StoryVarType.Number, out var numNull));
            Assert.Equal(0.0, numNull.NumberValue);

            Assert.True(StoryValue.TryFromJsonElement(nullDoc.RootElement, StoryVarType.String, out var strNull));
            Assert.Equal(string.Empty, strNull.StringValue);

            using var boolDoc = JsonDocument.Parse("true");
            Assert.True(StoryValue.TryFromJsonElement(boolDoc.RootElement, StoryVarType.Boolean, out var boolDirect));
            Assert.True(boolDirect.BoolValue);
        }

        // -------------------------------------------------------------
        // 7. SimulatorOptions StepSingleLine
        // -------------------------------------------------------------

        [Fact]
        public void SimulatorOptions_StepSingleLine_CanBeToggled()
        {
            var options = new SimulatorOptions();
            Assert.False(options.StepSingleLine);

            options.StepSingleLine = true;
            Assert.True(options.StepSingleLine);
        }

        // -------------------------------------------------------------
        // 8. TypewriterCharacterTiming, ThemeColor, and DebugModeResolver
        // -------------------------------------------------------------

        [Fact]
        public void TypewriterCharacterTiming_EqualsAndToString_WorkAccurately()
        {
            var t1 = new TypewriterCharacterTiming('A', 0, 0.05f, 1.0f, false);
            var t2 = new TypewriterCharacterTiming('A', 0, 0.05f, 1.0f, false);
            var t3 = new TypewriterCharacterTiming('B', 1, 0.20f, 4.0f, true);

            Assert.True(t1.Equals(t2));
            Assert.True(t1.Equals((object)t2));
            Assert.Equal(t1.GetHashCode(), t2.GetHashCode());
            Assert.False(t1.Equals(t3));
            Assert.False(t1.Equals(null));

            string str = t1.ToString();
            Assert.Contains("'A'", str);
            Assert.Contains("0.050s", str);
        }

        [Fact]
        public void TypewriterCadenceCalculator_EmptyAndStrippedText_ReturnsEmptyTimings()
        {
            Assert.Empty(TypewriterCadenceCalculator.CalculateTimings(string.Empty));
            Assert.Empty(TypewriterCadenceCalculator.CalculateTimings(null));
            Assert.Empty(TypewriterCadenceCalculator.CalculateTimings("<color=red></color>"));
        }

        [Fact]
        public void ThemeColor_EqualsAndToString_WorkAccurately()
        {
            var c1 = new ThemeColor(1f, 0.5f, 0.2f, 1f);
            var c2 = new ThemeColor(1f, 0.5f, 0.2f, 1f);
            var c3 = new ThemeColor(0f, 0f, 0f, 1f);

            Assert.True(c1.Equals(c2));
            Assert.True(c1.Equals((object)c2));
            Assert.Equal(c1.GetHashCode(), c2.GetHashCode());
            Assert.False(c1.Equals(c3));
            Assert.False(c1.Equals(null));

            string str = c1.ToString();
            Assert.Contains("RGBA", str);
        }

        [Fact]
        public void DebugModeResolver_UnsupportedEnumValue_ReturnsFalse()
        {
            var invalidMode = (DialogueDebugMode)999;
            Assert.False(DebugModeResolver.IsDebugActive(invalidMode, isEditorOrDebugBuild: true));
            Assert.False(DebugModeResolver.ShouldShowLockedChoiceReasons(invalidMode, isEditorOrDebugBuild: true));
        }

        [Fact]
        public void GoToNextBeatAndApplyResults_NonStrict_EmptyNextBeatId_EndsPathWithWarning()
        {
            var beat = new Beat
            {
                Id = "b1",
                Name = "Kael - Explaining the Seal",
                Lines = new List<Line> { new() { Id = "l1", Txt = "Exposition" } },
                Choices = new List<Choice>
                {
                    new() { Id = "c1", Txt = "Thank you for the guidance.", NextBeatId = "" }
                }
            };
            var story = new Story
            {
                Blackboard = new List<StoryVar>(),
                Beats = new List<Beat> { beat }
            };

            var diagnostics = new List<SimulatorDiagnostic>();
            var sim = new SceneSimulatorManager(
                story,
                "b1",
                options: new SimulatorOptions
                {
                    StrictMode = false,
                    DiagnosticLogger = d => diagnostics.Add(d)
                });

            sim.GetNextLineAndApplyResults();
            var endReason = sim.GoToNextBeatAndApplyResults("c1");

            Assert.Equal(EndReason.ChoiceWithoutTarget, endReason);
            Assert.True(sim.HasEnded);
            var diagnostic = Assert.Single(diagnostics);
            Assert.Equal(DiagnosticLevel.Warning, diagnostic.Level);
            Assert.Equal("The choice 'Thank you for the guidance.' in 'Kael - Explaining the Seal' has no target beat, so this path ends here.", diagnostic.Message);
        }

        [Fact]
        public void GoToNextBeatAndApplyResults_NonStrict_MissingTargetBeatId_EndsSafelyWithDiagnostic()
        {
            var beat = new Beat
            {
                Id = "b1",
                Name = "Start",
                Lines = new List<Line> { new() { Id = "l1", Txt = "Start line" } },
                Choices = new List<Choice>
                {
                    new() { Id = "c1", Txt = "Go to nowhere", NextBeatId = "non_existent_beat" }
                }
            };
            var story = new Story
            {
                Blackboard = new List<StoryVar>(),
                Beats = new List<Beat> { beat }
            };

            var diagnostics = new List<SimulatorDiagnostic>();
            var sim = new SceneSimulatorManager(
                story,
                "b1",
                options: new SimulatorOptions
                {
                    StrictMode = false,
                    DiagnosticLogger = d => diagnostics.Add(d)
                });

            sim.GetNextLineAndApplyResults();
            sim.GoToNextBeatAndApplyResults("c1");

            Assert.True(sim.HasEnded);
            Assert.Contains(diagnostics, d => d.Level == DiagnosticLevel.Error && d.Message.Contains("Couldn't find destination beat with ID 'non_existent_beat'"));
        }

        [Fact]
        public void GoToNextBeatAndApplyResults_StrictMode_EmptyNextBeatId_EndsPathWithoutError()
        {
            var beat = new Beat
            {
                Id = "b1",
                Name = "Kael - Explaining the Seal",
                Lines = new List<Line> { new() { Id = "l1", Txt = "Exposition" } },
                Choices = new List<Choice>
                {
                    new() { Id = "c1", Txt = "Thank you for the guidance.", NextBeatId = "" }
                }
            };
            var story = new Story
            {
                Blackboard = new List<StoryVar>(),
                Beats = new List<Beat> { beat }
            };

            var diagnostics = new List<SimulatorDiagnostic>();
            var sim = new SceneSimulatorManager(
                story,
                "b1",
                options: new SimulatorOptions
                {
                    StrictMode = true,
                    DiagnosticLogger = d => diagnostics.Add(d)
                });

            sim.GetNextLineAndApplyResults();
            var endReason = sim.GoToNextBeatAndApplyResults("c1");

            Assert.Equal(EndReason.ChoiceWithoutTarget, endReason);
            Assert.True(sim.HasEnded);
            Assert.DoesNotContain(diagnostics, d => d.Level == DiagnosticLevel.Error);
        }
    }
}
