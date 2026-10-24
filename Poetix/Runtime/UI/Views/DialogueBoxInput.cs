#nullable enable
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PoetixSDK.UI
{
    /// <summary>What the player did this frame while choices are on screen.</summary>
    internal struct ChoiceInput
    {
        /// <summary>Index (0-8) of the number key pressed, or -1.</summary>
        public int NumberIndex;

        /// <summary>Which way the player moved between choices: -1 to the previous one, 1 to the next, 0 not moved.</summary>
        public int Step;

        /// <summary>A key that picks the highlighted choice was pressed.</summary>
        public bool Submit;
    }

    /// <summary>
    /// Reads the Dialogue Box's keys according to its Input &amp; Choices settings (key toggles and the optional
    /// Input System actions). Decides only what was pressed; the box decides what happens.
    /// </summary>
    internal sealed class DialogueBoxInput
    {
        private readonly DialogueBox _box;
#if ENABLE_INPUT_SYSTEM
        // The Navigate action's direction last frame, so holding it moves one choice, not one per frame.
        private int _lastNavigateSign;
#endif

        public DialogueBoxInput(DialogueBox box)
        {
            _box = box;
        }

        /// <summary>True on the frame an Advance key, the Advance action, or a click / tap outside other UI was pressed.</summary>
        public bool WasAdvancePressed()
        {
#if ENABLE_INPUT_SYSTEM
            var action = DialogueKeys.ActionOf(_box.AdvanceAction);
            if (action != null)
            {
                if (action.WasPressedThisFrame()) return true;
            }
            else
#endif
            if ((_box.AdvanceWithSpace && DialogueKeys.WasPressed(DialogueKey.Space)) ||
                (_box.AdvanceWithEnter && DialogueKeys.WasPressed(DialogueKey.Enter)) ||
                (_box.AdvanceWithE && DialogueKeys.WasPressed(DialogueKey.E)) ||
                (_box.AdvanceWithGamepad && DialogueKeys.WasPressed(DialogueKey.GamepadSouth)))
            {
                return true;
            }

            return _box.EnableClickToAdvance && DialogueKeys.WasPointerPressed() && !IsPointerOverOtherUI();
        }

        /// <summary>True while a Fast Forward key or the Fast Forward action is held (and fast forward is allowed).</summary>
        public bool IsFastForwardHeld()
        {
            if (!_box.EnableFastForward) return false;
#if ENABLE_INPUT_SYSTEM
            var action = DialogueKeys.ActionOf(_box.FastForwardAction);
            if (action != null) return action.IsPressed();
#endif
            return (_box.FastForwardWithCtrl && DialogueKeys.IsHeld(DialogueKey.Ctrl)) ||
                   (_box.FastForwardWithTab && DialogueKeys.IsHeld(DialogueKey.Tab)) ||
                   (_box.FastForwardWithGamepad && DialogueKeys.IsHeld(DialogueKey.GamepadRightShoulder));
        }

        /// <summary>Number keys, moving between choices, and keys that pick the highlighted choice.</summary>
        public ChoiceInput ReadChoiceInput()
        {
            var input = new ChoiceInput { NumberIndex = _box.ChooseWithNumberKeys ? DialogueKeys.NumberKeyPressed() : -1 };
            if (input.NumberIndex >= 0) return input;

#if ENABLE_INPUT_SYSTEM
            var navigate = DialogueKeys.ActionOf(_box.NavigateAction);
            if (navigate != null)
            {
                input.Step = ReadNavigateAction(navigate);
            }
            else
#endif
            {
                input.Step = DialogueKeys.NavigationStep(_box.NavigateWithArrows, _box.NavigateWithWS, _box.NavigateWithGamepad);
            }

            input.Submit = WasPickPressed();
            return input;
        }

        /// <summary>
        /// True on the frame a key that picks the highlighted choice was pressed: the Pick action when one is set, otherwise
        /// Space (Space Picks a Choice), Enter (with Arrows or W / S on, or a Navigate action), Gamepad A (with Gamepad on,
        /// or a Navigate action) and the Advance action.
        /// </summary>
        public bool WasPickPressed()
        {
            bool keyboardNavigation = _box.NavigateWithArrows || _box.NavigateWithWS;
            bool gamepadNavigation = _box.NavigateWithGamepad;
#if ENABLE_INPUT_SYSTEM
            var pick = DialogueKeys.ActionOf(_box.PickAction);
            if (pick != null) return pick.WasPressedThisFrame();
            if (_box.NavigateAction != null) keyboardNavigation = gamepadNavigation = true;
            var advance = DialogueKeys.ActionOf(_box.AdvanceAction);
            if (advance != null && advance.WasPressedThisFrame()) return true;
#endif
            return (_box.AllowSpaceToSubmitChoice && DialogueKeys.WasPressed(DialogueKey.Space)) ||
                   (keyboardNavigation && DialogueKeys.WasPressed(DialogueKey.Enter)) ||
                   (gamepadNavigation && DialogueKeys.WasPressed(DialogueKey.GamepadSouth));
        }

#if ENABLE_INPUT_SYSTEM
        // A Vector2 action (e.g. UI Navigate) or an axis: up is the previous choice. Reports only the frame it starts pointing a new way.
        private int ReadNavigateAction(InputAction action)
        {
            object? value = action.ReadValueAsObject();
            float y = value is Vector2 vector ? vector.y : value is float axis ? axis : 0f;
            int sign = y > 0.5f ? 1 : y < -0.5f ? -1 : 0;
            int previous = _lastNavigateSign;
            _lastNavigateSign = sign;
            return sign != 0 && sign != previous ? -sign : 0;
        }

#endif
        /// <summary>
        /// For a choice button about to be pressed: whether the press came from the Space key, and whether it came from the
        /// mouse or a touch (a deliberate pick, so "Must Move Before Picking" does not apply).
        /// </summary>
        public static void ClassifyChoicePress(out bool isSpaceKey, out bool isPointer)
        {
            isPointer = DialogueKeys.WasPointerClicked();
            isSpaceKey = !isPointer && DialogueKeys.WasPressed(DialogueKey.Space);
        }

        private static bool IsPointerOverOtherUI()
        {
            var eventSystem = UnityEngine.EventSystems.EventSystem.current;
            if (eventSystem != null)
            {
                if (eventSystem.IsPointerOverGameObject()) return true;
#if !ENABLE_INPUT_SYSTEM
                if (Input.touchCount > 0 && eventSystem.IsPointerOverGameObject(Input.GetTouch(0).fingerId)) return true;
#endif
            }
            return DialogueInput.IsPointerOverOverlay || GUIUtility.hotControl != 0;
        }
    }
}
