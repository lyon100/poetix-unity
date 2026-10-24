#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PoetixSDK
{
    /// <summary>
    /// Decides when the Dialogue Box and Dialogue Starter ignore the player's keys and clicks: while the player is typing
    /// in a text field, and while game code has blocked dialogue input (for example while a pause menu is open).
    /// </summary>
    /// <example>
    /// <code>
    /// void OnPauseMenuOpened() => DialogueInput.Block(this);
    /// void OnPauseMenuClosed() => DialogueInput.Unblock(this);
    /// </code>
    /// </example>
    public static class DialogueInput
    {
        private static readonly HashSet<object> s_blockers = new();
        private static readonly List<Func<bool>> s_keyboardOverlays = new();
        private static readonly List<Func<bool>> s_pointerOverlays = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomainReload()
        {
            s_blockers.Clear();
            s_keyboardOverlays.Clear();
            s_pointerOverlays.Clear();
        }

        /// <summary>
        /// Stops dialogue keys and clicks until <see cref="Unblock"/> is called with the same owner. Blocking twice with
        /// one owner needs only one unblock. A destroyed Unity object stops blocking on its own.
        /// </summary>
        public static void Block(object owner)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            s_blockers.Add(owner);
        }

        /// <summary>Removes a block added by <see cref="Block"/>.</summary>
        public static void Unblock(object owner)
        {
            if (owner != null) s_blockers.Remove(owner);
        }

        /// <summary>True while dialogue input should be ignored: something blocked it, or the player is typing in a text field.</summary>
        public static bool IsBlocked => HasBlockers || IsTypingInTextField;

        /// <summary>True while at least one owner has called <see cref="Block"/> and not <see cref="Unblock"/>.</summary>
        public static bool HasBlockers
        {
            get
            {
                if (s_blockers.Count == 0) return false;
                s_blockers.RemoveWhere(o => o is UnityEngine.Object unityObject && unityObject == null);
                return s_blockers.Count > 0;
            }
        }

        /// <summary>True while a UI text field (TextMesh Pro or legacy) or a Poetix overlay such as the Debug Menu has keyboard focus.</summary>
        public static bool IsTypingInTextField
        {
            get
            {
                foreach (var overlay in s_keyboardOverlays)
                {
                    if (overlay()) return true;
                }

                var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                if (selected == null) return false;
                var tmpField = selected.GetComponent<TMPro.TMP_InputField>();
                if (tmpField != null && tmpField.isFocused) return true;
                var legacyField = selected.GetComponent<UnityEngine.UI.InputField>();
                return legacyField != null && legacyField.isFocused;
            }
        }

        /// <summary>True while the pointer is over an on-screen overlay drawn without UI objects (the Debug Menu), so a click there does not advance the dialogue.</summary>
        public static bool IsPointerOverOverlay
        {
            get
            {
                foreach (var overlay in s_pointerOverlays)
                {
                    if (overlay()) return true;
                }
                return false;
            }
        }

        /// <summary>Registers an overlay drawn without UI objects (IMGUI), so dialogue input ignores it while it has focus or the pointer.</summary>
        internal static void AddOverlay(Func<bool> hasKeyboardFocus, Func<bool> isPointerOver)
        {
            if (!s_keyboardOverlays.Contains(hasKeyboardFocus)) s_keyboardOverlays.Add(hasKeyboardFocus);
            if (!s_pointerOverlays.Contains(isPointerOver)) s_pointerOverlays.Add(isPointerOver);
        }

        internal static void RemoveOverlay(Func<bool> hasKeyboardFocus, Func<bool> isPointerOver)
        {
            s_keyboardOverlays.Remove(hasKeyboardFocus);
            s_pointerOverlays.Remove(isPointerOver);
        }
    }
}
