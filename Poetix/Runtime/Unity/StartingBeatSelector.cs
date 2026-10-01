using System;
using UnityEngine;
using Poetix.Core;

namespace Poetix
{
    /// <summary>
    /// Lightweight, non-intrusive component for resolving the starting beat of a dialogue interaction.
    /// Supports Inspector dropdown selection via <see cref="BeatPickerAttribute"/> and dynamic programmatic routing.
    /// </summary>
    [AddComponentMenu("Poetix/Dialogue/Starting Beat Selector")]
    public class StartingBeatSelector : MonoBehaviour, IStartingBeatProvider
    {
        [Header("Story Reference")]
        /// <summary>Optional reference to the dialogue asset. Populates the BeatPicker dropdown in the Inspector.</summary>
        [Tooltip("Optional reference to the DialogueAsset. Populates the BeatPicker dropdown in the Inspector.")]
        public DialogueAsset storyAsset;

        [Header("Starting Beat")]
        /// <summary>The human-readable name of the starting beat selected in the Inspector.</summary>
        [BeatPicker("storyAsset")]
        [Tooltip("The human-readable name of the starting beat selected in the Inspector.")]
        public string startingBeatName = "";

        /// <summary>
        /// Optional delegate hook for programmatic beat selection in Unity.
        /// Receives the active <see cref="DialogueRunner"/> and caller context.
        /// When set and returns a valid name, it overrides <see cref="startingBeatName"/>.
        /// </summary>
        public Func<DialogueRunner, object, string> DynamicBeatResolver { get; set; }

        /// <summary>
        /// Resolves the starting beat name. Checks the dynamic resolver first,
        /// falling back to the Inspector-selected starting beat name.
        /// </summary>
        /// <param name="runner">The active dialogue runner, if available.</param>
        /// <param name="context">Optional caller-supplied context.</param>
        /// <returns>The resolved beat name, or null/empty to auto-detect the root beat.</returns>
        public virtual string GetStartingBeatName(DialogueRunner runner = null, object context = null)
        {
            if (DynamicBeatResolver != null)
            {
                var dynamicBeat = DynamicBeatResolver.Invoke(runner, context);
                if (!string.IsNullOrEmpty(dynamicBeat))
                {
                    return dynamicBeat;
                }
            }

            return startingBeatName;
        }

        /// <summary>
        /// Implements <see cref="IStartingBeatProvider.GetStartingBeatName(object)"/>.
        /// </summary>
        /// <param name="context">Optional context or caller-supplied data.</param>
        /// <returns>The resolved starting beat name.</returns>
        string IStartingBeatProvider.GetStartingBeatName(object context)
        {
            if (context is DialogueRunner runner)
            {
                return GetStartingBeatName(runner, null);
            }
            return GetStartingBeatName(null, context);
        }

        /// <summary>
        /// Convenience helper to start dialogue on the given runner using this selector's resolved beat.
        /// </summary>
        /// <param name="runner">The target dialogue runner.</param>
        /// <param name="context">Optional caller context.</param>
        public void StartDialogue(DialogueRunner runner, object context = null)
        {
            if (runner == null) throw new ArgumentNullException(nameof(runner));
            runner.StartDialogue(GetStartingBeatName(runner, context));
        }
    }
}
