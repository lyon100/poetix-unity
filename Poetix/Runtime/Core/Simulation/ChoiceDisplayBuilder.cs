using System;
using System.Collections.Generic;

namespace Poetix.Core
{
    /// <summary>One choice as a dialogue box shows it.</summary>
    public readonly struct ChoiceDisplayEntry
    {
        /// <summary>The choice's id, passed back when it is picked.</summary>
        public string Id { get; }

        /// <summary>The text on the button, including the number hint for selectable choices.</summary>
        public string Label { get; }

        /// <summary>True when the choice's condition failed; only shown while debug info is on, and never pickable.</summary>
        public bool IsLocked { get; }

        /// <summary>The failed condition of a locked choice, when known.</summary>
        public string? LockReason { get; }

        /// <summary>Creates an entry.</summary>
        public ChoiceDisplayEntry(string id, string label, bool isLocked, string? lockReason)
        {
            Id = id;
            Label = label;
            IsLocked = isLocked;
            LockReason = lockReason;
        }
    }

    /// <summary>
    /// Decides which choices a dialogue box shows and how they are labelled: locked choices are left out unless debug
    /// info is on, and the first nine selectable choices get a number hint matching the number keys.
    /// </summary>
    public static class ChoiceDisplayBuilder
    {
        /// <summary>Builds the entries to show, in story order.</summary>
        /// <param name="choices">The choices offered by the story.</param>
        /// <param name="includeLocked">Show choices whose condition failed (debug info).</param>
        /// <param name="numberFormat">Hint placed before selectable choices 1-9, with {0} for the number; null or empty for none.</param>
        public static List<ChoiceDisplayEntry> Build(IReadOnlyList<SimChoice>? choices, bool includeLocked, string? numberFormat)
        {
            var entries = new List<ChoiceDisplayEntry>();
            if (choices == null) return entries;

            int number = 0;
            foreach (var choice in choices)
            {
                if (choice == null) continue;
                bool isConditionMet = choice.ConditionEval?.Result ?? true;
                if (!isConditionMet)
                {
                    if (includeLocked) entries.Add(new ChoiceDisplayEntry(choice.Id, choice.Text, true, choice.ConditionEval?.Expression));
                    continue;
                }

                number++;
                string prefix = number <= 9 && !string.IsNullOrEmpty(numberFormat) ? FormatNumber(numberFormat!, number) : string.Empty;
                entries.Add(new ChoiceDisplayEntry(choice.Id, prefix + choice.Text, false, null));
            }
            return entries;
        }

        // The format is typed in the Inspector; a malformed one falls back to a plain prefix.
        private static string FormatNumber(string format, int number)
        {
            try
            {
                return string.Format(format, number);
            }
            catch (FormatException)
            {
                return $"[{number}] ";
            }
        }
    }
}
