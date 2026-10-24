#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using PoetixSDK.Core;

namespace PoetixSDK.UI
{
    /// <summary>
    /// The choice buttons on screen. Buttons are kept and reused between choice sets instead of being created and
    /// destroyed every time; it also wires keyboard/gamepad navigation and highlights the first choice.
    /// </summary>
    internal sealed class DialogueChoiceList
    {
        private readonly List<GameObject> _shown = new();
        private readonly List<GameObject> _pool = new();
        private readonly List<string> _selectableIds = new();
        private GameObject? _poolPrefab;

        /// <summary>Ids of the choices that can be picked, in the order shown (number key 1 is index 0).</summary>
        public IReadOnlyList<string> SelectableIds => _selectableIds;

        /// <summary>True while at least one shown choice can be picked.</summary>
        public bool HasSelectable => _selectableIds.Count > 0;

        /// <summary>True while any choice button is shown.</summary>
        public bool IsShowing => _shown.Count > 0;

        /// <summary>The choice buttons on screen, in order.</summary>
        public IReadOnlyList<GameObject> ShownButtons => _shown;

        /// <summary>Frame the current choices appeared on, or -1.</summary>
        public int ShownFrame { get; private set; } = -1;

        /// <summary>Time the current choices appeared at, or -1.</summary>
        public float ShownTime { get; private set; } = -1f;

        /// <summary>True once the player has moved between the current choices or hovered one.</summary>
        public bool PlayerHasMoved { get; set; }

        /// <summary>Shows one button per entry under <paramref name="container"/>, replacing the current ones.</summary>
        /// <param name="style">Styles each button (the theme); called for reused buttons too.</param>
        /// <param name="navigation">Wire wrap-around keyboard/gamepad navigation; when false, buttons cannot be navigated.</param>
        /// <param name="highlightFirst">Select the first pickable choice in the Event System (only with navigation).</param>
        /// <param name="showLockDetails">Label locked choices with their failed condition (debug info).</param>
        /// <param name="showLockIcon">Show the theme's lock icon on locked choices.</param>
        public void Show(IReadOnlyList<ChoiceDisplayEntry> entries, Transform container, GameObject prefab, float now,
            bool navigation, bool highlightFirst, Action<GameObject>? style, Action<string> onSelected, Action onHover,
            Func<bool> canSelect, bool showLockDetails = true, bool showLockIcon = false)
        {
            Clear();
            ShownFrame = Time.frameCount;
            ShownTime = now;
            if (_poolPrefab != prefab) DiscardPooledButtons();
            _poolPrefab = prefab;

            var pickable = new List<Button>();
            foreach (var entry in entries)
            {
                var buttonObj = TakeButton(prefab, container);
                buttonObj.transform.SetAsLastSibling();
                buttonObj.SetActive(true);
                style?.Invoke(buttonObj);

                var choiceButton = buttonObj.GetComponent<DialogueChoiceButton>();
                if (choiceButton != null)
                {
                    choiceButton.Setup(entry.Id, entry.Label, onSelected, entry.IsLocked, entry.LockReason, onHover, canSelect,
                        showLockDetails, showLockIcon, entry.Number);
                }

                if (!entry.IsLocked)
                {
                    _selectableIds.Add(entry.Id);
                    var button = buttonObj.GetComponentInChildren<Button>();
                    if (button != null) pickable.Add(button);
                }
                _shown.Add(buttonObj);
            }

            WireNavigation(pickable, navigation);
            if (navigation && highlightFirst && pickable.Count > 0 && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(pickable[0].gameObject);
            }
        }

        /// <summary>Updates the labels of the shown buttons (same entries, rebuilt for a new theme's number style).</summary>
        public void Relabel(IReadOnlyList<ChoiceDisplayEntry> entries)
        {
            if (entries.Count != _shown.Count) return;
            for (int i = 0; i < entries.Count; i++)
            {
                var choiceButton = _shown[i] != null ? _shown[i].GetComponent<DialogueChoiceButton>() : null;
                if (choiceButton != null) choiceButton.SetLabel(entries[i].Label, entries[i].Number);
            }
        }

        /// <summary>Hides the shown buttons and keeps them for the next choice set.</summary>
        public void Clear()
        {
            var eventSystem = EventSystem.current;
            foreach (var buttonObj in _shown)
            {
                if (buttonObj == null) continue;
                // A hidden button must not stay selected, or the next "nothing highlighted yet" check would be wrong.
                if (eventSystem != null && eventSystem.currentSelectedGameObject != null &&
                    eventSystem.currentSelectedGameObject.transform.IsChildOf(buttonObj.transform))
                {
                    eventSystem.SetSelectedGameObject(null);
                }
                buttonObj.SetActive(false);
                _pool.Add(buttonObj);
            }
            _shown.Clear();
            _selectableIds.Clear();
            ShownFrame = -1;
            ShownTime = -1f;
            PlayerHasMoved = false;
        }

        /// <summary>Destroys the kept buttons, so the next choice set starts from the prefab (e.g. after the theme changed).</summary>
        public void DiscardPooledButtons()
        {
            foreach (var buttonObj in _pool)
            {
                if (buttonObj != null) UnityEngine.Object.Destroy(buttonObj);
            }
            _pool.Clear();
        }

        /// <summary>The first shown button that can be pressed, or null.</summary>
        public Button? FirstPickableButton()
        {
            foreach (var buttonObj in _shown)
            {
                if (buttonObj == null || !buttonObj.activeInHierarchy) continue;
                var button = buttonObj.GetComponentInChildren<Button>();
                if (button != null && button.interactable) return button;
            }
            return null;
        }

        private GameObject TakeButton(GameObject prefab, Transform container)
        {
            while (_pool.Count > 0)
            {
                var pooled = _pool[_pool.Count - 1];
                _pool.RemoveAt(_pool.Count - 1);
                if (pooled == null) continue;
                if (pooled.transform.parent != container) pooled.transform.SetParent(container, false);
                return pooled;
            }
            return UnityEngine.Object.Instantiate(prefab, container);
        }

        private static void WireNavigation(List<Button> buttons, bool enabled)
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                var nav = buttons[i].navigation;
                if (enabled)
                {
                    nav.mode = Navigation.Mode.Explicit;
                    nav.selectOnUp = buttons[i > 0 ? i - 1 : buttons.Count - 1];
                    nav.selectOnDown = buttons[i < buttons.Count - 1 ? i + 1 : 0];
                    nav.selectOnLeft = nav.selectOnUp;
                    nav.selectOnRight = nav.selectOnDown;
                }
                else
                {
                    nav.mode = Navigation.Mode.None;
                }
                buttons[i].navigation = nav;
            }
        }
    }
}
