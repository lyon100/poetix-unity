using System;
using System.Collections.Generic;
using System.Text;

namespace PoetixSDK.Core
{
    /// <summary>How choice numbers are written.</summary>
    public enum ChoiceNumerals
    {
        /// <summary>1, 2, 3.</summary>
        Arabic,

        /// <summary>I, II, III.</summary>
        Roman,
    }

    /// <summary>One choice as a dialogue box shows it.</summary>
    public readonly struct ChoiceDisplayEntry
    {
        /// <summary>The choice's id, passed back when it is picked.</summary>
        public string Id { get; }

        /// <summary>The text on the button, including the number hint for selectable choices when one was asked for.</summary>
        public string Label { get; }

        /// <summary>True when the choice's condition failed; shown when the view shows locked choices, and never pickable.</summary>
        public bool IsLocked { get; }

        /// <summary>The failed condition of a locked choice, when known.</summary>
        public string? LockReason { get; }

        /// <summary>The choice's number key (1-9) for selectable choices, or 0 (locked choices, and choices after the ninth).</summary>
        public int Number { get; }

        /// <summary>Creates an entry.</summary>
        public ChoiceDisplayEntry(string id, string label, bool isLocked, string? lockReason, int number = 0)
        {
            Id = id;
            Label = label;
            IsLocked = isLocked;
            LockReason = lockReason;
            Number = number;
        }
    }

    /// <summary>
    /// Decides which choices a dialogue box shows and how they are labelled: locked choices are left out unless debug
    /// info is on, and the first nine selectable choices get a number matching the number keys.
    /// </summary>
    public static class ChoiceDisplayBuilder
    {
        /// <summary>Builds the entries to show, in story order.</summary>
        /// <param name="choices">The choices offered by the story.</param>
        /// <param name="includeLocked">Show choices whose condition failed (locked choices).</param>
        /// <param name="numberFormat">Hint placed before selectable choices 1-9, with {0} for the number; null or empty for none
        /// (the number is still available as <see cref="ChoiceDisplayEntry.Number"/>, e.g. for a badge).</param>
        /// <param name="numerals">How the number in the hint is written.</param>
        /// <param name="numberColor">Optional rich-text color for the hint, e.g. "#C0392B".</param>
        public static List<ChoiceDisplayEntry> Build(IReadOnlyList<SimChoice>? choices, bool includeLocked, string? numberFormat,
            ChoiceNumerals numerals = ChoiceNumerals.Arabic, string? numberColor = null)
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
                int key = number <= 9 ? number : 0;
                string prefix = key > 0 && !string.IsNullOrEmpty(numberFormat) ? FormatNumber(numberFormat!, Numeral(key, numerals)) : string.Empty;
                if (prefix.Length > 0 && !string.IsNullOrEmpty(numberColor)) prefix = $"<color={numberColor}>{prefix}</color>";
                entries.Add(new ChoiceDisplayEntry(choice.Id, prefix + choice.Text, false, null, key));
            }
            return entries;
        }

        /// <summary>A number written as Arabic or Roman numerals (Roman for 1 to 3999).</summary>
        public static string Numeral(int number, ChoiceNumerals numerals)
        {
            if (numerals != ChoiceNumerals.Roman || number < 1 || number > 3999) return number.ToString();
            int[] values = { 1000, 900, 500, 400, 100, 90, 50, 40, 10, 9, 5, 4, 1 };
            string[] symbols = { "M", "CM", "D", "CD", "C", "XC", "L", "XL", "X", "IX", "V", "IV", "I" };
            var text = new StringBuilder();
            for (int i = 0; i < values.Length; i++)
            {
                while (number >= values[i])
                {
                    text.Append(symbols[i]);
                    number -= values[i];
                }
            }
            return text.ToString();
        }

        // The format is typed in the Inspector; a malformed one falls back to a plain prefix.
        private static string FormatNumber(string format, string number)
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
