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
        [SerializeField] private StoryAsset? storyAsset;

        [Header("Starting Beat")]
        [Tooltip("The story beat where this conversation begins. Leave empty to start from the story's root beat.")]
        [BeatPicker("storyAsset")]
        [SerializeField] private string startingBeatName = string.Empty;

        [Header("Dialogue Manager (Optional)")]
        [Tooltip("The Dialogue Manager that plays this conversation. Leave empty to use the one in the scene (normally the Dialogue Box).")]
        [UnityEngine.Serialization.FormerlySerializedAs("targetRunner")]
        [SerializeField] private DialogueManager? targetManager;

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
        [UnityEngine.Serialization.FormerlySerializedAs("onDialogueStart")]
        [SerializeField] private UnityEvent onDialogueStarted = new();

        [Tooltip("Invoked when dialogue conversation concludes.")]
        [UnityEngine.Serialization.FormerlySerializedAs("onDialogueEnd")]
        [SerializeField] private UnityEvent onDialogueEnded = new();

        private bool _isPlayerInRange;
        private bool _hasCollider;
        private GameObject? _playerObject;
        private DialogueManager? _activeSubscribedRunner;
        private DialogueManager? _cachedRunner;

        /// <summary>Fired when an eligible collider enters the trigger volume.</summary>
        public event Action? OnTriggerEntered;

        /// <summary>Fired when an eligible collider exits the trigger volume.</summary>
        public event Action? OnTriggerExited;

        /// <summary>Fired when dialogue conversation begins.</summary>
        public event Action? OnDialogueStarted;

        /// <summary>Fired when dialogue conversation concludes.</summary>
        public event Action? OnDialogueEnded;

        /// <summary>Gets or sets the story asset assigned to this trigger.</summary>
        public StoryAsset? StoryAsset { get => storyAsset; set => storyAsset = value; }

        /// <summary>Gets or sets the starting beat name.</summary>
        public string StartingBeatName { get => startingBeatName; set => startingBeatName = value; }

        /// <summary>Gets or sets the explicit target DialogueManager.</summary>
        public DialogueManager? TargetManager { get => targetManager; set { targetManager = value; _cachedRunner = value; } }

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
        public UnityEvent OnDialogueStartedEvent => onDialogueStarted;

        /// <summary>UnityEvent raised when dialogue concludes.</summary>
        public UnityEvent OnDialogueEndedEvent => onDialogueEnded;

        private void Awake()
        {
            _hasCollider = GetComponent<Collider>() != null || GetComponent<Collider2D>() != null;
        }

        private void Start()
        {
            if (interactionPrompt != null)
            {
                interactionPrompt.SetActive(false);
            }
        }

        private void Update()
        {
            if (!_hasCollider)
            {
                if (_playerObject == null || !_playerObject.activeInHierarchy)
                {
                    try
                    {
                        _playerObject = !string.IsNullOrEmpty(requiredTag) ? GameObject.FindGameObjectWithTag(requiredTag) : null;
                    }
                    catch
                    {
                        // Tag might not exist in ProjectSettings
                    }
                }

                if (_playerObject != null)
                {
                    float dist = Vector3.Distance(transform.position, _playerObject.transform.position);
                    bool inRange = dist <= interactionRadius;

                    if (inRange && !_isPlayerInRange)
                    {
                        _isPlayerInRange = true;
                        if (interactionPrompt != null && !triggerOnEnter) interactionPrompt.SetActive(true);
                        onTriggerEnter?.Invoke();
                        OnTriggerEntered?.Invoke();
                        if (triggerOnEnter)
                        {
                            var r = ResolveRunner();
                            if (r == null || !r.IsDialogueActive)
                            {
                                TriggerDialogue();
                            }
                        }
                    }
                    else if (!inRange && _isPlayerInRange)
                    {
                        _isPlayerInRange = false;
                        if (interactionPrompt != null) interactionPrompt.SetActive(false);
                        onTriggerExit?.Invoke();
                        OnTriggerExited?.Invoke();
                    }
                }
                else if (_isPlayerInRange)
                {
                    _isPlayerInRange = false;
                    if (interactionPrompt != null) interactionPrompt.SetActive(false);
                    onTriggerExit?.Invoke();
                    OnTriggerExited?.Invoke();
                }
            }

            if (triggerOnEnter || !_isPlayerInRange || DeveloperDebugHUD.IsEditingTextField) return;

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
            var runner = ResolveRunner();
            if (runner != null && runner.IsDialogueActive) return;
            TriggerDialogue();
        }

        /// <summary>
        /// Initiates the dialogue conversation on the resolved DialogueManager.
        /// </summary>
        public void TriggerDialogue()
        {
            var runner = ResolveRunner();
            if (runner == null)
            {
                Debug.LogWarning($"[DialogueTrigger] No DialogueManager found in scene for trigger '{gameObject.name}'.", this);
                return;
            }

            var assetToUse = storyAsset != null ? storyAsset : runner.storyAsset;
            if (assetToUse == null)
            {
                Debug.LogWarning($"[DialogueTrigger] Cannot start dialogue on '{gameObject.name}': No story assigned on the trigger or the Dialogue Manager.", this);
                return;
            }

            if (interactionPrompt != null)
            {
                interactionPrompt.SetActive(false);
            }

            // Hook into the manager's completion event to fire onDialogueEnded
            if (_activeSubscribedRunner != null)
            {
                _activeSubscribedRunner.OnDialogueEnded -= HandleDialogueEnded;
            }
            _activeSubscribedRunner = runner;
            runner.OnDialogueEnded += HandleDialogueEnded;

            onDialogueStarted?.Invoke();
            OnDialogueStarted?.Invoke();

            if (storyAsset != null)
            {
                runner.StartDialogue(storyAsset, string.IsNullOrEmpty(startingBeatName) ? null : startingBeatName);
            }
            else
            {
                runner.StartDialogue(string.IsNullOrEmpty(startingBeatName) ? null : startingBeatName);
            }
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

            onDialogueEnded?.Invoke();
            OnDialogueEnded?.Invoke();
        }

        private DialogueManager? ResolveRunner()
        {
            // Resolve() follows the Dialogue Manager kept between scenes when the referenced one was replaced.
            if (targetManager != null)
            {
                var resolvedTarget = DialogueManager.Resolve(targetManager);
                if (resolvedTarget != null) return resolvedTarget;
            }
            if (_cachedRunner != null)
            {
                _cachedRunner = DialogueManager.Resolve(_cachedRunner);
                if (_cachedRunner != null) return _cachedRunner;
            }
            if (DialogueManager.Instance != null)
            {
                _cachedRunner = DialogueManager.Instance;
                return _cachedRunner;
            }

#if UNITY_2023_1_OR_NEWER
            _cachedRunner = FindAnyObjectByType<DialogueManager>();
#else
            _cachedRunner = FindObjectOfType<DialogueManager>();
#endif
            return _cachedRunner;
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
                if (IsKeyPressed(interactKey) || IsKeyPressed(secondaryInteractKey))
                {
                    return true;
                }
            }
#endif
            try
            {
                if (Input.GetKeyDown(interactKey) || Input.GetKeyDown(secondaryInteractKey))
                {
                    return true;
                }

                // Gamepad South (A / Cross) on the legacy Input Manager
                if (allowGamepadInteract && Input.GetKeyDown(KeyCode.JoystickButton0))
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

#if ENABLE_INPUT_SYSTEM
        private static bool IsKeyPressed(KeyCode keyCode)
        {
            if (Keyboard.current == null) return false;
            return keyCode switch
            {
                KeyCode.E => Keyboard.current.eKey.wasPressedThisFrame,
                KeyCode.Return => Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame,
                KeyCode.Space => Keyboard.current.spaceKey.wasPressedThisFrame,
                KeyCode.F => Keyboard.current.fKey.wasPressedThisFrame,
                KeyCode.C => Keyboard.current.cKey.wasPressedThisFrame,
                KeyCode.X => Keyboard.current.xKey.wasPressedThisFrame,
                KeyCode.Z => Keyboard.current.zKey.wasPressedThisFrame,
                KeyCode.Q => Keyboard.current.qKey.wasPressedThisFrame,
                KeyCode.Tab => Keyboard.current.tabKey.wasPressedThisFrame,
                _ => TryCheckKeyByName(keyCode)
            };
        }

        private static bool TryCheckKeyByName(KeyCode keyCode)
        {
            if (Keyboard.current == null) return false;
            try
            {
                if (Enum.TryParse<Key>(keyCode.ToString(), true, out var key))
                {
                    return Keyboard.current[key].wasPressedThisFrame;
                }
            }
            catch
            {
                // Key name does not directly map to InputSystem.Key
            }
            return false;
        }
#endif

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null || !IsEligibleCollider(other.gameObject)) return;
            _isPlayerInRange = true;
            if (interactionPrompt != null && !triggerOnEnter) interactionPrompt.SetActive(true);
            onTriggerEnter?.Invoke();
            OnTriggerEntered?.Invoke();
            if (triggerOnEnter)
            {
                var runner = ResolveRunner();
                if (runner == null || !runner.IsDialogueActive)
                {
                    TriggerDialogue();
                }
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other == null || !IsEligibleCollider(other.gameObject)) return;
            _isPlayerInRange = false;
            if (interactionPrompt != null) interactionPrompt.SetActive(false);
            onTriggerExit?.Invoke();
            OnTriggerExited?.Invoke();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null || !IsEligibleCollider(other.gameObject)) return;
            _isPlayerInRange = true;
            if (interactionPrompt != null && !triggerOnEnter) interactionPrompt.SetActive(true);
            onTriggerEnter?.Invoke();
            OnTriggerEntered?.Invoke();
            if (triggerOnEnter)
            {
                var runner = ResolveRunner();
                if (runner == null || !runner.IsDialogueActive)
                {
                    TriggerDialogue();
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other == null || !IsEligibleCollider(other.gameObject)) return;
            _isPlayerInRange = false;
            if (interactionPrompt != null) interactionPrompt.SetActive(false);
            onTriggerExit?.Invoke();
            OnTriggerExited?.Invoke();
        }

        private void OnDisable()
        {
            _isPlayerInRange = false;
            _playerObject = null;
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
