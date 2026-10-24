using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

using PoetixSDK.Core;

using Xunit;

namespace PoetixSDK.Tests
{
    public class WebAppConformanceTests
    {
        private static string GetConformanceDirectory()
        {
            return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Conformance"));
        }

        public static IEnumerable<object[]> GetConformanceFiles()
        {
            string dir = GetConformanceDirectory();
            foreach (string file in Directory.GetFiles(dir, "*.json").OrderBy(f => f, StringComparer.Ordinal))
            {
                yield return new object[] { Path.GetFileName(file) };
            }
        }

        [Theory]
        [MemberData(nameof(GetConformanceFiles))]
        public void SharedConformanceSuite_ExecutesIdentically(string fileName)
        {
            string fullPath = Path.Combine(GetConformanceDirectory(), fileName);
            string rawJson = File.ReadAllText(fullPath);

            using var doc = JsonDocument.Parse(rawJson);
            var root = doc.RootElement;
            string startingBeatId = root.GetProperty("startingBeatId").GetString()!;
            string payloadJson = root.GetProperty("payload").GetRawText();

            var choiceQueue = new Queue<string>();
            foreach (var choiceEl in root.GetProperty("choiceIds").EnumerateArray())
            {
                choiceQueue.Enqueue(choiceEl.GetString()!);
            }

            var story = JsonParser.ParseStory(payloadJson);
            var simulator = new SceneSimulatorManager(story, startingBeatId, options: new SimulatorOptions
            {
                StrictMode = true,
                StepSingleLine = true
            });

            var actualLines = new List<(string CharacterId, string Text)>();
            int safetySteps = 0;

            while (safetySteps++ < 100)
            {
                if (simulator.HasLines())
                {
                    SimLine line;
                    do
                    {
                        line = simulator.GetNextLineAndApplyResults();
                        if (line.ConditionEval?.Result ?? true)
                        {
                            actualLines.Add((line.CharacterId, line.Text));
                        }
                    }
                    while (!line.IsLastLine);
                }

                if (simulator.IsLastBeat())
                {
                    break;
                }

                if (simulator.IsAutoChoice())
                {
                    simulator.GoToNextBeatAndApplyResults();
                }
                else
                {
                    Assert.True(choiceQueue.Count > 0, $"Conformance test '{fileName}' needed a manual choice at beat '{simulator.CurrentBeat.Id}', but choiceIds queue was empty.");
                    string nextChoiceId = choiceQueue.Dequeue();
                    simulator.GoToNextBeatAndApplyResults(nextChoiceId);
                }
            }

            Assert.Empty(choiceQueue);

            var expectedLines = root.GetProperty("expectedLines").EnumerateArray().ToList();
            Assert.Equal(expectedLines.Count, actualLines.Count);
            for (int i = 0; i < expectedLines.Count; i++)
            {
                Assert.Equal(expectedLines[i].GetProperty("charId").GetString(), actualLines[i].CharacterId);
                Assert.Equal(expectedLines[i].GetProperty("text").GetString(), actualLines[i].Text);
            }

            var snapshots = simulator.GetCopyOfStateVars().ToDictionary(s => s.Id, StringComparer.Ordinal);
            foreach (var expectedVar in root.GetProperty("expectedVariables").EnumerateArray())
            {
                string id = expectedVar.GetProperty("id").GetString()!;
                string type = expectedVar.GetProperty("type").GetString()!;
                var valEl = expectedVar.GetProperty("value");

                Assert.True(snapshots.TryGetValue(id, out var actualSnap), $"Variable '{id}' missing from final blackboard state.");
                switch (type)
                {
                    case "number":
                        Assert.Equal(StoryVarType.Number, actualSnap!.Value.Type);
                        Assert.Equal(valEl.GetDouble(), actualSnap.Value.NumberValue);
                        break;
                    case "boolean":
                        Assert.Equal(StoryVarType.Boolean, actualSnap!.Value.Type);
                        Assert.Equal(valEl.GetBoolean(), actualSnap.Value.BoolValue);
                        break;
                    case "string":
                        Assert.Equal(StoryVarType.String, actualSnap!.Value.Type);
                        Assert.Equal(valEl.GetString(), actualSnap.Value.StringValue);
                        break;
                }
            }
        }

        [Fact]
        public void RubensDagger_ContractAndFullPlaythrough_ReachesTerminalBeat()
        {
            string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Fixtures", "rubens_dagger.poetix"));
            string json = File.ReadAllText(path);

            // 1. Parses and validates with 0 errors
            var story = JsonParser.ParseStory(json);
            var report = StoryValidator.Validate(story);
            Assert.True(report.IsValid, $"Expected 0 errors on rubens_dagger.poetix, got: {string.Join("; ", report.Errors)}");
            Assert.Empty(report.Errors);

            // 2. Every variable keeps its declared type and starting value
            Assert.Equal(9, story.Blackboard.Count);
            Assert.Equal(5, story.Characters.Count);
            Assert.Equal(32, story.Beats.Count);
            foreach (var v in story.Blackboard)
            {
                Assert.True(EnumHelpers.TryParseStoryVarType(v.Type, out var parsedType));
                Assert.Equal(parsedType, v.Value.Type);
            }

            // 3. Every line and choice in every active beat is sorted in non-decreasing fractional order
            foreach (var beat in story.Beats.Where(b => b.DeletedAt == null))
            {
                for (int i = 1; i < beat.Lines.Count; i++)
                {
                    Assert.True(
                        string.CompareOrdinal(beat.Lines[i - 1].Order, beat.Lines[i].Order) <= 0,
                        $"Beat '{beat.Name}' lines not sorted: '{beat.Lines[i - 1].Order}' > '{beat.Lines[i].Order}'");
                }

                for (int i = 1; i < beat.Choices.Count; i++)
                {
                    Assert.True(
                        string.CompareOrdinal(beat.Choices[i - 1].Order, beat.Choices[i].Order) <= 0,
                        $"Beat '{beat.Name}' choices not sorted: '{beat.Choices[i - 1].Order}' > '{beat.Choices[i].Order}'");
                }
            }

            // 4. Full playthrough from root beat down a valid path reaches a terminal beat (IsLastBeat() == true)
            var probeSim = new SceneSimulatorManager(story, story.Beats.First(b => b.DeletedAt == null).Id);
            var roots = probeSim.FindRootBeats();
            Assert.NotEmpty(roots);

            // Find a root beat with outgoing choices and walk to a terminal beat
            var startRoot = roots.First(r => r.Choices != null && r.Choices.Count > 0);
            var sim = new SceneSimulatorManager(story, startRoot.Id);

            var visitedChoices = new HashSet<string>(StringComparer.Ordinal);
            int steps = 0;
            while (!sim.IsLastBeat() && steps++ < 50)
            {
                SimLine? lastLine = null;
                if (sim.HasLines())
                {
                    do
                    {
                        lastLine = sim.GetNextLineAndApplyResults();
                    }
                    while (!lastLine.IsLastLine);
                }

                if (sim.IsLastBeat())
                {
                    break;
                }

                if (sim.IsAutoChoice())
                {
                    sim.GoToNextBeatAndApplyResults();
                }
                else
                {
                    var choices = lastLine != null ? lastLine.Choices : sim.GetChoicesForCurrentBeat();
                    var validChoice = choices.FirstOrDefault(c => (c.ConditionEval?.Result ?? true) && !visitedChoices.Contains(c.Id))
                        ?? choices.First(c => c.ConditionEval?.Result ?? true);
                    visitedChoices.Add(validChoice.Id);
                    sim.GoToNextBeatAndApplyResults(validChoice.Id);
                }
            }

            Assert.True(sim.IsLastBeat(), "Expected playthrough of rubens_dagger.poetix to reach a terminal beat with no choices.");
        }

        [Fact]
        public void WebAppManagerTests_Ported_FullSimulationAndSnapshots()
        {
            var numericVar = new StoryVar { Id = "v_num", Name = "var_num", Type = "number", Value = 1 };
            var stringVar = new StoryVar { Id = "v_str", Name = "var_str", Type = "string", Value = "text 1" };
            var booleanVar = new StoryVar { Id = "v_bool", Name = "var_bool", Type = "boolean", Value = false };

            var char1 = new Character { Id = "c1", Name = "char 1" };
            var char2 = new Character { Id = "c2", Name = "char 2" };
            var char3 = new Character { Id = "c3", Name = "char 3" };

            Result IncNumericByOne() => new() { StoryVarId = numericVar.Id, Action = "increment", Value = 1 };

            var beat4 = new Beat
            {
                Id = "beat_4",
                Name = "beat 4",
                AutoChoice = false,
                Lines = new List<Line>
                {
                    new() { Id = "b4_l1", Txt = "beat 4 line 1", CharacterId = char1.Id },
                    new() { Id = "b4_l2", Txt = "beat 4 line 2", CharacterId = char2.Id }
                }
            };

            var beat3 = new Beat
            {
                Id = "beat_3",
                Name = "beat 3",
                AutoChoice = false,
                Lines = new List<Line>
                {
                    new() { Id = "b3_l1", Txt = "beat 3 line 1", CharacterId = char1.Id },
                    new() { Id = "b3_l2", Txt = "beat 3 line 2", CharacterId = char2.Id }
                }
            };

            var beat2 = new Beat
            {
                Id = "beat_2",
                Name = "beat 2",
                AutoChoice = false,
                Lines = new List<Line>
                {
                    new() { Id = "b2_l1", Txt = "beat 2 line 1", CharacterId = char1.Id, Results = new List<Result> { IncNumericByOne() } },
                    new() { Id = "b2_l2", Txt = "beat 2 line 2", CharacterId = char2.Id, Results = new List<Result> { IncNumericByOne(), IncNumericByOne() } }
                },
                Choices = new List<Choice>
                {
                    new()
                    {
                        Id = "choice 1 of beat 2",
                        NextBeatId = beat3.Id,
                        Conditions = new List<Condition> { new() { StoryVarId = numericVar.Id, Operator = "<", Value = 100 } },
                        Results = new List<Result>
                        {
                            IncNumericByOne(),
                            IncNumericByOne(),
                            new() { StoryVarId = stringVar.Id, Action = "set", Value = "new value as a result by choosing beat 3 from beat 2" }
                        }
                    },
                    new()
                    {
                        Id = "choice 2 of beat 2",
                        NextBeatId = beat4.Id,
                        Conditions = new List<Condition> { new() { StoryVarId = numericVar.Id, Operator = ">", Value = 100 } },
                        Results = new List<Result>
                        {
                            new() { StoryVarId = stringVar.Id, Action = "set", Value = "new value as a result by choosing beat 4 from beat 2" }
                        }
                    }
                }
            };

            var beat1 = new Beat
            {
                Id = "beat_1",
                Name = "beat 1",
                AutoChoice = true,
                Lines = new List<Line>
                {
                    new() { Id = "b1_l1", Txt = "beat 1 line 1", CharacterId = char1.Id, Results = new List<Result> { IncNumericByOne() } },
                    new() { Id = "b1_l2", Txt = "beat 1 line 2", CharacterId = char2.Id, Results = new List<Result> { IncNumericByOne() } },
                    new() { Id = "b1_l3", Txt = "beat 1 line 3", CharacterId = char3.Id, Results = new List<Result> { IncNumericByOne() } }
                },
                Choices = new List<Choice>
                {
                    new()
                    {
                        Id = "b1_c1",
                        NextBeatId = beat2.Id,
                        Conditions = new List<Condition> { new() { StoryVarId = booleanVar.Id, Operator = "==", Value = false } },
                        Results = new List<Result>
                        {
                            IncNumericByOne(),
                            new() { StoryVarId = stringVar.Id, Action = "set", Value = "new value as a result by choosing beat 2 from beat 1" }
                        }
                    },
                    new()
                    {
                        Id = "b1_c2",
                        NextBeatId = beat3.Id,
                        Conditions = new List<Condition> { new() { StoryVarId = stringVar.Id, Operator = "!=", Value = "text 1" } },
                        Results = new List<Result>
                        {
                            new() { StoryVarId = stringVar.Id, Action = "set", Value = "new value as a result by choosing beat 3 from beat 1" }
                        }
                    }
                }
            };

            var story = new Story
            {
                Characters = new List<Character> { char1, char2, char3 },
                Blackboard = new List<StoryVar> { numericVar, stringVar, booleanVar },
                Beats = new List<Beat> { beat1, beat2, beat3, beat4 }
            };

            var simulator = new SceneSimulatorManager(story, beat1.Id);

            var l1 = simulator.GetNextLineAndApplyResults();
            Assert.Equal("beat 1 line 1", l1.Text);
            Assert.False(l1.IsLastLine);
            Assert.Empty(l1.Choices);
            Assert.Equal(2, simulator.GetCopyOfStateVars()[0].Value.NumberValue);

            var l2 = simulator.GetNextLineAndApplyResults();
            Assert.Equal("beat 1 line 2", l2.Text);
            Assert.False(l2.IsLastLine);
            Assert.Equal(3, simulator.GetCopyOfStateVars()[0].Value.NumberValue);

            Assert.Throws<InvalidOperationException>(() => simulator.GoToNextBeatAndApplyResults());

            var l3 = simulator.GetNextLineAndApplyResults();
            Assert.Equal("beat 1 line 3", l3.Text);
            Assert.True(l3.IsLastLine);
            Assert.Empty(l3.Choices);
            Assert.Equal(4, simulator.GetCopyOfStateVars()[0].Value.NumberValue);

            Assert.Throws<InvalidOperationException>(() => simulator.GetNextLineAndApplyResults());
            Assert.Throws<ArgumentException>(() => simulator.GoToNextBeatAndApplyResults("some choice"));

            simulator.GoToNextBeatAndApplyResults();
            Assert.Equal(5, simulator.GetCopyOfStateVars()[0].Value.NumberValue);

            var b2l1 = simulator.GetNextLineAndApplyResults();
            Assert.Equal("beat 2 line 1", b2l1.Text);
            Assert.Equal(6, simulator.GetCopyOfStateVars()[0].Value.NumberValue);

            var b2l2 = simulator.GetNextLineAndApplyResults();
            Assert.Equal("beat 2 line 2", b2l2.Text);
            Assert.True(b2l2.IsLastLine);
            Assert.Equal(2, b2l2.Choices.Count);
            Assert.True(b2l2.Choices[0].ConditionEval!.Result);
            Assert.False(b2l2.Choices[1].ConditionEval!.Result);
            Assert.Equal(8, simulator.GetCopyOfStateVars()[0].Value.NumberValue);

            // Snapshot before choice selection
            var snapshotBeforeChoice = simulator.ExportState();

            Assert.Throws<InvalidOperationException>(() => simulator.GoToNextBeatAndApplyResults("choice 2 of beat 2"));

            simulator.GoToNextBeatAndApplyResults("choice 1 of beat 2");
            Assert.Equal(10, simulator.GetCopyOfStateVars()[0].Value.NumberValue);

            var b3l1 = simulator.GetNextLineAndApplyResults();
            Assert.Equal("beat 3 line 1", b3l1.Text);
            var b3l2 = simulator.GetNextLineAndApplyResults();
            Assert.Equal("beat 3 line 2", b3l2.Text);
            Assert.True(b3l2.IsLastLine);
            Assert.True(simulator.IsLastBeat());

            // Restore snapshot and verify state rewound to before choice
            simulator.ImportState(snapshotBeforeChoice);
            Assert.Equal(beat2.Id, simulator.CurrentBeat.Id);
            Assert.Equal(8, simulator.GetCopyOfStateVars()[0].Value.NumberValue);
        }
    }
}
