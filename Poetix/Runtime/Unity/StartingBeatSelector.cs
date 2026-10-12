using System;
using UnityEngine;
using Poetix.Core;

namespace Poetix
{
    /// <summary>
    /// Lightweight component for resolving the starting beat of a dialogue interaction.
    /// Provides Inspector dropdown selection via [BeatPicker]. Inherit from this class or
    /// implement <see cref="IStartingBeatProvider"/> to provide custom dynamic routing.
    /// </summary>
    [AddComponentMenu("Poetix/Dialogue/Starting Beat Selector")]
    public class StartingBeatSelector : MonoBehaviour, IStartingBeatProvider
    {
        [Header("Story Reference")]
        /// <summary>Optional reference to the dialogue asset. Populates the BeatPicker dropdown in the Inspector.</summary>
        [Tooltip("Optional reference to the DialogueAsset. Populates the BeatPicker dropdown in the Inspector.")]
        public DialogueAsset? storyAsset;

        [Header("Starting Beat")]
        /// <summary>The human-readable name of the starting beat selected in the Inspector.</summary>
        [BeatPicker("storyAsset")]
        [Tooltip("The human-readable name of the starting beat selected in the Inspector.")]
        public string startingBeatName = "";

        /// <summary>
        /// Resolves the starting beat name.
        /// Override this method in custom NPC subclasses to provide dynamic routing based on game state.
        /// </summary>
        /// <returns>The resolved beat name.</returns>
        public virtual string GetStartingBeatName()
        {
            return startingBeatName;
        }

        /// <summary>
        /// Convenience helper to start dialogue on the given runner using this selector's resolved beat.
        /// </summary>
        /// <param name="runner">The target dialogue runner.</param>
        public void StartDialogue(DialogueRunner runner)
        {
            if (runner == null) throw new ArgumentNullException(nameof(runner));
            if (this.storyAsset != null)
            {
                runner.StartDialogue(this.storyAsset, GetStartingBeatName());
            }
            else
            {
                runner.StartDialogue(GetStartingBeatName());
            }
        }
    }
}
