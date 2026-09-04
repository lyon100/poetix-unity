using System;

namespace DialogueSystem.Core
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

        public DialogueHistoryEntry(string characterId, string speakerName, string text, DateTime? timestamp = null)
        {
            CharacterId = characterId ?? string.Empty;
            SpeakerName = speakerName ?? (string.IsNullOrEmpty(characterId) ? "Narrator" : characterId);
            Text = text ?? string.Empty;
            Timestamp = timestamp ?? DateTime.UtcNow;
        }

        public override string ToString()
        {
            return $"[{Timestamp:HH:mm:ss}] {SpeakerName}: {Text}";
        }
    }
}
