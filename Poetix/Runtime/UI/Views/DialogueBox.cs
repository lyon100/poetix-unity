#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif
using Poetix.Core;
using Poetix.Core.Diagnostics;
using Poetix.Core.Input;
using Poetix.Core.Typewriter;
using Poetix.UI.Audio;
using Poetix.UI.Characters;
using Poetix.UI.Themes;

namespace Poetix.UI
{
    /// <summary>
    /// Out-of-the-box, adaptable uGUI Dialogue Window managing typewriter text streaming,
    /// character portrait display, branching choices, keyboard/mouse controls, and audio playback.
    /// Inherits from <see cref="DialogueViewBase"/>.
    /// </summary>
    [AddComponentMenu("Poetix/Dialogue Box")]
    [DisallowMultipleComponent]
    public class DialogueBox : DialogueViewBase
    {
        // Field groups are laid out by DialogueBoxEditor; keep its section lists in sync when adding fields.
        [Tooltip("Runner that drives this view. If empty, the first DialogueRunner in the scene is used at play time.")]
        [SerializeField] protected DialogueRunner? dialogueRunner;

        // UI references
        [SerializeField] protected GameObject? dialoguePanel;
        [SerializeField] protected TMP_Text? speakerNameText;
        [SerializeField] protected TMP_Text? dialogueBodyText;
        [SerializeField] protected Image? portraitImage;
        [SerializeField] protected GameObject? continueIndicator;
        [Tooltip("Optional continue button or panel click target to advance text.")]
        [SerializeField] protected Button? continueButton;

        [SerializeField] protected Transform? choicesContainer;
        [Tooltip("Template instantiated for each choice. Needs a Button and a DialogueChoiceButton component.")]
        [SerializeField] protected GameObject? choiceButtonPrefab;

        // Typewriter playback
        [Tooltip("Seconds per character. Lower is faster.")]
        [SerializeField] protected float typingSpeed = 0.025f;
        [Tooltip("When false, each line appears in full immediately.")]
        [SerializeField] protected bool useTypewriter = true;
        [Tooltip("Play the typewriter blip sound while text is revealed.")]
        [SerializeField] protected bool playTypewriterAudio = true;
        [Tooltip("Play a blip every N revealed characters.")]
        [SerializeField] protected int blipCharacterFrequency = 2;
        [Tooltip("When true, typewriter uses unscaled time so pausing the game (Time.timeScale = 0) does not freeze dialogue.")]
        [SerializeField] protected bool useUnscaledTime = true;

        [Tooltip("Inspector-configured character profiles mapping character IDs to names, portraits, and audio blips.")]
        [SerializeField] protected List<CharacterProfile> characterProfiles = new();
        [Tooltip("Optional ScriptableObject character database for centralized character management.")]
        [SerializeField] protected CharacterDatabase? characterDatabase;

        [Tooltip("Invoked when this dialogue UI opens.")]
        [SerializeField] private UnityEvent onDialogueOpened = new();
        [Tooltip("Invoked when this dialogue UI closes.")]
        [SerializeField] private UnityEvent onDialogueClosed = new();

        [Tooltip("When enabled, typewriter adds natural breathing pauses after punctuation marks.")]
        [SerializeField] protected bool usePunctuationPauses = true;
        [Tooltip("Typing speed multiplier applied when pausing after commas, semicolons, and colons (e.g. 4x).")]
        [SerializeField] protected float commaPauseMultiplier = 4f;
        [Tooltip("Typing speed multiplier applied when pausing after sentence terminals . ! ? (e.g. 8x).")]
        [SerializeField] protected float sentencePauseMultiplier = 8f;

        [SerializeField] protected DialogueAudioConfig audioConfig = new();

        [Tooltip("Active visual styling preset. Supports live editor preview on change.")]
        [SerializeField] protected DialogueTheme? activeTheme;

        [Tooltip("Show choices whose conditions are not met, greyed out with the failed condition. " +
                 "Only takes effect in the Editor and Development builds; release builds never show it.")]
        [SerializeField] protected bool showDebugInfo = false;

        /// <summary>Legacy alias for <see cref="ShowDebugInfo"/>.</summary>
        [Obsolete("Use ShowDebugInfo instead.")]
        public bool showLockedChoicesInDebug { get => showDebugInfo; set => showDebugInfo = value; }

        /// <summary>When true, digit keys (1-9) can be pressed to select dialogue choices directly.</summary>
        [Tooltip("When true, digit keys (1-9) can be pressed to select dialogue choices directly.")]
        public bool enableKeyboardShortcuts = true;

        [Tooltip("Text placed before each choice while number-key shortcuts are on. {0} is replaced by the number. Leave empty to show no number.")]
        [SerializeField] protected string choiceNumberFormat = "<color=#FFD700>[{0}]</color> ";

        /// <summary>When true, mouse clicks, screen taps, and gamepad button presses advance dialogue or skip typing.</summary>
        [Tooltip("When true, mouse clicks, screen taps, and gamepad button presses advance dialogue or skip typing.")]
        public bool enableClickToAdvance = true;

        [Tooltip("Grace period in seconds after choices appear during which confirmation inputs (Space/Enter) are ignored to prevent accidental mashing skips.")]
        [Range(0.0f, 1.0f)]
        public float choiceInputDelay = 0.25f;

        /// <summary>When true, Spacebar can be used to select the currently focused choice. When false, only Enter, Gamepad South, or mouse clicks confirm choices.</summary>
        [Tooltip("When true, Spacebar can be used to select the currently focused choice. When false, only Enter, Gamepad South, or mouse clicks confirm choices.")]
        public bool allowSpaceToSubmitChoice = true;

        /// <summary>When true, automatically focuses the first choice button when choices appear. When false, focus requires pressing an arrow key or Tab.</summary>
        [Tooltip("When true, automatically focuses the first choice button when choices appear. When false, focus requires pressing an arrow key or Tab.")]
        public bool autoFocusFirstChoice = true;

        /// <summary>When true, choices cannot be confirmed with Space/Enter until the player has explicitly pressed a navigation key (Arrow/WASD) or hovered with the mouse.</summary>
        [Tooltip("When true, choices cannot be confirmed with Space/Enter until the player has explicitly pressed a navigation key (Arrow/WASD) or hovered with the mouse.")]
        public bool requireNavigationBeforeSubmit = false;

        [Tooltip("When true, holding the fast-forward key rapidly skips through dialogue until a choice appears.")]
        public bool enableFastForward = true;

        [Tooltip("Delay in seconds to display each line before automatically advancing while fast-forwarding.")]
        [Range(0.02f, 0.5f)]
        public float fastForwardLineDelay = 0.12f;

        [Tooltip("Primary keyboard key for fast-forwarding.")]
        public KeyCode fastForwardKey = KeyCode.LeftControl;

        /// <summary>Returns true if dialogue is actively fast-forwarding through text lines.</summary>
        public bool IsFastForwarding { get; private set; }

        protected float _fastForwardTimer;

        protected Coroutine? _typingCoroutine;
        protected string _targetText = string.Empty;
        protected bool _isTyping;
        protected SimLine? _currentLine;
        protected Action? _onContinueCallback;
        protected Action<string>? _onChoiceSelectedCallback;
        protected readonly List<GameObject> _activeChoiceButtons = new();
        protected readonly List<string> _activeChoiceIds = new();
        protected IReadOnlyList<SimChoice>? _pendingChoices;

        // Locked choices can still be shown in debug builds. When every choice is locked the path ends,
        // so continuing must stay possible instead of waiting for a pick that can never happen.
        protected bool HasSelectableChoices => _activeChoiceIds.Count > 0;

        // Legacy font-size snapshots from before theme baselines existed. Only read to migrate older scenes.
        [SerializeField, HideInInspector] protected float _baseSpeakerFontSize = -1f;
        [SerializeField, HideInInspector] protected float _baseBodyFontSize = -1f;
        [SerializeField, HideInInspector] protected DialogueThemeBaseline _themeBaseline = new();
        protected int _lastAdvanceFrame = -1;
        protected int _choicesDisplayedFrame = -1;
        protected float _choicesDisplayedTime = -1f;
        protected bool _hasUserNavigatedChoices;
        private static bool _legacyInputAvailable = true;

        protected readonly Dictionary<string, string> _characterNames = new(StringComparer.OrdinalIgnoreCase);
        protected Func<string, Sprite?>? _portraitResolver;
        protected CharacterProfile? _currentLineProfile;
        protected Sprite? _activeCustomPortrait;

        /// <summary>Singleton instance of the active DialogueBox in the scene.</summary>
        public static DialogueBox? Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomainReload()
        {
            Instance = null;
            OnAnyDialogueOpened = null;
            OnAnyDialogueClosed = null;
        }

        /// <summary>Returns true if the dialogue panel is currently open and presenting text or choices.</summary>
        public static bool IsDialogueOpen => Instance != null && Instance._isDialogueActive;

        protected bool _isDialogueActive;

        /// <summary>Raised when this dialogue UI instance opens.</summary>
        public event Action? OnDialogueOpened;

        /// <summary>Raised when this dialogue UI instance closes.</summary>
        public event Action? OnDialogueClosed;

        /// <summary>Global static event fired when any dialogue window opens across the game.</summary>
        public static event Action? OnAnyDialogueOpened;

        /// <summary>Global static event fired when any dialogue window closes across the game.</summary>
        public static event Action? OnAnyDialogueClosed;

        /// <summary>Inspector UnityEvent fired when this dialogue UI instance opens.</summary>
        public UnityEvent OnDialogueOpenedEvent => onDialogueOpened;

        /// <summary>Inspector UnityEvent fired when this dialogue UI instance closes.</summary>
        public UnityEvent OnDialogueClosedEvent => onDialogueClosed;

        /// <summary>Gets or sets whether the typewriter uses unscaled time to remain responsive during game pauses.</summary>
        public bool UseUnscaledTime { get => useUnscaledTime; set => useUnscaledTime = value; }

        /// <summary>Gets the list of inspector-configured character profiles.</summary>
        public List<CharacterProfile> CharacterProfiles => characterProfiles;

        /// <summary>Gets or sets the optional central character database.</summary>
        public CharacterDatabase? CharacterDatabase { get => characterDatabase; set => characterDatabase = value; }

        /// <summary>
        /// Finds a CharacterProfile matching the character ID, checking the local inspector list first, then characterDatabase.
        /// </summary>
        public virtual CharacterProfile? FindCharacterProfile(string characterId)
        {
            if (string.IsNullOrEmpty(characterId)) return null;
            if (characterProfiles != null)
            {
                var match = characterProfiles.Find(p =>
                    string.Equals(p.characterId, characterId, StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrEmpty(p.displayName) && string.Equals(p.displayName, characterId, StringComparison.OrdinalIgnoreCase)));
                if (match != null) return match;
            }
            if (characterDatabase != null)
            {
                return characterDatabase.GetProfile(characterId);
            }
            return null;
        }

        /// <summary>Gets the audio effects configuration for dialogue transitions and typewriter sounds.</summary>
        public DialogueAudioConfig AudioConfig => audioConfig;

        /// <summary>Gets or sets whether natural breathing pauses are applied to punctuation marks during typewriter playback.</summary>
        public bool UsePunctuationPauses { get => usePunctuationPauses; set => usePunctuationPauses = value; }

        /// <summary>Gets or sets the multiplier applied to typing speed after commas, semicolons, and colons.</summary>
        public float CommaPauseMultiplier { get => commaPauseMultiplier; set => commaPauseMultiplier = value; }

        /// <summary>Gets or sets the multiplier applied to typing speed after sentence terminal punctuation (.!?).</summary>
        public float SentencePauseMultiplier { get => sentencePauseMultiplier; set => sentencePauseMultiplier = value; }

        /// <summary>
        /// Gets or sets whether locked choices are shown with their failed conditions.
        /// Only takes effect in the Editor and Development builds.
        /// </summary>
        public bool ShowDebugInfo { get => showDebugInfo; set => showDebugInfo = value; }

        /// <summary>Returns true if debug information is currently being shown in the dialogue box.</summary>
        public bool IsDebugInfoActive => showDebugInfo && (Application.isEditor || UnityEngine.Debug.isDebugBuild);

        /// <summary>Legacy accessor mapped onto <see cref="ShowDebugInfo"/>.</summary>
        [Obsolete("Use ShowDebugInfo instead. AlwaysOff turns debug info off; any other value turns it on.")]
        public DialogueDebugMode DebugMode
        {
            get => showDebugInfo ? DialogueDebugMode.AutoDetect : DialogueDebugMode.AlwaysOff;
            set => showDebugInfo = value != DialogueDebugMode.AlwaysOff;
        }

        /// <summary>Gets or sets the grace period in seconds after choices appear during which confirmation inputs are ignored.</summary>
        public float ChoiceInputDelay { get => choiceInputDelay; set => choiceInputDelay = Mathf.Max(0f, value); }

        /// <summary>Gets or sets whether Spacebar can select the currently focused choice.</summary>
        public bool AllowSpaceToSubmitChoice { get => allowSpaceToSubmitChoice; set => allowSpaceToSubmitChoice = value; }

        /// <summary>Gets or sets whether the first choice button is automatically focused when choices appear.</summary>
        public bool AutoFocusFirstChoice { get => autoFocusFirstChoice; set => autoFocusFirstChoice = value; }

        /// <summary>Gets or sets whether explicit navigation input is required before a choice can be submitted.</summary>
        public bool RequireNavigationBeforeSubmit { get => requireNavigationBeforeSubmit; set => requireNavigationBeforeSubmit = value; }

        /// <summary>Gets or sets the active theme preset, immediately applying it to all UI components.</summary>
        public DialogueTheme? ActiveTheme
        {
            get => activeTheme;
            set
            {
                activeTheme = value;
                if (value != null) ApplyTheme(value);
                else ClearTheme();
            }
        }

        /// <summary>
        /// Applies the specified DialogueTheme to the dialogue window, choice buttons, fonts, and continue indicator.
        /// </summary>
        /// <remarks>
        /// The view's un-themed state is captured the first time a theme is applied and restored before every
        /// later application, so switching themes never leaves styling from the previous theme behind.
        /// Choice buttons are styled per spawned instance; the choice prefab itself is never modified.
        /// </remarks>
        public void ApplyTheme(DialogueTheme theme)
        {
            if (theme == null) return;

            if (_themeBaseline.IsCaptured)
            {
                RestoreThemeBaseline();
            }
            else
            {
                CaptureThemeBaseline();
            }

            if (speakerNameText != null)
            {
                if (theme.fontAsset != null) speakerNameText.font = theme.fontAsset;
                speakerNameText.color = theme.speakerNameColor;
                if (_themeBaseline.SpeakerFontSize > 0f && theme.speakerNameSizeMultiplier > 0f)
                {
                    speakerNameText.fontSize = _themeBaseline.SpeakerFontSize * theme.speakerNameSizeMultiplier;
                }
            }

            if (dialogueBodyText != null)
            {
                if (theme.fontAsset != null) dialogueBodyText.font = theme.fontAsset;
                dialogueBodyText.color = theme.bodyTextColor;
                if (_themeBaseline.BodyFontSize > 0f && theme.bodyTextSizeMultiplier > 0f)
                {
                    dialogueBodyText.fontSize = _themeBaseline.BodyFontSize * theme.bodyTextSizeMultiplier;
                }
            }

            {
                var panelImage = GetPanelImage();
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

            {
                var frameImg = GetPortraitFrameImage();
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
                    if (theme.fontAsset != null) contText.font = theme.fontAsset;
                    if (!string.IsNullOrEmpty(theme.continueIndicatorText))
                    {
                        contText.text = ResolveSafeIndicatorText(contText, theme.continueIndicatorText);
                    }
                    contText.color = theme.continueIndicatorColor;
                }
                var contImg = continueIndicator.GetComponent<Image>();
                if (contImg != null && theme.continueIndicatorSprite != null)
                {
                    contImg.sprite = theme.continueIndicatorSprite;
                    contImg.color = theme.continueIndicatorColor;
                }
            }

            audioConfig.SetThemeClips(
                theme.dialogueOpenClip,
                theme.dialogueCloseClip,
                theme.dialogueNextClip,
                theme.choiceHoverClip,
                theme.choiceSelectClip,
                theme.typewriterBlipClip);
        }

        /// <summary>
        /// Removes the active theme and restores the view to the state it had before any theme was applied.
        /// </summary>
        public void ClearTheme()
        {
            activeTheme = null;
            if (_themeBaseline.IsCaptured)
            {
                RestoreThemeBaseline();
                _themeBaseline.Clear();
            }
            audioConfig.ClearThemeClips();
        }

        /// <summary>
        /// Styles a single spawned choice button with the given theme. Called for every choice instance,
        /// so themes never need to modify the shared choice prefab asset.
        /// </summary>
        protected virtual void ApplyThemeToChoice(GameObject choiceObj, DialogueTheme theme)
        {
            var btn = choiceObj.GetComponentInChildren<Button>();
            if (btn != null)
            {
                var colors = btn.colors;
                colors.normalColor = theme.choiceNormalColor;
                colors.highlightedColor = theme.choiceHighlightedColor;
                colors.selectedColor = theme.choiceHighlightedColor;
                colors.pressedColor = theme.choicePressedColor;
                colors.disabledColor = theme.choiceDisabledColor;
                btn.colors = colors;

                var img = btn.GetComponent<Image>();
                if (img != null && theme.choiceButtonSprite != null) img.sprite = theme.choiceButtonSprite;
            }

            var btnText = choiceObj.GetComponentInChildren<TMP_Text>();
            if (btnText != null)
            {
                btnText.color = theme.choiceTextColor;
                if (theme.fontAsset != null) btnText.font = theme.fontAsset;
            }
        }

        protected virtual void CaptureThemeBaseline()
        {
            _themeBaseline.Capture(speakerNameText, dialogueBodyText, GetPanelImage(), GetPortraitFrameImage(),
                GetContinueIndicatorText(), GetContinueIndicatorImage());
            // Scenes themed before baselines existed already hold themed font sizes; the legacy snapshot is the true original.
            _themeBaseline.OverrideFontSizes(_baseSpeakerFontSize, _baseBodyFontSize);
        }

        protected virtual void RestoreThemeBaseline()
        {
            _themeBaseline.Restore(speakerNameText, dialogueBodyText, GetPanelImage(), GetPortraitFrameImage(),
                GetContinueIndicatorText(), GetContinueIndicatorImage());
        }

        private Image? GetPanelImage() => dialoguePanel != null ? dialoguePanel.GetComponent<Image>() : null;

        private Image? GetPortraitFrameImage() =>
            portraitImage != null && portraitImage.transform.parent != null ? portraitImage.transform.parent.GetComponent<Image>() : null;

        private TMP_Text? GetContinueIndicatorText() => continueIndicator != null ? continueIndicator.GetComponent<TMP_Text>() : null;

        private Image? GetContinueIndicatorImage() => continueIndicator != null ? continueIndicator.GetComponent<Image>() : null;

        /// <summary>
        /// Validates that all glyphs in candidateText exist in the given text component's font asset (or its fallbacks).
        /// If missing glyphs are detected, resolves to a font-safe indicator glyph to prevent TextMeshPro missing character warnings.
        /// </summary>
        public static string ResolveSafeIndicatorText(TMP_Text textComponent, string candidateText)
        {
            if (string.IsNullOrEmpty(candidateText)) return candidateText;

            TMP_FontAsset? font = textComponent.font;
            if (font == null)
            {
                try
                {
                    font = TMP_Settings.defaultFontAsset;
                }
                catch
                {
                    font = null;
                }
            }

            if (font == null) return candidateText;

            bool allGlyphsPresent = true;
            for (int i = 0; i < candidateText.Length; i++)
            {
                if (!font.HasCharacter(candidateText[i], true))
                {
                    allGlyphsPresent = false;
                    break;
                }
            }

            if (allGlyphsPresent)
            {
                return candidateText;
            }

            // Fallback safely to characters verified in the font
            if (font.HasCharacter('▼', true)) return "▼";
            if (font.HasCharacter('>', true)) return ">";
            if (font.HasCharacter('v', true)) return "v";

            return ">";
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Deferred: modifying other components from inside OnValidate triggers Unity warnings.
            UnityEditor.EditorApplication.delayCall -= RefreshThemePreview;
            UnityEditor.EditorApplication.delayCall += RefreshThemePreview;
        }

        private void RefreshThemePreview()
        {
            if (this == null) return;
            if (activeTheme != null)
            {
                ApplyTheme(activeTheme);
            }
            else if (_themeBaseline.IsCaptured)
            {
                // The theme field was cleared in the Inspector: put the view back the way it was.
                ClearTheme();
            }
            else
            {
                return;
            }

            if (Application.isPlaying) return;
            // Changes made outside OnValidate are not tracked automatically; record them so they persist,
            // including as overrides on prefab instances.
            var touched = new UnityEngine.Object?[]
            {
                this, speakerNameText, dialogueBodyText, GetPanelImage(), GetPortraitFrameImage(),
                GetContinueIndicatorText(), GetContinueIndicatorImage()
            };
            foreach (var obj in touched)
            {
                if (obj == null) continue;
                UnityEditor.EditorUtility.SetDirty(obj);
                if (UnityEditor.PrefabUtility.IsPartOfPrefabInstance(obj))
                {
                    UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
                }
            }
        }
#endif

        /// <summary>Gets or sets the continue button component.</summary>
        public Button? ContinueButton { get => continueButton; set => continueButton = value; }

        /// <summary>Gets or sets the choice button template or prefab component.</summary>
        public GameObject? ChoiceButtonPrefab { get => choiceButtonPrefab; set => choiceButtonPrefab = value; }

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
            // Theme audio clips are not serialized, so the active theme has to be re-applied at runtime.
            if (activeTheme != null) ApplyTheme(activeTheme);
            EnsureValidEventSystem();
        }

        // EventSystem this box created because the scene had none. It is a child of the box so it stays with it (also
        // when the box is kept between scenes), and it is switched off whenever the scene has an EventSystem of its own.
        private GameObject? _ownEventSystem;

        /// <summary>
        /// Clicking and navigating choices needs an EventSystem. Uses the scene's own when there is one; otherwise
        /// creates one at play time, so scenes do not need to contain one.
        /// </summary>
        protected virtual void EnsureValidEventSystem()
        {
            UnityEngine.EventSystems.EventSystem? sceneEventSystem = null;
#if UNITY_6000_6_OR_NEWER
            var active = UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>();
#elif UNITY_2023_1_OR_NEWER
            var active = UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None);
#else
            var active = UnityEngine.Object.FindObjectsOfType<UnityEngine.EventSystems.EventSystem>();
#endif
            foreach (var candidate in active)
            {
                if (candidate.gameObject != _ownEventSystem)
                {
                    sceneEventSystem = candidate;
                    break;
                }
            }

            if (sceneEventSystem != null)
            {
                if (_ownEventSystem != null) _ownEventSystem.SetActive(false);
#if ENABLE_INPUT_SYSTEM
                if (sceneEventSystem.GetComponent<InputSystemUIInputModule>() == null &&
                    sceneEventSystem.GetComponent<UnityEngine.EventSystems.StandaloneInputModule>() == null)
                {
                    var uiModule = sceneEventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
                    uiModule.AssignDefaultActions();
                }
#endif
                return;
            }

            if (_ownEventSystem == null)
            {
                _ownEventSystem = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
                _ownEventSystem.transform.SetParent(transform, false);
#if ENABLE_INPUT_SYSTEM
                var uiModule = _ownEventSystem.AddComponent<InputSystemUIInputModule>();
                uiModule.AssignDefaultActions();
#else
                _ownEventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif
            }
            _ownEventSystem.SetActive(true);
        }

        protected virtual void OnDisable()
        {
            if (_typingCoroutine != null)
            {
                StopCoroutine(_typingCoroutine);
                _typingCoroutine = null;
            }
            _isTyping = false;
            IsFastForwarding = false;
            _fastForwardTimer = 0f;
        }

        protected virtual void Start()
        {
            if (dialogueRunner == null) dialogueRunner = GetComponent<DialogueRunner>();
            // Follows the Dialogue Runner kept between scenes when this scene's own copy is being replaced.
            dialogueRunner = DialogueRunner.Resolve(dialogueRunner);
            if (dialogueRunner == null)
            {
#if UNITY_2023_1_OR_NEWER
                dialogueRunner = UnityEngine.Object.FindAnyObjectByType<DialogueRunner>();
#else
                dialogueRunner = UnityEngine.Object.FindObjectOfType<DialogueRunner>();
#endif
            }

            if (dialogueRunner != null)
            {
                dialogueRunner.AddDialogueView(this);
                WarnIfRunnerHasOtherDialogueBox(dialogueRunner);
            }
        }

        private void WarnIfRunnerHasOtherDialogueBox(DialogueRunner runner)
        {
            foreach (var view in runner.DialogueViews)
            {
                if (view != null && view != this && view is DialogueBox other && other.isActiveAndEnabled)
                {
                    Debug.LogWarning($"[DialogueBox] '{name}' and '{other.name}' are both connected to the Dialogue Runner " +
                                     $"'{runner.name}', so every line is shown in two dialogue boxes. Remove or disable one of them.", this);
                    return;
                }
            }
        }

        protected virtual void OnDestroy()
        {
            if (dialogueRunner != null)
            {
                dialogueRunner.RemoveDialogueView(this);
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        protected virtual void Update()
        {
            if (DeveloperDebugHUD.IsEditingTextField) return;

            if (!_isDialogueActive)
            {
                IsFastForwarding = false;
                _fastForwardTimer = 0f;
                return;
            }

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

            // 2. Choice display active: prevent clicks/keys from advancing text, and restore lost gamepad/keyboard focus
            if (HasSelectableChoices)
            {
                IsFastForwarding = false;
                _fastForwardTimer = 0f;

                var eventSys = UnityEngine.EventSystems.EventSystem.current;

                bool submitPressed = false;
                bool spacePressed = false;
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                var gp = Gamepad.current;
                if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) submitPressed = true;
                if (kb != null && kb.spaceKey.wasPressedThisFrame) spacePressed = true;
                if (gp != null && gp.buttonSouth.wasPressedThisFrame) submitPressed = true;
#else
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.JoystickButton0)) submitPressed = true;
                if (Input.GetKeyDown(KeyCode.Space)) spacePressed = true;
#endif

                // Track directional navigation inputs (Arrow keys, WASD, D-Pad, Left Stick, Tab)
#if ENABLE_INPUT_SYSTEM
                bool navTrigger = (kb != null && (kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)) ||
                                  (gp != null && (gp.dpad.up.wasPressedThisFrame || gp.dpad.down.wasPressedThisFrame || gp.dpad.left.wasPressedThisFrame || gp.dpad.right.wasPressedThisFrame || Mathf.Abs(gp.leftStick.y.ReadValue()) > 0.5f || Mathf.Abs(gp.leftStick.x.ReadValue()) > 0.5f));
#else
                bool navTrigger = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow) ||
                                  Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow) ||
                                  Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.S) ||
                                  Input.GetKeyDown(KeyCode.Tab) ||
                                  Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.5f || Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.5f;
#endif
                if (navTrigger)
                {
                    _hasUserNavigatedChoices = true;
                }

                if (spacePressed && allowSpaceToSubmitChoice)
                {
                    submitPressed = true;
                }

                if (submitPressed)
                {
                    float currentTime = useUnscaledTime ? Time.unscaledTime : Time.time;
                    float timeSinceShown = (_choicesDisplayedTime >= 0f) ? (currentTime - _choicesDisplayedTime) : 0f;

                    bool isSpaceSubmit = spacePressed;
                    bool acceptSubmit = ChoiceInputSafety.ShouldAcceptSubmit(
                        timeSinceShown,
                        choiceInputDelay,
                        isSpaceSubmit,
                        allowSpaceToSubmitChoice,
                        _hasUserNavigatedChoices,
                        requireNavigationBeforeSubmit,
                        Time.frameCount,
                        _choicesDisplayedFrame);

                    if (!acceptSubmit)
                    {
                        submitPressed = false;
                    }
                }

                if (submitPressed)
                {
                    Button? targetBtn = null;
                    if (eventSys != null && eventSys.currentSelectedGameObject != null)
                    {
                        targetBtn = eventSys.currentSelectedGameObject.GetComponent<Button>() ??
                                    eventSys.currentSelectedGameObject.GetComponentInChildren<Button>();
                    }
                    if (targetBtn == null && !_hasUserNavigatedChoices && requireNavigationBeforeSubmit)
                    {
                        return;
                    }
                    if (targetBtn == null)
                    {
                        var firstObj = _activeChoiceButtons.Find(b => b != null && b.activeInHierarchy && b.GetComponentInChildren<Button>() != null && b.GetComponentInChildren<Button>().interactable);
                        if (firstObj != null) targetBtn = firstObj.GetComponentInChildren<Button>();
                    }

                    if (targetBtn != null && targetBtn.interactable)
                    {
                        targetBtn.onClick.Invoke();
                        return;
                    }
                }

                if (eventSys != null && eventSys.currentSelectedGameObject == null)
                {
                    if (navTrigger)
                    {
                        var first = _activeChoiceButtons.Find(b => b != null && b.activeInHierarchy && b.GetComponentInChildren<Button>() != null && b.GetComponentInChildren<Button>().interactable);
                        if (first != null)
                        {
                            var btnComp = first.GetComponentInChildren<Button>();
                            eventSys.SetSelectedGameObject(btnComp != null ? btnComp.gameObject : first);
                        }
                    }
                }
                return;
            }

            // 3. Fast-Forward / Skip Mode
            bool isFastForwardHeld = enableFastForward && IsFastForwardHeld();
            if (isFastForwardHeld)
            {
                IsFastForwarding = true;
                if (_isTyping)
                {
                    CompleteTypingImmediately();
                }

                if (HasSelectableChoices)
                {
                    IsFastForwarding = false;
                    _fastForwardTimer = 0f;
                    return;
                }

                float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                _fastForwardTimer += dt;
                if (_fastForwardTimer >= fastForwardLineDelay)
                {
                    _fastForwardTimer = 0f;
                    AdvanceOrCompleteTyping();
                }

                return;
            }
            else
            {
                IsFastForwarding = false;
                _fastForwardTimer = 0f;
            }

            // 4. Advance dialogue input checks (Keyboard, Gamepad, Mouse & Touch)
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
                bool pointerOverUI = UnityEngine.EventSystems.EventSystem.current != null &&
                                     UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
                bool overDebugHUD = DeveloperDebugHUD.IsPointerOverDebugHUD();

                if (!pointerOverUI && !overDebugHUD && GUIUtility.hotControl == 0)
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
            }
#else
            advancePressed = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.JoystickButton0);
            if (enableClickToAdvance)
            {
                bool pointerOverUI = UnityEngine.EventSystems.EventSystem.current != null &&
                                     (UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject() ||
                                      (Input.touchCount > 0 && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId)));
                bool overDebugHUD = DeveloperDebugHUD.IsPointerOverDebugHUD();

                if (!pointerOverUI && !overDebugHUD && GUIUtility.hotControl == 0)
                {
                    if (Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began))
                    {
                        advancePressed = true;
                    }
                }
            }
#endif

            if (advancePressed)
            {
                AdvanceOrCompleteTyping();
            }
        }

        /// <summary>
        /// Checks whether the primary fast-forward key, secondary keys (Right Control, Tab),
        /// or gamepad Right Shoulder are currently held down.
        /// </summary>
        protected virtual bool IsFastForwardHeld()
        {
            if (!enableFastForward) return false;

#if ENABLE_INPUT_SYSTEM
            var gamepad = Gamepad.current;
            if (gamepad != null && gamepad.rightShoulder.isPressed)
            {
                return true;
            }

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed || keyboard.tabKey.isPressed)
                {
                    return true;
                }
                if (IsFastForwardKeyHeld(fastForwardKey))
                {
                    return true;
                }
            }
#endif
            if (_legacyInputAvailable)
            {
                try
                {
                    if (Input.GetKey(fastForwardKey) || Input.GetKey(KeyCode.RightControl) || Input.GetKey(KeyCode.Tab) || Input.GetKey(KeyCode.JoystickButton5))
                    {
                        return true;
                    }
                }
                catch (InvalidOperationException)
                {
                    _legacyInputAvailable = false;
                }
                catch
                {
                    // Legacy InputManager not enabled or throwing
                }
            }

            return false;
        }

#if ENABLE_INPUT_SYSTEM
        private static bool IsFastForwardKeyHeld(KeyCode keyCode)
        {
            if (Keyboard.current == null || keyCode == KeyCode.None) return false;
            return keyCode switch
            {
                KeyCode.LeftControl => Keyboard.current.leftCtrlKey.isPressed,
                KeyCode.RightControl => Keyboard.current.rightCtrlKey.isPressed,
                KeyCode.Tab => Keyboard.current.tabKey.isPressed,
                KeyCode.Space => Keyboard.current.spaceKey.isPressed,
                KeyCode.LeftShift => Keyboard.current.leftShiftKey.isPressed,
                KeyCode.RightShift => Keyboard.current.rightShiftKey.isPressed,
                KeyCode.LeftAlt => Keyboard.current.leftAltKey.isPressed,
                KeyCode.RightAlt => Keyboard.current.rightAltKey.isPressed,
                _ => TryCheckKeyHeldByName(keyCode)
            };
        }

        private static bool TryCheckKeyHeldByName(KeyCode keyCode)
        {
            if (Keyboard.current == null || keyCode == KeyCode.None) return false;
            try
            {
                if (Enum.TryParse<Key>(keyCode.ToString(), true, out var key) && key != Key.None)
                {
                    var control = Keyboard.current[key];
                    return control != null && control.isPressed;
                }
            }
            catch
            {
                // Key name does not directly map to InputSystem.Key
            }
            return false;
        }
#endif

        /// <summary>
        /// Starts or resumes conversation using the specified StoryAsset and optional starting beat name.
        /// </summary>
        public virtual void StartConversation(StoryAsset story, string? startingBeatName = null, Sprite? customPortrait = null)
        {
            if (dialogueRunner == null)
            {
                UnityEngine.Debug.LogError("[DialogueBox] DialogueRunner is not assigned!");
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

            _activeCustomPortrait = customPortrait;
            if (portraitImage != null)
            {
                portraitImage.sprite = customPortrait;
                portraitImage.gameObject.SetActive(customPortrait != null);
            }

            dialogueRunner.AddDialogueView(this);
            dialogueRunner.StartDialogue(string.IsNullOrEmpty(startingBeatName) ? null : startingBeatName);
        }

        public virtual void SetPortrait(Sprite? portrait)
        {
            _activeCustomPortrait = portrait;
            if (portraitImage == null) return;
            portraitImage.sprite = portrait;
            portraitImage.gameObject.SetActive(portrait != null);
        }

        public override void OnDialogueStarted()
        {
            if (_isDialogueActive) return;
            _isDialogueActive = true;
            // The scene may have changed since Awake (e.g. this box is kept between scenes).
            EnsureValidEventSystem();
            _lastAdvanceFrame = Time.frameCount;
            IsFastForwarding = false;
            _fastForwardTimer = 0f;
            if (_characterNames.Count == 0 && dialogueRunner != null)
            {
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
            }

            if (dialoguePanel != null) dialoguePanel.SetActive(true);

            audioConfig.PlayOpen();
            OnDialogueOpened?.Invoke();
            OnAnyDialogueOpened?.Invoke();
            onDialogueOpened?.Invoke();
        }

        public override void PresentLine(SimLine line, Action onContinue)
        {
            _onContinueCallback = onContinue;
            _pendingChoices = null;
            HandleLineReady(line);
        }

        public override void PresentChoices(IReadOnlyList<SimChoice> choices, Action<string> onChoiceSelected)
        {
            _onChoiceSelectedCallback = onChoiceSelected;
            if (_isTyping)
            {
                _pendingChoices = choices;
            }
            else
            {
                _pendingChoices = null;
                DisplayChoices(choices);
            }
        }

        public override void OnDialogueEnded()
        {
            HandleDialogueEnded();
        }

        /// <summary>
        /// Closes the dialogue UI immediately and halts active dialogue playback.
        /// </summary>
        public virtual void CloseDialogue()
        {
            StopDialogue();
        }

        /// <summary>
        /// Halts dialogue playback immediately, closing the UI panel and clearing active choices.
        /// </summary>
        public virtual void StopDialogue()
        {
            if (dialogueRunner != null && dialogueRunner.IsDialogueActive)
            {
                dialogueRunner.StopDialogue();
            }
            else
            {
                HandleDialogueEnded();
            }
        }

        protected virtual void HandleLineReady(SimLine line)
        {
            _currentLine = line;
            ClearChoices();

            // A line without a character has no speaker: no name and no portrait are shown.
            bool hasSpeaker = !string.IsNullOrWhiteSpace(line.CharId);
            CharacterProfile? profile = hasSpeaker ? FindCharacterProfile(line.CharId) : null;
            _currentLineProfile = profile;

            if (portraitImage != null)
            {
                if (!hasSpeaker)
                {
                    portraitImage.gameObject.SetActive(false);
                    portraitImage.sprite = null;
                }
                else if (profile != null && profile.portrait != null)
                {
                    portraitImage.sprite = profile.portrait;
                    portraitImage.gameObject.SetActive(true);
                }
                else if (_portraitResolver != null)
                {
                    Sprite? p = null;
                    try
                    {
                        p = _portraitResolver.Invoke(line.CharId);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[DialogueBox] Portrait resolver threw exception for CharId '{line.CharId}': {ex.Message}");
                    }

                    if (p != null)
                    {
                        portraitImage.sprite = p;
                        portraitImage.gameObject.SetActive(true);
                    }
                    else if (_activeCustomPortrait != null)
                    {
                        portraitImage.sprite = _activeCustomPortrait;
                        portraitImage.gameObject.SetActive(true);
                    }
                    else
                    {
                        portraitImage.gameObject.SetActive(false);
                        portraitImage.sprite = null;
                    }
                }
                else if (_activeCustomPortrait != null)
                {
                    portraitImage.sprite = _activeCustomPortrait;
                    portraitImage.gameObject.SetActive(true);
                }
                else
                {
                    portraitImage.gameObject.SetActive(false);
                    portraitImage.sprite = null;
                }
            }

            if (speakerNameText != null)
            {
                speakerNameText.gameObject.SetActive(hasSpeaker);
                if (!hasSpeaker)
                {
                    speakerNameText.text = string.Empty;
                }
                else if (profile != null && !string.IsNullOrEmpty(profile.displayName))
                {
                    speakerNameText.text = profile.displayName;
                }
                else if (_characterNames.TryGetValue(line.CharId, out string? charName))
                {
                    speakerNameText.text = charName;
                }
                else if (dialogueRunner != null && dialogueRunner.TryGetCharacterName(line.CharId, out string runnerCharName))
                {
                    _characterNames[line.CharId] = runnerCharName;
                    speakerNameText.text = runnerCharName;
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

        protected virtual IEnumerator TypeTextRoutine(string text)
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
                            if (_currentLineProfile != null)
                            {
                                audioConfig.PlayTypewriterBlip(_currentLineProfile.voiceBlipClip, _currentLineProfile.voicePitch);
                            }
                            else
                            {
                                audioConfig.PlayTypewriterBlip();
                            }
                        }
                    }

                    float mult = (i > 0 && usePunctuationPauses)
                        ? TypewriterCadenceCalculator.GetPunctuationMultiplier(currentChar, nextChar, commaPauseMultiplier, sentencePauseMultiplier, usePunctuationPauses)
                        : 1f;

                    float delay = typingSpeed * mult;
                    if (delay > 0f)
                    {
                        float elapsed = 0f;
                        while (elapsed < delay)
                        {
                            elapsed += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                            yield return null;
                        }
                    }
                }
            }

            _isTyping = false;
            DisplayChoicesIfReady();
        }

        public virtual void AdvanceOrCompleteTyping()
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

            if (HasSelectableChoices)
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

        public virtual void CompleteTypingImmediately()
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

        protected virtual void DisplayChoicesIfReady()
        {
            var choicesToDisplay = _pendingChoices ?? (_currentLine != null && _currentLine.IsLastLine ? _currentLine.Choices : null);
            _pendingChoices = null;

            if (choicesToDisplay != null && choicesToDisplay.Count > 0)
            {
                DisplayChoices(choicesToDisplay);
            }
            else
            {
                if (continueIndicator != null) continueIndicator.SetActive(true);
            }
        }

        protected virtual void DisplayChoices(IReadOnlyList<SimChoice> choices)
        {
            ClearChoices();
            _choicesDisplayedFrame = Time.frameCount;
            _choicesDisplayedTime = useUnscaledTime ? Time.unscaledTime : Time.time;
            _hasUserNavigatedChoices = false;
            if (choicesContainer == null || choiceButtonPrefab == null) return;
            if (continueIndicator != null) continueIndicator.SetActive(false);

            int selectableIndex = 0;
            var interactableButtons = new List<Button>();

            for (int i = 0; i < choices.Count; i++)
            {
                var choice = choices[i];
                bool isConditionMet = choice.ConditionEval?.Result ?? true;
                if (!isConditionMet && !IsDebugInfoActive)
                {
                    continue;
                }

                string? unmetReason = isConditionMet ? null : choice.ConditionEval?.Expression;

                string labelText;
                if (isConditionMet)
                {
                    selectableIndex++;
                    string hotkeyPrefix = (enableKeyboardShortcuts && selectableIndex <= 9 && !string.IsNullOrEmpty(choiceNumberFormat))
                        ? FormatChoiceNumber(selectableIndex)
                        : string.Empty;
                    labelText = hotkeyPrefix + choice.Text;
                    _activeChoiceIds.Add(choice.Id);
                }
                else
                {
                    labelText = choice.Text;
                }

                var btnObj = Instantiate(choiceButtonPrefab, choicesContainer);
                btnObj.SetActive(true);
                if (activeTheme != null) ApplyThemeToChoice(btnObj, activeTheme);
                var btnScript = btnObj.GetComponent<DialogueChoiceButton>();

                if (btnScript != null)
                {
                    btnScript.Setup(
                        choice.Id,
                        labelText,
                        HandleChoiceSelected,
                        isLocked: !isConditionMet,
                        lockReason: unmetReason,
                        onHover: () =>
                        {
                            _hasUserNavigatedChoices = true;
                            audioConfig.PlayChoiceHover();
                        }
                    );
                }

                var uiButton = btnObj.GetComponentInChildren<Button>();
                if (uiButton != null && isConditionMet)
                {
                    interactableButtons.Add(uiButton);
                }

                _activeChoiceButtons.Add(btnObj);
            }

            // Configure explicit vertical and horizontal navigation across interactable buttons
            if (interactableButtons.Count > 0)
            {
                for (int b = 0; b < interactableButtons.Count; b++)
                {
                    var btn = interactableButtons[b];
                    var nav = btn.navigation;
                    nav.mode = Navigation.Mode.Explicit;
                    nav.selectOnUp = (b > 0) ? interactableButtons[b - 1] : interactableButtons[interactableButtons.Count - 1];
                    nav.selectOnDown = (b < interactableButtons.Count - 1) ? interactableButtons[b + 1] : interactableButtons[0];
                    nav.selectOnLeft = nav.selectOnUp;
                    nav.selectOnRight = nav.selectOnDown;
                    btn.navigation = nav;
                }

                // Automatically focus the first interactable button for gamepad/keyboard navigation if enabled
                if (autoFocusFirstChoice)
                {
                    var eventSystem = UnityEngine.EventSystems.EventSystem.current;
                    if (eventSystem != null)
                    {
                        eventSystem.SetSelectedGameObject(interactableButtons[0].gameObject);
                    }
                }
            }

            if (!HasSelectableChoices && continueIndicator != null)
            {
                continueIndicator.SetActive(true);
            }
        }

        private string FormatChoiceNumber(int number)
        {
            try
            {
                return string.Format(choiceNumberFormat, number);
            }
            catch (FormatException)
            {
                // The format is typed in the Inspector; a malformed one falls back to a plain prefix.
                return $"[{number}] ";
            }
        }

        public virtual void SelectChoiceByIndex(int index)
        {
            if (index >= 0 && index < _activeChoiceIds.Count)
            {
                HandleChoiceSelected(_activeChoiceIds[index]);
            }
        }

        protected virtual void HandleChoiceSelected(string choiceId)
        {
            if (_activeChoiceButtons.Count == 0) return;
            audioConfig.PlayChoiceSelect();
            ClearChoices();

            var callback = _onChoiceSelectedCallback;
            _onChoiceSelectedCallback = null;
            _pendingChoices = null;

            if (callback != null && callback != HandleChoiceSelected)
            {
                callback.Invoke(choiceId);
            }
            else if (dialogueRunner != null)
            {
                dialogueRunner.SelectChoice(choiceId);
            }
        }

        protected virtual void ClearChoices()
        {
            _choicesDisplayedFrame = -1;
            _choicesDisplayedTime = -1f;
            _hasUserNavigatedChoices = false;
            foreach (var btn in _activeChoiceButtons)
            {
                if (btn != null) Destroy(btn);
            }
            _activeChoiceButtons.Clear();
            _activeChoiceIds.Clear();
        }

        protected virtual void HandleDialogueEnded()
        {
            if (_typingCoroutine != null)
            {
                StopCoroutine(_typingCoroutine);
                _typingCoroutine = null;
            }
            _isTyping = false;
            _pendingChoices = null;
            _onContinueCallback = null;
            _onChoiceSelectedCallback = null;
            _isDialogueActive = false;
            _currentLine = null;
            IsFastForwarding = false;
            _fastForwardTimer = 0f;
            ClearChoices();
            _activeCustomPortrait = null;
            if (portraitImage != null)
            {
                portraitImage.sprite = null;
                portraitImage.gameObject.SetActive(false);
            }
            if (dialoguePanel != null) dialoguePanel.SetActive(false);

            audioConfig.PlayClose();
            OnDialogueClosed?.Invoke();
            OnAnyDialogueClosed?.Invoke();
            onDialogueClosed?.Invoke();
        }
    }
}
