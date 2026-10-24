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

        /// <summary>A key or stick that moves between choices was used.</summary>
        public bool Moved;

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
            if ((_box.advanceWithSpace && DialogueKeys.WasPressed(DialogueKey.Space)) ||
                (_box.advanceWithEnter && DialogueKeys.WasPressed(DialogueKey.Enter)) ||
                (_box.advanceWithE && DialogueKeys.WasPressed(DialogueKey.E)) ||
                (_box.advanceWithGamepad && DialogueKeys.WasPressed(DialogueKey.GamepadSouth)))
            {
                return true;
            }

            return _box.enableClickToAdvance && DialogueKeys.WasPointerPressed() && !IsPointerOverOtherUI();
        }

        /// <summary>True while a Fast Forward key or the Fast Forward action is held (and fast forward is allowed).</summary>
        public bool IsFastForwardHeld()
        {
            if (!_box.enableFastForward) return false;
#if ENABLE_INPUT_SYSTEM
            var action = DialogueKeys.ActionOf(_box.FastForwardAction);
            if (action != null) return action.IsPressed();
#endif
            return (_box.fastForwardWithCtrl && DialogueKeys.IsHeld(DialogueKey.Ctrl)) ||
                   (_box.fastForwardWithTab && DialogueKeys.IsHeld(DialogueKey.Tab)) ||
                   (_box.fastForwardWithGamepad && DialogueKeys.IsHeld(DialogueKey.GamepadRightShoulder));
        }

        /// <summary>Number keys, moving between choices, and keys that pick the highlighted choice.</summary>
        public ChoiceInput ReadChoiceInput()
        {
            var input = new ChoiceInput { NumberIndex = _box.chooseWithNumberKeys ? DialogueKeys.NumberKeyPressed() : -1 };
            if (input.NumberIndex >= 0) return input;

            input.Moved = _box.enableChoiceNavigation && DialogueKeys.WasNavigationPressed();
            input.Submit = (_box.allowSpaceToSubmitChoice && DialogueKeys.WasPressed(DialogueKey.Space)) ||
                           (_box.enableChoiceNavigation && (DialogueKeys.WasPressed(DialogueKey.Enter) || DialogueKeys.WasPressed(DialogueKey.GamepadSouth)));
#if ENABLE_INPUT_SYSTEM
            var advance = DialogueKeys.ActionOf(_box.AdvanceAction);
            if (advance != null && advance.WasPressedThisFrame()) input.Submit = true;
#endif
            return input;
        }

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
