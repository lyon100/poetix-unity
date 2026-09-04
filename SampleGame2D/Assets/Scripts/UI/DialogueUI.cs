using UnityEngine;
using DialogueSystem.UI;

namespace SampleGame2D.UI
{
    /// <summary>
    /// SampleGame2D integration wrapper for the package's <see cref="StandardDialogueUI"/>.
    /// Preserves Unity scene/prefab serialization while delegating core presentation logic to the package.
    /// </summary>
    public class DialogueUI : StandardDialogueUI
    {
        public static new DialogueUI? Instance => StandardDialogueUI.Instance as DialogueUI;
        public static new bool IsDialogueOpen => StandardDialogueUI.IsDialogueOpen;
    }
}
