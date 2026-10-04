using System;
using UnityEngine;

namespace Poetix.UI.Characters
{
    /// <summary>
    /// Configures identity, visual portrait, and voice audio blip parameters for a character in dialogue presentations.
    /// </summary>
    [Serializable]
    public class CharacterProfile
    {
        /// <summary>The unique character ID matching story asset lines (e.g. 'hero', 'merchant', 'guard').</summary>
        [Tooltip("The unique character ID matching story asset lines (e.g. 'hero', 'merchant', 'guard').")]
        public string characterId = string.Empty;

        /// <summary>Human-readable name displayed above dialogue text.</summary>
        [Tooltip("Human-readable name displayed above dialogue text.")]
        public string displayName = string.Empty;

        /// <summary>Portrait sprite displayed in the dialogue window.</summary>
        [Tooltip("Portrait sprite displayed in the dialogue window.")]
        public Sprite? portrait;

        /// <summary>Audio clip played during typewriter streaming when this character speaks.</summary>
        [Tooltip("Audio clip played during typewriter streaming when this character speaks.")]
        public AudioClip? voiceBlipClip;

        /// <summary>Playback pitch for the typewriter audio blip (default 1.0f).</summary>
        [Tooltip("Playback pitch for the typewriter audio blip (default 1.0f).")]
        [Range(0.2f, 3.0f)]
        public float voicePitch = 1.0f;
    }
}
