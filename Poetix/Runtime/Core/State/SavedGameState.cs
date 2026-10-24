using System;
using System.Collections.Generic;

namespace PoetixSDK.Core
{
    /// <summary>
    /// A save game's story state: every story's variables, and the conversation that was playing, if any. This is the
    /// text <c>Poetix.SaveState()</c> returns; game code stores it with the rest of its save.
    /// </summary>
    public class SavedGameState
    {
        /// <summary>The format this SDK writes. A save with a higher number was made by a newer SDK.</summary>
        public const int CurrentFormatVersion = 1;

        /// <summary>The format the save was written in.</summary>
        public int FormatVersion { get; set; } = CurrentFormatVersion;

        /// <summary>Each story's variables, by story ID.</summary>
        public Dictionary<string, List<StoryVarSnapshot>> Stories { get; set; } = new();

        /// <summary>The ID of the story whose conversation was playing, or empty when none was.</summary>
        public string ConversationStoryId { get; set; } = string.Empty;

        /// <summary>Where the conversation was (beat and line), or null when none was playing.</summary>
        public SimulatorStateDTO? Conversation { get; set; }
    }

    /// <summary>Helpers for carrying saved variable values into a story that may have changed since the save.</summary>
    public static class SavedVariables
    {
        /// <summary>A copy of the snapshots, so a stored list never shares objects with a live one.</summary>
        public static List<StoryVarSnapshot> Copy(IEnumerable<StoryVarSnapshot>? snapshots)
        {
            var copy = new List<StoryVarSnapshot>();
            if (snapshots == null) return copy;
            foreach (var s in snapshots)
            {
                if (s == null) continue;
                copy.Add(new StoryVarSnapshot { Id = s.Id, Name = s.Name, Type = s.Type, Value = s.Value });
            }
            return copy;
        }

        /// <summary>
        /// The saved values that still fit the story: a saved variable is matched by ID, or by name when the story's
        /// variable was deleted and created again, and kept only when its type is unchanged. Saved variables the story no
        /// longer has, or whose type changed, are left out and their names added to <paramref name="dropped"/>.
        /// Variables added to the story since the save are not in the result, so they keep their starting values.
        /// </summary>
        /// <param name="storyVariables">The story's variables now (e.g. a new <see cref="RuntimeBlackboard"/>'s snapshots).</param>
        /// <param name="saved">The saved values.</param>
        /// <param name="dropped">Receives the names of the saved variables that were left out.</param>
        public static List<StoryVarSnapshot> KeepKnown(IEnumerable<StoryVarSnapshot> storyVariables, IEnumerable<StoryVarSnapshot>? saved,
            ICollection<string>? dropped = null)
        {
            var byId = new Dictionary<string, StoryVarSnapshot>(StringComparer.Ordinal);
            var byName = new Dictionary<string, StoryVarSnapshot>(StringComparer.OrdinalIgnoreCase);
            foreach (var v in storyVariables)
            {
                if (v == null) continue;
                if (!string.IsNullOrEmpty(v.Id)) byId[v.Id] = v;
                if (!string.IsNullOrEmpty(v.Name) && !byName.ContainsKey(v.Name)) byName[v.Name] = v;
            }

            var kept = new List<StoryVarSnapshot>();
            if (saved == null) return kept;
            foreach (var s in saved)
            {
                if (s == null) continue;
                if ((!byId.TryGetValue(s.Id ?? string.Empty, out var target) && !byName.TryGetValue(s.Name ?? string.Empty, out target)) ||
                    target.Type != s.Type || s.Value.Type != target.Type)
                {
                    dropped?.Add(string.IsNullOrEmpty(s.Name) ? s.Id ?? string.Empty : s.Name);
                    continue;
                }
                kept.Add(new StoryVarSnapshot { Id = target.Id, Name = target.Name, Type = target.Type, Value = s.Value });
            }
            return kept;
        }
    }
}
