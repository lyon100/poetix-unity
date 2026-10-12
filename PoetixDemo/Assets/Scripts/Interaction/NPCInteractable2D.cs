using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Poetix;
using Poetix.UI;
using PoetixDemo.Gameplay;
using PoetixDemo.UI;

namespace PoetixDemo.Interaction
{
    /// <summary>
    /// Drop-in 2D NPC interaction trigger that displays a floating prompt and launches dialogue.
    /// Supports both Unity New Input System and Legacy Input.
    /// </summary>
    public class NPCInteractable2D : MonoBehaviour
    {
        [Header("Dialogue Configuration")]
        [Tooltip("The .story asset containing this NPC's dialogue.")]
        [SerializeField] private DialogueAsset storyAsset;

        [Tooltip("The human-readable starting beat name. Leave empty to use the root beat.")]
        [BeatPicker("storyAsset")]
        [UnityEngine.Serialization.FormerlySerializedAs("startingBeatId")]
        [SerializeField] private string startingBeatName;

        [System.Serializable]
        public struct EmotionPortrait
        {
            [Tooltip("Emotion identifier, e.g. 'happy', 'angry', 'surprised', 'sad'.")]
            public string emotion;
            [Tooltip("Sprite portrait representing this emotional state.")]
            public Sprite portrait;
        }

        [Header("NPC Visuals & Details")]
        [SerializeField] private string npcName = "NPC";
        [SerializeField] private Sprite portraitSprite;
        [SerializeField] private List<EmotionPortrait> emotionPortraits = new();

        public string StartingBeatName => startingBeatName;
        public Sprite PortraitSprite => portraitSprite;
        public string NpcName => npcName;
        public IReadOnlyList<EmotionPortrait> EmotionPortraits => emotionPortraits;

        /// <summary>
        /// Resolves a portrait sprite corresponding to the specified emotion name,
        /// falling back to the default portraitSprite if not found.
        /// </summary>
        public Sprite GetPortraitForEmotion(string emotion)
        {
            if (string.IsNullOrWhiteSpace(emotion)) return portraitSprite;
            foreach (var ep in emotionPortraits)
            {
                if (string.Equals(ep.emotion, emotion, StringComparison.OrdinalIgnoreCase) && ep.portrait != null)
                {
                    return ep.portrait;
                }
            }
            return portraitSprite;
        }

        [Header("Interaction Settings")]
        [SerializeField] private float interactionRadius = 2.2f;
        [SerializeField] private FloatingPrompt2D floatingPrompt;

        private bool _isPlayerInRange;

        private void Awake()
        {
            if (floatingPrompt == null)
            {
                floatingPrompt = GetComponentInChildren<FloatingPrompt2D>(true);
            }
            EnsureStoryAssetAssigned();
        }

        private void EnsureStoryAssetAssigned()
        {
            if (storyAsset == null)
            {
                var runner = UnityEngine.Object.FindFirstObjectByType<DialogueRunner>();
                if (runner != null && runner.storyAsset != null)
                {
                    storyAsset = runner.storyAsset;
                }
            }
        }

        private void OnEnable()
        {
            StandardDialogueUI.OnAnyDialogueClosed += HandleDialogueClosed;
        }

        private void OnDisable()
        {
            StandardDialogueUI.OnAnyDialogueClosed -= HandleDialogueClosed;
        }

        private void HandleDialogueClosed()
        {
            if (floatingPrompt != null && _isPlayerInRange)
            {
                floatingPrompt.SetVisible(true);
            }
        }

        private void Update()
        {
            if (PlayerController2D.Instance == null) return;

            float distance = Vector2.Distance(transform.position, PlayerController2D.Instance.transform.position);
            bool inRange = distance <= interactionRadius;

            if (inRange != _isPlayerInRange)
            {
                _isPlayerInRange = inRange;
                if (floatingPrompt != null)
                {
                    floatingPrompt.SetVisible(_isPlayerInRange && !StandardDialogueUI.IsDialogueOpen && !DeveloperDebugHUD.IsEditingTextField);
                }
            }

            // Check interact key
            bool interactPressed = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                interactPressed = kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
            }
#else
            interactPressed = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return);
#endif

            // If player is in range and presses E, trigger dialogue
            if (_isPlayerInRange && !StandardDialogueUI.IsDialogueOpen && !DeveloperDebugHUD.IsEditingTextField && interactPressed)
            {
                Interact();
            }
        }

        public void Interact()
        {
            EnsureStoryAssetAssigned();

            if (storyAsset == null)
            {
                Debug.LogWarning($"[NPCInteractable2D] No StoryAsset assigned to '{gameObject.name}'.", this);
                return;
            }

            if (floatingPrompt != null) floatingPrompt.SetVisible(false);

            if (StandardDialogueUI.Instance != null)
            {
                StandardDialogueUI.Instance.StartConversation(storyAsset, startingBeatName, portraitSprite);
            }
            else
            {
                Debug.LogWarning($"[NPCInteractable2D] No StandardDialogueUI instance found in scene for '{gameObject.name}'.", this);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, interactionRadius);
        }
    }
}
