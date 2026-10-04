using System;
using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Poetix.Core;
using Poetix.UI;

namespace Poetix
{
    /// <summary>
    /// Drop-in, zero-code narrative trigger component supporting 2D triggers, 3D triggers,
    /// and interact hotkeys (E, Enter, Gamepad South). Enables designers to connect NPCs
    /// or trigger volumes to dialogue conversations in seconds.
    /// </summary>
    [AddComponentMenu("Poetix/Dialogue Trigger")]
    public class DialogueTrigger : MonoBehaviour
    {
        [Header("Story Narrative Asset")]
        [Tooltip("The compiled story asset containing dialogue graphs.")]
        [SerializeField] private DialogueAsset? storyAsset;

        [Header("Starting Beat")]
        [Tooltip("The name of the story beat where conversation should begin. Leave empty for root beat.")]
        [BeatPicker("storyAsset")]
        [SerializeField] private string startingBeatName = string.Empty;

        [Header("Target Runner (Optional)")]
        [Tooltip("Explicit DialogueRunner target. If null, DialogueRunner.Instance or scene search is used.")]
        [SerializeField] private DialogueRunner? targetRunner;

        [Header("Trigger Mode & Input")]
        [Tooltip("When true, conversation starts immediately upon entering the trigger. When false, player must press interact key.")]
        [SerializeField] private bool triggerOnEnter = false;

        [Tooltip("Primary keyboard key to interact when in range (default E).")]
        [SerializeField] private KeyCode interactKey = KeyCode.E;

        [Tooltip("Secondary keyboard key to interact when in range (default Return).")]
        [SerializeField] private KeyCode secondaryInteractKey = KeyCode.Return;

        [Tooltip("If true, Gamepad South button (A / Cross) triggers interaction when in range.")]
        [SerializeField] private bool allowGamepadInteract = true;

        [Tooltip("Optional tag filter for triggering colliders. If empty, any collider triggers the volume (typically 'Player').")]
        [SerializeField] private string requiredTag = "Player";

        [Header("Interaction Prompt")]
        [Tooltip("Optional prompt GameObject (e.g. '[E] Talk') toggled when player is in range.")]
        [SerializeField] private GameObject? interactionPrompt;

        [Tooltip("Proximity interaction radius visualized in Scene view gizmos.")]
        [SerializeField] private float interactionRadius = 2.0f;

        [Header("Inspector Events")]
        [Tooltip("Invoked when an eligible collider enters the trigger volume.")]
        [SerializeField] private UnityEvent onTriggerEnter = new();

        [Tooltip("Invoked when an eligible collider exits the trigger volume.")]
        [SerializeField] private UnityEvent onTriggerExit = new();

        [Tooltip("Invoked when dialogue conversation begins.")]
        [SerializeField] private UnityEvent onDialogueStart = new();

        [Tooltip("Invoked when dialogue conversation concludes.")]
        [SerializeField] private UnityEvent onDialogueEnd = new();

        private bool _isPlayerInRange;
        private DialogueRunner? _activeSubscribedRunner;

        /// <summary>Gets or sets the story asset assigned to this trigger.</summary>
        public DialogueAsset? StoryAsset { get => storyAsset; set => storyAsset = value; }

        /// <summary>Gets or sets the starting beat name.</summary>
        public string StartingBeatName { get => startingBeatName; set => startingBeatName = value; }

        /// <summary>Gets or sets the explicit target DialogueRunner.</summary>
        public DialogueRunner? TargetRunner { get => targetRunner; set => targetRunner = value; }

        /// <summary>Gets or sets whether entering the trigger volume immediately starts dialogue.</summary>
        public bool TriggerOnEnter { get => triggerOnEnter; set => triggerOnEnter = value; }

        /// <summary>Gets or sets the interaction prompt GameObject.</summary>
        public GameObject? InteractionPrompt { get => interactionPrompt; set => interactionPrompt = value; }

        /// <summary>Gets or sets the interaction radius.</summary>
        public float InteractionRadius { get => interactionRadius; set => interactionRadius = value; }

        /// <summary>Gets a value indicating whether an eligible player is currently inside the trigger volume.</summary>
        public bool IsPlayerInRange => _isPlayerInRange;

        /// <summary>UnityEvent raised when player enters the trigger volume.</summary>
        public UnityEvent OnTriggerEnterEvent => onTriggerEnter;

        /// <summary>UnityEvent raised when player exits the trigger volume.</summary>
        public UnityEvent OnTriggerExitEvent => onTriggerExit;

        /// <summary>UnityEvent raised when dialogue begins.</summary>
        public UnityEvent OnDialogueStartEvent => onDialogueStart;

        /// <summary>UnityEvent raised when dialogue concludes.</summary>
        public UnityEvent OnDialogueEndEvent => onDialogueEnd;

        private void Start()
        {
            if (interactionPrompt != null)
            {
                interactionPrompt.SetActive(false);
            }
        }

        private void Update()
        {
            if (triggerOnEnter || !_isPlayerInRange) return;

            var runner = ResolveRunner();
            if (runner != null && runner.IsDialogueActive) return;

            if (WasInteractPressed())
            {
                TriggerDialogue();
            }
        }

        /// <summary>
        /// External interaction handler (e.g. from player interact raycasts or UI button clicks).
        /// </summary>
        public void OnUse()
        {
            TriggerDialogue();
        }

        /// <summary>
        /// Initiates the dialogue conversation on the resolved DialogueRunner.
        /// </summary>
        public void TriggerDialogue()
        {
            if (storyAsset == null)
            {
                Debug.LogWarning($"[DialogueTrigger] Cannot start dialogue on '{gameObject.name}': No storyAsset assigned.", this);
                return;
            }

            var runner = ResolveRunner();
            if (runner == null)
            {
                Debug.LogWarning($"[DialogueTrigger] No DialogueRunner found in scene for trigger '{gameObject.name}'.", this);
                return;
            }

            if (interactionPrompt != null)
            {
                interactionPrompt.SetActive(false);
            }

            // Hook into runner completion event to fire onDialogueEnd
            if (_activeSubscribedRunner != null)
            {
                _activeSubscribedRunner.OnDialogueEnded -= HandleDialogueEnded;
            }
            _activeSubscribedRunner = runner;
            runner.OnDialogueEnded += HandleDialogueEnded;

            onDialogueStart?.Invoke();
            runner.StartDialogue(storyAsset, string.IsNullOrEmpty(startingBeatName) ? null : startingBeatName);
        }

        private void HandleDialogueEnded()
        {
            if (_activeSubscribedRunner != null)
            {
                _activeSubscribedRunner.OnDialogueEnded -= HandleDialogueEnded;
                _activeSubscribedRunner = null;
            }

            if (_isPlayerInRange && interactionPrompt != null && !triggerOnEnter)
            {
                interactionPrompt.SetActive(true);
            }

            onDialogueEnd?.Invoke();
        }

        private DialogueRunner? ResolveRunner()
        {
            if (targetRunner != null) return targetRunner;
            if (DialogueRunner.Instance != null) return DialogueRunner.Instance;

#if UNITY_2023_1_OR_NEWER
            return FindFirstObjectByType<DialogueRunner>();
#else
            return FindObjectOfType<DialogueRunner>();
#endif
        }

        private bool IsEligibleCollider(GameObject go)
        {
            if (string.IsNullOrEmpty(requiredTag)) return true;
            return go.CompareTag(requiredTag);
        }

        private bool WasInteractPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (allowGamepadInteract && Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame)
            {
                return true;
            }

            if (Keyboard.current != null)
            {
                if (interactKey == KeyCode.E && Keyboard.current.eKey.wasPressedThisFrame) return true;
                if (interactKey == KeyCode.Return && Keyboard.current.enterKey.wasPressedThisFrame) return true;
                if (interactKey == KeyCode.Space && Keyboard.current.spaceKey.wasPressedThisFrame) return true;

                if (secondaryInteractKey == KeyCode.Return && Keyboard.current.enterKey.wasPressedThisFrame) return true;
                if (secondaryInteractKey == KeyCode.E && Keyboard.current.eKey.wasPressedThisFrame) return true;
                if (secondaryInteractKey == KeyCode.Space && Keyboard.current.spaceKey.wasPressedThisFrame) return true;
            }
#endif
            try
            {
                if (Input.GetKeyDown(interactKey) || Input.GetKeyDown(secondaryInteractKey))
                {
                    return true;
                }
            }
            catch
            {
                // Legacy InputManager not enabled or throwing
            }

            return false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null || !IsEligibleCollider(other.gameObject)) return;
            _isPlayerInRange = true;
            if (interactionPrompt != null && !triggerOnEnter) interactionPrompt.SetActive(true);
            onTriggerEnter?.Invoke();
            if (triggerOnEnter) TriggerDialogue();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other == null || !IsEligibleCollider(other.gameObject)) return;
            _isPlayerInRange = false;
            if (interactionPrompt != null) interactionPrompt.SetActive(false);
            onTriggerExit?.Invoke();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null || !IsEligibleCollider(other.gameObject)) return;
            _isPlayerInRange = true;
            if (interactionPrompt != null && !triggerOnEnter) interactionPrompt.SetActive(true);
            onTriggerEnter?.Invoke();
            if (triggerOnEnter) TriggerDialogue();
        }

        private void OnTriggerExit(Collider other)
        {
            if (other == null || !IsEligibleCollider(other.gameObject)) return;
            _isPlayerInRange = false;
            if (interactionPrompt != null) interactionPrompt.SetActive(false);
            onTriggerExit?.Invoke();
        }

        private void OnDisable()
        {
            if (_activeSubscribedRunner != null)
            {
                _activeSubscribedRunner.OnDialogueEnded -= HandleDialogueEnded;
                _activeSubscribedRunner = null;
            }
            if (interactionPrompt != null)
            {
                interactionPrompt.SetActive(false);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, interactionRadius);
        }
    }
}
