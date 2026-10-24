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
using Poetix.Core;
using Poetix.Core.Diagnostics;
using Poetix.Core.Input;
using Poetix.Core.Typewriter;
using Poetix.Core.Layout;
using Poetix.UI.Audio;
using Poetix.UI.Layout;
using Poetix.UI.Themes;

namespace Poetix.UI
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
    /// Out-of-the-box, adaptable uGUI Dialogue Window managing typewriter text streaming,
    /// character portrait display, branching choices, keyboard/mouse controls, and audio playback.
    /// Inherits from <see cref="DialogueViewBase"/>.
    /// </summary>
    [AddComponentMenu("Poetix/Dialogue Box")]
    [DisallowMultipleComponent]
    public class DialogueBox : DialogueViewBase
    {
        // Field groups are laid out by DialogueBoxEditor; keep its section lists in sync when adding fields.
        [Tooltip("The Dialogue Manager whose story this box shows. Leave empty to use the one on this object, or else the one in the scene.")]
        [UnityEngine.Serialization.FormerlySerializedAs("dialogueRunner")]
        [SerializeField] protected DialogueManager? dialogueManager;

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

        [Tooltip("When enabled, typewriter adds natural breathing pauses after punctuation marks.")]
        [SerializeField] protected bool usePunctuationPauses = true;
        [Tooltip("Typing speed multiplier applied when pausing after commas, semicolons, and colons (e.g. 4x).")]
        [SerializeField] protected float commaPauseMultiplier = 4f;
        [Tooltip("Typing speed multiplier applied when pausing after sentence terminals . ! ? (e.g. 8x).")]
        [SerializeField] protected float sentencePauseMultiplier = 8f;

        /// <summary>When true, each line moves on by itself after it has been shown for a while. Choices still wait for the player.</summary>
        [Tooltip("Move to the next line by itself once a line has been shown for a while. Choices still wait for the player, " +
                 "and an Advance key still moves on right away.")]
        public bool autoAdvance = false;

        [Tooltip("Seconds every line stays on screen after it has finished typing.")]
        [Min(0f)]
        public float autoAdvanceDelay = 1f;

        [Tooltip("Extra seconds per letter, so longer lines stay up longer.")]
        [Min(0f)]
        public float autoAdvancePerCharacter = 0.05f;

        [SerializeField] protected DialogueAudioConfig audioConfig = new();

        [Tooltip("Active visual styling preset. Supports live editor preview on change.")]
        [SerializeField] protected DialogueTheme? activeTheme;

        // Used when the theme is missing (e.g. its asset was deleted): the built-in default theme.
        [SerializeField, HideInInspector] private DialogueTheme? fallbackTheme;

        // True only when "None" was chosen on purpose; a missing theme falls back instead.
        [SerializeField, HideInInspector] private bool noTheme;

        [Tooltip("Where the box, portrait, name and choices go.")]
        [SerializeField] protected DialogueLayoutSettings layout = new();

        // The layout last applied to the view, so reloading a scene does not re-apply (and re-save) it.
        [SerializeField, HideInInspector] private string _appliedLayoutKey = string.Empty;

        private DialogueLayoutResult? _layoutResult;
        private Sprite? _shownPortrait;
        private bool _bodyHiddenForChoices;

        [Tooltip("Show choices whose conditions are not met, greyed out with the failed condition. " +
                 "Only takes effect in the Editor and Development builds; release builds never show it.")]
        [SerializeField] protected bool showDebugInfo = false;

        /// <summary>Legacy alias for <see cref="ShowDebugInfo"/>.</summary>
        [Obsolete("Use ShowDebugInfo instead.")]
        public bool showLockedChoicesInDebug { get => showDebugInfo; set => showDebugInfo = value; }

        [Tooltip("Space shows the next line, or the rest of the line being typed.")]
        public bool advanceWithSpace = true;

        [Tooltip("Enter shows the next line, or the rest of the line being typed.")]
        public bool advanceWithEnter = true;

        [Tooltip("E shows the next line. Off by default because the Dialogue Starter starts conversations with E.")]
        public bool advanceWithE = false;

        /// <summary>When true, a mouse click or screen tap outside other UI advances the dialogue or finishes typing.</summary>
        [Tooltip("A mouse click or screen tap (outside other UI) shows the next line, or the rest of the line being typed.")]
        public bool enableClickToAdvance = true;

        [Tooltip("Gamepad A (Cross) shows the next line, or the rest of the line being typed.")]
        public bool advanceWithGamepad = true;

        [Tooltip("Holding Ctrl fast-forwards.")]
        public bool fastForwardWithCtrl = true;

        [Tooltip("Holding Tab fast-forwards.")]
        public bool fastForwardWithTab = true;

        [Tooltip("Holding the gamepad's right shoulder button (RB / R1) fast-forwards.")]
        public bool fastForwardWithGamepad = true;

        /// <summary>When true, number keys 1-9 pick a choice directly.</summary>
        [Tooltip("Number keys 1-9 pick a choice directly.")]
        [UnityEngine.Serialization.FormerlySerializedAs("enableKeyboardShortcuts")]
        public bool chooseWithNumberKeys = true;

        [Tooltip("Text placed before each choice while number keys are on. {0} is replaced by the number. Leave empty to show no number.")]
        [SerializeField] protected string choiceNumberFormat = "[{0}] ";

        /// <summary>When true, arrow keys, W/S, Tab, the D-pad and the stick move between choices, and Enter or gamepad A picks the highlighted one.</summary>
        [Tooltip("Arrow keys, W/S, Tab, the D-pad and the stick move between choices, and Enter or gamepad A picks the highlighted one.")]
        public bool enableChoiceNavigation = true;

        [Tooltip("Seconds after choices appear during which every way of picking one is ignored, so a player skipping through lines does not pick a choice by accident.")]
        [Range(0.0f, 1.0f)]
        public float choiceInputDelay = 0.25f;

        /// <summary>When true, Space picks the highlighted choice.</summary>
        [Tooltip("Space picks the highlighted choice. Turn off if players use Space to skip lines and might pick a choice by accident.")]
        public bool allowSpaceToSubmitChoice = true;

        /// <summary>When true, the first choice is highlighted when choices appear, so Enter or gamepad A picks it right away.</summary>
        [Tooltip("Highlight the first choice when choices appear, so Enter or gamepad A picks it right away.")]
        public bool autoFocusFirstChoice = true;

        /// <summary>How choices whose condition is not met are shown to players.</summary>
        [Tooltip("How choices whose condition is not met are shown to players. Debug info (Debugging section) always shows them with the failed condition.")]
        public LockedChoiceDisplay lockedChoices = LockedChoiceDisplay.Hidden;

        /// <summary>When true, a choice can only be picked with a key after the player has moved between choices (or hovered one with the mouse).</summary>
        [Tooltip("A choice can only be picked with a key after the player has moved between choices (or hovered one with the mouse).")]
        public bool requireNavigationBeforeSubmit = false;

        [Tooltip("When true, holding a fast-forward key skips through lines until a choice appears.")]
        public bool enableFastForward = true;

        [Tooltip("Delay in seconds to display each line before automatically advancing while fast-forwarding.")]
        [Range(0.02f, 0.5f)]
        public float fastForwardLineDelay = 0.12f;

#if ENABLE_INPUT_SYSTEM
        [Tooltip("Optional Input System action that replaces the Advance keys (Click / Tap still applies). It also picks the highlighted choice.")]
        [SerializeField] protected InputActionReference? advanceAction;

        [Tooltip("Optional Input System action that replaces the Fast Forward keys. Fast-forwards while held.")]
        [SerializeField] protected InputActionReference? fastForwardAction;
#endif

#if ENABLE_INPUT_SYSTEM
        internal InputActionReference? AdvanceAction => advanceAction;
        internal InputActionReference? FastForwardAction => fastForwardAction;
#endif

        /// <summary>Returns true if dialogue is actively fast-forwarding through text lines.</summary>
        public bool IsFastForwarding { get; private set; }

        protected float _fastForwardTimer;
        protected float _autoAdvanceElapsed;
        protected bool _autoAdvanceFired;

        // Typing, the choice buttons and key reading live in focused helpers; this component wires them together.
        private readonly DialogueTypewriter _typewriter = new();
        private readonly DialogueChoiceList _choices = new();
        private DialogueBoxInput? _input;
        private DialogueBoxInput Keys => _input ??= new DialogueBoxInput(this);
        private Action? _playBlip;

        protected SimLine? _currentLine;
        protected int _currentLineLength;
        protected Action? _onContinueCallback;
        protected Action<string>? _onChoiceSelectedCallback;
        protected IReadOnlyList<SimChoice>? _pendingChoices;

        /// <summary>True while the current line is still being typed out.</summary>
        protected bool IsTyping => _typewriter.IsTyping;

        // Locked choices can still be shown in debug builds. When every choice is locked the path ends,
        // so continuing must stay possible instead of waiting for a pick that can never happen.
        protected bool HasSelectableChoices => _choices.HasSelectable;

        [SerializeField, HideInInspector] protected DialogueThemeBaseline _themeBaseline = new();
        // The theme last applied to the view, so reloading a scene does not re-apply (and re-save) it.
        [SerializeField, HideInInspector] private DialogueTheme? _appliedTheme;
        protected int _lastAdvanceFrame = -1;

        protected readonly Dictionary<string, string> _characterNames = new(StringComparer.OrdinalIgnoreCase);
        protected Func<string, Sprite?>? _portraitResolver;
        protected Sprite? _activeCustomPortrait;

        /// <summary>Singleton instance of the active DialogueBox in the scene.</summary>
        public static DialogueBox? Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomainReload()
        {
            Instance = null;
#pragma warning disable CS0618 // Obsolete statics are still raised for older code.
            OnAnyDialogueOpened = null;
            OnAnyDialogueClosed = null;
#pragma warning restore CS0618
        }

        /// <summary>Returns true if the dialogue panel is currently open and presenting text or choices.</summary>
        [Obsolete("Use DialogueState.IsActive, which also works with custom dialogue UIs and several Dialogue Managers.")]
        public static bool IsDialogueOpen => Instance != null && Instance._isDialogueActive;

        protected bool _isDialogueActive;

        /// <summary>Raised when this dialogue UI instance opens.</summary>
        public event Action? OnDialogueOpened;

        /// <summary>Raised when this dialogue UI instance closes.</summary>
        public event Action? OnDialogueClosed;

        /// <summary>Global static event fired when any dialogue window opens across the game.</summary>
        [Obsolete("Use DialogueState.Started, which also works with custom dialogue UIs and several Dialogue Managers.")]
        public static event Action? OnAnyDialogueOpened;

        /// <summary>Global static event fired when any dialogue window closes across the game.</summary>
        [Obsolete("Use DialogueState.Ended, which also works with custom dialogue UIs and several Dialogue Managers.")]
        public static event Action? OnAnyDialogueClosed;

        /// <summary>Gets or sets whether the typewriter uses unscaled time to remain responsive during game pauses.</summary>
        public bool UseUnscaledTime { get => useUnscaledTime; set => useUnscaledTime = value; }

        /// <summary>
        /// Returns the portrait for a character from the story being played (set on the story asset's Characters list),
        /// or null when it has none.
        /// </summary>
        public virtual Sprite? FindPortrait(string characterId)
        {
            if (string.IsNullOrEmpty(characterId) || dialogueManager == null || dialogueManager.storyAsset == null) return null;
            return dialogueManager.storyAsset.GetPortrait(characterId);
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
            _appliedLayoutKey = layout.Key;
            DialogueThemeApplier.ApplyTheme(theme, parts, _themeBaseline, textScale, namePlatePlacedByLayout: _layoutResult != null);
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

            if (theme != null)
            {
                audioConfig.SetThemeClips(theme.openSound, theme.closeSound, theme.nextLineSound, theme.choiceHoverSound,
                    theme.choiceSelectSound, theme.typingSound, theme.typingPitchVariation);
                _choiceStyle = DialogueChoiceStyle.From(theme, ChoiceBaseFontSize(), textScale);
            }
            else
            {
                _choiceStyle = null;
                audioConfig.ClearThemeClips();
            }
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

        // The theme decides how numbers look: a prefix (the Number Hint Format, while number keys are on) in its numerals
        // and color, a badge, or none. Both only while number keys are on.
        private List<ChoiceDisplayEntry> BuildChoiceEntries(IReadOnlyList<SimChoice> choices, bool includeLocked)
        {
            var theme = EffectiveTheme;
            bool noPrefix = theme != null && theme.choiceNumberStyle != ChoiceNumberStyle.Prefix;
            string? format = !chooseWithNumberKeys || noPrefix ? null
                : theme != null && !string.IsNullOrEmpty(theme.choiceNumberFormat) ? theme.choiceNumberFormat : choiceNumberFormat;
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
        // Added by hand (not from the prefab): use the built-in default theme as the fallback.
        protected virtual void Reset()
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

#if ENABLE_INPUT_SYSTEM
            DialogueKeys.Enable(advanceAction);
            DialogueKeys.Enable(fastForwardAction);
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

        protected virtual void OnEnable()
        {
            PlayerSettingsChanged += HandlePlayerSettingsChanged;
        }

        protected virtual void OnDisable()
        {
            PlayerSettingsChanged -= HandlePlayerSettingsChanged;
            // Typing is driven by Update, so it simply waits while the box is disabled and resumes afterwards.
            ResetFastForward();
        }

        protected virtual void Start()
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
                dialogueManager.AddDialogueView(this);
                WarnIfRunnerHasOtherDialogueBox(dialogueManager);
            }
        }

        private void WarnIfRunnerHasOtherDialogueBox(DialogueManager runner)
        {
            foreach (var view in runner.DialogueViews)
            {
                if (view != null && view != this && view is DialogueBox other && other.isActiveAndEnabled)
                {
                    Debug.LogWarning($"[DialogueBox] '{name}' and '{other.name}' are both connected to the Dialogue Manager " +
                                     $"'{runner.name}', so every line is shown in two dialogue boxes. Remove or disable one of them.", this);
                    return;
                }
            }
        }

        protected virtual void OnDestroy()
        {
            if (dialogueManager != null)
            {
                dialogueManager.RemoveDialogueView(this);
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private float DeltaTime => useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

        private float Now => useUnscaledTime ? Time.unscaledTime : Time.time;

        protected virtual void Update()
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
                if (_typewriter.Tick(DeltaTime, playTypewriterAudio ? _playBlip : null)) DisplayChoicesIfReady();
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
        protected virtual void HandleChoiceInput()
        {
            var input = Keys.ReadChoiceInput();
            if (input.NumberIndex >= 0)
            {
                if (CanPickChoice(isSpaceKey: false, isDeliberate: true)) SelectChoiceByIndex(input.NumberIndex);
                return;
            }

            if (input.Moved) _choices.PlayerHasMoved = true;

            var eventSys = UnityEngine.EventSystems.EventSystem.current;
            if (input.Submit)
            {
                Button? targetBtn = null;
                if (eventSys != null && eventSys.currentSelectedGameObject != null)
                {
                    targetBtn = eventSys.currentSelectedGameObject.GetComponent<Button>() ??
                                eventSys.currentSelectedGameObject.GetComponentInChildren<Button>();
                }
                if (targetBtn == null && !_choices.PlayerHasMoved && requireNavigationBeforeSubmit)
                {
                    return;
                }
                if (targetBtn == null)
                {
                    targetBtn = _choices.FirstPickableButton();
                }

                // The click goes through the same check as a mouse click (CanPickChoiceFromButton).
                if (targetBtn != null && targetBtn.interactable)
                {
                    targetBtn.onClick.Invoke();
                    return;
                }
            }

            // Nothing highlighted yet: the first move highlights the first choice.
            if (input.Moved && eventSys != null && eventSys.currentSelectedGameObject == null)
            {
                var first = _choices.FirstPickableButton();
                if (first != null) eventSys.SetSelectedGameObject(first.gameObject);
            }
        }

        /// <summary>
        /// Whether a choice may be picked right now. Every way of picking one (number keys, Enter, Space, gamepad, mouse,
        /// and the Event System pressing a highlighted button) goes through this, so <see cref="choiceInputDelay"/> always applies.
        /// </summary>
        /// <param name="isSpaceKey">The pick came from the Space key.</param>
        /// <param name="isDeliberate">The player clearly aimed at a choice (a number key or the mouse), so "Must Move Before Picking" does not apply.</param>
        protected virtual bool CanPickChoice(bool isSpaceKey, bool isDeliberate)
        {
            float timeSinceShown = _choices.ShownTime >= 0f ? Now - _choices.ShownTime : 0f;
            return ChoiceInputSafety.ShouldAcceptSubmit(
                timeSinceShown,
                choiceInputDelay,
                isSpaceKey,
                allowSpaceToSubmitChoice,
                isDeliberate || _choices.PlayerHasMoved,
                requireNavigationBeforeSubmit,
                Time.frameCount,
                _choices.ShownFrame);
        }

        /// <summary>Called by a choice button before it is pressed, whether by the mouse, the Event System or this box.</summary>
        private bool CanPickChoiceFromButton()
        {
            DialogueBoxInput.ClassifyChoicePress(out bool isSpaceKey, out bool isPointer);
            return CanPickChoice(isSpaceKey, isDeliberate: isPointer);
        }

        /// <summary>True on the frame an Advance key, the Advance action, or a click / tap outside other UI was pressed.</summary>
        protected virtual bool WasAdvancePressed() => Keys.WasAdvancePressed();

        /// <summary>True while a Fast Forward key or the Fast Forward action is held (and fast forward is allowed).</summary>
        protected virtual bool IsFastForwardHeld() => Keys.IsFastForwardHeld();

        /// <summary>
        /// Starts a conversation using the specified StoryAsset and optional starting beat name. Does nothing while a
        /// conversation is playing, unless <paramref name="restart"/> is true.
        /// </summary>
        /// <returns>True when the conversation started; false when one was already playing.</returns>
        public virtual bool StartConversation(StoryAsset story, string? startingBeatName = null, Sprite? customPortrait = null,
            bool restart = false)
        {
            if (dialogueManager == null)
            {
                UnityEngine.Debug.LogError("[DialogueBox] DialogueManager is not assigned!");
                return false;
            }

            if (dialogueManager.IsDialogueActive && !restart) return false;

            if (story != null)
            {
                dialogueManager.storyAsset = story;
            }

            _characterNames.Clear();
            CacheCharacterNames();
            SetPortrait(customPortrait);

            dialogueManager.AddDialogueView(this);
            return dialogueManager.StartDialogue(string.IsNullOrEmpty(startingBeatName) ? null : startingBeatName, restart);
        }

        /// <summary>
        /// Sets the portrait used for lines whose character has no portrait of its own (on the story or from the
        /// portrait resolver), and shows it now.
        /// </summary>
        public virtual void SetPortrait(Sprite? portrait)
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
                    _characterNames[c.Id] = string.IsNullOrEmpty(c.Name) ? c.Id : c.Name;
                }
            }
        }

        public override void OnDialogueStarted()
        {
            if (_isDialogueActive) return;
            _isDialogueActive = true;
            // The scene may have changed since Awake (e.g. this box is kept between scenes).
            EnsureValidEventSystem();
            _lastAdvanceFrame = Time.frameCount;
            ResetFastForward();
            if (_characterNames.Count == 0) CacheCharacterNames();

            SetPanelVisible(true);
            _animator.Open(EffectiveTheme);

            audioConfig.PlayOpen();
            OnDialogueOpened?.Invoke();
#pragma warning disable CS0618
            OnAnyDialogueOpened?.Invoke();
#pragma warning restore CS0618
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
            if (dialogueManager != null && dialogueManager.IsDialogueActive)
            {
                dialogueManager.StopDialogue();
            }
            else
            {
                HandleDialogueEnded();
            }
        }

        protected virtual void HandleLineReady(SimLine line)
        {
            _currentLine = line;
            _autoAdvanceElapsed = 0f;
            _autoAdvanceFired = false;
            ClearChoices();

            ShowPortrait(ResolvePortrait(line));

            // A line without a character has no speaker: no name and no portrait are shown.
            bool hasSpeaker = !string.IsNullOrWhiteSpace(line.CharId);
            if (speakerNameText != null)
            {
                var speakerRoot = Parts.SpeakerRoot;
                if (speakerRoot != null) speakerRoot.SetActive(hasSpeaker);
                speakerNameText.text = hasSpeaker ? ResolveSpeakerName(line.CharId) : string.Empty;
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
                    PunctuationPauses = usePunctuationPauses,
                    CommaPauseMultiplier = commaPauseMultiplier,
                    SentencePauseMultiplier = sentencePauseMultiplier,
                    BlipEvery = Mathf.Max(1, blipCharacterFrequency),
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
        }

        /// <summary>
        /// The portrait for a line: the story's portrait for its character, else the one from
        /// <see cref="SetPortraitResolver"/>, else the conversation's custom portrait (<see cref="SetPortrait"/>).
        /// A line without a character has none.
        /// </summary>
        protected virtual Sprite? ResolvePortrait(SimLine line)
        {
            if (string.IsNullOrWhiteSpace(line.CharId)) return null;

            Sprite? portrait = FindPortrait(line.CharId);
            if (portrait == null && _portraitResolver != null)
            {
                try
                {
                    portrait = _portraitResolver.Invoke(line.CharId);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[DialogueBox] Portrait resolver threw exception for CharId '{line.CharId}': {ex.Message}");
                }
            }
            return portrait != null ? portrait : _activeCustomPortrait;
        }

        private float _textAreaLeft = float.NaN;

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
            if (largeImage != null)
            {
                largeImage.sprite = portrait;
                largeImage.preserveAspect = true;
                largeImage.gameObject.SetActive(large);
            }

            var textArea = Parts.TextArea;
            if (textArea == null) return;
            if (_layoutResult != null)
            {
                // The name and line make room for the portrait in the box, or a large one standing in front of it.
                bool makeRoom = inBox || large;
                textArea.offsetMin = new Vector2(makeRoom ? _layoutResult.TextInsetLeft : 0f, textArea.offsetMin.y);
                textArea.offsetMax = new Vector2(makeRoom ? -_layoutResult.TextInsetRight : 0f, textArea.offsetMax.y);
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

        /// <summary>The character's name from the story, or its id when the story has no name for it.</summary>
        protected virtual string ResolveSpeakerName(string characterId)
        {
            if (_characterNames.TryGetValue(characterId, out string? cachedName)) return cachedName;
            if (dialogueManager != null && dialogueManager.TryGetCharacterName(characterId, out string storyName))
            {
                _characterNames[characterId] = storyName;
                return storyName;
            }
            return characterId;
        }

        public virtual void AdvanceOrCompleteTyping()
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
            if (_onContinueCallback != null)
            {
                _onContinueCallback.Invoke();
            }
            else if (dialogueManager != null)
            {
                dialogueManager.Continue();
            }
        }

        public virtual void CompleteTypingImmediately()
        {
            _typewriter.Complete();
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
            var choicesParent = ChoicesParent;
            if (choicesParent == null || choiceButtonPrefab == null) return;
            if (continueIndicator != null) continueIndicator.SetActive(false);
            if (choicesParent == Parts.InlineChoices && dialogueBodyText != null)
            {
                dialogueBodyText.gameObject.SetActive(false);
                _bodyHiddenForChoices = true;
            }

            bool debug = IsDebugInfoActive;
            _shownChoices = choices;
            _shownIncludeLocked = debug || lockedChoices != LockedChoiceDisplay.Hidden;
            var entries = BuildChoiceEntries(choices, _shownIncludeLocked);
            _choices.Show(entries, choicesParent, choiceButtonPrefab, Now, enableChoiceNavigation, autoFocusFirstChoice,
                StyleChoice,
                HandleChoiceSelected,
                () =>
                {
                    _choices.PlayerHasMoved = true;
                    audioConfig.PlayChoiceHover();
                },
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

        public virtual void SelectChoiceByIndex(int index)
        {
            var ids = _choices.SelectableIds;
            if (index >= 0 && index < ids.Count)
            {
                HandleChoiceSelected(ids[index]);
            }
        }

        protected virtual void HandleChoiceSelected(string choiceId)
        {
            if (!_choices.IsShowing) return;
            audioConfig.PlayChoiceSelect();
            ClearChoices();

            var callback = _onChoiceSelectedCallback;
            _onChoiceSelectedCallback = null;
            _pendingChoices = null;

            if (callback != null && callback != HandleChoiceSelected)
            {
                callback.Invoke(choiceId);
            }
            else if (dialogueManager != null)
            {
                dialogueManager.SelectChoice(choiceId);
            }
        }

        protected virtual void ClearChoices()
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

        protected virtual void HandleDialogueEnded()
        {
            _typewriter.Stop();
            _pendingChoices = null;
            _onContinueCallback = null;
            _onChoiceSelectedCallback = null;
            _isDialogueActive = false;
            _currentLine = null;
            _autoAdvanceElapsed = 0f;
            ResetFastForward();
            ClearChoices();
            _activeCustomPortrait = null;
            ShowPortrait(null);
            if (isActiveAndEnabled && dialoguePanel != null && dialoguePanel.activeSelf) _animator.Close(EffectiveTheme, () => SetPanelVisible(false));
            else SetPanelVisible(false);

            audioConfig.PlayClose();
            OnDialogueClosed?.Invoke();
#pragma warning disable CS0618
            OnAnyDialogueClosed?.Invoke();
#pragma warning restore CS0618
        }
    }
}
