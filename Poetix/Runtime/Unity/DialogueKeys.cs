#nullable enable
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace PoetixSDK
{
    /// <summary>The fixed keys the Dialogue Box and Dialogue Starter can be set to use.</summary>
    internal enum DialogueKey
    {
        Space,
        Enter,
        E,
        Ctrl,
        Tab,
        GamepadSouth,
        GamepadRightShoulder,
        F,
    }

    /// <summary>
    /// Reads dialogue keys from the Input System when it is active, otherwise from the legacy Input Manager, so the
    /// Dialogue Box and Dialogue Starter work with either Active Input Handling setting.
    /// </summary>
    internal static class DialogueKeys
    {
        /// <summary>True on the frame the key went down.</summary>
        public static bool WasPressed(DialogueKey key) => Read(key, held: false);

        /// <summary>True while the key is held down.</summary>
        public static bool IsHeld(DialogueKey key) => Read(key, held: true);

#if ENABLE_INPUT_SYSTEM
        private static readonly Key[] DigitKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
        };

        private static readonly Key[] NumpadKeys =
        {
            Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9
        };

        private static bool Read(DialogueKey key, bool held)
        {
            var keyboard = Keyboard.current;
            var gamepad = Gamepad.current;
            switch (key)
            {
                case DialogueKey.Space: return keyboard != null && Check(keyboard.spaceKey, held);
                case DialogueKey.Enter: return keyboard != null && (Check(keyboard.enterKey, held) || Check(keyboard.numpadEnterKey, held));
                case DialogueKey.E: return keyboard != null && Check(keyboard.eKey, held);
                case DialogueKey.Ctrl: return keyboard != null && (Check(keyboard.leftCtrlKey, held) || Check(keyboard.rightCtrlKey, held));
                case DialogueKey.Tab: return keyboard != null && Check(keyboard.tabKey, held);
                case DialogueKey.GamepadSouth: return gamepad != null && Check(gamepad.buttonSouth, held);
                case DialogueKey.GamepadRightShoulder: return gamepad != null && Check(gamepad.rightShoulder, held);
                case DialogueKey.F: return keyboard != null && Check(keyboard.fKey, held);
                default: return false;
            }
        }

        private static bool Check(ButtonControl control, bool held) => held ? control.isPressed : control.wasPressedThisFrame;

        /// <summary>The choice index (0-8) of the number key pressed this frame, or -1.</summary>
        public static int NumberKeyPressed()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return -1;
            for (int i = 0; i < DigitKeys.Length; i++)
            {
                if (keyboard[DigitKeys[i]].wasPressedThisFrame || keyboard[NumpadKeys[i]].wasPressedThisFrame) return i;
            }
            return -1;
        }

        /// <summary>True when a key or stick that moves between choices was used this frame.</summary>
        public static bool WasNavigationPressed()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame ||
                                     keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame ||
                                     keyboard.wKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame ||
                                     keyboard.tabKey.wasPressedThisFrame))
            {
                return true;
            }

            var gamepad = Gamepad.current;
            return gamepad != null && (gamepad.dpad.up.wasPressedThisFrame || gamepad.dpad.down.wasPressedThisFrame ||
                                       gamepad.dpad.left.wasPressedThisFrame || gamepad.dpad.right.wasPressedThisFrame ||
                                       Mathf.Abs(gamepad.leftStick.y.ReadValue()) > 0.5f || Mathf.Abs(gamepad.leftStick.x.ReadValue()) > 0.5f);
        }

        /// <summary>True on the frame the mouse button or a touch went down.</summary>
        public static bool WasPointerPressed()
        {
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;
            var touchscreen = Touchscreen.current;
            return touchscreen != null && touchscreen.primaryTouch.press.wasPressedThisFrame;
        }

        /// <summary>True on the frame the mouse button or a touch went down or up (a UI click fires on release).</summary>
        public static bool WasPointerClicked()
        {
            if (WasPointerPressed()) return true;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasReleasedThisFrame) return true;
            var touchscreen = Touchscreen.current;
            return touchscreen != null && touchscreen.primaryTouch.press.wasReleasedThisFrame;
        }

        /// <summary>Turns on an assigned action so it can be read; actions start disabled.</summary>
        public static void Enable(InputActionReference? reference)
        {
            var action = reference != null ? reference.action : null;
            if (action != null && !action.enabled) action.Enable();
        }

        /// <summary>The assigned action, or null when none is assigned.</summary>
        public static InputAction? ActionOf(InputActionReference? reference) => reference != null ? reference.action : null;
#else
        private static readonly KeyCode[][] KeyCodes =
        {
            new[] { KeyCode.Space },
            new[] { KeyCode.Return, KeyCode.KeypadEnter },
            new[] { KeyCode.E },
            new[] { KeyCode.LeftControl, KeyCode.RightControl },
            new[] { KeyCode.Tab },
            new[] { KeyCode.JoystickButton0 },
            new[] { KeyCode.JoystickButton5 },
            new[] { KeyCode.F },
        };

        private static bool Read(DialogueKey key, bool held)
        {
            foreach (var code in KeyCodes[(int)key])
            {
                if (held ? Input.GetKey(code) : Input.GetKeyDown(code)) return true;
            }
            return false;
        }

        public static int NumberKeyPressed()
        {
            for (int i = 0; i < 9; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) return i;
            }
            return -1;
        }

        public static bool WasNavigationPressed()
        {
            return Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow) ||
                   Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow) ||
                   Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.Tab) ||
                   Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.5f || Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.5f;
        }

        public static bool WasPointerPressed()
        {
            return Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);
        }

        public static bool WasPointerClicked()
        {
            return WasPointerPressed() || Input.GetMouseButtonUp(0) ||
                   (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Ended);
        }
#endif
    }
}
