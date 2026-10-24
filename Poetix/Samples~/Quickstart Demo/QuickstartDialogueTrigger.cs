using UnityEngine;
using PoetixSDK;
using PoetixSDK.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PoetixSDK.Samples.Quickstart
{
    /// <summary>
    /// Demonstrates how to start a dialogue conversation in response to player interaction.
    /// Press [E] or [Space] when inside the trigger collider to talk.
    /// </summary>
    public class QuickstartDialogueTrigger : MonoBehaviour
    {
        [Header("Story Narrative Asset")]
        [Tooltip("The .poetix asset containing dialogue beats, characters, and variables.")]
        [SerializeField] private StoryAsset storyAsset;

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
            if (!_isPlayerInRange || DialogueInput.IsTypingInTextField) return;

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
        /// Initiates the dialogue through the active DialogueBox view.
        /// </summary>
        public void TriggerDialogue()
        {
            if (DialogueBox.Instance == null)
            {
                Debug.LogWarning("[QuickstartDialogueTrigger] No DialogueBox found in scene. Ensure a dialogue Canvas is present.");
                return;
            }

            if (storyAsset == null)
            {
                Debug.LogWarning("[QuickstartDialogueTrigger] No StoryAsset assigned. Please assign quickstart_adventure.poetix in the Inspector.");
                return;
            }

            if (speakerPortrait != null) DialogueBox.Instance.SetPortrait(speakerPortrait);
            Poetix.Play(storyAsset, startingBeat);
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
