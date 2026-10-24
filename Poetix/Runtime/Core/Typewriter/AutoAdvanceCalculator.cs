using System;

namespace PoetixSDK.Core.Typewriter
{
    /// <summary>
    /// How long a fully shown line stays on screen before auto-advance moves to the next one: a base delay plus a
    /// little per letter, so longer lines stay up longer.
    /// </summary>
    public static class AutoAdvanceCalculator
    {
        /// <summary>Seconds to wait after a line has finished typing.</summary>
        /// <param name="visibleCharacters">Letters shown in the line (rich-text tags excluded).</param>
        /// <param name="baseSeconds">Seconds every line waits.</param>
        /// <param name="secondsPerCharacter">Extra seconds per letter.</param>
        public static float GetDelay(int visibleCharacters, float baseSeconds, float secondsPerCharacter)
        {
            return Math.Max(0f, baseSeconds) + Math.Max(0, visibleCharacters) * Math.Max(0f, secondsPerCharacter);
        }
    }
}
