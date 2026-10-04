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
using Poetix.Core;
using Poetix.Core.Diagnostics;
using Poetix.Core.Typewriter;
using Poetix.UI.Audio;
using Poetix.UI.Themes;

namespace Poetix.UI
{
    /// <summary>
    /// Out-of-the-box, adaptable uGUI Dialogue Window managing typewriter text streaming,
    /// character portrait display, branching choices, keyboard/mouse controls, and audio playback.
    /// Inherits from <see cref="DialogueViewBase"/>.
    /// </summary>
    public class StandardDialogueUI : DialogueViewBase
    {
        [Header("Dialogue Runner Reference")]
        [SerializeField] private DialogueRunner? dialogueRunner;

        [Header("UI Canvas Components")]
        [SerializeField] private GameObject? dialoguePanel;
        [SerializeField] private TMP_Text? speakerNameText;
        [SerializeField] private TMP_Text? dialogueBodyText;
        [SerializeField] private Image? portraitImage;
        [SerializeField] private GameObject? continueIndicator;
        [Tooltip("Optional continue button or panel click target to advance text.")]
        [SerializeField] private Button? continueButton;

        [Header("Choice Container")]
        [SerializeField] private Transform? choicesContainer;
        [SerializeField] private GameObject? choiceButtonPrefab;

        [Header("Typewriter Settings")]
        [SerializeField] private float typingSpeed = 0.025f;
        [SerializeField] private bool useTypewriter = true;
        [SerializeField] private bool playTypewriterAudio = true;
        [SerializeField] private int blipCharacterFrequency = 2;

        [Header("Natural Punctuation Cadence")]
        [Tooltip("When enabled, typewriter adds natural breathing pauses after punctuation marks.")]
        [SerializeField] private bool usePunctuationPauses = true;
        [Tooltip("Typing speed multiplier applied when pausing after commas, semicolons, and colons (e.g. 4x).")]
        [SerializeField] private float commaPauseMultiplier = 4f;
        [Tooltip("Typing speed multiplier applied when pausing after sentence terminals . ! ? (e.g. 8x).")]
        [SerializeField] private float sentencePauseMultiplier = 8f;

        [Header("Audio SFX Configuration")]
        [SerializeField] private DialogueAudioConfig audioConfig = new();

        [Header("Theme Preset")]
        [Tooltip("Active visual styling preset. Supports live editor preview on change.")]
        [SerializeField] private DialogueTheme? activeTheme;

        [Header("Developer & Diagnostics")]
        [Tooltip("Governs whether developer diagnostics, hotkeys, and internal condition expressions are active or suppressed.")]
        [SerializeField] private DialogueDebugMode debugMode = DialogueDebugMode.AutoDetect;
        /// <summary>When true, unmet/locked choices are displayed in a disabled greyed-out state with failure reasons.</summary>
        [Tooltip("When true, unmet/locked choices are displayed in a disabled greyed-out state with failure reasons.")]
        public bool showLockedChoicesInDebug = true;

        [Header("Controls & Input")]
        /// <summary>When true, digit keys (1-9) can be pressed to select dialogue choices directly.</summary>
        [Tooltip("When true, digit keys (1-9) can be pressed to select dialogue choices directly.")]
        public bool enableKeyboardShortcuts = true;

        /// <summary>When true, mouse clicks, screen taps, and gamepad button presses advance dialogue or skip typing.</summary>
        [Tooltip("When true, mouse clicks, screen taps, and gamepad button presses advance dialogue or skip typing.")]
        public bool enableClickToAdvance = true;

        private Coroutine? _typingCoroutine;
        private string _targetText = string.Empty;
        private bool _isTyping;
        private SimLine? _currentLine;
        private Action? _onContinueCallback;
        private Action<string>? _onChoiceSelectedCallback;
        private readonly List<GameObject> _activeChoiceButtons = new();
        private readonly List<string> _activeChoiceIds = new();
        private float _defaultSpeakerFontSize = -1f;
        private float _defaultBodyFontSize = -1f;
        private int _lastAdvanceFrame = -1;

        private readonly Dictionary<string, string> _characterNames = new(StringComparer.OrdinalIgnoreCase);
        private Func<string, Sprite?>? _portraitResolver;

        /// <summary>Singleton instance of the active StandardDialogueUI in the scene.</summary>
        public static StandardDialogueUI? Instance { get; private set; }

        /// <summary>Returns true if the dialogue panel is currently open and presenting text or choices.</summary>
        public static bool IsDialogueOpen => Instance != null && Instance._isDialogueActive;

        private bool _isDialogueActive;

        /// <summary>Raised when this dialogue UI instance opens.</summary>
        public event Action? OnDialogueOpened;

        /// <summary>Raised when this dialogue UI instance closes.</summary>
        public event Action? OnDialogueClosed;

        /// <summary>Global static event fired when any dialogue window opens across the game.</summary>
        public static event Action? OnAnyDialogueOpened;

        /// <summary>Global static event fired when any dialogue window closes across the game.</summary>
        public static event Action? OnAnyDialogueClosed;

        /// <summary>Gets the audio effects configuration for dialogue transitions and typewriter sounds.</summary>
        public DialogueAudioConfig AudioConfig => audioConfig;

        /// <summary>Gets or sets whether natural breathing pauses are applied to punctuation marks during typewriter playback.</summary>
        public bool UsePunctuationPauses { get => usePunctuationPauses; set => usePunctuationPauses = value; }

        /// <summary>Gets or sets the multiplier applied to typing speed after commas, semicolons, and colons.</summary>
        public float CommaPauseMultiplier { get => commaPauseMultiplier; set => commaPauseMultiplier = value; }

        /// <summary>Gets or sets the multiplier applied to typing speed after sentence terminal punctuation (.!?).</summary>
        public float SentencePauseMultiplier { get => sentencePauseMultiplier; set => sentencePauseMultiplier = value; }

        /// <summary>Gets or sets the production safety and diagnostic debug mode.</summary>
        public DialogueDebugMode DebugMode { get => debugMode; set => debugMode = value; }

        /// <summary>Gets or sets the active theme preset, immediately applying it to all UI components.</summary>
        public DialogueTheme? ActiveTheme
        {
            get => activeTheme;
            set
            {
                activeTheme = value;
                if (value != null) ApplyTheme(value);
            }
        }

        /// <summary>
        /// Applies the specified DialogueTheme to the dialogue window, choice buttons, fonts, and continue indicator.
        /// </summary>
        public void ApplyTheme(DialogueTheme theme)
        {
            if (theme == null) return;

            if (speakerNameText != null)
            {
                if (_defaultSpeakerFontSize <= 0f) _defaultSpeakerFontSize = speakerNameText.fontSize;
                if (theme.fontAsset != null) speakerNameText.font = theme.fontAsset;
                speakerNameText.color = theme.speakerNameColor;
                if (_defaultSpeakerFontSize > 0f && theme.speakerNameSizeMultiplier > 0f)
                {
                    speakerNameText.fontSize = _defaultSpeakerFontSize * theme.speakerNameSizeMultiplier;
                }
            }

            if (dialogueBodyText != null)
            {
                if (_defaultBodyFontSize <= 0f) _defaultBodyFontSize = dialogueBodyText.fontSize;
                if (theme.fontAsset != null) dialogueBodyText.font = theme.fontAsset;
                dialogueBodyText.color = theme.bodyTextColor;
                if (_defaultBodyFontSize > 0f && theme.bodyTextSizeMultiplier > 0f)
                {
                    dialogueBodyText.fontSize = _defaultBodyFontSize * theme.bodyTextSizeMultiplier;
                }
            }

            if (dialoguePanel != null)
            {
                var panelImage = dialoguePanel.GetComponent<Image>();
                if (panelImage != null)
                {
                    if (theme.panelBackgroundSprite != null)
                    {
                        panelImage.sprite = theme.panelBackgroundSprite;
                        panelImage.type = theme.panelImageType;
                    }
                    panelImage.color = theme.panelTintColor;
                }
            }

            if (portraitImage != null && portraitImage.transform.parent != null)
            {
                var frameImg = portraitImage.transform.parent.GetComponent<Image>();
                if (frameImg != null)
                {
                    if (theme.portraitFrameSprite != null) frameImg.sprite = theme.portraitFrameSprite;
                    frameImg.color = theme.portraitFrameColor;
                }
            }

            if (continueIndicator != null)
            {
                var contText = continueIndicator.GetComponent<TMP_Text>();
                if (contText != null)
                {
                    if (!string.IsNullOrEmpty(theme.continueIndicatorText)) contText.text = theme.continueIndicatorText;
                    contText.color = theme.continueIndicatorColor;
                    if (theme.fontAsset != null) contText.font = theme.fontAsset;
                }
                var contImg = continueIndicator.GetComponent<Image>();
                if (contImg != null && theme.continueIndicatorSprite != null)
                {
                    contImg.sprite = theme.continueIndicatorSprite;
                    contImg.color = theme.continueIndicatorColor;
                }
            }

            if (theme.dialogueOpenClip != null) audioConfig.DialogueOpenClip = theme.dialogueOpenClip;
            if (theme.dialogueCloseClip != null) audioConfig.DialogueCloseClip = theme.dialogueCloseClip;
            if (theme.dialogueNextClip != null) audioConfig.DialogueNextClip = theme.dialogueNextClip;
            if (theme.choiceHoverClip != null) audioConfig.ChoiceHoverClip = theme.choiceHoverClip;
            if (theme.choiceSelectClip != null) audioConfig.ChoiceSelectClip = theme.choiceSelectClip;
            if (theme.typewriterBlipClip != null) audioConfig.TypewriterBlipClip = theme.typewriterBlipClip;

            if (choiceButtonPrefab != null)
            {
                var btn = choiceButtonPrefab.GetComponentInChildren<Button>();
                if (btn != null)
                {
                    var colors = btn.colors;
                    colors.normalColor = theme.choiceNormalColor;
                    colors.highlightedColor = theme.choiceHighlightedColor;
                    colors.pressedColor = theme.choicePressedColor;
                    colors.disabledColor = theme.choiceDisabledColor;
                    btn.colors = colors;

                    var img = btn.GetComponent<Image>();
                    if (img != null && theme.choiceButtonSprite != null) img.sprite = theme.choiceButtonSprite;
                }

                var btnText = choiceButtonPrefab.GetComponentInChildren<TMP_Text>();
                if (btnText != null)
                {
                    btnText.color = theme.choiceTextColor;
                    if (theme.fontAsset != null) btnText.font = theme.fontAsset;
                }
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (activeTheme != null)
            {
                ApplyTheme(activeTheme);
            }
        }
#endif

        /// <summary>
        /// <summary>Gets or sets the continue button component.</summary>
        public Button? ContinueButton { get => continueButton; set => continueButton = value; }

        /// <summary>
        /// Registers a custom delegate to resolve character portrait sprites by character ID or name.
        /// </summary>
        public void SetPortraitResolver(Func<string, Sprite?> resolver)
        {
            _portraitResolver = resolver;
        }

        protected virtual void Awake()
        {
            Instance = this;
            if (dialoguePanel != null) dialoguePanel.SetActive(false);

            if (speakerNameText != null && _defaultSpeakerFontSize <= 0f)
            {
                _defaultSpeakerFontSize = speakerNameText.fontSize;
            }
            if (dialogueBodyText != null && _defaultBodyFontSize <= 0f)
            {
                _defaultBodyFontSize = dialogueBodyText.fontSize;
            }

            if (continueButton != null)
            {
                continueButton.onClick.AddListener(AdvanceOrCompleteTyping);
            }
            if (continueIndicator != null)
            {
                var indicatorBtn = continueIndicator.GetComponent<Button>();
                if (indicatorBtn != null && indicatorBtn != continueButton)
                {
                    indicatorBtn.onClick.AddListener(AdvanceOrCompleteTyping);
                }
            }
            if (dialoguePanel != null)
            {
                var panelBtn = dialoguePanel.GetComponent<Button>();
                if (panelBtn != null && panelBtn != continueButton)
                {
                    panelBtn.onClick.AddListener(AdvanceOrCompleteTyping);
                }
            }

            audioConfig.Initialize(gameObject);
            EnsureValidEventSystem();
        }

        private void EnsureValidEventSystem()
        {
            var eventSystem = UnityEngine.Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (eventSystem != null)
            {
#if ENABLE_INPUT_SYSTEM
                if (eventSystem.GetComponent<InputSystemUIInputModule>() == null &&
                    eventSystem.GetComponent<UnityEngine.EventSystems.StandaloneInputModule>() == null)
                {
                    eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
                }
#endif
            }
        }

        protected virtual void OnDisable()
        {
            if (_typingCoroutine != null)
            {
                StopCoroutine(_typingCoroutine);
                _typingCoroutine = null;
            }
            _isTyping = false;
        }

        protected virtual void Start()
        {
            if (dialogueRunner == null)
            {
                dialogueRunner = UnityEngine.Object.FindFirstObjectByType<DialogueRunner>();
            }

            if (dialogueRunner != null)
            {
                dialogueRunner.OnLineReady += HandleLineReady;
                dialogueRunner.OnDialogueEnded += HandleDialogueEnded;
            }
        }

        private void OnDestroy()
        {
            if (dialogueRunner != null)
            {
                dialogueRunner.OnLineReady -= HandleLineReady;
                dialogueRunner.OnDialogueEnded -= HandleDialogueEnded;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (!_isDialogueActive) return;

            // 1. Check for number keys to pick choices directly
            if (enableKeyboardShortcuts && _activeChoiceIds.Count > 0 && !_isTyping)
            {
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) { SelectChoiceByIndex(0); return; }
                    if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) { SelectChoiceByIndex(1); return; }
                    if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) { SelectChoiceByIndex(2); return; }
                    if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) { SelectChoiceByIndex(3); return; }
                    if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame) { SelectChoiceByIndex(4); return; }
                    if (kb.digit6Key.wasPressedThisFrame || kb.numpad6Key.wasPressedThisFrame) { SelectChoiceByIndex(5); return; }
                    if (kb.digit7Key.wasPressedThisFrame || kb.numpad7Key.wasPressedThisFrame) { SelectChoiceByIndex(6); return; }
                    if (kb.digit8Key.wasPressedThisFrame || kb.numpad8Key.wasPressedThisFrame) { SelectChoiceByIndex(7); return; }
                    if (kb.digit9Key.wasPressedThisFrame || kb.numpad9Key.wasPressedThisFrame) { SelectChoiceByIndex(8); return; }
                }
#else
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) { SelectChoiceByIndex(0); return; }
                if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) { SelectChoiceByIndex(1); return; }
                if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) { SelectChoiceByIndex(2); return; }
                if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) { SelectChoiceByIndex(3); return; }
                if (Input.GetKeyDown(KeyCode.Alpha5) || Input.GetKeyDown(KeyCode.Keypad5)) { SelectChoiceByIndex(4); return; }
                if (Input.GetKeyDown(KeyCode.Alpha6) || Input.GetKeyDown(KeyCode.Keypad6)) { SelectChoiceByIndex(5); return; }
                if (Input.GetKeyDown(KeyCode.Alpha7) || Input.GetKeyDown(KeyCode.Keypad7)) { SelectChoiceByIndex(6); return; }
                if (Input.GetKeyDown(KeyCode.Alpha8) || Input.GetKeyDown(KeyCode.Keypad8)) { SelectChoiceByIndex(7); return; }
                if (Input.GetKeyDown(KeyCode.Alpha9) || Input.GetKeyDown(KeyCode.Keypad9)) { SelectChoiceByIndex(8); return; }
#endif
            }

            // 2. Advance dialogue input checks (Keyboard, Gamepad, Mouse & Touch)
            // If choices are displayed, clicks and keys do not advance or skip choices.
            if (_activeChoiceButtons.Count > 0)
            {
                return;
            }

            bool advancePressed = false;
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
            {
                advancePressed = true;
            }

            var gamepad = Gamepad.current;
            if (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame)
            {
                advancePressed = true;
            }

            if (enableClickToAdvance)
            {
                var mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                {
                    advancePressed = true;
                }
                var touchscreen = Touchscreen.current;
                if (touchscreen != null && touchscreen.primaryTouch.press.wasPressedThisFrame)
                {
                    advancePressed = true;
                }
            }
#else
            advancePressed = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.JoystickButton0);
            if (enableClickToAdvance)
            {
                if (Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began))
                {
                    advancePressed = true;
                }
            }
#endif

            if (advancePressed)
            {
                AdvanceOrCompleteTyping();
            }
        }

        /// <summary>
        /// Starts or resumes conversation using the specified DialogueAsset and optional starting beat name.
        /// </summary>
        public void StartConversation(DialogueAsset story, string? startingBeatName = null, Sprite? customPortrait = null)
        {
            if (dialogueRunner == null)
            {
                UnityEngine.Debug.LogError("[StandardDialogueUI] DialogueRunner is not assigned!");
                return;
            }

            if (story != null)
            {
                dialogueRunner.storyAsset = story;
            }

            _characterNames.Clear();
            var parsedStory = dialogueRunner.GetOrParseStory();
            if (parsedStory?.Characters != null)
            {
                foreach (var c in parsedStory.Characters)
                {
                    if (!string.IsNullOrEmpty(c.Id))
                    {
                        _characterNames[c.Id] = string.IsNullOrEmpty(c.Name) ? c.Id : c.Name;
                    }
                }
            }

            if (customPortrait != null && portraitImage != null)
            {
                portraitImage.sprite = customPortrait;
                portraitImage.gameObject.SetActive(true);
            }
            else if (portraitImage != null)
            {
                portraitImage.gameObject.SetActive(false);
            }

            _isDialogueActive = true;
            _lastAdvanceFrame = Time.frameCount;
            if (dialoguePanel != null) dialoguePanel.SetActive(true);

            audioConfig.PlayOpen();
            OnDialogueOpened?.Invoke();
            OnAnyDialogueOpened?.Invoke();

            dialogueRunner.StartDialogue(string.IsNullOrEmpty(startingBeatName) ? null : startingBeatName);
        }

        public void SetPortrait(Sprite? portrait)
        {
            if (portraitImage == null) return;
            if (portrait != null)
            {
                portraitImage.sprite = portrait;
                portraitImage.gameObject.SetActive(true);
            }
            else
            {
                portraitImage.gameObject.SetActive(false);
            }
        }

        public override void PresentLine(SimLine line, Action onContinue)
        {
            _onContinueCallback = onContinue;
            HandleLineReady(line);
        }

        public override void PresentChoices(IReadOnlyList<SimChoice> choices, Action<string> onChoiceSelected)
        {
            _onChoiceSelectedCallback = onChoiceSelected;
            DisplayChoices(choices);
        }

        public override void OnDialogueEnded()
        {
            HandleDialogueEnded();
        }

        private void HandleLineReady(SimLine line)
        {
            _currentLine = line;
            ClearChoices();

            if (portraitImage != null && (portraitImage.sprite == null || !portraitImage.gameObject.activeSelf))
            {
                var p = _portraitResolver?.Invoke(line.CharId);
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
                else if (_characterNames.TryGetValue(line.CharId, out string? charName))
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

                    char currentChar = '\0';
                    char? nextChar = null;

                    if (i > 0 && i - 1 < totalVisibleCharacters)
                    {
                        currentChar = dialogueBodyText.textInfo.characterInfo[i - 1].character;
                        if (i < totalVisibleCharacters)
                        {
                            nextChar = dialogueBodyText.textInfo.characterInfo[i].character;
                        }

                        if (playTypewriterAudio && (i % blipCharacterFrequency == 0) && !char.IsWhiteSpace(currentChar))
                        {
                            audioConfig.PlayTypewriterBlip();
                        }
                    }

                    float mult = (i > 0 && usePunctuationPauses)
                        ? TypewriterCadenceCalculator.GetPunctuationMultiplier(currentChar, nextChar, commaPauseMultiplier, sentencePauseMultiplier, usePunctuationPauses)
                        : 1f;

                    yield return new WaitForSeconds(typingSpeed * mult);
                }
            }

            _isTyping = false;
            DisplayChoicesIfReady();
        }

        public void AdvanceOrCompleteTyping()
        {
            if (Time.frameCount == _lastAdvanceFrame)
            {
                return;
            }
            _lastAdvanceFrame = Time.frameCount;

            if (_isTyping)
            {
                CompleteTypingImmediately();
                return;
            }

            if (_activeChoiceButtons.Count > 0)
            {
                return;
            }

            audioConfig.PlayNext();
            if (_onContinueCallback != null)
            {
                _onContinueCallback.Invoke();
            }
            else if (dialogueRunner != null)
            {
                dialogueRunner.Continue();
            }
        }

        public void CompleteTypingImmediately()
        {
            if (_typingCoroutine != null)
            {
                StopCoroutine(_typingCoroutine);
                _typingCoroutine = null;
            }

            if (dialogueBodyText != null)
            {
                dialogueBodyText.maxVisibleCharacters = int.MaxValue;
            }

            _isTyping = false;
            DisplayChoicesIfReady();
        }

        private void DisplayChoicesIfReady()
        {
            if (_currentLine != null && _currentLine.IsLastLine && _currentLine.Choices != null && _currentLine.Choices.Count > 0)
            {
                DisplayChoices(_currentLine.Choices);
            }
            else
            {
                if (continueIndicator != null) continueIndicator.SetActive(true);
            }
        }

        private void DisplayChoices(IReadOnlyList<SimChoice> choices)
        {
            ClearChoices();
            if (choicesContainer == null || choiceButtonPrefab == null) return;
            if (continueIndicator != null) continueIndicator.SetActive(false);

            int selectableIndex = 0;

            for (int i = 0; i < choices.Count; i++)
            {
                var choice = choices[i];
                bool isConditionMet = choice.ConditionEval?.Result ?? true;
                bool isEditorOrDebug = Application.isEditor || UnityEngine.Debug.isDebugBuild;
                bool showReasons = DebugModeResolver.ShouldShowLockedChoiceReasons(debugMode, isEditorOrDebug);
                bool shouldShowLocked = DebugModeResolver.ShouldShowLockedChoices(debugMode, isEditorOrDebug, showLockedChoicesInDebug);

                if (!isConditionMet && !shouldShowLocked)
                {
                    continue;
                }

                string? unmetReason = (isConditionMet || !showReasons) ? null : choice.ConditionEval?.Expression;

                string labelText;
                if (isConditionMet)
                {
                    selectableIndex++;
                    string hotkeyPrefix = (enableKeyboardShortcuts && selectableIndex <= 9) ? $"<color=#FFD700>[{selectableIndex}]</color> " : string.Empty;
                    labelText = hotkeyPrefix + choice.Text;
                    _activeChoiceIds.Add(choice.Id);
                }
                else
                {
                    labelText = choice.Text;
                }

                var btnObj = Instantiate(choiceButtonPrefab, choicesContainer);
                btnObj.SetActive(true);
                var btnScript = btnObj.GetComponent<DialogueChoiceButton>();

                if (btnScript != null)
                {
                    btnScript.Setup(
                        choice.Id,
                        labelText,
                        HandleChoiceSelected,
                        isLocked: !isConditionMet,
                        lockReason: unmetReason,
                        onHover: audioConfig.PlayChoiceHover
                    );
                }

                _activeChoiceButtons.Add(btnObj);
            }

            if (_activeChoiceButtons.Count == 0 && continueIndicator != null)
            {
                continueIndicator.SetActive(true);
            }
        }

        public void SelectChoiceByIndex(int index)
        {
            if (index >= 0 && index < _activeChoiceIds.Count)
            {
                HandleChoiceSelected(_activeChoiceIds[index]);
            }
        }

        private void HandleChoiceSelected(string choiceId)
        {
            audioConfig.PlayChoiceSelect();
            ClearChoices();

            if (_onChoiceSelectedCallback != null)
            {
                _onChoiceSelectedCallback.Invoke(choiceId);
            }
            else if (dialogueRunner != null)
            {
                dialogueRunner.SelectChoice(choiceId);
            }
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

        private void HandleDialogueEnded()
        {
            _isDialogueActive = false;
            _currentLine = null;
            ClearChoices();
            if (dialoguePanel != null) dialoguePanel.SetActive(false);

            audioConfig.PlayClose();
            OnDialogueClosed?.Invoke();
            OnAnyDialogueClosed?.Invoke();
        }
    }
}
