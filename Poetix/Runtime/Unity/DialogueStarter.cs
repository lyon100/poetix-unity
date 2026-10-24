using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PoetixSDK
{
    /// <summary>
    /// Remembers which story and beat an object (an NPC, a doorway, a sign) starts, and starts it: when game code or a
    /// UnityEvent calls <see cref="Play"/>, when the player walks into the object's trigger collider, or when the player
    /// presses the interact key while in range. Games with their own interaction system use <see cref="StartMode.Manually"/>
    /// and call <see cref="Play"/> from it.
    /// </summary>
    [AddComponentMenu("Poetix/Dialogue Starter")]
    public class DialogueStarter : MonoBehaviour
    {
        /// <summary>What starts the conversation.</summary>
        public enum StartMode
        {
            /// <summary>Only <see cref="Play"/> starts it, called from game code, a UnityEvent, a UI button or a Timeline signal.</summary>
            [InspectorName("Manually (call Play)")] Manually,

            /// <summary>The player walking into this object's trigger collider starts it.</summary>
            [InspectorName("When the player enters")] WhenPlayerEnters,

            /// <summary>The interact key, pressed while the player is inside this object's trigger collider, starts it.</summary>
            [InspectorName("Interact key in range")] InteractKeyInRange,
        }

        /// <summary>The keyboard keys <see cref="StartMode.InteractKeyInRange"/> can use.</summary>
        public enum InteractKey
        {
            E,
            F,
            Enter,
            Space,
        }

        [Tooltip("The story this object starts. Leave empty to use the Dialogue Manager's story.")]
        [SerializeField] private StoryAsset? storyAsset;

        [Tooltip("The story beat where this conversation begins. Leave empty to start from the story's root beat.")]
        [BeatPicker("storyAsset")]
        [SerializeField] private string startingBeatName = string.Empty;

        [Tooltip("What starts the conversation: your own code or events calling Play(), the player walking in, or the interact key while the player is in range.")]
        [SerializeField] private StartMode startOn = StartMode.InteractKeyInRange;

        [Tooltip("Start the conversation only the first time. Play() does nothing afterwards until HasPlayed is set back to false.")]
        [SerializeField] private bool playOnce;

        [Tooltip("The key that starts the conversation while the player is in range.")]
        [SerializeField] private InteractKey interactKey = InteractKey.E;

        [Tooltip("Gamepad A (Cross) also starts the conversation while the player is in range.")]
        [SerializeField] private bool interactWithGamepad = true;

#if ENABLE_INPUT_SYSTEM
        [Tooltip("Optional Input System action that replaces the interact key and gamepad button above.")]
        [SerializeField] private InputActionReference? interactAction;
#endif

        [Tooltip("Only colliders on objects with this tag (or whose Rigidbody's object has it) count as the player. Leave empty to accept any collider.")]
        [SerializeField] private string playerTag = "Player";

        [Tooltip("Optional object (e.g. a floating '[E] Talk' label) shown while the player is in range and the conversation can start.")]
        [SerializeField] private GameObject? interactionPrompt;

        [Tooltip("The Dialogue Manager that plays this conversation. Leave empty to use the one in the scene (normally the Dialogue Box).")]
        [SerializeField] private DialogueManager? targetManager;

        [Tooltip("Invoked when the player comes into range.")]
        [SerializeField] private UnityEvent onPlayerEntered = new();

        [Tooltip("Invoked when the player leaves the range.")]
        [SerializeField] private UnityEvent onPlayerExited = new();

        [Tooltip("Invoked when this object's conversation begins.")]
        [SerializeField] private UnityEvent onDialogueStarted = new();

        [Tooltip("Invoked when this object's conversation ends.")]
        [SerializeField] private UnityEvent onDialogueEnded = new();

        // Starters using the interact key whose player is in range. One press starts only the nearest of them.
        private static readonly List<DialogueStarter> s_inRange = new();
        private static int s_pressFrame = -1;
        private static DialogueStarter? s_pressWinner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomainReload()
        {
            s_inRange.Clear();
            s_pressFrame = -1;
            s_pressWinner = null;
        }

        // A player with several colliders (body and feet) is in range until the last one leaves.
        private readonly List<Component> _playerColliders = new();
        private DialogueManager? _subscribedManager;
        private DialogueManager? _cachedManager;
        private bool _hasPlayed;

        /// <summary>Fired when the player comes into range.</summary>
        public event Action? OnPlayerEntered;

        /// <summary>Fired when the player leaves the range.</summary>
        public event Action? OnPlayerExited;

        /// <summary>Fired when this object's conversation begins.</summary>
        public event Action? OnDialogueStarted;

        /// <summary>Fired when this object's conversation ends.</summary>
        public event Action? OnDialogueEnded;

        /// <summary>Gets or sets the story this object starts. Null uses the Dialogue Manager's story.</summary>
        public StoryAsset? StoryAsset { get => storyAsset; set => storyAsset = value; }

        /// <summary>Gets or sets the starting beat name. Empty starts from the story's root beat.</summary>
        public string StartingBeatName { get => startingBeatName; set => startingBeatName = value; }

        /// <summary>Gets or sets what starts the conversation.</summary>
        public StartMode StartOn
        {
            get => startOn;
            set { startOn = value; RefreshRangeState(); }
        }

        /// <summary>Gets or sets whether the conversation only starts the first time.</summary>
        public bool PlayOnce { get => playOnce; set { playOnce = value; RefreshPrompt(); } }

        /// <summary>
        /// Gets or sets whether the conversation has started at least once. With <see cref="PlayOnce"/>, set it back to
        /// false to allow another play (for example when loading a save made before it played).
        /// </summary>
        public bool HasPlayed { get => _hasPlayed; set { _hasPlayed = value; RefreshPrompt(); } }

        /// <summary>Gets or sets the explicit Dialogue Manager. Null uses the one in the scene.</summary>
        public DialogueManager? TargetManager { get => targetManager; set { targetManager = value; _cachedManager = value; } }

        /// <summary>Gets or sets the prompt object shown while the player is in range.</summary>
        public GameObject? InteractionPrompt { get => interactionPrompt; set { interactionPrompt = value; RefreshPrompt(); } }

        /// <summary>True while the player is inside this object's trigger collider. Always false in <see cref="StartMode.Manually"/>.</summary>
        public bool IsPlayerInRange => _playerColliders.Count > 0;

        /// <summary>UnityEvent raised when the player comes into range.</summary>
        public UnityEvent OnPlayerEnteredEvent => onPlayerEntered;

        /// <summary>UnityEvent raised when the player leaves the range.</summary>
        public UnityEvent OnPlayerExitedEvent => onPlayerExited;

        /// <summary>UnityEvent raised when this object's conversation begins.</summary>
        public UnityEvent OnDialogueStartedEvent => onDialogueStarted;

        /// <summary>UnityEvent raised when this object's conversation ends.</summary>
        public UnityEvent OnDialogueEndedEvent => onDialogueEnded;

        private bool CanPlay => !(playOnce && _hasPlayed);

        private void Awake()
        {
#if ENABLE_INPUT_SYSTEM
            DialogueKeys.Enable(interactAction);
#endif
        }

        private void OnEnable()
        {
            // The prompt hides while any conversation is open, not only this object's.
            DialogueState.Started += RefreshPrompt;
            DialogueState.Ended += RefreshPrompt;
        }

        private void Start()
        {
            RefreshPrompt();
        }

        private void Update()
        {
            if (_playerColliders.Count == 0) return;

            // Disabled or destroyed colliders never report leaving.
            if (_playerColliders.RemoveAll(c => !IsLive(c)) > 0 && _playerColliders.Count == 0)
            {
                HandlePlayerExited();
                return;
            }

            if (startOn != StartMode.InteractKeyInRange || !CanPlay || DialogueState.IsActive || DialogueInput.IsBlocked) return;
            if (WasInteractPressed() && ReferenceEquals(PressWinner(), this))
            {
                Play();
            }
        }

        /// <summary>
        /// Starts this object's conversation. Does nothing while any conversation is playing, or when
        /// <see cref="PlayOnce"/> is on and it already played. Call it from your own interaction code, a UnityEvent, a UI
        /// button or a Timeline signal.
        /// </summary>
        public void Play() => TryPlay();

        /// <summary>Same as <see cref="Play"/>, and returns whether the conversation started.</summary>
        public bool TryPlay()
        {
            if (!CanPlay) return false;

            var manager = ResolveManager();
            if (manager == null)
            {
                Debug.LogWarning($"[DialogueStarter] No Dialogue Manager found for '{gameObject.name}'. Add a Dialogue Box to the scene (GameObject > Poetix > Dialogue Box).", this);
                return false;
            }
            if (manager.IsDialogueActive) return false;

            var story = storyAsset != null ? storyAsset : manager.storyAsset;
            if (story == null)
            {
                Debug.LogWarning($"[DialogueStarter] Cannot start dialogue on '{gameObject.name}': no story assigned on the Dialogue Starter or the Dialogue Manager.", this);
                return false;
            }

            // Subscribed before starting: a conversation with nothing to show can end before StartDialogue returns.
            Unsubscribe();
            _subscribedManager = manager;
            manager.OnDialogueEnded += HandleDialogueEnded;

            _hasPlayed = true;
            RefreshPrompt();
            onDialogueStarted?.Invoke();
            OnDialogueStarted?.Invoke();

            string? beat = string.IsNullOrEmpty(startingBeatName) ? null : startingBeatName;
            if (storyAsset != null) manager.StartDialogue(storyAsset, beat);
            else manager.StartDialogue(beat);
            return true;
        }

        private void HandleDialogueEnded()
        {
            Unsubscribe();
            RefreshPrompt();
            onDialogueEnded?.Invoke();
            OnDialogueEnded?.Invoke();
        }

        private void Unsubscribe()
        {
            if (_subscribedManager == null) return;
            _subscribedManager.OnDialogueEnded -= HandleDialogueEnded;
            _subscribedManager = null;
        }

        private DialogueManager? ResolveManager()
        {
            // Resolve() follows the Dialogue Manager kept between scenes when the referenced one was replaced.
            if (targetManager != null)
            {
                var resolvedTarget = DialogueManager.Resolve(targetManager);
                if (resolvedTarget != null) return resolvedTarget;
            }
            if (_cachedManager != null)
            {
                _cachedManager = DialogueManager.Resolve(_cachedManager);
                if (_cachedManager != null) return _cachedManager;
            }
            if (DialogueManager.Instance != null)
            {
                _cachedManager = DialogueManager.Instance;
                return _cachedManager;
            }

#if UNITY_2023_1_OR_NEWER
            _cachedManager = FindAnyObjectByType<DialogueManager>();
#else
            _cachedManager = FindObjectOfType<DialogueManager>();
#endif
            return _cachedManager;
        }

        private bool WasInteractPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var action = DialogueKeys.ActionOf(interactAction);
            if (action != null) return action.WasPressedThisFrame();
#endif
            return DialogueKeys.WasPressed(ToDialogueKey(interactKey)) ||
                   (interactWithGamepad && DialogueKeys.WasPressed(DialogueKey.GamepadSouth));
        }

        private static DialogueKey ToDialogueKey(InteractKey key)
        {
            switch (key)
            {
                case InteractKey.F: return DialogueKey.F;
                case InteractKey.Enter: return DialogueKey.Enter;
                case InteractKey.Space: return DialogueKey.Space;
                default: return DialogueKey.E;
            }
        }

        // The in-range starter nearest its player that responds to this frame's press, worked out once per frame.
        private static DialogueStarter? PressWinner()
        {
            if (s_pressFrame == Time.frameCount) return s_pressWinner;
            s_pressFrame = Time.frameCount;
            s_pressWinner = null;
            float best = float.MaxValue;
            foreach (var starter in s_inRange)
            {
                if (starter == null || !starter.CanPlay || !starter.WasInteractPressed()) continue;
                float distance = starter.DistanceToPlayer();
                if (distance < best)
                {
                    best = distance;
                    s_pressWinner = starter;
                }
            }
            return s_pressWinner;
        }

        private float DistanceToPlayer()
        {
            return _playerColliders.Count > 0
                ? Vector3.Distance(transform.position, _playerColliders[0].transform.position)
                : float.MaxValue;
        }

        private void HandlePlayerEntered(Component collider)
        {
            if (startOn == StartMode.Manually || _playerColliders.Contains(collider)) return;
            _playerColliders.Add(collider);
            if (_playerColliders.Count > 1) return;

            if (startOn == StartMode.InteractKeyInRange && !s_inRange.Contains(this)) s_inRange.Add(this);
            RefreshPrompt();
            onPlayerEntered?.Invoke();
            OnPlayerEntered?.Invoke();

            if (startOn == StartMode.WhenPlayerEnters) Play();
        }

        private void HandlePlayerLeft(Component collider)
        {
            if (!_playerColliders.Remove(collider) || _playerColliders.Count > 0) return;
            HandlePlayerExited();
        }

        private void HandlePlayerExited()
        {
            s_inRange.Remove(this);
            RefreshPrompt();
            onPlayerExited?.Invoke();
            OnPlayerExited?.Invoke();
        }

        // Called when the start mode changes at runtime: drops the player when switching to Manually.
        private void RefreshRangeState()
        {
            if (startOn == StartMode.InteractKeyInRange && IsPlayerInRange)
            {
                if (!s_inRange.Contains(this)) s_inRange.Add(this);
            }
            else
            {
                s_inRange.Remove(this);
            }

            if (startOn == StartMode.Manually && IsPlayerInRange)
            {
                _playerColliders.Clear();
                HandlePlayerExited();
                return;
            }
            RefreshPrompt();
        }

        private void RefreshPrompt()
        {
            if (interactionPrompt == null) return;
            bool show = startOn == StartMode.InteractKeyInRange && IsPlayerInRange && CanPlay && !DialogueState.IsActive;
            if (interactionPrompt.activeSelf != show) interactionPrompt.SetActive(show);
        }

        private bool IsPlayer(GameObject colliderObject, Component? body)
        {
            if (string.IsNullOrEmpty(playerTag)) return true;
            return colliderObject.CompareTag(playerTag) || (body != null && body.gameObject.CompareTag(playerTag));
        }

        private static bool IsLive(Component collider)
        {
            if (collider == null || !collider.gameObject.activeInHierarchy) return false;
            if (collider is Collider collider3D) return collider3D.enabled;
            return collider is Collider2D collider2D && collider2D.enabled;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other != null && IsPlayer(other.gameObject, other.attachedRigidbody)) HandlePlayerEntered(other);
        }

        private void OnTriggerExit(Collider other)
        {
            if (other != null) HandlePlayerLeft(other);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other != null && IsPlayer(other.gameObject, other.attachedRigidbody)) HandlePlayerEntered(other);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other != null) HandlePlayerLeft(other);
        }

        private void OnDisable()
        {
            DialogueState.Started -= RefreshPrompt;
            DialogueState.Ended -= RefreshPrompt;
            bool wasInRange = IsPlayerInRange;
            _playerColliders.Clear();
            s_inRange.Remove(this);
            Unsubscribe();
            if (interactionPrompt != null) interactionPrompt.SetActive(false);
            if (wasInRange)
            {
                onPlayerExited?.Invoke();
                OnPlayerExited?.Invoke();
            }
        }
    }
}
