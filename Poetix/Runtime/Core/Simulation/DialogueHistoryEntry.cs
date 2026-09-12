using System;

namespace Poetix.Core
{
    /// <summary>
    /// Immutable record of a dialogue turn displayed to the player,
    /// capturing the speaker identifier, display name, text content, and timestamp.
    /// </summary>
    public class DialogueHistoryEntry
    {
        /// <summary>Gets the unique ID of the character who spoke this line, or empty for narrator.</summary>
        public string CharacterId { get; }

        /// <summary>Gets the resolved display name of the speaker.</summary>
        public string SpeakerName { get; }

        /// <summary>Convenience alias for <see cref="SpeakerName"/>.</summary>
        public string Speaker => SpeakerName;

        /// <summary>Gets the displayed dialogue text with markup commands stripped.</summary>
        public string Text { get; }

        /// <summary>Gets the UTC timestamp when this dialogue turn occurred.</summary>
        public DateTime Timestamp { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="DialogueHistoryEntry"/> class.
        /// </summary>
        /// <param name="characterId">The identifier of the character speaking.</param>
        /// <param name="speakerName">The display name of the speaker.</param>
        /// <param name="text">The spoken text.</param>
        /// <param name="timestamp">Optional UTC timestamp when the line occurred; defaults to <see cref="DateTime.UtcNow"/>.</param>
        public DialogueHistoryEntry(string characterId, string speakerName, string text, DateTime? timestamp = null)
        {
            CharacterId = characterId ?? string.Empty;
            SpeakerName = speakerName ?? (string.IsNullOrEmpty(characterId) ? "Narrator" : characterId);
            Text = text ?? string.Empty;
            Timestamp = timestamp ?? DateTime.UtcNow;
        }

        /// <summary>
        /// Returns a string representation of the history entry formatted with timestamp and speaker.
        /// </summary>
        /// <returns>A formatted string representing the history entry.</returns>
        public override string ToString()
        {
            return $"[{Timestamp:HH:mm:ss}] {SpeakerName}: {Text}";
        }
    }
}
