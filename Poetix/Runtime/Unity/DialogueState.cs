#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;

namespace PoetixSDK
{
    /// <summary>
    /// Tells game code whether a conversation is playing, without finding a Dialogue Manager first. Poetix does not
    /// pause the game during dialogue: each game decides what to stop (movement, its own interact key, the HUD) and
    /// reads this to do it.
    /// </summary>
    /// <example>
    /// <code>
    /// void Update()
    /// {
    ///     if (DialogueState.IsActive) return; // no walking while a conversation is open
    ///     Move();
    /// }
    ///
    /// void OnEnable() => DialogueState.Started += HideHud;
    /// void OnDisable() => DialogueState.Started -= HideHud;
    /// </code>
    /// </example>
    public static class DialogueState
    {
        private static readonly List<DialogueManager> s_managers = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomainReload()
        {
            s_managers.Clear();
            Started = null;
            Ended = null;
            LastEndedFrame = -1;
        }

        /// <summary>
        /// The frame the last conversation ended in, so the key press or click that ended it doesn't also start the
        /// next one (Dialogue Starters check this).
        /// </summary>
        internal static int LastEndedFrame { get; private set; } = -1;

        /// <summary>True while any Dialogue Manager is playing a conversation.</summary>
        public static bool IsActive
        {
            get
            {
                foreach (var manager in s_managers)
                {
                    if (manager != null && manager.IsDialogueActive) return true;
                }
                return false;
            }
        }

        /// <summary>
        /// Fired when any Dialogue Manager starts a conversation. It fires again without <see cref="Ended"/> in between
        /// when a conversation is restarted on purpose (<c>StartDialogue(..., restart: true)</c>).
        /// </summary>
        public static event Action? Started;

        /// <summary>Fired when a conversation ends, or when the Dialogue Manager playing it is destroyed.</summary>
        public static event Action? Ended;

        internal static void Register(DialogueManager manager)
        {
            if (!s_managers.Contains(manager)) s_managers.Add(manager);
        }

        internal static void Unregister(DialogueManager manager)
        {
            s_managers.Remove(manager);
        }

        internal static void RaiseStarted() => Started?.Invoke();

        internal static void RaiseEnded()
        {
            LastEndedFrame = Time.frameCount;
            Ended?.Invoke();
        }
    }
}
