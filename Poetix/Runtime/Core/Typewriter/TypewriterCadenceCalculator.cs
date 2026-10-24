using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace PoetixSDK.Core.Typewriter
{
    /// <summary>
    /// Represents the calculated typing timing for a single visible character in a dialogue line.
    /// </summary>
    public readonly struct TypewriterCharacterTiming : IEquatable<TypewriterCharacterTiming>
    {
        /// <summary>The visible character being typed.</summary>
        public char Character { get; }

        /// <summary>Zero-based index of this character in the visible character stream.</summary>
        public int VisibleIndex { get; }

        /// <summary>Calculated delay in seconds before or after typing this character.</summary>
        public float Delay { get; }

        /// <summary>Multiplier applied to the base typing speed.</summary>
        public float Multiplier { get; }

        /// <summary>True if this character triggered an extended punctuation cadence pause.</summary>
        public bool IsPunctuationPause { get; }

        /// <summary>Creates a new character timing record.</summary>
        public TypewriterCharacterTiming(char character, int visibleIndex, float delay, float multiplier, bool isPunctuationPause)
        {
            Character = character;
            VisibleIndex = visibleIndex;
            Delay = delay;
            Multiplier = multiplier;
            IsPunctuationPause = isPunctuationPause;
        }

        /// <summary>Checks equality against another timing instance.</summary>
        public bool Equals(TypewriterCharacterTiming other)
        {
            return Character == other.Character &&
                   VisibleIndex == other.VisibleIndex &&
                   Math.Abs(Delay - other.Delay) < 0.0001f &&
                   Math.Abs(Multiplier - other.Multiplier) < 0.0001f &&
                   IsPunctuationPause == other.IsPunctuationPause;
        }

        /// <summary>Checks equality against another object.</summary>
        public override bool Equals(object? obj) => obj is TypewriterCharacterTiming other && Equals(other);

        /// <summary>Gets the hash code for this timing instance.</summary>
        public override int GetHashCode() => HashCode.Combine(Character, VisibleIndex, Delay, Multiplier, IsPunctuationPause);

        /// <summary>Returns a formatted debug string representing this character timing.</summary>
        public override string ToString() => $"['{Character}' #{VisibleIndex} Delay={Delay:F3}s x{Multiplier:F1}]";
    }

    /// <summary>
    /// Studio-grade typewriter cadence engine that calculates natural breathing pauses for punctuation
    /// (commas, semicolons, sentence terminals, ellipses) while cleanly ignoring rich-text formatting tags.
    /// </summary>
    public static class TypewriterCadenceCalculator
    {
        private static readonly Regex RichTextRegex = new Regex(@"</?[a-zA-Z#][^>]*>", RegexOptions.Compiled);

        /// <summary>Default base typing delay per character (seconds).</summary>
        public const float DefaultBaseTypingSpeed = 0.025f;

        /// <summary>Default multiplier for mid-sentence punctuation pauses (comma, semicolon, colon, dashes).</summary>
        public const float DefaultCommaMultiplier = 4f;

        /// <summary>Default multiplier for sentence terminal punctuation pauses (period, question mark, exclamation point).</summary>
        public const float DefaultSentenceMultiplier = 8f;

        /// <summary>
        /// Strips all rich-text formatting tags (e.g. &lt;color=...&gt;, &lt;b&gt;, &lt;size=...&gt;)
        /// from the given dialogue string, returning only the visible characters.
        /// </summary>
        public static string StripRichText(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            return RichTextRegex.Replace(text, string.Empty);
        }

        /// <summary>
        /// Determines the typing pause multiplier for a character in context.
        /// Pauses naturally on commas/semicolons and sentence terminals (.!?),
        /// while intelligently deferring ellipsis and repeated punctuation clusters to their final character,
        /// and ignoring decimal points and digit separator commas in numbers.
        /// </summary>
        /// <param name="current">The current visible character.</param>
        /// <param name="nextChar">The subsequent visible character, or null if end of line.</param>
        /// <param name="commaMultiplier">Multiplier for mid-sentence pauses.</param>
        /// <param name="sentenceMultiplier">Multiplier for sentence terminal pauses.</param>
        /// <param name="usePunctuationPauses">When false, returns 1.0f for all characters.</param>
        /// <returns>The calculated multiplier to apply to the base typing speed.</returns>
        public static float GetPunctuationMultiplier(
            char current,
            char? nextChar = null,
            float commaMultiplier = DefaultCommaMultiplier,
            float sentenceMultiplier = DefaultSentenceMultiplier,
            bool usePunctuationPauses = true)
        {
            if (!usePunctuationPauses)
            {
                return 1f;
            }

            if (commaMultiplier < 1f) commaMultiplier = 1f;
            if (sentenceMultiplier < 1f) sentenceMultiplier = 1f;

            // Ignore decimal points in numbers (e.g. 3.14, 0.5)
            if (current == '.' && nextChar.HasValue && char.IsDigit(nextChar.Value))
            {
                return 1f;
            }

            // Sentence terminals: . ! ?
            if (current == '.' || current == '!' || current == '?')
            {
                // If followed by another punctuation mark of the same group (e.g. in ellipsis "..." or "?!"),
                // keep the fast base speed and defer the long breath to the terminal character.
                if (nextChar.HasValue && (nextChar.Value == '.' || nextChar.Value == '!' || nextChar.Value == '?'))
                {
                    return 1f;
                }

                return sentenceMultiplier;
            }

            // Ignore digit separator commas in numbers (e.g. 10,000, 1,000,000)
            if (current == ',' && nextChar.HasValue && char.IsDigit(nextChar.Value))
            {
                return 1f;
            }

            // Mid-sentence punctuation: , ; : — –
            if (current == ',' || current == ';' || current == ':' || current == '—' || current == '–')
            {
                return commaMultiplier;
            }

            return 1f;
        }

        /// <summary>
        /// Calculates the full sequence of visible character timings for a raw dialogue string.
        /// Rich-text tags are excluded from visible counting and delay application.
        /// </summary>
        public static IReadOnlyList<TypewriterCharacterTiming> CalculateTimings(
            string? text,
            float baseSpeed = DefaultBaseTypingSpeed,
            float commaMultiplier = DefaultCommaMultiplier,
            float sentenceMultiplier = DefaultSentenceMultiplier,
            bool usePunctuationPauses = true)
        {
            if (string.IsNullOrEmpty(text))
            {
                return Array.Empty<TypewriterCharacterTiming>();
            }

            float safeBaseSpeed = Math.Max(0.001f, baseSpeed);
            string visibleText = StripRichText(text);

            if (visibleText.Length == 0)
            {
                return Array.Empty<TypewriterCharacterTiming>();
            }

            var timings = new List<TypewriterCharacterTiming>(visibleText.Length);

            for (int i = 0; i < visibleText.Length; i++)
            {
                char c = visibleText[i];
                char? nextC = (i + 1 < visibleText.Length) ? visibleText[i + 1] : (char?)null;

                float multiplier = GetPunctuationMultiplier(c, nextC, commaMultiplier, sentenceMultiplier, usePunctuationPauses);
                float delay = safeBaseSpeed * multiplier;
                bool isPause = multiplier > 1.05f;

                timings.Add(new TypewriterCharacterTiming(c, i, delay, multiplier, isPause));
            }

            return timings;
        }

        /// <summary>
        /// Computes the total presentation duration in seconds for a dialogue line when played through the typewriter engine.
        /// </summary>
        public static float GetTotalDuration(
            string? text,
            float baseSpeed = DefaultBaseTypingSpeed,
            float commaMultiplier = DefaultCommaMultiplier,
            float sentenceMultiplier = DefaultSentenceMultiplier,
            bool usePunctuationPauses = true)
        {
            var timings = CalculateTimings(text, baseSpeed, commaMultiplier, sentenceMultiplier, usePunctuationPauses);
            float total = 0f;
            for (int i = 0; i < timings.Count; i++)
            {
                total += timings[i].Delay;
            }
            return total;
        }
    }
}
