using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif
using DialogueSystem;
using DialogueSystem.Core;
using SampleGame2D.Audio;
using SampleGame2D.Gameplay;

namespace SampleGame2D.UI
{
    /// <summary>
    /// Complete uGUI Dialogue Window managing typewriter text effect, character portraits, and choice selection.
    /// Supports both mouse clicks and keyboard (1/2/3 keys, Space, E, Enter).
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        [Header("Dialogue Runner Reference")]
        [SerializeField] private DialogueRunner dialogueRunner;

        [Header("UI Canvas Components")]
        [SerializeField] private GameObject dialoguePanel;
        [SerializeField] private TMP_Text speakerNameText;
        [SerializeField] private TMP_Text dialogueBodyText;
        [SerializeField] private Image portraitImage;
        [SerializeField] private GameObject continueIndicator;

        [Header("Choice Container")]
        [SerializeField] private Transform choicesContainer;
        [SerializeField] private GameObject choiceButtonPrefab;

        [Header("Typewriter Settings")]
        [SerializeField] private float typingSpeed = 0.025f;
        [SerializeField] private bool useTypewriter = true;
        [SerializeField] private bool playTypewriterAudio = true;
        [SerializeField] private int blipCharacterFrequency = 2;

        [Header("Developer & Debug Settings")]
        public bool showLockedChoicesInDebug = true;

        private Coroutine _typingCoroutine;
        private string _targetText = "";
        private bool _isTyping;
        private SimLine _currentLine;
        private readonly List<GameObject> _activeChoiceButtons = new();
        private readonly List<string> _activeChoiceIds = new();

        public static DialogueUI Instance { get; private set; }
        public static bool IsDialogueOpen => Instance != null && Instance._isDialogueActive;

        private bool _isDialogueActive;

        public event Action OnDialogueOpened;
        public event Action OnDialogueClosed;

        private void Awake()
        {
            Instance = this;
            if (dialoguePanel != null) dialoguePanel.SetActive(false);

            EnsureValidEventSystem();
        }

        private void EnsureValidEventSystem()
        {
            var eventSystem = FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (eventSystem != null)
            {
#if ENABLE_INPUT_SYSTEM
                var standalone = eventSystem.GetComponent<UnityEngine.EventSystems.StandaloneInputModule>();
                if (standalone != null)
                {
                    DestroyImmediate(standalone);
                }
                if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
                {
                    eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
                }
#endif
            }
        }

        private void Start()
        {
            if (dialogueRunner != null)
            {
                dialogueRunner.showDebugUI = false;
                dialogueRunner.OnLineReady += HandleLineReady;
                dialogueRunner.OnDialogueEnded += HandleDialogueEnded;
                dialogueRunner.RegisterCommandHandler("emotion", HandleEmotionCommand);
                dialogueRunner.RegisterCommandHandler("portrait", HandleEmotionCommand);
                dialogueRunner.RegisterCommandHandler("sfx", HandleSfxCommand);
                dialogueRunner.RegisterCommandHandler("toast", HandleToastCommand);
            }
        }

        private void OnDestroy()
        {
            if (dialogueRunner != null)
            {
                dialogueRunner.OnLineReady -= HandleLineReady;
                dialogueRunner.OnDialogueEnded -= HandleDialogueEnded;
                dialogueRunner.UnregisterCommandHandler("emotion");
                dialogueRunner.UnregisterCommandHandler("portrait");
                dialogueRunner.UnregisterCommandHandler("sfx");
                dialogueRunner.UnregisterCommandHandler("toast");
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandleEmotionCommand(string[] args)
        {
            if (args != null && args.Length > 0)
            {
                SetEmotion(args[0]);
            }
        }

        private void HandleSfxCommand(string[] args)
        {
            if (args == null || args.Length == 0) return;
            string sfx = args[0].ToLowerInvariant();
            switch (sfx)
            {
                case "gold":
                case "coin":
                    AudioSFXManager.PlayGoldChange();
                    break;
                case "item":
                case "reward":
                    AudioSFXManager.PlayItemReceived();
                    break;
                case "open":
                    AudioSFXManager.PlayDialogueOpen();
                    break;
                case "close":
                    AudioSFXManager.PlayDialogueClose();
                    break;
                case "next":
                case "advance":
                    AudioSFXManager.PlayDialogueNext();
                    break;
                case "hover":
                    AudioSFXManager.PlayChoiceHover();
                    break;
            }
        }

        private void HandleToastCommand(string[] args)
        {
            if (args == null || args.Length == 0 || NotificationToastUI.Instance == null) return;
            string title = args[0];
            string detail = args.Length > 1 ? args[1] : "";
            NotificationToastUI.Instance.QueueToast(title, detail, true);
        }

        private void Update()
        {
            if (!_isDialogueActive) return;

            // 1. Check for number keys to pick choices directly
            if (_activeChoiceIds.Count > 0 && !_isTyping)
            {
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) { SelectChoiceByIndex(0); return; }
                    if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) { SelectChoiceByIndex(1); return; }
                    if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) { SelectChoiceByIndex(2); return; }
                    if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) { SelectChoiceByIndex(3); return; }
                }
#else
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) { SelectChoiceByIndex(0); return; }
                if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) { SelectChoiceByIndex(1); return; }
                if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) { SelectChoiceByIndex(2); return; }
                if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) { SelectChoiceByIndex(3); return; }
#endif
            }

            // 2. Advance dialogue key check
            bool advancePressed = false;
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
            {
                advancePressed = true;
            }
#else
            advancePressed = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return);
#endif

            if (advancePressed)
            {
                OnAdvancePressed();
            }
        }

        private readonly Dictionary<string, string> _characterNames = new Dictionary<string, string>();

        public void StartConversation(DialogueAsset story, string startingBeatId = null, Sprite portrait = null)
        {
            if (dialogueRunner == null)
            {
dialogueRunner = FindFirstObjectByType<DialogueRunner>();
            }

            _characterNames.Clear();
            if (story != null && !string.IsNullOrEmpty(story.JsonPayload))
            {
                try
                {
                    var parsedStory = JsonParser.ParseStory(story.JsonPayload);
                    if (parsedStory?.Characters != null)
                    {
                        foreach (var ch in parsedStory.Characters)
                        {
                            if (!string.IsNullOrEmpty(ch.Id) && !string.IsNullOrEmpty(ch.Name))
                            {
                                _characterNames[ch.Id] = ch.Name;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[DialogueUI] Could not parse characters from story: {ex.Message}");
                }
            }

            _activeNpc = ResolveNpcForBeat(startingBeatId);

            if (portrait == null && !string.IsNullOrEmpty(startingBeatId))
            {
                portrait = ResolvePortraitForBeat(startingBeatId);
            }

            if (portraitImage != null && portrait != null)
            {
                portraitImage.sprite = portrait;
                portraitImage.gameObject.SetActive(true);
            }
            else if (portraitImage != null)
            {
                portraitImage.gameObject.SetActive(false);
            }

            _isDialogueActive = true;
            if (dialoguePanel != null) dialoguePanel.SetActive(true);

            if (PlayerController2D.Instance != null) PlayerController2D.Instance.CanMove = false;

            AudioSFXManager.PlayDialogueOpen();
            OnDialogueOpened?.Invoke();

            dialogueRunner.storyAsset = story;
            dialogueRunner.StartDialogue(string.IsNullOrEmpty(startingBeatId) ? null : startingBeatId);
        }

        private SampleGame2D.Interaction.NPCInteractable2D _activeNpc;

        public void SetEmotion(string emotion)
        {
            if (portraitImage == null) return;

            Sprite targetPortrait = null;
            if (_activeNpc != null)
            {
                targetPortrait = _activeNpc.GetPortraitForEmotion(emotion);
            }

            if (targetPortrait == null && _currentLine != null)
            {
                var npc = ResolveNpcForChar(_currentLine.CharId);
                if (npc != null) targetPortrait = npc.GetPortraitForEmotion(emotion);
            }

            if (targetPortrait != null)
            {
                portraitImage.sprite = targetPortrait;
                portraitImage.gameObject.SetActive(true);
            }
        }

        public Sprite ResolvePortraitForBeat(string beatId)
        {
            var npc = ResolveNpcForBeat(beatId);
            return npc?.PortraitSprite;
        }

        public SampleGame2D.Interaction.NPCInteractable2D ResolveNpcForBeat(string beatId)
        {
            if (string.IsNullOrEmpty(beatId)) return null;
            var npcs = FindObjectsByType<SampleGame2D.Interaction.NPCInteractable2D>(FindObjectsSortMode.None);
            foreach (var npc in npcs)
            {
                if (string.Equals(npc.StartingBeatId, beatId, StringComparison.OrdinalIgnoreCase))
                {
                    return npc;
                }
            }
            return null;
        }

        public Sprite ResolvePortraitForChar(string charId)
        {
            var npc = ResolveNpcForChar(charId);
            return npc?.PortraitSprite;
        }

        public SampleGame2D.Interaction.NPCInteractable2D ResolveNpcForChar(string charId)
        {
            if (string.IsNullOrEmpty(charId)) return null;
            string charName = _characterNames.TryGetValue(charId, out var n) ? n : charId;
            var npcs = FindObjectsByType<SampleGame2D.Interaction.NPCInteractable2D>(FindObjectsSortMode.None);
            foreach (var npc in npcs)
            {
                if (npc.NpcName != null && (npc.NpcName.IndexOf(charName, StringComparison.OrdinalIgnoreCase) >= 0 || charName.IndexOf(npc.NpcName, StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    return npc;
                }
            }
            return null;
        }

        private void HandleLineReady(SimLine line)
        {
            _currentLine = line;
            ClearChoices();

            if (portraitImage != null && (portraitImage.sprite == null || !portraitImage.gameObject.activeSelf))
            {
                var p = ResolvePortraitForChar(line.CharId);
                if (p != null)
                {
                    portraitImage.sprite = p;
                    portraitImage.gameObject.SetActive(true);
                }
            }

            if (speakerNameText != null)
            {
                if (string.IsNullOrEmpty(line.CharId))
                {
                    speakerNameText.text = "Narrator";
                }
                else if (_characterNames.TryGetValue(line.CharId, out string charName))
                {
                    speakerNameText.text = charName;
                }
                else
                {
                    speakerNameText.text = line.CharId;
                }
            }

            _targetText = line.Text;
            if (useTypewriter && gameObject.activeInHierarchy)
            {
                if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
                _typingCoroutine = StartCoroutine(TypeTextRoutine(_targetText));
            }
            else
            {
                if (dialogueBodyText != null)
                {
                    dialogueBodyText.text = _targetText;
                    dialogueBodyText.maxVisibleCharacters = int.MaxValue;
                }
                _isTyping = false;
                DisplayChoicesIfReady();
            }
        }

        private IEnumerator TypeTextRoutine(string text)
        {
            _isTyping = true;
            if (continueIndicator != null) continueIndicator.SetActive(false);

            if (dialogueBodyText != null)
            {
                dialogueBodyText.text = text;
                dialogueBodyText.maxVisibleCharacters = 0;
                dialogueBodyText.ForceMeshUpdate();

                int totalVisibleCharacters = dialogueBodyText.textInfo.characterCount;

                for (int i = 0; i <= totalVisibleCharacters; i++)
                {
                    dialogueBodyText.maxVisibleCharacters = i;

                    if (playTypewriterAudio && i > 0 && (i % blipCharacterFrequency == 0))
                    {
                        int charIdx = i - 1;
                        if (charIdx < dialogueBodyText.textInfo.characterInfo.Length)
                        {
                            char c = dialogueBodyText.textInfo.characterInfo[charIdx].character;
                            if (!char.IsWhiteSpace(c))
                            {
                                AudioSFXManager.PlayTypewriterBlip();
                            }
                        }
                    }

                    yield return new WaitForSeconds(typingSpeed);
                }

                dialogueBodyText.maxVisibleCharacters = int.MaxValue;
            }

            _isTyping = false;
            DisplayChoicesIfReady();
        }

        private void DisplayChoicesIfReady()
        {
            if (continueIndicator != null && (_currentLine.Choices == null || _currentLine.Choices.Count == 0))
            {
                continueIndicator.SetActive(true);
            }

            if (_currentLine.IsLastLine && _currentLine.Choices != null && _currentLine.Choices.Count > 0)
            {
                var displayChoices = new List<(SimChoice choice, bool isLocked, string reason)>();
                int validCount = 0;

                foreach (var c in _currentLine.Choices)
                {
                    bool isMet = c.ConditionEval == null || c.ConditionEval.Result;
                    if (isMet)
                    {
                        displayChoices.Add((c, false, null));
                        validCount++;
                    }
                    else if (showLockedChoicesInDebug)
                    {
                        string reason = c.ConditionEval?.Expression ?? "Condition not met";
                        displayChoices.Add((c, true, reason));
                    }
                }

                if (displayChoices.Count > 0)
                {
                    if (continueIndicator != null) continueIndicator.SetActive(false);

                    int choiceIdx = 1;
                    for (int i = 0; i < displayChoices.Count; i++)
                    {
                        var entry = displayChoices[i];
                        if (!entry.isLocked)
                        {
                            _activeChoiceIds.Add(entry.choice.Id);
                        }

                        if (choiceButtonPrefab != null && choicesContainer != null)
                        {
                            var btnObj = Instantiate(choiceButtonPrefab, choicesContainer);
                            var btnComponent = btnObj.GetComponent<DialogueChoiceButton>();
                            if (btnComponent != null)
                            {
                                string numPrefix = entry.isLocked ? "" : $"<b>[{choiceIdx++}]</b> ";
                                string choiceLabel = $"{numPrefix}{entry.choice.Text}";
                                btnComponent.Setup(entry.choice.Id, choiceLabel, OnChoiceSelected, entry.isLocked, entry.reason);
                            }
                            _activeChoiceButtons.Add(btnObj);
                        }
                    }
                }
                else if (continueIndicator != null)
                {
                    continueIndicator.SetActive(true);
                }
            }
        }

        private void OnAdvancePressed()
        {
            if (_isTyping)
            {
                if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
                if (dialogueBodyText != null)
                {
                    dialogueBodyText.text = _targetText;
                    dialogueBodyText.maxVisibleCharacters = int.MaxValue;
                }
                _isTyping = false;
                DisplayChoicesIfReady();
                return;
            }

            if (_currentLine != null && _currentLine.IsLastLine && _currentLine.Choices != null && _currentLine.Choices.Count > 0)
            {
                return;
            }

            if (dialogueRunner != null)
            {
                AudioSFXManager.PlayDialogueNext();
                dialogueRunner.Continue();
            }
        }

        private void SelectChoiceByIndex(int index)
        {
            if (index >= 0 && index < _activeChoiceIds.Count)
            {
                OnChoiceSelected(_activeChoiceIds[index]);
            }
        }

        public void OnChoiceSelected(string choiceId)
        {
            AudioSFXManager.PlayDialogueNext();
            ClearChoices();
            if (dialogueRunner != null)
            {
                dialogueRunner.SelectChoice(choiceId);
            }
        }

        private void HandleDialogueEnded()
        {
            AudioSFXManager.PlayDialogueClose();
            _isDialogueActive = false;
            _activeNpc = null;
            ClearChoices();

            if (dialoguePanel != null) dialoguePanel.SetActive(false);

            if (PlayerController2D.Instance != null) PlayerController2D.Instance.CanMove = true;

            OnDialogueClosed?.Invoke();
        }

        private void ClearChoices()
        {
            foreach (var btn in _activeChoiceButtons)
            {
                if (btn != null) Destroy(btn);
            }
            _activeChoiceButtons.Clear();
            _activeChoiceIds.Clear();
        }
    }
}
