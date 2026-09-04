using System;
using System.Collections.Generic;
using UnityEngine;
using DialogueSystem.Core;

namespace DialogueSystem.UI
{
    /// <summary>
    /// Abstract base class for any UI presentation component that renders dialogue lines and choices.
    /// Inherit from this class to build custom visual presentations (e.g. 3D speech bubbles, Visual Novel overlays, Canvas UI).
    /// </summary>
    public abstract class DialogueViewBase : MonoBehaviour
    {
        /// <summary>
        /// Called when dialogue begins.
        /// </summary>
        public virtual void OnDialogueStarted() { }

        /// <summary>
        /// Presents a spoken line of dialogue.
        /// </summary>
        /// <param name="line">The evaluated simulation line containing speaker, text, and condition results.</param>
        /// <param name="onContinue">Callback to advance to the next line or trigger choices.</param>
        public abstract void PresentLine(SimLine line, Action onContinue);

        /// <summary>
        /// Presents the player's available choices.
        /// </summary>
        /// <param name="choices">List of choices for the current beat.</param>
        /// <param name="onChoiceSelected">Callback invoked with the selected choice ID.</param>
        public abstract void PresentChoices(IReadOnlyList<SimChoice> choices, Action<string> onChoiceSelected);

        /// <summary>
        /// Called when the active conversation concludes.
        /// </summary>
        public virtual void OnDialogueEnded() { }
    }
}
