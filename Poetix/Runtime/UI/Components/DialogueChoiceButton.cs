using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace Poetix.UI
{
    /// <summary>
    /// Interactive button spawned for each available branching choice with hover events and locked condition display.
    /// </summary>
    [AddComponentMenu("Poetix/UI/Dialogue Choice Button")]
    [RequireComponent(typeof(Button))]
    public class DialogueChoiceButton : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        [SerializeField] private TMP_Text? choiceText;
        [SerializeField] private Button? button;

        [Tooltip("Label for a locked choice (shown only while debug info is on). {0} is the choice text.")]
        [SerializeField] private string lockedFormat = "<b><color=#888888>[LOCKED]</color></b> <color=#777777>{0}</color>";

        [Tooltip("Appended to a locked choice's label when its failed condition is known. {0} is the condition.")]
        [SerializeField] private string lockReasonFormat = "  <color=#FF7777><size=16>[Unmet: {0}]</size></color>";

        private string _choiceId = string.Empty;
        private Action<string>? _onSelectedCallback;
        private Action? _onHoverCallback;
        private Func<bool>? _canSelect;
        private bool _isLocked;

        /// <summary>Global event fired when any choice button is hovered or selected.</summary>
        public static event Action? OnAnyChoiceHovered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomainReload()
        {
            OnAnyChoiceHovered = null;
        }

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
        public void Setup(string choiceId, string text, Action<string> onSelected, bool isLocked = false, string? lockReason = null, Action? onHover = null,
            Func<bool>? canSelect = null)
        {
            _choiceId = choiceId;
            _onSelectedCallback = onSelected;
            _onHoverCallback = onHover;
            _canSelect = canSelect;
            _isLocked = isLocked;

            if (choiceText != null)
            {
                if (isLocked)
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
                if (isLocked && button.colors.disabledColor.a <= 0.01f)
                {
                    var colors = button.colors;
                    colors.disabledColor = new Color(0.25f, 0.25f, 0.28f, 0.6f);
                    button.colors = colors;
                }
            }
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
        public void OnPointerEnter(PointerEventData eventData) => HandleHover();

        /// <summary>Invoked by Unity EventSystem when the button is selected via navigation.</summary>
        public void OnSelect(BaseEventData eventData) => HandleHover();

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
            if (_isLocked) return;
            if (_canSelect != null && !_canSelect()) return;
            _isLocked = true;
            _onSelectedCallback?.Invoke(_choiceId);
        }
    }
}
