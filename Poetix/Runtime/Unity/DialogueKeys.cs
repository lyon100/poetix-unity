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

        /// <summary>True on the frame the mouse button or a touch went down or up (a UI click fires on release).</summary>
        public static bool WasPointerClicked() => WasPointerPressed() || WasPointerReleased();

        /// <summary>
        /// True while the mouse or a touch is over Unity UI (a HUD button, the Dialogue Box) or a registered overlay such as
        /// the debug menu, so a click there doesn't also count as a click in the game world.
        /// </summary>
        public static bool IsPointerOverUI()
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

        /// <summary>
        /// Which way the player moved between choices this frame with the allowed keys: -1 up (previous choice), 1 down
        /// (next choice), 0 not moved. Only up and down count, so left and right stay free for the game.
        /// </summary>
        public static int NavigationStep(bool arrows, bool ws, bool gamepad)
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if ((arrows && keyboard.upArrowKey.wasPressedThisFrame) || (ws && keyboard.wKey.wasPressedThisFrame)) return -1;
                if ((arrows && keyboard.downArrowKey.wasPressedThisFrame) || (ws && keyboard.sKey.wasPressedThisFrame)) return 1;
            }

            var pad = gamepad ? Gamepad.current : null;
            if (pad != null)
            {
                if (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame) return -1;
                if (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame) return 1;
            }
            return 0;
        }

        /// <summary>True on the frame the mouse button or a touch went down.</summary>
        public static bool WasPointerPressed()
        {
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;
            var touchscreen = Touchscreen.current;
            return touchscreen != null && touchscreen.primaryTouch.press.wasPressedThisFrame;
        }

        /// <summary>True on the frame the mouse button or a touch went up.</summary>
        public static bool WasPointerReleased()
        {
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasReleasedThisFrame) return true;
            var touchscreen = Touchscreen.current;
            return touchscreen != null && touchscreen.primaryTouch.press.wasReleasedThisFrame;
        }

        /// <summary>
        /// The screen position of the touch (while touching, and on the frame it ends) or else the mouse. False when
        /// there is neither, e.g. a touch screen with no finger down.
        /// </summary>
        public static bool TryGetPointerPosition(out Vector2 position)
        {
            var touchscreen = Touchscreen.current;
            if (touchscreen != null && (touchscreen.primaryTouch.press.isPressed || touchscreen.primaryTouch.press.wasReleasedThisFrame))
            {
                position = touchscreen.primaryTouch.position.ReadValue();
                return true;
            }
            var mouse = Mouse.current;
            position = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            return mouse != null;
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

        // Sign of the "Vertical" axis last frame, so holding the stick moves one choice, not one per frame.
        private static int s_lastAxisSign;
        private static int s_lastAxisFrame = -1;

        public static int NavigationStep(bool arrows, bool ws, bool gamepad)
        {
            if ((arrows && Input.GetKeyDown(KeyCode.UpArrow)) || (ws && Input.GetKeyDown(KeyCode.W))) return -1;
            if ((arrows && Input.GetKeyDown(KeyCode.DownArrow)) || (ws && Input.GetKeyDown(KeyCode.S))) return 1;
            if (!gamepad) return 0;

            // The Input Manager's "Vertical" axis also follows the arrow keys and W/S, so it only counts while none of them is held.
            bool keyHeld = Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.S);
            float axis = keyHeld ? 0f : Input.GetAxisRaw("Vertical");
            int sign = axis > 0.5f ? 1 : axis < -0.5f ? -1 : 0;
            if (s_lastAxisFrame == Time.frameCount) return 0;
            s_lastAxisFrame = Time.frameCount;
            int previous = s_lastAxisSign;
            s_lastAxisSign = sign;
            // Stick up is a positive axis, which means the previous choice.
            return sign != 0 && sign != previous ? -sign : 0;
        }

        public static bool WasPointerPressed()
        {
            return Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);
        }

        public static bool WasPointerReleased()
        {
            return Input.GetMouseButtonUp(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Ended);
        }

        public static bool TryGetPointerPosition(out Vector2 position)
        {
            if (Input.touchCount > 0)
            {
                position = Input.GetTouch(0).position;
                return true;
            }
            position = Input.mousePosition;
            return Input.mousePresent;
        }
#endif
    }
}
