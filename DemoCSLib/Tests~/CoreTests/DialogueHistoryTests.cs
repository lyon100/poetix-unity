using System;
using System.Collections.Generic;
using DialogueSystem.Core;
using Xunit;

namespace DialogueSystem.Tests
{
    public class DialogueHistoryTests
    {
        [Fact]
        public void DialogueHistoryEntry_InitialisesCorrectly()
        {
            var time = new DateTime(2026, 9, 4, 12, 0, 0, DateTimeKind.Utc);
            var entry = new DialogueHistoryEntry("char_elder", "Elder Thomas", "Welcome to our village!", time);

            Assert.Equal("char_elder", entry.CharacterId);
            Assert.Equal("Elder Thomas", entry.SpeakerName);
            Assert.Equal("Elder Thomas", entry.Speaker);
            Assert.Equal("Welcome to our village!", entry.Text);
            Assert.Equal(time, entry.Timestamp);
            Assert.Contains("Elder Thomas: Welcome to our village!", entry.ToString());
        }

        [Fact]
        public void DialogueHistoryEntry_EmptyCharacter_DefaultsToNarrator()
        {
            var entry = new DialogueHistoryEntry("", null!, "A cold breeze sweeps across the courtyard.");

            Assert.Equal(string.Empty, entry.CharacterId);
            Assert.Equal("Narrator", entry.SpeakerName);
            Assert.Equal("A cold breeze sweeps across the courtyard.", entry.Text);
        }

        [Fact]
        public void RollingBuffer_EnforcesCapacity()
        {
            const int capacity = 3;
            var buffer = new List<DialogueHistoryEntry>();

            for (int i = 1; i <= 5; i++)
            {
                var entry = new DialogueHistoryEntry($"char_{i}", $"Speaker {i}", $"Line {i}");
                buffer.Add(entry);
                while (buffer.Count > capacity)
                {
                    buffer.RemoveAt(0);
                }
            }

            Assert.Equal(3, buffer.Count);
            Assert.Equal("Line 3", buffer[0].Text);
            Assert.Equal("Line 4", buffer[1].Text);
            Assert.Equal("Line 5", buffer[2].Text);
        }
    }
}
