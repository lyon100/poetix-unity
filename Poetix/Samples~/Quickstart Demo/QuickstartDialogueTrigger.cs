using UnityEngine;
using Poetix;
using Poetix.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Poetix.Samples.Quickstart
{
    /// <summary>
    /// Demonstrates how to start a dialogue conversation in response to player interaction.
    /// Press [E] or [Space] when inside the trigger collider to talk.
    /// </summary>
    public class QuickstartDialogueTrigger : MonoBehaviour
    {
        [Header("Story Narrative Asset")]
        [Tooltip("The .story asset containing dialogue beats, characters, and variables.")]
        [SerializeField] private DialogueAsset storyAsset;

        [Header("Dialogue Beat")]
        [Tooltip("The name of the story beat where conversation should begin.")]
        [SerializeField, BeatPicker("storyAsset")]
        private string startingBeat = "Elder - Welcome";

        [Header("Speaker Portrait (Optional)")]
        [Tooltip("Optional 2D portrait sprite displayed in the dialogue window.")]
        [SerializeField] private Sprite speakerPortrait;

        private bool _isPlayerInRange;

        private void Update()
        {
            if (!_isPlayerInRange || DeveloperDebugHUD.IsEditingTextField) return;

            bool interactPressed = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
            {
                interactPressed = true;
            }
#else
            try
            {
                interactPressed = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space);
            }
            catch (System.InvalidOperationException)
            {
            }
#endif
            if (interactPressed)
            {
                TriggerDialogue();
            }
        }

        /// <summary>
        /// Initiates the dialogue through the active StandardDialogueUI view.
        /// </summary>
        public void TriggerDialogue()
        {
            if (StandardDialogueUI.Instance == null)
            {
                Debug.LogWarning("[QuickstartDialogueTrigger] No StandardDialogueUI found in scene. Ensure a dialogue Canvas is present.");
                return;
            }

            if (storyAsset == null)
            {
                Debug.LogWarning("[QuickstartDialogueTrigger] No DialogueAsset assigned. Please assign quickstart_adventure.story in the Inspector.");
                return;
            }

            StandardDialogueUI.Instance.StartConversation(storyAsset, startingBeat, speakerPortrait);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            _isPlayerInRange = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            _isPlayerInRange = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            _isPlayerInRange = true;
        }

        private void OnTriggerExit(Collider other)
        {
            _isPlayerInRange = false;
        }
    }
}
