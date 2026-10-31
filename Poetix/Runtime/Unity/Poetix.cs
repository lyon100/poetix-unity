#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
using PoetixSDK.Core;

namespace PoetixSDK
{
    /// <summary>
    /// The one place game code talks to Poetix: start and stop conversations, read and change story variables, block
    /// dialogue input, read the history and save the story state. It works the same with the built-in Dialogue Box and
    /// with your own dialogue UI, and talks to the scene's Dialogue Manager (<see cref="DialogueManager.Instance"/>),
    /// so no reference is needed.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Your own dialogue UI.</b> Subscribe to <see cref="LineReady"/> and <see cref="ChoicesReady"/>, show what they
    /// give you, and call <see cref="Continue"/> and <see cref="Choose(SimChoice)"/> when the player answers. Poetix
    /// checks conditions, applies results and picks the next line and beat.
    /// </para>
    /// <para>
    /// The look of the built-in box (theme, layout, typing) is set on its <c>DialogueBox</c> component. Games with
    /// several Dialogue Managers playing at once talk to each <see cref="DialogueManager"/> directly.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// Poetix.Play("Boss Reveal");
    /// int gold = Poetix.GetVar&lt;int&gt;("Gold");
    /// Poetix.SetVar("Gold", gold + 10);
    /// Poetix.BlockInput(this);   // while the pause menu is open
    /// </code>
    /// </example>
    public static class Poetix
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomainReload()
        {
            LineReady = null;
            ChoicesReady = null;
            HistoryAdded = null;
            ChoicePicked = null;
            s_watches.Clear();
        }

        // =========================================================================
        // CONVERSATIONS
        // =========================================================================

        /// <summary>
        /// Starts a conversation of the Dialogue Manager's story from <paramref name="beat"/> (a beat name), or from the
        /// story's root beat when none is given. Returns false when a conversation is already playing, unless
        /// <paramref name="restart"/> is true.
        /// </summary>
        public static bool Play(string? beat = null, bool restart = false) => Manager.StartDialogue(beat, restart);

        /// <summary>Starts a conversation of <paramref name="story"/>, which becomes the Dialogue Manager's story.</summary>
        public static bool Play(StoryAsset story, string? beat = null, bool restart = false) => Manager.StartDialogue(story, beat, restart);

        /// <summary>Ends the conversation that is playing, if any.</summary>
        public static void Stop() => Current?.StopDialogue();

        /// <summary>True while a conversation is playing.</summary>
        public static bool IsPlaying => DialogueState.IsActive;

        /// <summary>Fired when a conversation starts.</summary>
        public static event Action? Started
        {
            add => DialogueState.Started += value;
            remove => DialogueState.Started -= value;
        }

        /// <summary>Fired when a conversation ends.</summary>
        public static event Action? Ended
        {
            add => DialogueState.Ended += value;
            remove => DialogueState.Ended -= value;
        }

        // =========================================================================
        // SHOWING LINES AND CHOICES (YOUR OWN DIALOGUE UI)
        // =========================================================================

        /// <summary>
        /// Fired when the next line is ready to show: its condition passed, its results were applied and its
        /// <c>{{variables}}</c> are filled in. Show it, then call <see cref="Continue"/> when the player moves on.
        /// </summary>
        public static event Action<SimLine>? LineReady;

        /// <summary>
        /// Fired after the last line of a beat with its choices, each with its condition already checked
        /// (<see cref="SimChoice.ConditionEval"/>): hide the ones that failed, or show them locked. Call
        /// <see cref="Choose(SimChoice)"/> with the one the player picks.
        /// </summary>
        public static event Action<IReadOnlyList<SimChoice>>? ChoicesReady;

        /// <summary>
        /// Fired when the player picks a choice (with the box, a custom UI or <see cref="Choose(SimChoice)"/>), before its
        /// results are applied. Useful for analytics or a sound; a choice picked by an auto-choice beat does not fire it.
        /// </summary>
        public static event Action<SimChoice>? ChoicePicked;

        /// <summary>The line being shown, or null when no conversation is playing.</summary>
        public static SimLine? CurrentLine => Current?.CurrentLine;

        /// <summary>The choices waiting for the player, or an empty list while a line is showing.</summary>
        public static IReadOnlyList<SimChoice> CurrentChoices => Current?.CurrentChoices ?? Array.Empty<SimChoice>();

        /// <summary>
        /// Moves on from the line being shown. Does nothing while choices are waiting, and in the frame the line appeared,
        /// so one key press handled by two scripts moves on only one line.
        /// </summary>
        public static void Continue()
        {
            var manager = Current;
            if (manager == null || Time.frameCount == manager.LineShownFrame) return;
            manager.Continue();
        }

        /// <summary>
        /// Picks one of <see cref="CurrentChoices"/>. Choices whose condition failed cannot be picked. Ignored in the
        /// frame the choices appeared, so the key press that brought them up does not also pick one.
        /// </summary>
        public static void Choose(SimChoice choice)
        {
            if (choice == null) throw new ArgumentNullException(nameof(choice));
            var manager = Current;
            if (manager == null || Time.frameCount == manager.ChoicesShownFrame) return;

            foreach (var offered in manager.CurrentChoices)
            {
                if (offered == null || !string.Equals(offered.Id, choice.Id, StringComparison.Ordinal)) continue;
                if (offered.ConditionEval?.Result == false)
                {
                    Debug.LogWarning($"[Poetix] Choose: \"{offered.Text}\" cannot be picked because its condition is not met.");
                    return;
                }
                manager.SelectChoice(offered.Id);
                return;
            }

            Debug.LogWarning($"[Poetix] Choose: \"{choice.Text}\" is not one of the choices waiting for the player.");
        }

        /// <summary>
        /// Picks a choice by its position among the choices the player can pick (0 is the first; choices whose
        /// condition failed are not counted), the same order as the number keys.
        /// </summary>
        public static void Choose(int index)
        {
            var manager = Current;
            if (manager == null) return;

            int position = 0;
            foreach (var choice in manager.CurrentChoices)
            {
                if (choice == null || choice.ConditionEval?.Result == false) continue;
                if (position++ == index)
                {
                    Choose(choice);
                    return;
                }
            }

            Debug.LogWarning($"[Poetix] Choose: there is no choice number {index} (0 is the first).");
        }

        // =========================================================================
        // VARIABLES
        // =========================================================================

        /// <summary>Reads a story variable by name, e.g. <c>Poetix.GetVar&lt;int&gt;("Gold")</c>.</summary>
        public static T GetVar<T>(string name, T defaultValue = default!) => Manager.GetVar(name, defaultValue);

        /// <summary>Changes a story variable by name. The value is converted to the variable's type.</summary>
        public static void SetVar(string name, object value) => Manager.SetVar(name, value);

        /// <summary>
        /// Calls <paramref name="onChange"/> with the old and the new value whenever a story variable changes: from the
        /// story, from <see cref="SetVar"/>, after <see cref="LoadState"/> or <see cref="ResetState"/>, and when a newly
        /// loaded scene's Dialogue Manager starts from other values. With <paramref name="callNow"/> it is also called
        /// once right away (old and new are then the same), so a HUD shows the current value from the start.
        /// </summary>
        /// <returns>
        /// A handle: call <c>Dispose()</c> on it to stop watching. Watching also stops by itself when
        /// <paramref name="owner"/> is destroyed. Without an owner, that is the object the callback belongs to. C# only
        /// ties a callback to its object when it uses no local variables or method parameters, so a callback that does
        /// needs an owner or <c>Dispose()</c>.
        /// </returns>
        /// <example>
        /// <code>
        /// Poetix.WatchVar&lt;int&gt;("Gold", (before, after) => goldLabel.text = after.ToString(), callNow: true);
        /// </code>
        /// </example>
        public static IDisposable WatchVar<T>(string name, Action<T, T> onChange, bool callNow = false, UnityEngine.Object? owner = null)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A variable name is required.", nameof(name));
            if (onChange == null) throw new ArgumentNullException(nameof(onChange));

            var watch = new VarWatch<T>(name, onChange, callNow, owner);
            s_watches.Add(watch);
            var manager = Current;
            if (manager != null) watch.Sync(manager);
            return watch;
        }

        // =========================================================================
        // INPUT
        // =========================================================================

        /// <summary>
        /// Stops dialogue keys and clicks until <see cref="UnblockInput"/> is called with the same owner, e.g. while a
        /// pause menu is open. A destroyed owner stops blocking on its own.
        /// </summary>
        public static void BlockInput(object owner) => DialogueInput.Block(owner);

        /// <summary>Removes a block added by <see cref="BlockInput"/>.</summary>
        public static void UnblockInput(object owner) => DialogueInput.Unblock(owner);

        /// <summary>True while dialogue ignores the player's keys and clicks (blocked, or the player is typing in a text field).</summary>
        public static bool IsInputBlocked => DialogueInput.IsBlocked;

        // =========================================================================
        // HISTORY
        // =========================================================================

        /// <summary>
        /// The lines shown so far and the choices picked (<see cref="DialogueHistoryEntry.IsChoice"/>), oldest first, up to
        /// the Dialogue Manager's History Size.
        /// </summary>
        public static IReadOnlyList<DialogueHistoryEntry> History => Current?.GetHistory() ?? Array.Empty<DialogueHistoryEntry>();

        /// <summary>Fired when a line is added to <see cref="History"/>.</summary>
        public static event Action<DialogueHistoryEntry>? HistoryAdded;

        /// <summary>Empties <see cref="History"/>.</summary>
        public static void ClearHistory() => Current?.ClearHistory();

        // =========================================================================
        // SAVING
        // =========================================================================

        /// <summary>
        /// The story state as text, for your save game: every variable and, during a conversation, the line being shown.
        /// Poetix does not write files; store the text with the rest of your save.
        /// </summary>
        public static string SaveState() => Manager.ExportStateJson();

        /// <summary>Restores a state made by <see cref="SaveState"/>.</summary>
        public static void LoadState(string state) => Manager.ImportStateJson(state);

        /// <summary>Ends any conversation and sets every variable back to its starting value, e.g. for a new game.</summary>
        public static void ResetState() => Manager.ResetState();

        // =========================================================================
        // INTERNAL
        // =========================================================================

        private static DialogueManager? Current => DialogueManager.Instance != null ? DialogueManager.Instance : null;

        private static DialogueManager Manager => Current ?? throw new InvalidOperationException(
            "Poetix: the scene has no Dialogue Manager yet. Add a Dialogue Box (Tools > Poetix > Create Dialogue Box), " +
            "or a Dialogue Manager for your own dialogue UI. Calls made in Awake can run before it is ready; use Start.");

        // Only the current manager's lines reach these events, matching where Continue and Choose go.
        internal static void RaiseLineReady(DialogueManager source, SimLine line)
        {
            if (source == Current) LineReady?.Invoke(line);
        }

        internal static void RaiseChoicesReady(DialogueManager source, IReadOnlyList<SimChoice> choices)
        {
            if (source == Current) ChoicesReady?.Invoke(choices);
        }

        internal static void RaiseChoicePicked(DialogueManager source, SimChoice choice)
        {
            if (source == Current) ChoicePicked?.Invoke(choice);
        }

        internal static void RaiseHistoryAdded(DialogueManager source, DialogueHistoryEntry entry)
        {
            if (source == Current) HistoryAdded?.Invoke(entry);
        }

        private static readonly List<VarWatch> s_watches = new();

        internal static void RaiseVarChanged(DialogueManager source, OnVarChangedDetails details)
        {
            if (source != Current || s_watches.Count == 0) return;
            foreach (var watch in s_watches.ToArray())
            {
                if (watch.Matches(details)) watch.Sync(source);
            }
        }

        /// <summary>Re-reads every watched variable, after values changed without a change event (load, reset, new scene).</summary>
        internal static void SyncWatchedVars(DialogueManager source)
        {
            if (source != Current || s_watches.Count == 0) return;
            foreach (var watch in s_watches.ToArray()) watch.Sync(source);
        }

        private abstract class VarWatch : IDisposable
        {
            protected readonly string Name;

            protected VarWatch(string name) => Name = name;

            public bool Matches(OnVarChangedDetails details) =>
                string.Equals(details.Name, Name, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(details.Id, Name, StringComparison.OrdinalIgnoreCase);

            public abstract void Sync(DialogueManager manager);

            public void Dispose() => s_watches.Remove(this);
        }

        // Remembers the last value it reported, so a change is reported once however it was detected.
        private sealed class VarWatch<T> : VarWatch
        {
            private readonly Action<T, T> _onChange;
            private readonly UnityEngine.Object? _owner;
            private bool _callOnFirstSync;
            private bool _hasValue;
            private T _value = default!;

            public VarWatch(string name, Action<T, T> onChange, bool callNow, UnityEngine.Object? owner) : base(name)
            {
                _onChange = onChange;
                _owner = owner != null ? owner : onChange.Target as UnityEngine.Object;
                _callOnFirstSync = callNow;
            }

            public override void Sync(DialogueManager manager)
            {
                // A destroyed owner (a HUD from an unloaded scene) stops the watch instead of throwing.
                if (_owner is UnityEngine.Object owner && owner == null)
                {
                    Dispose();
                    return;
                }

                T now = manager.GetVar<T>(Name);
                if (!_hasValue)
                {
                    _hasValue = true;
                    _value = now;
                    if (!HasVariable(manager)) Debug.LogWarning($"[Poetix] WatchVar: the story has no variable named \"{Name}\".");
                    if (_callOnFirstSync) Invoke(now, now);
                    _callOnFirstSync = false;
                    return;
                }

                if (EqualityComparer<T>.Default.Equals(_value, now)) return;
                T before = _value;
                _value = now;
                Invoke(before, now);
            }

            private bool HasVariable(DialogueManager manager)
            {
                foreach (var variable in manager.GetAllVariables())
                {
                    if (string.Equals(variable.Name, Name, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(variable.Id, Name, StringComparison.OrdinalIgnoreCase)) return true;
                }
                return false;
            }

            // A broken callback must not stop the story, which may be in the middle of applying a line's results.
            private void Invoke(T before, T after)
            {
                try
                {
                    _onChange(before, after);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        }
    }
}
