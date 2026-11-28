#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif
using PoetixSDK.Core;
using PoetixSDK.Core.Diagnostics;
using PoetixSDK.Core.Input;
using PoetixSDK.Core.Typewriter;
using PoetixSDK.Core.Layout;
using PoetixSDK.UI.Audio;
using PoetixSDK.UI.Layout;
using PoetixSDK.UI.Themes;

namespace PoetixSDK.UI
{
    /// <summary>How the Dialogue Box shows choices whose condition is not met.</summary>
    public enum LockedChoiceDisplay
    {
        /// <summary>Not shown.</summary>
        Hidden,

        /// <summary>Shown greyed out; they cannot be picked.</summary>
        GreyedOut,

        /// <summary>Shown greyed out with the theme's lock icon.</summary>
        GreyedOutWithLock,
    }

    /// <summary>
    /// The built-in dialogue box: shows the Dialogue Manager's lines and choices with typing, portraits, themes, layouts,
    /// keys and sounds. It is built on the same public events and calls as a custom dialogue UI
    /// (<see cref="DialogueManager.OnLineReady"/>, <see cref="DialogueManager.OnChoicesReady"/>,
    /// <see cref="DialogueManager.Continue"/>, <see cref="DialogueManager.SelectChoice"/>).
    /// </summary>
    [HelpURL(PoetixDocsUrls.DialogueBox)]
    [AddComponentMenu("Poetix/Dialogue Box")]
    [DisallowMultipleComponent]
    public sealed class DialogueBox : MonoBehaviour
    {
        // Field groups are laid out by DialogueBoxEditor; keep its section lists in sync when adding fields.
        [Tooltip("The Dialogue Manager whose story this box shows. Leave empty to use the one on this object, or else the one in the scene.")]
        [UnityEngine.Serialization.FormerlySerializedAs("dialogueRunner")]
        [SerializeField] private DialogueManager? dialogueManager;

        // UI references
        [SerializeField] private GameObject? dialoguePanel;
        [SerializeField] private TMP_Text? speakerNameText;
        [SerializeField] private TMP_Text? dialogueBodyText;
        [SerializeField] private Image? portraitImage;
        [SerializeField] private GameObject? continueIndicator;
        [Tooltip("Optional continue button or panel click target to advance text.")]
        [SerializeField] private Button? continueButton;

        [SerializeField] private Transform? choicesContainer;
        [Tooltip("Template instantiated for each choice. Needs a Button and a DialogueChoiceButton component.")]
        [SerializeField] private GameObject? choiceButtonPrefab;

        // Typewriter playback
        [Tooltip("Seconds per character. Lower is faster.")]
        [SerializeField] private float typingSpeed = 0.025f;
        [Tooltip("When false, each line appears in full immediately.")]
        [SerializeField] private bool useTypewriter = true;
        [Tooltip("Play the theme's typing sound while letters appear.")]
        [SerializeField] private bool playTypingSound = true;
        [Tooltip("Play the typing sound once every this many letters (spaces are skipped).")]
        [Min(1)]
        [SerializeField] private int typingSoundEvery = 2;
        [Tooltip("Dialogue stops while the game's time is stopped (Time.timeScale = 0).")]
        [SerializeField] private bool pauseWithGameTime = false;

        [Tooltip("Extra seconds after commas, semicolons, colons and dashes while typing. 0 for no pause.")]
        [Range(0f, 0.5f)]
        [SerializeField] private float pauseAfterCommas = TypewriterCadenceCalculator.DefaultPauseAfterCommas;
        [Tooltip("Extra seconds after . ! ? while typing. 0 for no pause.")]
        [Range(0f, 1f)]
        [SerializeField] private float pauseAfterSentences = TypewriterCadenceCalculator.DefaultPauseAfterSentences;

        /// <summary>When true, each line moves on by itself after it has been shown for a while. Choices still wait for the player.</summary>
        [Tooltip("Move to the next line by itself once a line has been shown for a while. Choices still wait for the player, " +
                 "and an Advance key still moves on right away.")]
        [SerializeField] private bool autoAdvance = false;

        [Tooltip("Seconds every line stays on screen after it has finished typing.")]
        [Min(0f)]
        [SerializeField] private float autoAdvanceDelay = 1f;

        [Tooltip("Extra seconds per letter, so longer lines stay up longer.")]
        [Min(0f)]
        [SerializeField] private float autoAdvancePerCharacter = 0.05f;

        [SerializeField] private DialogueAudioConfig audioConfig = new();

        [Tooltip("Active visual styling preset. Supports live editor preview on change.")]
        [SerializeField] private DialogueTheme? activeTheme;

        // Used when the theme is missing (e.g. its asset was deleted): the built-in default theme.
        [SerializeField, HideInInspector] private DialogueTheme? fallbackTheme;

        // True only when "None" was chosen on purpose; a missing theme falls back instead.
        [SerializeField, HideInInspector] private bool noTheme;

        [Tooltip("Where the box, portrait, name and choices go.")]
        [SerializeField] private DialogueLayoutSettings layout = new();

        // The layout last applied to the view, so reloading a scene does not re-apply (and re-save) it.
        [SerializeField, HideInInspector] private string _appliedLayoutKey = string.Empty;

        private DialogueLayoutResult? _layoutResult;
        private Sprite? _shownPortrait;
        private bool _bodyHiddenForChoices;

        [Tooltip("While testing, show every locked choice with the condition it failed, whatever Locked Choices is set to. " +
                 "Editor and Development builds only.")]
        [UnityEngine.Serialization.FormerlySerializedAs("showDebugInfo")]
        [SerializeField] private bool showFailedConditions = false;

        [Tooltip("Space shows the next line, or the rest of the line being typed.")]
        [SerializeField] private bool advanceWithSpace = true;

        [Tooltip("Enter shows the next line, or the rest of the line being typed.")]
        [SerializeField] private bool advanceWithEnter = true;

        [Tooltip("E shows the next line. Off by default because the Dialogue Starter starts conversations with E.")]
        [SerializeField] private bool advanceWithE = false;

        /// <summary>When true, a mouse click or screen tap outside other UI advances the dialogue or finishes typing.</summary>
        [Tooltip("A mouse click or screen tap (outside other UI) shows the next line, or the rest of the line being typed.")]
        [SerializeField] private bool enableClickToAdvance = true;

        [Tooltip("Gamepad A (Cross) shows the next line, or the rest of the line being typed.")]
        [SerializeField] private bool advanceWithGamepad = true;

        [Tooltip("Holding Ctrl fast-forwards.")]
        [SerializeField] private bool fastForwardWithCtrl = true;

        [Tooltip("Holding Tab fast-forwards.")]
        [SerializeField] private bool fastForwardWithTab = true;

        [Tooltip("Holding the gamepad's right shoulder button (RB / R1) fast-forwards.")]
        [SerializeField] private bool fastForwardWithGamepad = true;

        /// <summary>When true, number keys 1-9 pick a choice directly.</summary>
        [Tooltip("Number keys 1-9 pick a choice directly.")]
        [UnityEngine.Serialization.FormerlySerializedAs("enableKeyboardShortcuts")]
        [SerializeField] private bool chooseWithNumberKeys = true;

        /// <summary>When true, the Up and Down arrow keys move between choices.</summary>
        [Tooltip("The Up and Down arrow keys move between choices. Turn off when the arrows move your player.")]
        [SerializeField] private bool navigateWithArrows = true;

        /// <summary>When true, W and S move between choices.</summary>
        [Tooltip("W and S move between choices. Turn off when W and S move your player.")]
        [SerializeField] private bool navigateWithWS = true;

        /// <summary>When true, the gamepad's D-pad and left stick (up and down) move between choices.</summary>
        [Tooltip("The gamepad's D-pad and left stick (up and down) move between choices.")]
        [SerializeField] private bool navigateWithGamepad = true;

        [Tooltip("Enter picks the highlighted choice.")]
        [SerializeField] private bool pickWithEnter = true;

        [Tooltip("Space picks the highlighted choice.")]
        [UnityEngine.Serialization.FormerlySerializedAs("allowSpaceToSubmitChoice")]
        [SerializeField] private bool pickWithSpace = true;

        [Tooltip("Gamepad A (Cross) picks the highlighted choice.")]
        [SerializeField] private bool pickWithGamepad = true;

        [Tooltip("How long choices ignore input after they appear, so a player skipping lines doesn't pick one by accident.")]
        [Range(0.0f, 1.0f)]
        [SerializeField] private float choiceInputDelay = 0.25f;

        /// <summary>When true, the first choice is highlighted when choices appear.</summary>
        [Tooltip("Highlight the first choice when choices appear. When off, nothing is highlighted until the player moves, " +
                 "and the first press of a pick key highlights the first choice instead of picking it.")]
        [SerializeField] private bool autoFocusFirstChoice = true;

        /// <summary>How choices whose condition is not met are shown to players.</summary>
        [Tooltip("How choices whose condition is not met are shown to players. Show Failed Conditions (Debugging section) shows them all, with the condition, while testing.")]
        [SerializeField] private LockedChoiceDisplay lockedChoices = LockedChoiceDisplay.Hidden;

        [Tooltip("Holding a fast-forward key (set under Input & Choices) skips through lines until a choice appears.")]
        [SerializeField] private bool enableFastForward = true;

        [Tooltip("Seconds each line is shown while fast-forwarding.")]
        [Range(0.02f, 0.5f)]
        [SerializeField] private float fastForwardLineDelay = 0.12f;

        /// <summary>Lines move on by themselves once shown for <see cref="AutoAdvanceDelay"/> plus <see cref="AutoAdvancePerCharacter"/> per letter, e.g. for a cutscene. Choices still wait for the player.</summary>
        public bool AutoAdvance { get => autoAdvance; set => autoAdvance = value; }

        /// <summary>Seconds every line stays on screen after it has finished typing, with <see cref="AutoAdvance"/>.</summary>
        public float AutoAdvanceDelay { get => autoAdvanceDelay; set => autoAdvanceDelay = Mathf.Max(0f, value); }

        /// <summary>Extra seconds per letter with <see cref="AutoAdvance"/>, so longer lines stay up longer.</summary>
        public float AutoAdvancePerCharacter { get => autoAdvancePerCharacter; set => autoAdvancePerCharacter = Mathf.Max(0f, value); }

        /// <summary>Seconds per letter while typing. Lower is faster.</summary>
        public float TypingSpeed { get => typingSpeed; set => typingSpeed = Mathf.Max(0f, value); }

        /// <summary>When false, each line appears in full immediately.</summary>
        public bool UseTypewriter { get => useTypewriter; set => useTypewriter = value; }

        /// <summary>Plays the theme's typing sound while a line is typed.</summary>
        public bool PlayTypingSound { get => playTypingSound; set => playTypingSound = value; }

        /// <summary>Plays the typing sound once every this many letters (spaces are skipped).</summary>
        public int TypingSoundEvery { get => typingSoundEvery; set => typingSoundEvery = Mathf.Max(1, value); }

        /// <summary>Space shows the next line, or the rest of the line being typed.</summary>
        public bool AdvanceWithSpace { get => advanceWithSpace; set => advanceWithSpace = value; }

        /// <summary>Enter shows the next line, or the rest of the line being typed.</summary>
        public bool AdvanceWithEnter { get => advanceWithEnter; set => advanceWithEnter = value; }

        /// <summary>E shows the next line, or the rest of the line being typed.</summary>
        public bool AdvanceWithE { get => advanceWithE; set => advanceWithE = value; }

        /// <summary>A mouse click or screen tap (outside other UI) shows the next line, or the rest of the line being typed.</summary>
        public bool EnableClickToAdvance { get => enableClickToAdvance; set => enableClickToAdvance = value; }

        /// <summary>Gamepad A shows the next line, or the rest of the line being typed.</summary>
        public bool AdvanceWithGamepad { get => advanceWithGamepad; set => advanceWithGamepad = value; }

        /// <summary>Holding a fast-forward key skips through lines until a choice appears.</summary>
        public bool EnableFastForward { get => enableFastForward; set => enableFastForward = value; }

        /// <summary>Seconds each line is shown while fast-forwarding.</summary>
        public float FastForwardLineDelay { get => fastForwardLineDelay; set => fastForwardLineDelay = Mathf.Max(0.02f, value); }

        /// <summary>Holding Ctrl fast-forwards.</summary>
        public bool FastForwardWithCtrl { get => fastForwardWithCtrl; set => fastForwardWithCtrl = value; }

        /// <summary>Holding Tab fast-forwards.</summary>
        public bool FastForwardWithTab { get => fastForwardWithTab; set => fastForwardWithTab = value; }

        /// <summary>Holding the gamepad's right shoulder button (RB / R1) fast-forwards.</summary>
        public bool FastForwardWithGamepad { get => fastForwardWithGamepad; set => fastForwardWithGamepad = value; }

        /// <summary>Number keys 1-9 pick a choice directly.</summary>
        public bool ChooseWithNumberKeys { get => chooseWithNumberKeys; set => chooseWithNumberKeys = value; }

        /// <summary>The Up and Down arrow keys move between choices.</summary>
        public bool NavigateWithArrows { get => navigateWithArrows; set => navigateWithArrows = value; }

        /// <summary>W and S move between choices.</summary>
        public bool NavigateWithWS { get => navigateWithWS; set => navigateWithWS = value; }

        /// <summary>The gamepad's D-pad and left stick (up and down) move between choices.</summary>
        public bool NavigateWithGamepad { get => navigateWithGamepad; set => navigateWithGamepad = value; }

        /// <summary>Enter picks the highlighted choice.</summary>
        public bool PickWithEnter { get => pickWithEnter; set => pickWithEnter = value; }

        /// <summary>Space picks the highlighted choice.</summary>
        public bool PickWithSpace { get => pickWithSpace; set => pickWithSpace = value; }

        /// <summary>Gamepad A picks the highlighted choice.</summary>
        public bool PickWithGamepad { get => pickWithGamepad; set => pickWithGamepad = value; }

        /// <summary>How choices whose condition is not met are shown to players.</summary>
        public LockedChoiceDisplay LockedChoices { get => lockedChoices; set => lockedChoices = value; }

#if ENABLE_INPUT_SYSTEM
        [Tooltip("Optional Input System action that replaces the Advance keys (Click / Tap still applies). It also picks the highlighted choice.")]
        [SerializeField] private InputActionReference? advanceAction;

        [Tooltip("Optional Input System action that replaces the Fast Forward keys. Fast-forwards while held.")]
        [SerializeField] private InputActionReference? fastForwardAction;

        [Tooltip("Optional Input System action that replaces the keys that move between choices (Arrows, W / S, Gamepad). " +
                 "A Vector2 (e.g. the UI Navigate action) or an axis: up moves to the previous choice, down to the next.")]
        [SerializeField] private InputActionReference? navigateAction;

        [Tooltip("Optional Input System action that replaces the keys that pick the highlighted choice (Enter, Space, Gamepad A).")]
        [SerializeField] private InputActionReference? pickAction;
#endif

#if ENABLE_INPUT_SYSTEM
        internal InputActionReference? AdvanceAction => advanceAction;
        internal InputActionReference? FastForwardAction => fastForwardAction;
        internal InputActionReference? NavigateAction => navigateAction;
        internal InputActionReference? PickAction => pickAction;
#endif

        /// <summary>True when some key or action uses the highlight: one that moves it, or one that picks the highlighted choice.</summary>
        internal bool UsesChoiceHighlight
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                if (navigateAction != null || pickAction != null || advanceAction != null) return true;
#endif
                return navigateWithArrows || navigateWithWS || navigateWithGamepad || pickWithEnter || pickWithSpace || pickWithGamepad;
            }
        }

        /// <summary>Returns true if dialogue is actively fast-forwarding through text lines.</summary>
        public bool IsFastForwarding { get; private set; }

        private float _fastForwardTimer;
        private float _autoAdvanceElapsed;
        private bool _autoAdvanceFired;

        // Typing, the choice buttons and key reading live in focused helpers; this component wires them together.
        private readonly DialogueTypewriter _typewriter = new();
        private readonly DialogueChoiceList _choices = new();
        private DialogueBoxInput? _input;
        private DialogueBoxInput Keys => _input ??= new DialogueBoxInput(this);
        private Action? _playBlip;

        private SimLine? _currentLine;
        private int _currentLineLength;
        private IReadOnlyList<SimChoice>? _pendingChoices;

        // The manager whose events this box listens to (dialogueManager once resolved in Start).
        private DialogueManager? _connectedManager;
        private static readonly List<DialogueBox> s_enabledBoxes = new();

        /// <summary>True while the current line is still being typed out.</summary>
        private bool IsTyping => _typewriter.IsTyping;

        // Locked choices can still be shown in debug builds. When every choice is locked the path ends,
        // so continuing must stay possible instead of waiting for a pick that can never happen.
        private bool HasSelectableChoices => _choices.HasSelectable;

        [SerializeField, HideInInspector] private DialogueThemeBaseline _themeBaseline = new();
        // The theme last applied to the view, so reloading a scene does not re-apply (and re-save) it.
        [SerializeField, HideInInspector] private DialogueTheme? _appliedTheme;
        private int _lastAdvanceFrame = -1;

        private readonly Dictionary<string, string> _characterNames = new(StringComparer.OrdinalIgnoreCase);
        private Func<string, Sprite?>? _portraitResolver;
        private Func<string, string?>? _speakerNameResolver;
        private Sprite? _activeCustomPortrait;

        /// <summary>Singleton instance of the active DialogueBox in the scene.</summary>
        public static DialogueBox? Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomainReload()
        {
            Instance = null;
            s_enabledBoxes.Clear();
            PlayerSettingsChanged = null;
            s_textScale = 1f;
            s_reduceMotion = false;
        }

        private bool _isDialogueActive;

        /// <summary>
        /// When true, dialogue stops while <c>Time.timeScale</c> is 0 (typing, auto-advance and fast-forward wait). When
        /// false (the default), dialogue keeps running, e.g. in a pause menu that stops time.
        /// </summary>
        public bool PauseWithGameTime { get => pauseWithGameTime; set => pauseWithGameTime = value; }

        /// <summary>
        /// Returns the portrait for a character from the story being played (set on the story asset's Characters list),
        /// or null when it has none.
        /// </summary>
        public Sprite? FindPortrait(string characterId)
        {
            if (string.IsNullOrEmpty(characterId) || dialogueManager == null || dialogueManager.StoryAsset == null) return null;
            return dialogueManager.StoryAsset.GetPortrait(characterId);
        }

        /// <summary>Gets the audio effects configuration for dialogue transitions and typewriter sounds.</summary>
        public DialogueAudioConfig AudioConfig => audioConfig;

        /// <summary>Extra seconds after commas, semicolons, colons and dashes while typing (0 for no pause).</summary>
        public float PauseAfterCommas { get => pauseAfterCommas; set => pauseAfterCommas = Mathf.Max(0f, value); }

        /// <summary>Extra seconds after . ! ? while typing (0 for no pause).</summary>
        public float PauseAfterSentences { get => pauseAfterSentences; set => pauseAfterSentences = Mathf.Max(0f, value); }

        /// <summary>
        /// Gets or sets whether every locked choice is shown with the condition it failed, whatever
        /// <see cref="LockedChoices"/> is set to. Only takes effect in the Editor and Development builds.
        /// </summary>
        public bool ShowFailedConditions { get => showFailedConditions; set => showFailedConditions = value; }

        /// <summary>True while failed conditions are shown: <see cref="ShowFailedConditions"/> is on, in the Editor or a Development build.</summary>
        public bool AreFailedConditionsShown => showFailedConditions && (Application.isEditor || UnityEngine.Debug.isDebugBuild);

        /// <summary>Gets or sets the grace period in seconds after choices appear during which confirmation inputs are ignored.</summary>
        public float ChoiceInputDelay { get => choiceInputDelay; set => choiceInputDelay = Mathf.Max(0f, value); }

        /// <summary>
        /// Gets or sets whether the first choice is highlighted when choices appear. When false, the first press of a pick
        /// key highlights the first choice instead of picking it.
        /// </summary>
        public bool AutoFocusFirstChoice { get => autoFocusFirstChoice; set => autoFocusFirstChoice = value; }

        /// <summary>Gets or sets the active theme, applying it right away. Null shows the layout's own look.</summary>
        public DialogueTheme? ActiveTheme
        {
            get => activeTheme;
            set
            {
                activeTheme = value;
                noTheme = value == null;
                if (value != null) ApplyTheme(value);
                else ClearTheme();
            }
        }

        /// <summary>
        /// The theme the box shows: the active theme, or the built-in default (Modern Minimal) when the active theme is
        /// missing, for example because its asset was deleted. Null only when no theme was chosen on purpose.
        /// </summary>
        public DialogueTheme? EffectiveTheme => activeTheme != null ? activeTheme : noTheme ? null : fallbackTheme;

        /// <summary>The layout settings. After changing them from code, call <see cref="RefreshLayout"/>.</summary>
        public DialogueLayoutSettings Layout => layout;

        /// <summary>Switches to a layout preset and applies it.</summary>
        public void ApplyLayout(LayoutPreset preset)
        {
            layout.UsePreset(preset);
            ApplyStyle(EffectiveTheme);
        }

        /// <summary>Applies the current <see cref="Layout"/> settings (after changing them from code).</summary>
        public void RefreshLayout()
        {
            layout.UpdatePresetFromSettings();
            ApplyStyle(EffectiveTheme);
        }

        // ---------------------------------------------------------------- Player settings
        private static float s_textScale = 1f;
        private static bool s_reduceMotion;

        /// <summary>
        /// Player setting: text size of every dialogue box (1 = the theme's size, 0.75 to 2). Games can offer it in their
        /// own options menu; changing it updates open dialogue boxes right away.
        /// </summary>
        public static float TextScale
        {
            get => s_textScale;
            set
            {
                float clamped = Mathf.Clamp(value, 0.75f, 2f);
                if (Mathf.Approximately(clamped, s_textScale)) return;
                s_textScale = clamped;
                PlayerSettingsChanged?.Invoke();
            }
        }

        /// <summary>
        /// Player setting: turns off the theme's animations (opening, closing, choices appearing, the continue prompt and
        /// choice highlight growth) for every dialogue box.
        /// </summary>
        public static bool ReduceMotion
        {
            get => s_reduceMotion;
            set
            {
                if (s_reduceMotion == value) return;
                s_reduceMotion = value;
                PlayerSettingsChanged?.Invoke();
            }
        }

        /// <summary>Raised when <see cref="TextScale"/> or <see cref="ReduceMotion"/> changes.</summary>
        public static event Action? PlayerSettingsChanged;

        // ---------------------------------------------------------------- Theme application
        private DialogueBoxParts? _parts;
        private DialogueChoiceStyle? _choiceStyle;
        private readonly DialogueBoxAnimator _animator = new();

        /// <summary>The parts of this box's layout that themes style.</summary>
        public DialogueBoxParts Parts => _parts ??= DialogueBoxParts.Find(dialoguePanel, speakerNameText, dialogueBodyText, portraitImage,
            continueIndicator, choicesContainer);

        /// <summary>
        /// Applies the specified theme to the dialogue box: fonts, panel, name plate, portrait frame, choices, continue
        /// prompt, dimmer, motion and sounds.
        /// </summary>
        /// <remarks>
        /// The box's un-themed look is captured the first time a theme is applied and restored before every later
        /// application, so switching themes never leaves styling from the previous theme behind. Choice buttons are styled
        /// per spawned instance; the choice prefab itself is never modified.
        /// </remarks>
        public void ApplyTheme(DialogueTheme theme)
        {
            if (theme == null) return;
            ApplyStyle(theme);
        }

        /// <summary>
        /// Removes the active theme and restores the view to the state it had before any theme was applied.
        /// </summary>
        public void ClearTheme()
        {
            activeTheme = null;
            noTheme = true;
            ApplyStyle(null);
        }

        // The view's look, in order: the un-themed baseline, the layout (where parts go), the theme (how they look), and the
        // player's text size. Text size and motion settings only apply in Play Mode.
        private void ApplyStyle(DialogueTheme? theme)
        {
            float textScale = Application.isPlaying ? TextScale : 1f;
            var parts = Parts;
            DialogueThemeApplier.RestoreBaseline(parts, _themeBaseline);
            var metrics = LayoutMetrics(theme, parts);
            _layoutResult = DialogueLayoutApplier.Apply(layout, parts, metrics);
            _nameShift = 0f;
            _appliedLayoutKey = layout.Key;
            DialogueThemeApplier.ApplyTheme(theme, parts, _themeBaseline, textScale, namePlatePlacedByLayout: _layoutResult != null);
            if (_layoutResult != null && !_layoutResult.ShowPanel) DialogueLayoutApplier.HidePanel(parts);
            _appliedTheme = theme;
            // The name plate's size is only known once the theme (font, padding, text size) is on it; the line and the
            // choices then make room for it.
            if (_layoutResult != null)
            {
                float plateHeight = DialogueLayoutApplier.MeasureNamePlate(parts);
                if (plateHeight > 1f && Mathf.Abs(plateHeight - metrics.NamePlateHeight) > 0.5f)
                {
                    metrics.NamePlateHeight = plateHeight;
                    _layoutResult = DialogueLayoutCalculator.Calculate(layout.ToOptions(), metrics);
                    DialogueLayoutApplier.ApplyNameRoom(_layoutResult, parts);
                }
            }
            ApplyPortraitLayout();
            FitPanelToLine();

            if (theme != null)
            {
                _choiceStyle = DialogueChoiceStyle.From(theme, ChoiceBaseFontSize(), textScale);
            }
            else
            {
                _choiceStyle = null;
            }
            audioConfig.UseTheme(theme);
            _animator.SetContinueAnimation(theme != null ? theme.continueAnimation : ContinuePromptAnimation.None);
            RefreshContinueKey();
            _choices.DiscardPooledButtons();
            // Choices already on screen take the new style too, including the theme's way of numbering them.
            foreach (var shown in _choices.ShownButtons)
            {
                if (shown != null) StyleChoice(shown);
            }
            if (_choices.IsShowing && _shownChoices != null) _choices.Relabel(BuildChoiceEntries(_shownChoices, _shownIncludeLocked));
            UpdateChoiceListPanel();
        }

        // The theme's choice list background is only drawn while choices are shown in that list (not inside the box).
        private void UpdateChoiceListPanel()
        {
            var listPanel = Parts.ChoiceListPanel;
            if (listPanel == null) return;
            var theme = EffectiveTheme;
            listPanel.enabled = theme != null && theme.choiceListPanel.IsVisible && _choices.IsShowing && ChoicesParent == choicesContainer;
        }

        // The choices on screen, kept so their labels can be rebuilt when the theme changes.
        private IReadOnlyList<SimChoice>? _shownChoices;
        private bool _shownIncludeLocked;

        /// <summary>The number prefix used when the theme sets no Number Format of its own.</summary>
        internal const string DefaultChoiceNumberFormat = "[{0}] ";

        // The theme decides how numbers look: a prefix in its format, numerals and color, a badge, or none. Both only
        // while number keys are on.
        private List<ChoiceDisplayEntry> BuildChoiceEntries(IReadOnlyList<SimChoice> choices, bool includeLocked)
        {
            var theme = EffectiveTheme;
            bool noPrefix = theme != null && theme.choiceNumberStyle != ChoiceNumberStyle.Prefix;
            string? format = !chooseWithNumberKeys || noPrefix ? null
                : theme != null && !string.IsNullOrEmpty(theme.choiceNumberFormat) ? theme.choiceNumberFormat : DefaultChoiceNumberFormat;
            var numerals = theme != null ? theme.choiceNumerals : ChoiceNumerals.Arabic;
            string? color = theme != null && theme.choiceNumberColor.a > 0.001f ? "#" + ColorUtility.ToHtmlStringRGBA(theme.choiceNumberColor) : null;
            var entries = ChoiceDisplayBuilder.Build(choices, includeLocked, format, numerals, color);
            if (!chooseWithNumberKeys)
            {
                // The number tells the player which key picks the choice; with number keys off there is none (no badge either).
                for (int i = 0; i < entries.Count; i++)
                {
                    var entry = entries[i];
                    entries[i] = new ChoiceDisplayEntry(entry.Id, entry.Label, entry.IsLocked, entry.LockReason);
                }
            }
            return entries;
        }

        /// <summary>
        /// Name of the key that continues, for the theme's key hint: the Advance action's first binding when one is set,
        /// otherwise the first enabled Advance key. Empty when only clicking continues.
        /// </summary>
        public string ContinueKeyName
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var action = advanceAction != null ? advanceAction.action : null;
                if (action != null)
                {
                    string display = action.GetBindingDisplayString();
                    int separator = display.IndexOf(" | ", StringComparison.Ordinal);
                    if (separator >= 0) display = display.Substring(0, separator);
                    if (!string.IsNullOrWhiteSpace(display)) return display.Trim().ToUpperInvariant();
                }
#endif
                if (advanceWithSpace) return "SPACE";
                if (advanceWithEnter) return "ENTER";
                if (advanceWithE) return "E";
                if (advanceWithGamepad) return "A";
                return string.Empty;
            }
        }

        private void RefreshContinueKey()
        {
            var keyText = Parts.ContinueKeyText;
            if (keyText == null) return;
            string key = ContinueKeyName;
            keyText.text = key;
            if (key.Length == 0 && Parts.ContinueKey != null) Parts.ContinueKey.gameObject.SetActive(false);
        }

        // The theme's padding (or the layout prefab's own, without a theme) for the layout to work with.
        private static DialogueLayoutMetrics LayoutMetrics(DialogueTheme? theme, DialogueBoxParts parts)
        {
            var metrics = DialogueLayoutMetrics.Default;
            if (theme != null)
            {
                metrics.ContentPaddingTop = theme.contentPadding.top;
                metrics.ContentPaddingBottom = theme.contentPadding.bottom;
                metrics.ContentPaddingSide = theme.contentPadding.left;
                if (theme.shadowOnChoices && theme.shadowColor.a > 0.001f) metrics.ChoiceOverhang = -theme.shadowOffset.y;
            }
            else if (parts.Content != null)
            {
                metrics.ContentPaddingTop = -parts.Content.offsetMax.y;
                metrics.ContentPaddingBottom = parts.Content.offsetMin.y;
                metrics.ContentPaddingSide = parts.Content.offsetMin.x;
            }
            return metrics;
        }

        private float ChoiceBaseFontSize()
        {
            var text = choiceButtonPrefab != null ? choiceButtonPrefab.GetComponentInChildren<TMP_Text>(true) : null;
            return text != null ? text.fontSize : 18f;
        }

        private void HandlePlayerSettingsChanged()
        {
            if (this == null) return;
            ApplyStyle(EffectiveTheme);
        }

        /// <summary>
        /// Validates that all glyphs in candidateText exist in the given text component's font asset (or its fallbacks).
        /// If missing glyphs are detected, resolves to a font-safe indicator glyph to prevent TextMeshPro missing character warnings.
        /// </summary>
        internal static string ResolveSafeIndicatorText(TMP_Text textComponent, string candidateText)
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
        // Added by hand (not from the prefab): use the built-in default theme as the fallback.
        private void Reset()
        {
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets("ModernMinimal t:DialogueTheme"))
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid).Replace('\\', '/');
                if (!path.EndsWith("/Themes/BuiltIn/ModernMinimal/ModernMinimal.asset")) continue;
                fallbackTheme = UnityEditor.AssetDatabase.LoadAssetAtPath<DialogueTheme>(path);
                break;
            }
        }

        private void OnValidate()
        {
            // The box's Canvas is on a child and draws over the screen, so a plain Transform here moves nothing.
            // A box of your own on a Rect Transform keeps it: there, it does place the box.
            if (!(transform is RectTransform) && (transform.hideFlags & HideFlags.HideInInspector) == 0)
            {
                transform.hideFlags |= HideFlags.HideInInspector;
            }

            // Opening a scene also calls OnValidate; the theme is only re-applied when the field changed, so loading a scene
            // never modifies it. Edits to the theme asset itself arrive through DialogueTheme.Changed (see the editor).
            // Deferred: modifying other components from inside OnValidate triggers Unity warnings.
            layout.UpdatePresetFromSettings();
            // Only parts already found: looking them up here would cache them before a new component's references are set.
            var keyText = _parts?.ContinueKeyText;
            bool keyHintStale = keyText != null && keyText.text != ContinueKeyName;
            if (EffectiveTheme == _appliedTheme && layout.Key == _appliedLayoutKey && !keyHintStale)
            {
                UnityEditor.EditorApplication.delayCall -= RestoreThemeFonts;
                UnityEditor.EditorApplication.delayCall += RestoreThemeFonts;
                return;
            }
            UnityEditor.EditorApplication.delayCall -= RefreshThemePreview;
            UnityEditor.EditorApplication.delayCall += RefreshThemePreview;
        }

        // Theme fonts are made in memory (ThemeFonts), so they are not saved with the scene. When a scene is opened, the
        // theme is applied again without marking anything changed, so the Scene view shows the theme's fonts.
        private void RestoreThemeFonts()
        {
            if (this == null) return;
            var theme = EffectiveTheme;
            if (theme == null || Parts.Body == null) return;
            var expected = ThemeFonts.Resolve(theme.body);
            if (expected != null && Parts.Body.font != expected) ApplyStyle(theme);
        }

        /// <summary>Re-applies the theme in the editor and records the changes so they are saved (also as prefab overrides).</summary>
        internal void RefreshThemePreview()
        {
            if (this == null) return;
            ApplyStyle(EffectiveTheme);

            if (Application.isPlaying) return;
            var touched = new List<UnityEngine.Object> { this };
            touched.AddRange(Parts.StyledObjects());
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

        /// <summary>
        /// Editor previews: shows the panel with sample content without running the dialogue (no Awake or Start in the
        /// preview scene). Choice <paramref name="highlightedChoice"/> is drawn highlighted.
        /// </summary>
        internal void ShowPreview(string speaker, string line, IReadOnlyList<SimChoice> choices, Sprite? portrait, int highlightedChoice)
        {
            ApplyStyle(EffectiveTheme);
            SetPanelVisible(true);
            ShowPortrait(portrait);
            if (speakerNameText != null) speakerNameText.text = speaker;
            if (dialogueBodyText != null)
            {
                dialogueBodyText.text = line;
                dialogueBodyText.maxVisibleCharacters = int.MaxValue;
                FitPanelToLine();
            }
            if (continueIndicator != null) continueIndicator.SetActive(choices.Count == 0);
            var choicesParent = ChoicesParent;
            if (choices.Count > 0 && choicesParent != null && choiceButtonPrefab != null)
            {
                if (choicesParent == Parts.InlineChoices && dialogueBodyText != null) dialogueBodyText.gameObject.SetActive(false);
                _shownChoices = choices;
                _shownIncludeLocked = true;
                var entries = BuildChoiceEntries(choices, includeLocked: true);
                _choices.Show(entries, choicesParent, choiceButtonPrefab, 0f, navigation: false, highlightFirst: false, StyleChoice,
                    _ => { }, () => { }, () => false, showLockDetails: false, showLockIcon: true);
                UpdateChoiceListPanel();
                var shown = _choices.ShownButtons;
                if (highlightedChoice >= 0 && highlightedChoice < shown.Count)
                {
                    var button = shown[highlightedChoice].GetComponent<DialogueChoiceButton>();
                    if (button != null) button.SetPreviewHighlight(true);
                }
            }
        }
#endif

        /// <summary>Gets or sets the continue button component.</summary>
        public Button? ContinueButton { get => continueButton; set => continueButton = value; }

        /// <summary>Gets or sets the choice button template or prefab component.</summary>
        public GameObject? ChoiceButtonPrefab { get => choiceButtonPrefab; set => choiceButtonPrefab = value; }

        /// <summary>
        /// Lets game code pick the portrait shown for a character, e.g. a silhouette until the player has met them. Called
        /// with the character's ID for every line with a character; return null to show the usual portrait (the story's,
        /// else <see cref="SetPortrait"/>'s). Pass null to remove the callback.
        /// </summary>
        public void SetPortraitResolver(Func<string, Sprite?>? resolver)
        {
            _portraitResolver = resolver;
        }

        /// <summary>
        /// Lets game code pick the name shown for a character, e.g. "???" until the player has met them. Called with the
        /// character's ID for every line with a character; return null to show the story's name, or an empty string for no
        /// name plate. Pass null to remove the callback.
        /// </summary>
        public void SetSpeakerNameResolver(Func<string, string?>? resolver)
        {
            _speakerNameResolver = resolver;
        }

        private void Awake()
        {
            Instance = this;
            if (dialoguePanel != null) dialoguePanel.SetActive(false);

            if (continueButton != null)
            {
                continueButton.onClick.AddListener(AdvanceFromClick);
            }
            if (continueIndicator != null)
            {
                var indicatorBtn = continueIndicator.GetComponent<Button>();
                if (indicatorBtn != null && indicatorBtn != continueButton)
                {
                    indicatorBtn.onClick.AddListener(AdvanceFromClick);
                }
            }
            if (dialoguePanel != null)
            {
                var panelBtn = dialoguePanel.GetComponent<Button>();
                if (panelBtn != null && panelBtn != continueButton)
                {
                    panelBtn.onClick.AddListener(AdvanceFromClick);
                }
            }

#if ENABLE_INPUT_SYSTEM
            DialogueKeys.Enable(advanceAction);
            DialogueKeys.Enable(fastForwardAction);
            DialogueKeys.Enable(navigateAction);
            DialogueKeys.Enable(pickAction);
#endif
            audioConfig.Initialize(gameObject);
            // Theme audio clips are not serialized, so the theme is applied again at runtime (with the player's text size).
            ApplyStyle(EffectiveTheme);
            _animator.Bind(dialoguePanel, Parts.Dimmer != null ? Parts.Dimmer.gameObject : null, continueIndicator,
                choicesContainer != null ? choicesContainer.gameObject : null, Parts.LargePortrait != null ? Parts.LargePortrait.gameObject : null);
            SetPanelVisible(false);
            EnsureValidEventSystem();
        }

        // EventSystem this box created because the scene had none. It is a child of the box so it stays with it (also
        // when the box is kept between scenes), and it is switched off whenever the scene has an EventSystem of its own.
        private GameObject? _ownEventSystem;

        /// <summary>
        /// Clicking and navigating choices needs an EventSystem. Uses the scene's own when there is one; otherwise
        /// creates one at play time, so scenes do not need to contain one.
        /// </summary>
        private void EnsureValidEventSystem()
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

        private void OnEnable()
        {
            PlayerSettingsChanged += HandlePlayerSettingsChanged;
            if (!s_enabledBoxes.Contains(this)) s_enabledBoxes.Add(this);
        }

        private void OnDisable()
        {
            PlayerSettingsChanged -= HandlePlayerSettingsChanged;
            s_enabledBoxes.Remove(this);
            // Typing is driven by Update, so it simply waits while the box is disabled and resumes afterwards.
            ResetFastForward();
        }

        private void Start()
        {
            if (dialogueManager == null) dialogueManager = GetComponent<DialogueManager>();
            // Follows the Dialogue Manager kept between scenes when this scene's own copy is being replaced.
            dialogueManager = DialogueManager.Resolve(dialogueManager);
            if (dialogueManager == null)
            {
#if UNITY_2023_1_OR_NEWER
                dialogueManager = UnityEngine.Object.FindAnyObjectByType<DialogueManager>();
#else
                dialogueManager = UnityEngine.Object.FindObjectOfType<DialogueManager>();
#endif
            }

            if (dialogueManager != null)
            {
                Connect(dialogueManager);
                WarnIfRunnerHasOtherDialogueBox(dialogueManager);
            }
        }

        /// <summary>The Dialogue Manager this box shows, once connected at play time.</summary>
        internal DialogueManager? ConnectedManager => _connectedManager;

        /// <summary>The dialogue boxes that are enabled, for the editor's "connected boxes" list.</summary>
        internal static IReadOnlyList<DialogueBox> EnabledBoxes => s_enabledBoxes;

        private void Connect(DialogueManager manager)
        {
            if (_connectedManager == manager) return;
            Disconnect();
            _connectedManager = manager;
            manager.OnDialogueStarted += HandleManagerStarted;
            manager.OnLineReady += ShowLine;
            manager.OnChoicesReady += ShowChoices;
            manager.OnDialogueEnded += HandleDialogueEnded;

            // A box that connects in the middle of a conversation (e.g. in a newly loaded scene) catches up.
            if (!manager.IsDialogueActive) return;
            HandleManagerStarted();
            var line = manager.CurrentLine;
            bool isTransitionLine = line != null && string.IsNullOrEmpty(line.LineId) && string.IsNullOrWhiteSpace(line.Text);
            if (line != null && !isTransitionLine) ShowLine(line);
            if (manager.CurrentChoices.Count > 0) ShowChoices(manager.CurrentChoices);
        }

        private void Disconnect()
        {
            if (_connectedManager == null) return;
            _connectedManager.OnDialogueStarted -= HandleManagerStarted;
            _connectedManager.OnLineReady -= ShowLine;
            _connectedManager.OnChoicesReady -= ShowChoices;
            _connectedManager.OnDialogueEnded -= HandleDialogueEnded;
            _connectedManager = null;
        }

        private void WarnIfRunnerHasOtherDialogueBox(DialogueManager runner)
        {
            foreach (var other in s_enabledBoxes)
            {
                if (other != null && other != this && other._connectedManager == runner)
                {
                    Debug.LogWarning($"[DialogueBox] '{name}' and '{other.name}' are both connected to the Dialogue Manager " +
                                     $"'{runner.name}', so every line is shown in two dialogue boxes. Remove or disable one of them.", this);
                    return;
                }
            }
        }

        private void OnDestroy()
        {
            Disconnect();

            // A newly loaded scene's copy claims Instance in Awake and is then destroyed in favor of the box kept between
            // scenes, so Instance goes back to a box that is still alive.
            if (Instance == this)
            {
                Instance = s_enabledBoxes.Count > 0 ? s_enabledBoxes[s_enabledBoxes.Count - 1] : null;
            }
        }

        private float DeltaTime => pauseWithGameTime ? Time.deltaTime : Time.unscaledDeltaTime;

        private float Now => pauseWithGameTime ? Time.time : Time.unscaledTime;

        private void Update()
        {
            _animator.Tick(Time.unscaledDeltaTime);
            if (!_isDialogueActive)
            {
                ResetFastForward();
                return;
            }

            // Typing continues while input is blocked (e.g. a pause menu that keeps time running).
            if (_typewriter.IsTyping)
            {
                _playBlip ??= () => audioConfig.PlayTypewriterBlip();
                if (_typewriter.Tick(DeltaTime, playTypingSound ? _playBlip : null)) DisplayChoicesIfReady();
            }

            if (DialogueInput.IsBlocked)
            {
                ResetFastForward();
                return;
            }

            // Choices on screen: keys pick or move between choices instead of advancing.
            if (HasSelectableChoices)
            {
                ResetFastForward();
                HandleChoiceInput();
                return;
            }

            if (IsFastForwardHeld())
            {
                TickFastForward();
                return;
            }
            ResetFastForward();

            if (WasAdvancePressed())
            {
                AdvanceOrCompleteTyping();
                return;
            }

            TickAutoAdvance();
        }

        // Fast forward shows each line briefly and stops at the next choice.
        private void TickFastForward()
        {
            IsFastForwarding = true;
            if (IsTyping) CompleteTypingImmediately();
            if (HasSelectableChoices)
            {
                ResetFastForward();
                return;
            }

            _fastForwardTimer += DeltaTime;
            if (_fastForwardTimer >= fastForwardLineDelay)
            {
                _fastForwardTimer = 0f;
                AdvanceOrCompleteTyping();
            }
        }

        private void ResetFastForward()
        {
            IsFastForwarding = false;
            _fastForwardTimer = 0f;
        }

        // Auto-advance waits until the line has finished typing, then for its delay (paused while input is blocked).
        // It fires once per line; the next line starts a new wait.
        private void TickAutoAdvance()
        {
            if (!autoAdvance || IsTyping || _currentLine == null || _autoAdvanceFired) return;

            _autoAdvanceElapsed += DeltaTime;
            if (_autoAdvanceElapsed >= AutoAdvanceCalculator.GetDelay(_currentLineLength, autoAdvanceDelay, autoAdvancePerCharacter))
            {
                _autoAdvanceFired = true;
                AdvanceOrCompleteTyping();
            }
        }

        /// <summary>Number keys, moving between choices, and picking the highlighted choice.</summary>
        private void HandleChoiceInput()
        {
            var input = Keys.ReadChoiceInput();
            if (input.NumberIndex >= 0)
            {
                if (CanPickChoice()) SelectChoiceByIndex(input.NumberIndex);
                return;
            }

            if (input.Step != 0) _choices.Step(input.Step);

            var eventSys = UnityEngine.EventSystems.EventSystem.current;
            if (input.Submit)
            {
                Button? targetBtn = null;
                if (eventSys != null && eventSys.currentSelectedGameObject != null)
                {
                    targetBtn = eventSys.currentSelectedGameObject.GetComponent<Button>() ??
                                eventSys.currentSelectedGameObject.GetComponentInChildren<Button>();
                }
                // Only a highlighted choice is picked. With nothing highlighted, the press highlights the first one.
                if (targetBtn == null)
                {
                    _choices.Step(1);
                    _highlightedByPickFrame = Time.frameCount;
                    return;
                }

                // The click goes through the same check as a mouse click (CanPickChoiceFromButton).
                if (targetBtn.interactable) targetBtn.onClick.Invoke();
            }
        }

        // The frame a pick key highlighted the first choice, so the Event System does not press it in the same frame.
        private int _highlightedByPickFrame = -1;

        /// <summary>
        /// Whether a choice may be picked right now. Every way of picking one (number keys, Enter, Space, gamepad, mouse,
        /// and the Event System pressing a highlighted button) goes through this, so <see cref="choiceInputDelay"/> always applies.
        /// Which keys may pick is decided where they are read (<see cref="DialogueBoxInput.WasPickPressed"/>).
        /// </summary>
        private bool CanPickChoice()
        {
            float timeSinceShown = _choices.ShownTime >= 0f ? Now - _choices.ShownTime : 0f;
            return ChoiceInputSafety.ShouldAcceptSubmit(
                timeSinceShown,
                choiceInputDelay,
                isSpaceKey: false,
                allowSpaceToSubmit: true,
                hasUserNavigated: true,
                requireNavigationBeforeSubmit: false,
                Time.frameCount,
                _choices.ShownFrame);
        }

        /// <summary>Called by a choice button before it is pressed, whether by the mouse, the Event System or this box.</summary>
        private bool CanPickChoiceFromButton()
        {
            // Mouse clicks and the Event System's Submit reach the buttons directly, so the input block is checked here too.
            if (DialogueInput.IsBlocked) return false;
            if (!DialogueKeys.WasPointerClicked())
            {
                // Unity's Event System presses the highlighted button with its own Submit keys; only the keys allowed in
                // Input & Choices (or the Pick action) may pick a choice, and not the press that just highlighted it.
                if (!Keys.WasPickPressed() || _highlightedByPickFrame == Time.frameCount) return false;
            }
            return CanPickChoice();
        }

        /// <summary>True on the frame an Advance key, the Advance action, or a click / tap outside other UI was pressed.</summary>
        private bool WasAdvancePressed() => Keys.WasAdvancePressed();

        /// <summary>True while a Fast Forward key or the Fast Forward action is held (and fast forward is allowed).</summary>
        private bool IsFastForwardHeld() => Keys.IsFastForwardHeld();

        /// <summary>
        /// Sets the portrait used for lines whose character has no portrait of its own (on the story or from the
        /// portrait resolver), and shows it now.
        /// </summary>
        public void SetPortrait(Sprite? portrait)
        {
            _activeCustomPortrait = portrait;
            ShowPortrait(portrait);
        }

        private void CacheCharacterNames()
        {
            var parsedStory = dialogueManager != null ? dialogueManager.GetOrParseStory() : null;
            if (parsedStory?.Characters == null) return;
            foreach (var c in parsedStory.Characters)
            {
                if (!string.IsNullOrEmpty(c.Id))
                {
                    _characterNames[c.Id] = c.Name ?? string.Empty;
                }
            }
        }

        /// <summary>Opens the box when the Dialogue Manager starts a conversation.</summary>
        private void HandleManagerStarted()
        {
            if (_isDialogueActive) return;
            _isDialogueActive = true;
            // The scene may have changed since Awake (e.g. this box is kept between scenes).
            EnsureValidEventSystem();
            _lastAdvanceFrame = Time.frameCount;
            ResetFastForward();
            // The story may have changed since the last conversation (Poetix.Play(story, ...)).
            _characterNames.Clear();
            CacheCharacterNames();

            SetPanelVisible(true);
            _animator.Open(EffectiveTheme);

            audioConfig.PlayOpen();
        }

        /// <summary>Shows a line the Dialogue Manager has ready (<see cref="DialogueManager.OnLineReady"/>).</summary>
        private void ShowLine(SimLine line)
        {
            _pendingChoices = null;
            HandleLineReady(line);
        }

        /// <summary>
        /// Shows the choices the Dialogue Manager has ready (<see cref="DialogueManager.OnChoicesReady"/>), once the line
        /// before them has finished typing.
        /// </summary>
        private void ShowChoices(IReadOnlyList<SimChoice> choices)
        {
            if (IsTyping)
            {
                _pendingChoices = choices;
            }
            else
            {
                _pendingChoices = null;
                DisplayChoices(choices);
            }
        }

        /// <summary>
        /// Halts dialogue playback immediately, closing the UI panel and clearing active choices.
        /// </summary>
        public void StopDialogue()
        {
            if (dialogueManager != null && dialogueManager.IsDialogueActive)
            {
                dialogueManager.StopDialogue();
            }
            else
            {
                HandleDialogueEnded();
            }
        }

        private void HandleLineReady(SimLine line)
        {
            _currentLine = line;
            _autoAdvanceElapsed = 0f;
            _autoAdvanceFired = false;
            ClearChoices();

            ShowPortrait(ResolvePortrait(line));

            // A line without a character has no speaker: no name and no portrait are shown. A character without a name
            // shows no name plate either; IDs are never shown.
            string speakerName = string.IsNullOrWhiteSpace(line.CharacterId) ? string.Empty : ResolveSpeakerName(line.CharacterId);
            if (speakerNameText != null)
            {
                var speakerRoot = Parts.SpeakerRoot;
                if (speakerRoot != null) speakerRoot.SetActive(speakerName.Length > 0);
                speakerNameText.text = speakerName;
            }

            if (dialogueBodyText == null)
            {
                _currentLineLength = line.Text.Length;
                DisplayChoicesIfReady();
                return;
            }

            if (useTypewriter && gameObject.activeInHierarchy)
            {
                if (continueIndicator != null) continueIndicator.SetActive(false);
                _typewriter.Begin(dialogueBodyText, line.Text, new TypewriterSettings
                {
                    SecondsPerCharacter = typingSpeed,
                    PauseAfterCommas = pauseAfterCommas,
                    PauseAfterSentences = pauseAfterSentences,
                    BlipEvery = Mathf.Max(1, typingSoundEvery),
                });
                _currentLineLength = _typewriter.VisibleCharacterCount;
            }
            else
            {
                _typewriter.Stop();
                dialogueBodyText.text = line.Text;
                dialogueBodyText.maxVisibleCharacters = int.MaxValue;
                dialogueBodyText.ForceMeshUpdate();
                _currentLineLength = dialogueBodyText.textInfo.characterCount;
                DisplayChoicesIfReady();
            }
            FitPanelToLine();
        }

        // Without a panel the box fits its line: the name and line then sit at the box's screen edge, however long the
        // line, and the continue prompt stays below it. With a panel (or choices inside it) the layout's height is kept.
        private void FitPanelToLine()
        {
            if (_layoutResult == null || _layoutResult.ShowPanel || _layoutResult.ChoicesInsideBox || dialogueBodyText == null) return;
            var panel = Parts.Panel;
            if (panel == null) return;
            var panelRect = panel.rectTransform;
            var body = dialogueBodyText.rectTransform;
            // Everything in the panel but the line: the paddings and the room for the name above it.
            float around = panelRect.rect.height - body.rect.height;
            float prompt = continueIndicator != null ? ((RectTransform)continueIndicator.transform).rect.height : 0f;
            float line = dialogueBodyText.GetPreferredValues(dialogueBodyText.text, body.rect.width, 0f).y;
            panelRect.sizeDelta = new Vector2(panelRect.sizeDelta.x, around + line + prompt);
        }

        // The portrait for a line: the portrait resolver's when it gives one, else the story's portrait for the character,
        // else the conversation's custom portrait (SetPortrait). A line without a character has none.
        private Sprite? ResolvePortrait(SimLine line)
        {
            if (string.IsNullOrWhiteSpace(line.CharacterId)) return null;

            Sprite? portrait = null;
            if (_portraitResolver != null)
            {
                try
                {
                    portrait = _portraitResolver.Invoke(line.CharacterId);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
            if (portrait == null) portrait = FindPortrait(line.CharacterId);
            return portrait != null ? portrait : _activeCustomPortrait;
        }

        private float _textAreaLeft = float.NaN;

        // How far the name plate is moved from where the layout put it, to follow a large portrait's width.
        private float _nameShift;

        // Shows the portrait where the layout puts it: in the box (Left/Right), large beside it, or not at all. Without an
        // in-box portrait the frame is hidden and the name and line use its space.
        private void ShowPortrait(Sprite? portrait)
        {
            _shownPortrait = portrait;
            bool inBox = portrait != null && (_layoutResult == null || _layoutResult.InBoxPortrait);
            bool large = portrait != null && _layoutResult != null && _layoutResult.LargePortrait;

            if (portraitImage != null)
            {
                portraitImage.sprite = portrait;
                portraitImage.gameObject.SetActive(inBox);
            }
            var frame = Parts.PortraitFrame;
            if (frame != null) frame.gameObject.SetActive(inBox);

            var largeImage = Parts.LargePortrait;
            // How much narrower than its room the large portrait is, once sized to the image; the text moves in by as much.
            float largeSpare = 0f;
            if (largeImage != null)
            {
                largeImage.sprite = portrait;
                largeImage.preserveAspect = true;
                largeImage.gameObject.SetActive(large);
                if (large)
                {
                    var room = _layoutResult!.LargePortraitRect.Size;
                    var fit = DialogueLayoutCalculator.FitLargePortrait(room, portrait!.rect.width, portrait.rect.height);
                    largeImage.rectTransform.sizeDelta = new Vector2(fit.X, fit.Y);
                    largeSpare = room.X - fit.X;
                }
            }

            // A name on the edge beside a portrait standing on the box follows the portrait's width, and goes back to the
            // box's corner for lines without one.
            var plate = Parts.NamePlate;
            if (plate != null && _layoutResult != null && _layoutResult.NameShiftForPortrait > 0f)
            {
                float nameShift = large ? -largeSpare : -_layoutResult.NameShiftForPortrait;
                plate.rectTransform.anchoredPosition += new Vector2(nameShift - _nameShift, 0f);
                _nameShift = nameShift;
            }

            var textArea = Parts.TextArea;
            if (textArea == null) return;
            if (_layoutResult != null)
            {
                // The name and line make room for the portrait in the box, or a large one standing in front of it.
                bool makeRoom = inBox || large;
                float insetLeft = _layoutResult.TextInsetLeft > 0f ? Mathf.Max(0f, _layoutResult.TextInsetLeft - largeSpare) : 0f;
                float insetRight = _layoutResult.TextInsetRight > 0f ? Mathf.Max(0f, _layoutResult.TextInsetRight - largeSpare) : 0f;
                textArea.offsetMin = new Vector2(makeRoom ? insetLeft : 0f, textArea.offsetMin.y);
                textArea.offsetMax = new Vector2(makeRoom ? -insetRight : 0f, textArea.offsetMax.y);
            }
            else
            {
                // Manual layout: the prefab's own text position is kept for lines with a portrait.
                if (float.IsNaN(_textAreaLeft)) _textAreaLeft = textArea.offsetMin.x;
                textArea.offsetMin = new Vector2(inBox ? _textAreaLeft : 0f, textArea.offsetMin.y);
            }
        }

        // After a layout change: mid-dialogue, show the current portrait the new way; otherwise show the layout's frame (or
        // none) so the Scene view matches the layout.
        private void ApplyPortraitLayout()
        {
            if (_isDialogueActive)
            {
                ShowPortrait(_shownPortrait);
                return;
            }
            if (_layoutResult == null) return;
            var frame = Parts.PortraitFrame;
            if (frame != null) frame.gameObject.SetActive(_layoutResult.InBoxPortrait);
            if (Parts.LargePortrait != null) Parts.LargePortrait.gameObject.SetActive(false);
        }

        // Where choice buttons go: in the box (in place of the line) when the layout says so, otherwise the choice list.
        private Transform? ChoicesParent =>
            _layoutResult != null && _layoutResult.ChoicesInsideBox && Parts.InlineChoices != null ? Parts.InlineChoices : choicesContainer;

        // The name shown for a character: the name resolver's when it gives one, else the story's name, else none (no name plate).
        private string ResolveSpeakerName(string characterId)
        {
            if (_speakerNameResolver != null)
            {
                try
                {
                    string? custom = _speakerNameResolver.Invoke(characterId);
                    if (custom != null) return custom;
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
            if (_characterNames.TryGetValue(characterId, out string? cachedName)) return cachedName;
            string storyName = dialogueManager != null ? dialogueManager.GetCharacterName(characterId) : string.Empty;
            _characterNames[characterId] = storyName;
            return storyName;
        }

        public void AdvanceOrCompleteTyping()
        {
            if (Time.frameCount == _lastAdvanceFrame)
            {
                return;
            }
            _lastAdvanceFrame = Time.frameCount;

            if (IsTyping)
            {
                CompleteTypingImmediately();
                return;
            }

            if (HasSelectableChoices)
            {
                return;
            }

            audioConfig.PlayNext();
            if (dialogueManager != null) dialogueManager.Continue();
        }

        // Clicks on the continue prompt or the panel are Unity buttons, so they check the input block themselves.
        private void AdvanceFromClick()
        {
            if (DialogueInput.IsBlocked) return;
            AdvanceOrCompleteTyping();
        }

        public void CompleteTypingImmediately()
        {
            _typewriter.Complete();
            DisplayChoicesIfReady();
        }

        private void DisplayChoicesIfReady()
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

        private void DisplayChoices(IReadOnlyList<SimChoice> choices)
        {
            ClearChoices();
            var choicesParent = ChoicesParent;
            if (choicesParent == null || choiceButtonPrefab == null) return;
            if (continueIndicator != null) continueIndicator.SetActive(false);
            if (choicesParent == Parts.InlineChoices && dialogueBodyText != null)
            {
                dialogueBodyText.gameObject.SetActive(false);
                _bodyHiddenForChoices = true;
            }

            bool debug = AreFailedConditionsShown;
            _shownChoices = choices;
            _shownIncludeLocked = debug || lockedChoices != LockedChoiceDisplay.Hidden;
            var entries = BuildChoiceEntries(choices, _shownIncludeLocked);
            _choices.Show(entries, choicesParent, choiceButtonPrefab, Now, UsesChoiceHighlight, autoFocusFirstChoice,
                StyleChoice,
                HandleChoiceSelected,
                audioConfig.PlayChoiceHover,
                CanPickChoiceFromButton,
                showLockDetails: debug,
                showLockIcon: lockedChoices == LockedChoiceDisplay.GreyedOutWithLock);
            var theme = EffectiveTheme;
            _animator.RevealChoices(_choices.ShownButtons, theme != null ? theme.choiceStagger : 0f);
            UpdateChoiceListPanel();

            if (!HasSelectableChoices && continueIndicator != null)
            {
                continueIndicator.SetActive(true);
            }
        }

        private void StyleChoice(GameObject choiceObj)
        {
            var button = choiceObj.GetComponent<DialogueChoiceButton>();
            if (button != null) button.ApplyStyle(_choiceStyle);
        }

        // The dimmer (when the theme has one) is shown and hidden with the panel.
        private void SetPanelVisible(bool visible)
        {
            if (dialoguePanel != null) dialoguePanel.SetActive(visible);
            var dimmer = Parts.Dimmer;
            if (dimmer != null) dimmer.gameObject.SetActive(visible && dimmer.enabled);
            // The choice list and the large portrait sit next to the panel, not in it.
            if (choicesContainer != null && !choicesContainer.IsChildOf(dialoguePanel != null ? dialoguePanel.transform : transform))
            {
                choicesContainer.gameObject.SetActive(visible);
            }
            if (!visible && Parts.LargePortrait != null) Parts.LargePortrait.gameObject.SetActive(false);
        }

        public void SelectChoiceByIndex(int index)
        {
            var ids = _choices.SelectableIds;
            if (index >= 0 && index < ids.Count)
            {
                HandleChoiceSelected(ids[index]);
            }
        }

        private void HandleChoiceSelected(string choiceId)
        {
            if (!_choices.IsShowing) return;
            audioConfig.PlayChoiceSelect();
            ClearChoices();
            _pendingChoices = null;
            if (dialogueManager != null) dialogueManager.SelectChoice(choiceId);
        }

        private void ClearChoices()
        {
            _choices.Clear();
            _shownChoices = null;
            UpdateChoiceListPanel();
            if (_bodyHiddenForChoices && dialogueBodyText != null)
            {
                dialogueBodyText.gameObject.SetActive(true);
                _bodyHiddenForChoices = false;
            }
        }

        private void HandleDialogueEnded()
        {
            _typewriter.Stop();
            _pendingChoices = null;
            _isDialogueActive = false;
            _currentLine = null;
            _autoAdvanceElapsed = 0f;
            ResetFastForward();
            ClearChoices();
            _activeCustomPortrait = null;
            // The portrait is removed once the box is closed: removing it first moves the name and line into its space
            // while the box is still closing. A conversation started meanwhile keeps its own portrait.
            void Closed()
            {
                SetPanelVisible(false);
                if (!_isDialogueActive) ShowPortrait(null);
            }
            if (isActiveAndEnabled && dialoguePanel != null && dialoguePanel.activeSelf) _animator.Close(EffectiveTheme, Closed);
            else Closed();

            audioConfig.PlayClose();
        }
    }
}
