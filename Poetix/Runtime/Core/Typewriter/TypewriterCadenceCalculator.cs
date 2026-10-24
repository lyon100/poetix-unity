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

        /// <summary>Seconds before the next character appears: the letter time plus <see cref="Pause"/>.</summary>
        public float Delay { get; }

        /// <summary>Extra seconds of pause after this character (0 when it is not a pausing punctuation mark).</summary>
        public float Pause { get; }

        /// <summary>True if this character is followed by a punctuation pause.</summary>
        public bool IsPunctuationPause => Pause > 0f;

        /// <summary>Creates a new character timing record.</summary>
        public TypewriterCharacterTiming(char character, int visibleIndex, float delay, float pause)
        {
            Character = character;
            VisibleIndex = visibleIndex;
            Delay = delay;
            Pause = pause;
        }

        /// <summary>Checks equality against another timing instance.</summary>
        public bool Equals(TypewriterCharacterTiming other)
        {
            return Character == other.Character &&
                   VisibleIndex == other.VisibleIndex &&
                   Math.Abs(Delay - other.Delay) < 0.0001f &&
                   Math.Abs(Pause - other.Pause) < 0.0001f;
        }

        /// <summary>Checks equality against another object.</summary>
        public override bool Equals(object? obj) => obj is TypewriterCharacterTiming other && Equals(other);

        /// <summary>Gets the hash code for this timing instance.</summary>
        public override int GetHashCode() => HashCode.Combine(Character, VisibleIndex, Delay, Pause);

        /// <summary>Returns a formatted debug string representing this character timing.</summary>
        public override string ToString() => $"['{Character}' #{VisibleIndex} Delay={Delay:F3}s Pause={Pause:F3}s]";
    }

    /// <summary>
    /// Typewriter cadence: the short pauses after punctuation (commas, semicolons, sentence ends, ellipses) that make
    /// typed lines read naturally, ignoring rich-text formatting tags.
    /// </summary>
    public static class TypewriterCadenceCalculator
    {
        private static readonly Regex RichTextRegex = new Regex(@"</?[a-zA-Z#][^>]*>", RegexOptions.Compiled);

        /// <summary>Default seconds per letter.</summary>
        public const float DefaultSecondsPerLetter = 0.025f;

        /// <summary>Default extra seconds after mid-sentence punctuation (comma, semicolon, colon, dashes).</summary>
        public const float DefaultPauseAfterCommas = 0.1f;

        /// <summary>Default extra seconds after a sentence end (period, question mark, exclamation point).</summary>
        public const float DefaultPauseAfterSentences = 0.2f;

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
        /// The extra seconds to pause after a character. Pauses on commas and similar marks and on sentence ends (.!?),
        /// moving the pause of an ellipsis or a cluster like "?!" to its last mark, and ignoring decimal points and
        /// thousands separators in numbers.
        /// </summary>
        /// <param name="current">The current visible character.</param>
        /// <param name="nextChar">The next visible character, or null at the end of the line.</param>
        /// <param name="pauseAfterCommas">Seconds after mid-sentence punctuation; 0 for none.</param>
        /// <param name="pauseAfterSentences">Seconds after a sentence end; 0 for none.</param>
        public static float GetPunctuationPause(
            char current,
            char? nextChar = null,
            float pauseAfterCommas = DefaultPauseAfterCommas,
            float pauseAfterSentences = DefaultPauseAfterSentences)
        {
            pauseAfterCommas = Math.Max(0f, pauseAfterCommas);
            pauseAfterSentences = Math.Max(0f, pauseAfterSentences);

            // Ignore decimal points in numbers (e.g. 3.14, 0.5)
            if (current == '.' && nextChar.HasValue && char.IsDigit(nextChar.Value))
            {
                return 0f;
            }

            // Sentence terminals: . ! ?
            if (current == '.' || current == '!' || current == '?')
            {
                // If followed by another mark of the same group (e.g. in an ellipsis "..." or "?!"),
                // keep typing and pause after the last mark.
                if (nextChar.HasValue && (nextChar.Value == '.' || nextChar.Value == '!' || nextChar.Value == '?'))
                {
                    return 0f;
                }

                return pauseAfterSentences;
            }

            // Ignore digit separator commas in numbers (e.g. 10,000, 1,000,000)
            if (current == ',' && nextChar.HasValue && char.IsDigit(nextChar.Value))
            {
                return 0f;
            }

            // Mid-sentence punctuation: , ; : — –
            if (current == ',' || current == ';' || current == ':' || current == '—' || current == '–')
            {
                return pauseAfterCommas;
            }

            return 0f;
        }

        /// <summary>
        /// Calculates the full sequence of visible character timings for a raw dialogue string.
        /// Rich-text tags are excluded from visible counting and delay application.
        /// </summary>
        public static IReadOnlyList<TypewriterCharacterTiming> CalculateTimings(
            string? text,
            float secondsPerLetter = DefaultSecondsPerLetter,
            float pauseAfterCommas = DefaultPauseAfterCommas,
            float pauseAfterSentences = DefaultPauseAfterSentences)
        {
            if (string.IsNullOrEmpty(text))
            {
                return Array.Empty<TypewriterCharacterTiming>();
            }

            float letter = Math.Max(0.001f, secondsPerLetter);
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

                float pause = GetPunctuationPause(c, nextC, pauseAfterCommas, pauseAfterSentences);
                timings.Add(new TypewriterCharacterTiming(c, i, letter + pause, pause));
            }

            return timings;
        }

        /// <summary>
        /// Computes the total presentation duration in seconds for a dialogue line when played through the typewriter engine.
        /// </summary>
        public static float GetTotalDuration(
            string? text,
            float secondsPerLetter = DefaultSecondsPerLetter,
            float pauseAfterCommas = DefaultPauseAfterCommas,
            float pauseAfterSentences = DefaultPauseAfterSentences)
        {
            var timings = CalculateTimings(text, secondsPerLetter, pauseAfterCommas, pauseAfterSentences);
            float total = 0f;
            for (int i = 0; i < timings.Count; i++)
            {
                total += timings[i].Delay;
            }
            return total;
        }
    }
}
