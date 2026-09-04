using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace DialogueSystem.UI
{
    /// <summary>
    /// Interactive button spawned for each available branching choice with hover events and locked condition display.
    /// </summary>
    public class DialogueChoiceButton : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        [SerializeField] private TMP_Text choiceText;
        [SerializeField] private Button button;

        private string _choiceId = string.Empty;
        private Action<string>? _onSelectedCallback;
        private Action? _onHoverCallback;
        private bool _isLocked;

        /// <summary>Global event fired when any choice button is hovered or selected.</summary>
        public static event Action? OnAnyChoiceHovered;

        private void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (choiceText == null) choiceText = GetComponentInChildren<TMP_Text>();

            if (button != null)
            {
                button.onClick.AddListener(HandleClick);
            }
        }

        public void Setup(string choiceId, string text, Action<string> onSelected, bool isLocked = false, string? lockReason = null, Action? onHover = null)
        {
            _choiceId = choiceId;
            _onSelectedCallback = onSelected;
            _onHoverCallback = onHover;
            _isLocked = isLocked;

            if (choiceText != null)
            {
                if (isLocked)
                {
                    string reasonStr = string.IsNullOrEmpty(lockReason) ? "Condition Unmet" : lockReason;
                    choiceText.text = $"<b><color=#888888>[LOCKED]</color></b> <color=#777777>{text}</color>  <color=#FF7777><size=16>[Unmet: {reasonStr}]</size></color>";
                }
                else
                {
                    choiceText.text = text;
                }
            }

            if (button != null)
            {
                button.interactable = !isLocked;
                var colors = button.colors;
                if (isLocked)
                {
                    colors.disabledColor = new Color(0.25f, 0.25f, 0.28f, 0.6f);
                }
                button.colors = colors;
            }
        }

        public void OnPointerEnter(PointerEventData eventData) => HandleHover();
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
            if (!_isLocked)
            {
                _onSelectedCallback?.Invoke(_choiceId);
            }
        }
    }
}
