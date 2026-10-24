using System;
using System.Collections.Generic;

using PoetixSDK.Core;

using Xunit;

namespace PoetixSDK.Tests
{
    public class RouterAndAuditFixTests
    {
        [Fact]
        public void ZeroLineBeat_ReturnsSyntheticLine_WithChoicesAndIsLastLineTrue()
        {
            var story = new Story
            {
                Id = "s1",
                Title = "Test Story",
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "RouterBeat",
                        AutoChoice = false,
                        Lines = new List<Line>(),
                        Choices = new List<Choice>
                        {
                            new() { Id = "c1", Txt = "Option A", NextBeatId = "b2" },
                            new() { Id = "c2", Txt = "Option B", NextBeatId = "b2" }
                        }
                    },
                    new()
                    {
                        Id = "b2",
                        Name = "DestBeat",
                        Lines = new List<Line>
                        {
                            new() { Id = "l1", Txt = "Destination arrived" }
                        }
                    }
                }
            };

            var sim = new SceneSimulatorManager(story, "RouterBeat");

            var line = sim.GetNextLineAndApplyResults();
            Assert.NotNull(line);
            Assert.True(line.IsLastLine);
            Assert.Equal(string.Empty, line.Text);
            Assert.Equal(2, line.Choices.Count);
            Assert.Equal("Option A", line.Choices[0].Text);

            // Subsequent calls should throw "No more lines in the current beat"
            var ex = Assert.Throws<InvalidOperationException>(() => sim.GetNextLineAndApplyResults());
            Assert.Contains("No more lines in the current beat", ex.Message);

            // Now advance to destination beat
            sim.GoToNextBeatAndApplyResults("c1");
            Assert.Equal("b2", sim.CurrentBeat.Id);

            var nextLine = sim.GetNextLineAndApplyResults();
            Assert.Equal("Destination arrived", nextLine.Text);
        }

        [Fact]
        public void ZeroLineBeat_AutoChoice_RoutesSeamlessly_AndDoesNotExposeChoices()
        {
            var story = new Story
            {
                Id = "s1",
                Title = "Auto Router Story",
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "router",
                        Name = "AutoRouter",
                        AutoChoice = true,
                        Lines = new List<Line>(),
                        Choices = new List<Choice>
                        {
                            new() { Id = "c_auto", NextBeatId = "destination" }
                        }
                    },
                    new()
                    {
                        Id = "destination",
                        Name = "Destination",
                        Lines = new List<Line>
                        {
                            new() { Id = "l1", Txt = "Welcome!" }
                        }
                    }
                }
            };

            var sim = new SceneSimulatorManager(story, "AutoRouter");
            Assert.False(sim.HasLines());
            Assert.True(sim.IsAutoChoice());
            Assert.Empty(sim.GetChoicesForCurrentBeat());

            var line = sim.GetNextLineAndApplyResults();
            Assert.True(line.IsLastLine);
            Assert.Equal(string.Empty, line.Text);
            Assert.Empty(line.Choices);

            var restored = sim.ConsumeRestoredLine();
            Assert.Empty(restored.Choices);

            sim.GoToNextBeatAndApplyResults(null);
            Assert.Equal("destination", sim.CurrentBeat.Id);
            Assert.True(sim.HasLines());
            Assert.False(sim.IsAutoChoice());

            var destLine = sim.GetNextLineAndApplyResults();
            Assert.Equal("Welcome!", destLine.Text);
        }

        [Fact]
        public void GetChoicesForCurrentBeat_ExposesChoicesOnZeroLineManualBeat_AndThrowsWhenNotAtLastLine()
        {
            var story = new Story
            {
                Id = "s1",
                Title = "Transition Beat Story",
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "transition",
                        Name = "Transition",
                        AutoChoice = false,
                        Lines = new List<Line>(),
                        Choices = new List<Choice>
                        {
                            new() { Id = "go", Txt = "Go", NextBeatId = "target" }
                        }
                    },
                    new()
                    {
                        Id = "target",
                        Name = "Target",
                        AutoChoice = false,
                        Lines = new List<Line>
                        {
                            new() { Id = "l1", Txt = "Arrived" }
                        },
                        Choices = new List<Choice>
                        {
                            new() { Id = "done", Txt = "Done", NextBeatId = "transition" }
                        }
                    }
                }
            };

            var sim = new SceneSimulatorManager(story, "transition");
            Assert.False(sim.HasLines());
            Assert.False(sim.IsLastBeat());
            Assert.False(sim.IsAutoChoice());

            // 0-line manual beat is already at its last line (0 >= 0), so GetChoicesForCurrentBeat works immediately:
            var choices = sim.GetChoicesForCurrentBeat();
            Assert.Single(choices);
            Assert.Equal("go", choices[0].Id);
            Assert.Equal("Go", choices[0].Text);

            sim.GoToNextBeatAndApplyResults("go");
            Assert.Equal("target", sim.CurrentBeat.Id);
            Assert.True(sim.HasLines());

            // Target has 1 unread line, so GetChoicesForCurrentBeat throws before line is consumed:
            Assert.Throws<InvalidOperationException>(() => sim.GetChoicesForCurrentBeat());

            sim.GetNextLineAndApplyResults();
            var targetChoices = sim.GetChoicesForCurrentBeat();
            Assert.Single(targetChoices);
            Assert.Equal("done", targetChoices[0].Id);
        }

        [Fact]
        public void ConsumeRestoredLine_ZeroLineBeat_ReturnsSyntheticLine()
        {
            var story = new Story
            {
                Id = "s1",
                Title = "Test Story",
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "RouterBeat",
                        AutoChoice = false,
                        Lines = new List<Line>(),
                        Choices = new List<Choice>
                        {
                            new() { Id = "c1", Txt = "Option A" }
                        }
                    }
                }
            };

            var sim = new SceneSimulatorManager(story, "RouterBeat");
            sim.GetNextLineAndApplyResults();

            var restoredLine = sim.ConsumeRestoredLine();
            Assert.NotNull(restoredLine);
            Assert.True(restoredLine.IsLastLine);
            Assert.Equal(string.Empty, restoredLine.Text);
            Assert.Single(restoredLine.Choices);
        }

        [Fact]
        public void SoftDeletedBeats_AreIgnoredDuringIndexingAndLookup()
        {
            var story = new Story
            {
                Id = "s1",
                Title = "Deleted Beat Story",
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b_active",
                        Name = "Active Beat",
                        DeletedAt = null,
                        Lines = new List<Line> { new() { Id = "l1", Txt = "Hello" } },
                        Choices = new List<Choice>
                        {
                            new() { Id = "c_to_del", NextBeatId = "b_deleted" }
                        }
                    },
                    new()
                    {
                        Id = "b_deleted",
                        Name = "Deleted Beat",
                        DeletedAt = 1700000000000L,
                        Lines = new List<Line> { new() { Id = "l2", Txt = "Should not be accessed" } }
                    }
                }
            };

            // Cannot start on soft-deleted beat
            Assert.Throws<KeyNotFoundException>(() => new SceneSimulatorManager(story, "Deleted Beat"));

            // Active beat runs, but branching to deleted beat throws KeyNotFoundException
            var sim = new SceneSimulatorManager(story, "Active Beat");
            sim.GetNextLineAndApplyResults();
            Assert.Throws<KeyNotFoundException>(() => sim.GoToNextBeatAndApplyResults("c_to_del"));
        }

        [Fact]
        public void FindRootBeats_FiltersSoftDeletedBeats_AndGuardsNullChoices()
        {
            var story = new Story
            {
                Id = "s1",
                Title = "Story With Null Choices",
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b_root",
                        Name = "Root Beat",
                        DeletedAt = null,
                        Choices = null! // Null choices guard
                    },
                    new()
                    {
                        Id = "b_del_root",
                        Name = "Deleted Root Beat",
                        DeletedAt = 1600000000L,
                        Choices = new List<Choice>()
                    }
                }
            };

            var sim = new SceneSimulatorManager(story, "Root Beat");
            var roots = sim.FindRootBeats();

            Assert.Single(roots);
            Assert.Equal("b_root", roots[0].Id);
        }

        [Fact]
        public void StoryValue_EqualsAndGetHashCode_UsesExactDoubleEquality()
        {
            var v1 = StoryValue.FromNumber(42.0000000001);
            var v2 = StoryValue.FromNumber(42.0000000002);
            var v3 = StoryValue.FromNumber(42.0000000001);

            Assert.False(v1.Equals(v2));
            Assert.True(v1.Equals(v3));
            Assert.Equal(v1.GetHashCode(), v3.GetHashCode());

            // Bool values
            var b1 = StoryValue.FromBool(true);
            var b2 = StoryValue.FromBool(true);
            Assert.Equal(b1.GetHashCode(), b2.GetHashCode());

            // String values
            var s1 = StoryValue.FromString("test");
            var s2 = StoryValue.FromString("test");
            Assert.Equal(s1.GetHashCode(), s2.GetHashCode());
        }

        [Fact]
        public void RuntimeBlackboard_Contains_NullOrEmpty_ReturnsFalse()
        {
            var bb = new RuntimeBlackboard(new List<StoryVar>
            {
                new() { Id = "v1", Name = "Gold", Type = "number", Value = 0 }
            });

            Assert.True(bb.Contains("v1"));
            Assert.True(bb.Contains("Gold"));
            Assert.False(bb.Contains(null!));
            Assert.False(bb.Contains(""));
            Assert.False(bb.Contains("NonExistent"));
        }

        [Fact]
        public void ZeroLineBeat_ExportAndImportState_RestoresWithoutException()
        {
            var story = new Story
            {
                Id = "s1",
                Title = "Test Story",
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b1",
                        Name = "RouterBeat",
                        AutoChoice = false,
                        Lines = new List<Line>(),
                        Choices = new List<Choice>
                        {
                            new() { Id = "c1", Txt = "Continue Ahead" }
                        }
                    }
                }
            };

            var sim = new SceneSimulatorManager(story, "RouterBeat");
            var line = sim.GetNextLineAndApplyResults();
            Assert.True(line.IsLastLine);

            var exportedState = sim.ExportState();
            Assert.Equal(1, exportedState.NextLineIndex);
            Assert.Equal("b1", exportedState.CurrentBeatId);

            var restoredSim = new SceneSimulatorManager(story, "RouterBeat");
            restoredSim.ImportState(exportedState);

            var restoredLine = restoredSim.ConsumeRestoredLine();
            Assert.NotNull(restoredLine);
            Assert.True(restoredLine.IsLastLine);
            Assert.Equal(string.Empty, restoredLine.Text);
            Assert.Single(restoredLine.Choices);
            Assert.Equal("Continue Ahead", restoredLine.Choices[0].Text);
        }

        [Fact]
        public void ZeroLineBeat_WithNullLinesList_HandledSafely()
        {
            var story = new Story
            {
                Id = "s1",
                Title = "Null Lines Story",
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "b_null_lines",
                        Name = "NullLinesBeat",
                        AutoChoice = false,
                        Lines = null!,
                        Choices = new List<Choice>
                        {
                            new() { Id = "c1", Txt = "Option 1" }
                        }
                    }
                }
            };

            var sim = new SceneSimulatorManager(story, "NullLinesBeat");
            var line = sim.GetNextLineAndApplyResults();
            Assert.NotNull(line);
            Assert.True(line.IsLastLine);
            Assert.Single(line.Choices);
        }

        [Fact]
        public void FindRootBeats_HandlesNullBeatsAndChoicesInCollection()
        {
            var story = new Story
            {
                Id = "s1",
                Title = "Null Elements Story",
                Beats = new List<Beat>
                {
                    null!,
                    new()
                    {
                        Id = "b_valid_root",
                        Name = "Valid Root",
                        DeletedAt = null,
                        Choices = null!
                    }
                }
            };

            var sim = new SceneSimulatorManager(story, "Valid Root");
            var roots = sim.FindRootBeats();
            Assert.Single(roots);
            Assert.Equal("b_valid_root", roots[0].Id);
        }

        [Fact]
        public void MultiHopRouterBeats_ChainSeamlessly()
        {
            var story = new Story
            {
                Id = "s1",
                Title = "Multi-Hop Router Story",
                Beats = new List<Beat>
                {
                    new()
                    {
                        Id = "r1",
                        Name = "Router 1",
                        AutoChoice = true,
                        Lines = new List<Line>(),
                        Choices = new List<Choice> { new() { Id = "c1", NextBeatId = "r2" } }
                    },
                    new()
                    {
                        Id = "r2",
                        Name = "Router 2",
                        AutoChoice = true,
                        Lines = new List<Line>(),
                        Choices = new List<Choice> { new() { Id = "c2", NextBeatId = "dest" } }
                    },
                    new()
                    {
                        Id = "dest",
                        Name = "Destination",
                        Lines = new List<Line> { new() { Id = "l1", Txt = "Reached destination successfully!" } },
                        Choices = new List<Choice>()
                    }
                }
            };

            var sim = new SceneSimulatorManager(story, "Router 1");
            var l1 = sim.GetNextLineAndApplyResults();
            Assert.True(l1.IsLastLine);
            sim.GoToNextBeatAndApplyResults(null);

            var l2 = sim.GetNextLineAndApplyResults();
            Assert.True(l2.IsLastLine);
            sim.GoToNextBeatAndApplyResults(null);

            var finalLine = sim.GetNextLineAndApplyResults();
            Assert.Equal("Reached destination successfully!", finalLine.Text);
        }
    }
}
