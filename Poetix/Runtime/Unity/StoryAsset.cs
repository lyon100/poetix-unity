using System;
using System.Collections.Generic;
using UnityEngine;

namespace Poetix
{
    /// <summary>The portrait shown for one character of a story.</summary>
    [Serializable]
    public class CharacterPortrait
    {
        /// <summary>The character's ID in the story.</summary>
        public string characterId = string.Empty;

        /// <summary>The portrait sprite, or null when the character has none.</summary>
        public Sprite? portrait;
    }

    /// <summary>
    /// Unity ScriptableObject container holding compiled story graphs, beats, and blackboard variables, plus the
    /// character portraits assigned in Unity. Created automatically by <see cref="Poetix.Editor.StoryImporter"/>
    /// when importing .poetix JSON files.
    /// </summary>
    public class StoryAsset : ScriptableObject
    {
        [SerializeField, HideInInspector]
        private string jsonPayload = string.Empty;

        // Filled from the story's import settings on every import, so assignments survive re-importing the .poetix file.
        [SerializeField, HideInInspector]
        private List<CharacterPortrait> characterPortraits = new();

        /// <summary>Gets the raw JSON text payload representing the compiled story.</summary>
        public string JsonPayload => jsonPayload;

        /// <summary>Gets the character portraits assigned to this story.</summary>
        public IReadOnlyList<CharacterPortrait> CharacterPortraits => characterPortraits;

        /// <summary>Returns the raw JSON text payload representing the compiled story.</summary>
        /// <returns>The raw story JSON string.</returns>
        public string GetStoryJson() => jsonPayload;

        /// <summary>Assigns the raw JSON text payload for this story asset.</summary>
        /// <param name="payload">The story JSON text.</param>
        public void SetPayload(string payload)
        {
            jsonPayload = payload;
        }

        /// <summary>Returns the portrait assigned to a character, or null when it has none.</summary>
        /// <param name="characterId">The character's ID in the story.</param>
        public Sprite? GetPortrait(string? characterId)
        {
            if (string.IsNullOrEmpty(characterId)) return null;
            foreach (var entry in characterPortraits)
            {
                if (entry != null && string.Equals(entry.characterId, characterId, StringComparison.OrdinalIgnoreCase))
                {
                    return entry.portrait;
                }
            }
            return null;
        }

        /// <summary>
        /// Replaces the assigned portraits. Used by the importer; to change portraits in the Editor, use the story's
        /// Characters list in the Inspector so the change is saved in its import settings.
        /// </summary>
        public void SetPortraits(IEnumerable<CharacterPortrait> portraits)
        {
            characterPortraits = new List<CharacterPortrait>(portraits ?? Array.Empty<CharacterPortrait>());
        }
    }
}
