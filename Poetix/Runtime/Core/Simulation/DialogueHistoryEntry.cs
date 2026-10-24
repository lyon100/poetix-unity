using System;

namespace PoetixSDK.Core
{
    /// <summary>
    /// One entry of the dialogue history: a line shown to the player, or a choice the player picked
    /// (<see cref="IsChoice"/>), for backlog and log screens.
    /// </summary>
    public class DialogueHistoryEntry
    {
        /// <summary>Gets the unique ID of the character who spoke this line, or empty for a line with no speaker.</summary>
        public string CharacterId { get; }

        /// <summary>The speaker's name, ready to show. Empty for a line with no character and for choices.</summary>
        public string SpeakerName { get; }

        /// <summary>Gets the displayed dialogue text with markup commands stripped.</summary>
        public string Text { get; }

        /// <summary>Gets the UTC timestamp when this dialogue turn occurred.</summary>
        public DateTime Timestamp { get; }

        /// <summary>The name of the beat the line or choice belongs to.</summary>
        public string BeatName { get; }

        /// <summary>True for a choice the player picked; <see cref="Text"/> is then the choice's text.</summary>
        public bool IsChoice { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="DialogueHistoryEntry"/> class.
        /// </summary>
        /// <param name="characterId">The identifier of the character speaking.</param>
        /// <param name="speakerName">The display name of the speaker.</param>
        /// <param name="text">The spoken text.</param>
        /// <param name="timestamp">Optional UTC timestamp when the line occurred; defaults to <see cref="DateTime.UtcNow"/>.</param>
        /// <param name="beatName">The name of the beat the line or choice belongs to.</param>
        /// <param name="isChoice">True for a choice the player picked.</param>
        public DialogueHistoryEntry(string characterId, string speakerName, string text, DateTime? timestamp = null,
            string? beatName = null, bool isChoice = false)
        {
            CharacterId = characterId ?? string.Empty;
            // Never falls back to the character ID: IDs are not shown to players.
            SpeakerName = speakerName ?? string.Empty;
            Text = text ?? string.Empty;
            Timestamp = timestamp ?? DateTime.UtcNow;
            BeatName = beatName ?? string.Empty;
            IsChoice = isChoice;
        }

        /// <summary>
        /// Returns a string representation of the history entry formatted with timestamp and speaker.
        /// </summary>
        /// <returns>A formatted string representing the history entry.</returns>
        public override string ToString()
        {
            if (IsChoice) return $"[{Timestamp:HH:mm:ss}] > {Text}";
            return string.IsNullOrEmpty(SpeakerName) ? $"[{Timestamp:HH:mm:ss}] {Text}" : $"[{Timestamp:HH:mm:ss}] {SpeakerName}: {Text}";
        }
    }
}
