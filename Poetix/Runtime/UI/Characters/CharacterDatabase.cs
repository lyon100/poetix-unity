using System;
using System.Collections.Generic;
using UnityEngine;

namespace Poetix.UI.Characters
{
    /// <summary>
    /// ScriptableObject database storing central character profiles (portraits, display names, audio blips)
    /// across an entire game project.
    /// </summary>
    [CreateAssetMenu(fileName = "CharacterDatabase", menuName = "Poetix/Character Database")]
    public class CharacterDatabase : ScriptableObject
    {
        [Tooltip("The collection of character profiles registered in this database.")]
        [SerializeField] private List<CharacterProfile> profiles = new();

        /// <summary>Gets the list of registered character profiles.</summary>
        public List<CharacterProfile> Profiles => profiles;

        /// <summary>
        /// Looks up a character profile by character ID (case-insensitive).
        /// </summary>
        /// <param name="characterId">The character ID to find.</param>
        /// <returns>The matching CharacterProfile, or null if not found.</returns>
        public CharacterProfile? GetProfile(string characterId)
        {
            if (string.IsNullOrEmpty(characterId)) return null;
            return profiles.Find(p => string.Equals(p.characterId, characterId, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Attempts to look up a character profile by character ID.
        /// </summary>
        /// <param name="characterId">The character ID to search for.</param>
        /// <param name="profile">The found profile, or null if not found.</param>
        /// <returns>True if a matching profile was found; otherwise false.</returns>
        public bool TryGetProfile(string characterId, out CharacterProfile? profile)
        {
            profile = GetProfile(characterId);
            return profile != null;
        }
    }
}
