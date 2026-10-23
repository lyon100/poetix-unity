#nullable enable
using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using Poetix.UI.Themes;

namespace Poetix.UI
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

        [Tooltip("Label for a locked choice while debug info is on. {0} is the choice text.")]
        [SerializeField] private string lockedFormat = "<b><color=#888888>[LOCKED]</color></b> <color=#777777>{0}</color>";

        [Tooltip("Appended to a locked choice's label while debug info is on. {0} is the failed condition.")]
        [SerializeField] private string lockReasonFormat = "  <color=#FF7777><size=16>[Unmet: {0}]</size></color>";

        private string _choiceId = string.Empty;
        private Action<string>? _onSelectedCallback;
        private Action? _onHoverCallback;
        private Func<bool>? _canSelect;
        private bool _isLocked;
        private bool _wasPicked;
        private bool _showLockIcon;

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

        private void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (choiceText == null) choiceText = GetComponentInChildren<TMP_Text>();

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
        }

        /// <summary>
        /// Styles the button with a theme's choice style, or returns it to the Button's own look when null.
        /// Call before <see cref="Setup"/>.
        /// </summary>
        public void ApplyStyle(DialogueChoiceStyle? style)
        {
            _style = style;
            if (button == null) button = GetComponent<Button>();
            if (style == null)
            {
                if (button != null) button.transition = Selectable.Transition.ColorTint;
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
                choiceText.rectTransform.offsetMin = new Vector2(style.TextInset, choiceText.rectTransform.offsetMin.y);
            }
            if (markerText != null)
            {
                if (style.Font != null) markerText.font = style.Font;
                markerText.fontSize = style.FontSize;
                markerText.text = style.MarkerText;
            }
            if (markerIcon != null)
            {
                markerIcon.sprite = style.MarkerSprite;
                markerIcon.preserveAspect = true;
            }
            if (lockIcon != null)
            {
                lockIcon.sprite = style.LockIcon;
                lockIcon.preserveAspect = true;
            }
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
        /// <param name="showLockDetails">Show a locked choice as "[LOCKED] text [Unmet: condition]" (debug info); otherwise as plain text.</param>
        /// <param name="showLockIcon">Show the style's lock icon on a locked choice.</param>
        public void Setup(string choiceId, string text, Action<string> onSelected, bool isLocked = false, string? lockReason = null, Action? onHover = null,
            Func<bool>? canSelect = null, bool showLockDetails = true, bool showLockIcon = false)
        {
            _choiceId = choiceId;
            _onSelectedCallback = onSelected;
            _onHoverCallback = onHover;
            _canSelect = canSelect;
            _isLocked = isLocked;
            _wasPicked = false;
            _showLockIcon = showLockIcon;

            if (choiceText != null)
            {
                if (isLocked && showLockDetails)
                {
                    string label = SafeFormat(lockedFormat, text);
                    if (!string.IsNullOrEmpty(lockReason) && !string.IsNullOrEmpty(lockReasonFormat))
                    {
                        label += SafeFormat(lockReasonFormat, lockReason!);
                    }
                    choiceText.text = label;
                }
                else
                {
                    choiceText.text = text;
                }
            }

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
                return;
            }

            var image = button != null ? button.targetGraphic as Image : null;
            if (image != null)
            {
                Sprite? sprite = _isLocked ? style.NormalSprite
                    : _pressed ? style.PressedSprite
                    : highlighted ? style.HighlightedSprite
                    : style.NormalSprite;
                image.sprite = sprite;
                image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                image.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.05f, style.BorderScale);
                image.color = _isLocked ? style.LockedColor : _pressed ? style.PressedColor : highlighted ? style.HighlightedColor : style.NormalColor;
            }

            Color textColor = _isLocked ? style.LockedTextColor : highlighted || _pressed ? style.HighlightedTextColor : style.TextColor;
            if (choiceText != null) choiceText.color = textColor;

            bool showMarker = highlighted || _pressed;
            bool useMarkerSprite = style.MarkerSprite != null && markerIcon != null;
            if (markerIcon != null)
            {
                markerIcon.gameObject.SetActive(showMarker && useMarkerSprite);
                markerIcon.color = textColor;
            }
            if (markerText != null)
            {
                markerText.gameObject.SetActive(showMarker && !useMarkerSprite && !string.IsNullOrEmpty(style.MarkerText));
                markerText.color = textColor;
            }
            if (lockIcon != null) lockIcon.color = textColor;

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
