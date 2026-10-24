#nullable enable
using System;
using TMPro;
using PoetixSDK.Core.Typewriter;

namespace PoetixSDK.UI
{
    /// <summary>The typewriter settings used for one line.</summary>
    internal struct TypewriterSettings
    {
        public float SecondsPerCharacter;
        public bool PunctuationPauses;
        public float CommaPauseMultiplier;
        public float SentencePauseMultiplier;

        /// <summary>Play a blip every N letters; 0 for no blips.</summary>
        public int BlipEvery;
    }

    /// <summary>
    /// Reveals a line letter by letter. <see cref="DialogueBox"/> calls <see cref="Tick"/> from its Update, so typing
    /// pauses while the box is disabled, and several letters can appear in one frame when the speed needs it.
    /// </summary>
    internal sealed class DialogueTypewriter
    {
        private TMP_Text? _text;
        private TypewriterSettings _settings;
        private int _revealed;
        private float _wait;

        /// <summary>True while letters are still being revealed.</summary>
        public bool IsTyping { get; private set; }

        /// <summary>Letters in the current line (rich-text tags excluded).</summary>
        public int VisibleCharacterCount { get; private set; }

        /// <summary>Puts <paramref name="content"/> in <paramref name="text"/> with no letters shown yet and starts typing.</summary>
        public void Begin(TMP_Text text, string content, TypewriterSettings settings)
        {
            _text = text;
            _settings = settings;
            text.text = content;
            text.maxVisibleCharacters = 0;
            text.ForceMeshUpdate();
            VisibleCharacterCount = text.textInfo.characterCount;
            _revealed = 0;
            _wait = settings.SecondsPerCharacter;
            IsTyping = true;
        }

        /// <summary>
        /// Reveals the letters due after <paramref name="deltaTime"/> more seconds, playing at most one blip.
        /// Returns true on the call that finishes the line.
        /// </summary>
        public bool Tick(float deltaTime, Action? onBlip)
        {
            if (!IsTyping || _text == null) return false;

            _wait -= deltaTime;
            bool blip = false;
            var characters = _text.textInfo.characterInfo;
            while (_wait <= 0f && _revealed < VisibleCharacterCount && _revealed < characters.Length)
            {
                _revealed++;
                _text.maxVisibleCharacters = _revealed;

                char current = characters[_revealed - 1].character;
                char? next = _revealed < VisibleCharacterCount && _revealed < characters.Length ? characters[_revealed].character : (char?)null;
                if (_settings.BlipEvery > 0 && _revealed % _settings.BlipEvery == 0 && !char.IsWhiteSpace(current)) blip = true;

                float multiplier = _settings.PunctuationPauses
                    ? TypewriterCadenceCalculator.GetPunctuationMultiplier(current, next, _settings.CommaPauseMultiplier, _settings.SentencePauseMultiplier, true)
                    : 1f;
                _wait += _settings.SecondsPerCharacter * multiplier;
            }

            if (blip) onBlip?.Invoke();
            // The pause after the last letter (e.g. after a final period) still runs before the line counts as finished.
            if ((_revealed >= VisibleCharacterCount || _revealed >= characters.Length) && _wait <= 0f)
            {
                Complete();
                return true;
            }
            return false;
        }

        /// <summary>Shows the whole line at once.</summary>
        public void Complete()
        {
            if (_text != null) _text.maxVisibleCharacters = int.MaxValue;
            IsTyping = false;
        }

        /// <summary>Stops typing and leaves the text as it is (the dialogue ended).</summary>
        public void Stop()
        {
            IsTyping = false;
            _text = null;
        }
    }
}
