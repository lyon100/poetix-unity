using System;

using PoetixSDK.Core.Typewriter;

using Xunit;

namespace PoetixSDK.Tests.CoreTests
{
    public class TypewriterCadenceCalculatorTests
    {
        [Fact]
        public void StripRichText_RemovesTagsCorrectly()
        {
            string raw = "Hello, <color=#FF0000><b>brave adventurer</b></color>! Welcome to <size=24>Poetix</size>.";
            string stripped = TypewriterCadenceCalculator.StripRichText(raw);

            Assert.Equal("Hello, brave adventurer! Welcome to Poetix.", stripped);
        }

        [Fact]
        public void StripRichText_HandlesNullAndEmpty()
        {
            Assert.Equal(string.Empty, TypewriterCadenceCalculator.StripRichText(null));
            Assert.Equal(string.Empty, TypewriterCadenceCalculator.StripRichText(string.Empty));
            Assert.Equal(string.Empty, TypewriterCadenceCalculator.StripRichText("<b><color=red></color></b>"));
        }

        [Theory]
        [InlineData(',')]
        [InlineData(';')]
        [InlineData(':')]
        [InlineData('—')]
        [InlineData('–')]
        public void GetPunctuationPause_CommaAndMidSentenceMarks_ReturnCommaPause(char mark)
        {
            float pause = TypewriterCadenceCalculator.GetPunctuationPause(mark, ' ');
            Assert.Equal(TypewriterCadenceCalculator.DefaultPauseAfterCommas, pause);
        }

        [Theory]
        [InlineData('.')]
        [InlineData('!')]
        [InlineData('?')]
        public void GetPunctuationPause_SentenceTerminals_ReturnSentencePause(char mark)
        {
            float pause = TypewriterCadenceCalculator.GetPunctuationPause(mark, ' ');
            Assert.Equal(TypewriterCadenceCalculator.DefaultPauseAfterSentences, pause);
        }

        [Fact]
        public void GetPunctuationPause_Ellipsis_OnlyPausesOnFinalDot()
        {
            Assert.Equal(0f, TypewriterCadenceCalculator.GetPunctuationPause('.', '.'));
            Assert.Equal(0.3f, TypewriterCadenceCalculator.GetPunctuationPause('.', ' ', pauseAfterSentences: 0.3f));
        }

        [Fact]
        public void GetPunctuationPause_PunctuationCluster_OnlyPausesOnLastChar()
        {
            // "?!" -> '?' followed by '!' should not pause
            Assert.Equal(0f, TypewriterCadenceCalculator.GetPunctuationPause('?', '!'));
            Assert.Equal(0.3f, TypewriterCadenceCalculator.GetPunctuationPause('!', ' ', pauseAfterSentences: 0.3f));
        }

        [Fact]
        public void GetPunctuationPause_ZeroOrNegative_MeansNoPause()
        {
            Assert.Equal(0f, TypewriterCadenceCalculator.GetPunctuationPause(',', ' ', pauseAfterCommas: 0f));
            Assert.Equal(0f, TypewriterCadenceCalculator.GetPunctuationPause('.', ' ', pauseAfterSentences: -1f));
        }

        [Fact]
        public void CalculateTimings_AddsThePauseToTheLetterTime()
        {
            string line = "Wait, look!";
            var timings = TypewriterCadenceCalculator.CalculateTimings(line, secondsPerLetter: 0.02f, pauseAfterCommas: 0.04f,
                pauseAfterSentences: 0.08f);

            Assert.Equal(11, timings.Count);

            // ',' -> 0.02 + 0.04
            Assert.Equal(',', timings[4].Character);
            Assert.Equal(0.06f, timings[4].Delay, precision: 4);
            Assert.Equal(0.04f, timings[4].Pause, precision: 4);
            Assert.True(timings[4].IsPunctuationPause);

            // '!' -> 0.02 + 0.08
            Assert.Equal('!', timings[10].Character);
            Assert.Equal(0.10f, timings[10].Delay, precision: 4);
            Assert.True(timings[10].IsPunctuationPause);

            // Regular letter 'W' -> 0.02
            Assert.Equal('W', timings[0].Character);
            Assert.Equal(0.02f, timings[0].Delay, precision: 4);
            Assert.False(timings[0].IsPunctuationPause);
        }

        [Fact]
        public void CalculateTimings_IgnoresRichTextTagsInCharacterCount()
        {
            string raw = "<b>Go!</b>";
            var timings = TypewriterCadenceCalculator.CalculateTimings(raw, secondsPerLetter: 0.01f);

            // Visible chars are: 'G', 'o', '!'
            Assert.Equal(3, timings.Count);
            Assert.Equal('G', timings[0].Character);
            Assert.Equal('o', timings[1].Character);
            Assert.Equal('!', timings[2].Character);
        }

        [Fact]
        public void GetTotalDuration_CalculatesSumOfDelays()
        {
            string line = "A, B.";
            // 5 letters (0.05) + comma pause (0.03) + sentence pause (0.07) = 0.15
            float total = TypewriterCadenceCalculator.GetTotalDuration(line, secondsPerLetter: 0.01f, pauseAfterCommas: 0.03f,
                pauseAfterSentences: 0.07f);

            Assert.Equal(0.15f, total, precision: 3);
        }

        [Theory]
        [InlineData('.', '0')]
        [InlineData('.', '5')]
        [InlineData('.', '9')]
        public void GetPunctuationPause_DecimalNumbers_DoNotTriggerSentencePause(char mark, char nextDigit)
        {
            Assert.Equal(0f, TypewriterCadenceCalculator.GetPunctuationPause(mark, nextDigit));
        }

        [Theory]
        [InlineData(',', '0')]
        [InlineData(',', '5')]
        public void GetPunctuationPause_DigitSeparatorCommas_DoNotTriggerCommaPause(char mark, char nextDigit)
        {
            Assert.Equal(0f, TypewriterCadenceCalculator.GetPunctuationPause(mark, nextDigit));
        }

        [Fact]
        public void StripRichText_PreservesMathematicalInequalities()
        {
            string mathText = "Condition: x < 5 and y > 2";
            string result = TypewriterCadenceCalculator.StripRichText(mathText);
            Assert.Equal("Condition: x < 5 and y > 2", result);
        }

        [Fact]
        public void CalculateTimings_NumbersWithDecimalsAndCommas_DoNotPauseOnSeparators()
        {
            string line = "Cost: $1,250.50!";
            var timings = TypewriterCadenceCalculator.CalculateTimings(line, secondsPerLetter: 0.01f);

            // Find ',' at index 8 and '.' at index 12
            var commaTiming = timings[8];
            var dotTiming = timings[12];
            var exTiming = timings[15];

            Assert.Equal(',', commaTiming.Character);
            Assert.False(commaTiming.IsPunctuationPause);

            Assert.Equal('.', dotTiming.Character);
            Assert.False(dotTiming.IsPunctuationPause);

            Assert.Equal('!', exTiming.Character);
            Assert.Equal(TypewriterCadenceCalculator.DefaultPauseAfterSentences, exTiming.Pause);
        }
    }
}
