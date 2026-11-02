#nullable enable
using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using PoetixSDK.UI.Themes;

namespace PoetixSDK.UI
{
    /// <summary>
    /// Button spawned for each choice. With a theme it draws its own states (normal, highlighted, pressed, locked),
    /// including the theme's highlight marker and lock icon; without one it keeps the Button's own color transition.
    /// </summary>
    [AddComponentMenu("Poetix/UI/Dialogue Choice Button")]
    [RequireComponent(typeof(Button))]
    public class DialogueChoiceButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private TMP_Text? choiceText;
        [SerializeField] private Button? button;

        [Tooltip("Optional image before the text, shown on the highlighted choice when the theme has a marker sprite.")]
        [SerializeField] private Image? markerIcon;

        [Tooltip("Optional text before the choice text, shown on the highlighted choice when the theme has a marker symbol.")]
        [SerializeField] private TMP_Text? markerText;

        [Tooltip("Optional image shown on locked choices when the theme has a lock icon.")]
        [SerializeField] private Image? lockIcon;

        [Tooltip("Optional badge before the text holding the choice's number, shown when the theme's numbers are badges.")]
        [SerializeField] private Image? numberBadge;

        [Tooltip("The number inside the badge.")]
        [SerializeField] private TMP_Text? numberBadgeText;

        [Tooltip("Optional images on the left and right ends, showing the theme's marker on both ends of the highlighted choice.")]
        [SerializeField] private Image? ornamentLeft;

        [SerializeField] private Image? ornamentRight;

        [Tooltip("Label for a locked choice while Show Failed Conditions is on. {0} is the choice text.")]
        [SerializeField] private string lockedFormat = "<b><color=#888888>[LOCKED]</color></b> <color=#777777>{0}</color>";

        [Tooltip("Appended to a locked choice's label while Show Failed Conditions is on. {0} is the failed condition.")]
        [SerializeField] private string lockReasonFormat = "  <color=#FF7777><size=16>[Unmet: {0}]</size></color>";

        private string _choiceId = string.Empty;
        private Action<string>? _onSelectedCallback;
        private Action? _onHoverCallback;
        private Func<bool>? _canSelect;
        private bool _isLocked;
        private bool _wasPicked;
        private bool _showLockIcon;
        private bool _showLockDetails;
        private string? _lockReason;
        private int _number;
        private Shadow? _shadow;

        private DialogueChoiceStyle? _style;
        private bool _hovered;
        private bool _selected;
        private bool _pressed;
        private float _targetScale = 1f;

        /// <summary>Global event fired when any choice button is hovered or selected.</summary>
        public static event Action? OnAnyChoiceHovered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomainReload()
        {
            OnAnyChoiceHovered = null;
        }

        /// <summary>True while the choice is hovered or selected (and not locked).</summary>
        public bool IsHighlighted => (_hovered || _selected) && !_isLocked;

        // The button's own look (from its prefab), restored when a theme's style is removed.
        private bool _defaultsCaptured;
        private Sprite? _defaultSprite;
        private Image.Type _defaultImageType;
        private Color _defaultImageColor = Color.white;
        private float _defaultPixelsPerUnit = 1f;
        private TMP_FontAsset? _defaultFont;
        private Material? _defaultFontMaterial;
        private Color _defaultTextColor = Color.white;
        private float _defaultFontSize;
        private FontStyles _defaultFontStyle;
        private float _defaultCharacterSpacing;
        private Vector2 _defaultSize;
        private float _defaultTextInset;
        private float _defaultMarkerIconX;
        private float _defaultMarkerTextX;

        private void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (choiceText == null) choiceText = GetComponentInChildren<TMP_Text>();
            CaptureDefaults();

            if (button != null)
            {
                button.onClick.AddListener(HandleClick);
            }
        }

        private void OnDestroy()
        {
            if (button != null)
            {
                button.onClick.RemoveListener(HandleClick);
            }
        }

        private void OnDisable()
        {
            // Reused buttons start the next choice set un-highlighted.
            _hovered = _selected = _pressed = false;
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;
        }

        /// <summary>
        /// Styles the button with a theme's choice style, or returns it to the Button's own look when null.
        /// Call before <see cref="Setup"/>.
        /// </summary>
        public void ApplyStyle(DialogueChoiceStyle? style)
        {
            _style = style;
            if (button == null) button = GetComponent<Button>();
            CaptureDefaults();
            if (style == null)
            {
                RestoreDefaults();
                RefreshVisuals(instant: true);
                return;
            }

            if (button != null)
            {
                button.transition = Selectable.Transition.None;
                // The Button's color transition tints the graphic separately from Image.color; clear what it left behind.
                if (button.targetGraphic != null) button.targetGraphic.canvasRenderer.SetColor(Color.white);
            }
            var rect = (RectTransform)transform;
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, style.Height);

            if (choiceText != null)
            {
                if (style.Font != null) choiceText.font = style.Font;
                if (style.FontMaterial != null) choiceText.fontSharedMaterial = style.FontMaterial;
                choiceText.fontSize = style.FontSize;
                choiceText.characterSpacing = style.CharacterSpacing;
                choiceText.fontStyle = style.FontStyle;
            }
            // A trailing marker sits at the right end, where the lock icon goes (a locked choice is never highlighted).
            bool trailing = style.MarkerPosition == ChoiceMarkerPosition.After;
            if (markerText != null)
            {
                if (style.Font != null) markerText.font = style.Font;
                markerText.fontSize = style.FontSize;
                markerText.text = style.MarkerText;
                PlaceAtEnd(markerText.rectTransform, trailing, _defaultMarkerTextX);
            }
            if (markerIcon != null)
            {
                markerIcon.sprite = style.MarkerSprite;
                markerIcon.preserveAspect = true;
                PlaceAtEnd(markerIcon.rectTransform, trailing, _defaultMarkerIconX);
            }
            foreach (var ornament in new[] { ornamentLeft, ornamentRight })
            {
                if (ornament == null) continue;
                ornament.sprite = style.MarkerSprite;
                ornament.preserveAspect = true;
            }
            if (lockIcon != null)
            {
                lockIcon.sprite = style.LockIcon;
                lockIcon.preserveAspect = true;
            }
            if (numberBadge != null)
            {
                numberBadge.sprite = style.BadgeSprite;
                numberBadge.type = style.BadgeSprite != null && style.BadgeSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                numberBadge.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.05f, style.BadgeBorderScale);
                numberBadge.rectTransform.sizeDelta = style.BadgeSize;
            }
            if (numberBadgeText != null)
            {
                if (style.Font != null) numberBadgeText.font = style.Font;
                numberBadgeText.fontSize = style.FontSize * 0.85f;
                // Without a visible badge the numbers form a column, so they line up on the left.
                bool visibleBadge = style.BadgeColor.a > 0.001f || style.BadgeHighlightedColor.a > 0.001f;
                numberBadgeText.alignment = visibleBadge ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
            }
            if (_shadow == null) _shadow = GetComponent<Shadow>();
            if (_shadow != null)
            {
                _shadow.enabled = style.Shadow;
                _shadow.effectColor = style.ShadowColor;
                _shadow.effectDistance = style.ShadowOffset;
            }
            PlaceText();
            // Also restyles a button that is already on screen (the theme changed while choices were shown).
            RefreshVisuals(instant: true);
        }

        private void CaptureDefaults()
        {
            if (_defaultsCaptured) return;
            _defaultsCaptured = true;
            var image = button != null ? button.targetGraphic as Image : null;
            if (image != null)
            {
                _defaultSprite = image.sprite;
                _defaultImageType = image.type;
                _defaultImageColor = image.color;
                _defaultPixelsPerUnit = image.pixelsPerUnitMultiplier;
            }
            if (choiceText != null)
            {
                _defaultFont = choiceText.font;
                _defaultFontMaterial = choiceText.fontSharedMaterial;
                _defaultTextColor = choiceText.color;
                _defaultFontSize = choiceText.fontSize;
                _defaultFontStyle = choiceText.fontStyle;
                _defaultCharacterSpacing = choiceText.characterSpacing;
                _defaultTextInset = choiceText.rectTransform.offsetMin.x;
            }
            if (markerIcon != null) _defaultMarkerIconX = markerIcon.rectTransform.anchoredPosition.x;
            if (markerText != null) _defaultMarkerTextX = markerText.rectTransform.anchoredPosition.x;
            _defaultSize = ((RectTransform)transform).sizeDelta;
        }

        // A marker before the text keeps its prefab position; a trailing one is mirrored to the right end.
        private static void PlaceAtEnd(RectTransform rect, bool trailing, float defaultX)
        {
            float side = trailing ? 1f : 0f;
            rect.anchorMin = new Vector2(side, rect.anchorMin.y);
            rect.anchorMax = new Vector2(side, rect.anchorMax.y);
            rect.pivot = new Vector2(side, rect.pivot.y);
            rect.anchoredPosition = new Vector2(trailing ? -defaultX : defaultX, rect.anchoredPosition.y);
        }

        private bool ShowsBadge => _style != null && _style.NumberStyle == ChoiceNumberStyle.Badge && _number > 0 && numberBadge != null;

        // The text starts after the badge when there is one.
        private void PlaceText()
        {
            if (choiceText == null) return;
            float inset = _style != null ? _style.TextInset : _defaultTextInset;
            if (ShowsBadge)
            {
                var badgeRect = numberBadge!.rectTransform;
                badgeRect.anchoredPosition = new Vector2(inset, badgeRect.anchoredPosition.y);
                inset += badgeRect.sizeDelta.x + 10f;
            }
            choiceText.rectTransform.offsetMin = new Vector2(inset, choiceText.rectTransform.offsetMin.y);
        }

        private void RestoreDefaults()
        {
            if (button != null)
            {
                button.transition = Selectable.Transition.ColorTint;
                if (button.targetGraphic is Image image)
                {
                    image.sprite = _defaultSprite;
                    image.type = _defaultImageType;
                    image.color = _defaultImageColor;
                    image.pixelsPerUnitMultiplier = _defaultPixelsPerUnit;
                }
            }
            if (choiceText != null)
            {
                if (_defaultFont != null) choiceText.font = _defaultFont;
                if (_defaultFontMaterial != null) choiceText.fontSharedMaterial = _defaultFontMaterial;
                choiceText.color = _defaultTextColor;
                choiceText.fontSize = _defaultFontSize;
                choiceText.fontStyle = _defaultFontStyle;
                choiceText.characterSpacing = _defaultCharacterSpacing;
                choiceText.rectTransform.offsetMin = new Vector2(_defaultTextInset, choiceText.rectTransform.offsetMin.y);
            }
            if (markerIcon != null) PlaceAtEnd(markerIcon.rectTransform, false, _defaultMarkerIconX);
            if (markerText != null) PlaceAtEnd(markerText.rectTransform, false, _defaultMarkerTextX);
            if (_shadow == null) _shadow = GetComponent<Shadow>();
            if (_shadow != null) _shadow.enabled = false;
            ((RectTransform)transform).sizeDelta = _defaultSize;
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;
        }

        /// <summary>
        /// Configures the choice button with display text, selection callback, and optional locked state details.
        /// </summary>
        /// <param name="choiceId">The ID of the branch choice.</param>
        /// <param name="text">The display text for the choice button.</param>
        /// <param name="onSelected">Callback invoked when the button is clicked.</param>
        /// <param name="isLocked">True if the choice's condition was not satisfied.</param>
        /// <param name="lockReason">Optional description of the failed condition.</param>
        /// <param name="onHover">Optional callback invoked on pointer hover.</param>
        /// <param name="canSelect">Optional check run before each press; a press it rejects is ignored and the button stays usable.</param>
        /// <param name="showLockDetails">Show a locked choice as "[LOCKED] text [Unmet: condition]" (Show Failed Conditions); otherwise as plain text.</param>
        /// <param name="showLockIcon">Show the style's lock icon on a locked choice.</param>
        /// <param name="number">The choice's number key (1-9), shown in the badge when the theme uses badges; 0 for none.</param>
        public void Setup(string choiceId, string text, Action<string> onSelected, bool isLocked = false, string? lockReason = null, Action? onHover = null,
            Func<bool>? canSelect = null, bool showLockDetails = true, bool showLockIcon = false, int number = 0)
        {
            _choiceId = choiceId;
            _onSelectedCallback = onSelected;
            _onHoverCallback = onHover;
            _canSelect = canSelect;
            _isLocked = isLocked;
            _wasPicked = false;
            _showLockIcon = showLockIcon;
            _showLockDetails = showLockDetails;
            _lockReason = lockReason;

            SetLabel(text, number);

            if (button != null)
            {
                button.interactable = !isLocked;
                if (_style == null && isLocked && button.colors.disabledColor.a <= 0.01f)
                {
                    var colors = button.colors;
                    colors.disabledColor = new Color(0.25f, 0.25f, 0.28f, 0.6f);
                    button.colors = colors;
                }
            }
            RefreshVisuals(instant: true);
        }

        /// <summary>Changes the label and number of a choice already on screen (the theme's number style changed).</summary>
        public void SetLabel(string text, int number)
        {
            _number = number;
            if (choiceText != null)
            {
                if (_isLocked && _showLockDetails)
                {
                    string label = SafeFormat(lockedFormat, text);
                    if (!string.IsNullOrEmpty(_lockReason) && !string.IsNullOrEmpty(lockReasonFormat))
                    {
                        label += SafeFormat(lockReasonFormat, _lockReason!);
                    }
                    choiceText.text = label;
                }
                else
                {
                    choiceText.text = text;
                }
            }
            if (_style != null) PlaceText();
            RefreshVisuals(instant: true);
        }

        /// <summary>Shows the button as highlighted without input (theme previews).</summary>
        public void SetPreviewHighlight(bool highlighted)
        {
            _selected = highlighted;
            RefreshVisuals(instant: true);
        }

        // Formats are typed by users in the Inspector, so a malformed one falls back instead of throwing.
        private static string SafeFormat(string format, string value)
        {
            if (string.IsNullOrEmpty(format)) return value;
            try
            {
                return string.Format(format, value);
            }
            catch (FormatException)
            {
                return value;
            }
        }

        /// <summary>Invoked by Unity EventSystem when the pointer enters the button.</summary>
        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            RefreshVisuals(instant: false);
            HandleHover();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _pressed = false;
            RefreshVisuals(instant: false);
        }

        /// <summary>Invoked by Unity EventSystem when the button is selected via navigation.</summary>
        public void OnSelect(BaseEventData eventData)
        {
            _selected = true;
            RefreshVisuals(instant: false);
            HandleHover();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _selected = false;
            RefreshVisuals(instant: false);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _pressed = true;
            RefreshVisuals(instant: true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed = false;
            RefreshVisuals(instant: true);
        }

        private void Update()
        {
            if (Mathf.Approximately(transform.localScale.x, _targetScale)) return;
            // A highlight scale of 1.05 is reached in about a tenth of a second.
            float scale = Mathf.MoveTowards(transform.localScale.x, _targetScale, Time.unscaledDeltaTime * 0.6f);
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        private void RefreshVisuals(bool instant)
        {
            bool highlighted = IsHighlighted;
            if (lockIcon != null) lockIcon.gameObject.SetActive(_isLocked && _showLockIcon && lockIcon.sprite != null);

            var style = _style;
            if (style == null)
            {
                if (markerIcon != null) markerIcon.gameObject.SetActive(false);
                if (markerText != null) markerText.gameObject.SetActive(false);
                if (numberBadge != null) numberBadge.gameObject.SetActive(false);
                if (ornamentLeft != null) ornamentLeft.gameObject.SetActive(false);
                if (ornamentRight != null) ornamentRight.gameObject.SetActive(false);
                return;
            }

            var image = button != null ? button.targetGraphic as Image : null;
            if (image != null)
            {
                Sprite? sprite = _isLocked ? (style.LockedSprite != null ? style.LockedSprite : style.NormalSprite)
                    : _pressed ? style.PressedSprite
                    : highlighted ? style.HighlightedSprite
                    : style.NormalSprite;
                image.sprite = sprite;
                // A locked sprite is tiled, so patterns along its edges (dashes, stripes) repeat instead of stretching.
                bool lockedPattern = _isLocked && sprite != null && sprite == style.LockedSprite;
                image.type = lockedPattern ? Image.Type.Tiled
                    : sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                image.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.05f, style.BorderScale);
                image.color = _isLocked ? style.LockedColor : _pressed ? style.PressedColor : highlighted ? style.HighlightedColor : style.NormalColor;
            }

            bool lit = highlighted || _pressed;
            Color textColor = _isLocked ? style.LockedTextColor : lit ? style.HighlightedTextColor : style.TextColor;
            if (choiceText != null)
            {
                choiceText.color = textColor;
                choiceText.fontStyle = lit ? style.FontStyle | style.HighlightedFontStyle : style.FontStyle;
            }

            // Both Ends draws the marker sprite on the two ornaments; otherwise one marker before or after the text.
            bool bothEnds = style.MarkerPosition == ChoiceMarkerPosition.BothEnds && style.MarkerSprite != null
                && ornamentLeft != null && ornamentRight != null;
            bool useMarkerSprite = style.MarkerSprite != null && markerIcon != null;
            Color markerColor = style.MarkerColor.a > 0.001f ? style.MarkerColor : textColor;
            if (markerIcon != null)
            {
                markerIcon.gameObject.SetActive(lit && useMarkerSprite && !bothEnds);
                markerIcon.color = markerColor;
            }
            if (markerText != null)
            {
                markerText.gameObject.SetActive(lit && !useMarkerSprite && !bothEnds && !string.IsNullOrEmpty(style.MarkerText));
                markerText.color = markerColor;
            }
            foreach (var ornament in new[] { ornamentLeft, ornamentRight })
            {
                if (ornament == null) continue;
                ornament.gameObject.SetActive(lit && bothEnds);
                ornament.color = markerColor;
            }
            if (lockIcon != null) lockIcon.color = textColor;

            if (numberBadge != null)
            {
                bool badge = ShowsBadge;
                numberBadge.gameObject.SetActive(badge);
                if (badge)
                {
                    numberBadge.color = lit && style.BadgeHighlightedColor.a > 0.001f ? style.BadgeHighlightedColor : style.BadgeColor;
                    if (numberBadgeText != null)
                    {
                        string numeral = PoetixSDK.Core.ChoiceDisplayBuilder.Numeral(_number, style.Numerals);
                        numberBadgeText.text = string.IsNullOrEmpty(style.NumberFormat) ? numeral : SafeFormat(style.NumberFormat, numeral);
                        Color numberColor = lit ? style.NumberHighlightedColor : style.NumberColor;
                        numberBadgeText.color = numberColor.a > 0.001f ? numberColor : textColor;
                    }
                }
            }

            transform.localRotation = Quaternion.Euler(0f, 0f, lit && !_isLocked ? style.HighlightRotation : 0f);
            _targetScale = highlighted && !DialogueBox.ReduceMotion ? style.HighlightScale : 1f;
            if (instant || DialogueBox.ReduceMotion) transform.localScale = new Vector3(_targetScale, _targetScale, 1f);
        }

        private void HandleHover()
        {
            if (!_isLocked)
            {
                _onHoverCallback?.Invoke();
                OnAnyChoiceHovered?.Invoke();
            }
        }

        private void HandleClick()
        {
            if (_isLocked || _wasPicked) return;
            if (_canSelect != null && !_canSelect()) return;
            _wasPicked = true;
            _onSelectedCallback?.Invoke(_choiceId);
        }
    }
}
