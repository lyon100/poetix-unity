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
        [InlineData(',', 4f)]
        [InlineData(';', 4f)]
        [InlineData(':', 4f)]
        [InlineData('—', 4f)]
        [InlineData('–', 4f)]
        public void GetPunctuationMultiplier_CommaAndMidSentenceMarks_ReturnCommaMultiplier(char mark, float expectedMultiplier)
        {
            float mult = TypewriterCadenceCalculator.GetPunctuationMultiplier(mark, ' ');
            Assert.Equal(expectedMultiplier, mult);
        }

        [Theory]
        [InlineData('.', 8f)]
        [InlineData('!', 8f)]
        [InlineData('?', 8f)]
        public void GetPunctuationMultiplier_SentenceTerminals_ReturnSentenceMultiplier(char mark, float expectedMultiplier)
        {
            float mult = TypewriterCadenceCalculator.GetPunctuationMultiplier(mark, ' ');
            Assert.Equal(expectedMultiplier, mult);
        }

        [Fact]
        public void GetPunctuationMultiplier_Ellipsis_OnlyPausesOnFinalDot()
        {
            // First dot followed by dot -> 1.0f
            float dot1 = TypewriterCadenceCalculator.GetPunctuationMultiplier('.', '.');
            Assert.Equal(1f, dot1);

            // Second dot followed by dot -> 1.0f
            float dot2 = TypewriterCadenceCalculator.GetPunctuationMultiplier('.', '.');
            Assert.Equal(1f, dot2);

            // Third dot followed by space -> 8.0f
            float dot3 = TypewriterCadenceCalculator.GetPunctuationMultiplier('.', ' ');
            Assert.Equal(8f, dot3);
        }

        [Fact]
        public void GetPunctuationMultiplier_PunctuationCluster_OnlyPausesOnLastChar()
        {
            // "?!" -> '?' followed by '!' should not pause
            float q = TypewriterCadenceCalculator.GetPunctuationMultiplier('?', '!');
            Assert.Equal(1f, q);

            // '!' followed by space -> pauses
            float ex = TypewriterCadenceCalculator.GetPunctuationMultiplier('!', ' ');
            Assert.Equal(8f, ex);
        }

        [Fact]
        public void GetPunctuationMultiplier_WhenDisabled_AlwaysReturnsOne()
        {
            float comma = TypewriterCadenceCalculator.GetPunctuationMultiplier(',', ' ', usePunctuationPauses: false);
            float period = TypewriterCadenceCalculator.GetPunctuationMultiplier('.', ' ', usePunctuationPauses: false);

            Assert.Equal(1f, comma);
            Assert.Equal(1f, period);
        }

        [Fact]
        public void CalculateTimings_ProducesCorrectVisibleCountAndDelays()
        {
            string line = "Wait, look!";
            var timings = TypewriterCadenceCalculator.CalculateTimings(line, baseSpeed: 0.02f, commaMultiplier: 3f, sentenceMultiplier: 5f);

            Assert.Equal(11, timings.Count);

            // Character at index 4 is ',' -> delay should be 0.02 * 3 = 0.06
            Assert.Equal(',', timings[4].Character);
            Assert.Equal(0.06f, timings[4].Delay, precision: 4);
            Assert.True(timings[4].IsPunctuationPause);

            // Character at index 10 is '!' -> delay should be 0.02 * 5 = 0.10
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
            var timings = TypewriterCadenceCalculator.CalculateTimings(raw, baseSpeed: 0.01f);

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
            // 'A' (0.01) + ',' (0.04) + ' ' (0.01) + 'B' (0.01) + '.' (0.08) = 0.15
            float total = TypewriterCadenceCalculator.GetTotalDuration(line, baseSpeed: 0.01f, commaMultiplier: 4f, sentenceMultiplier: 8f);

            Assert.Equal(0.15f, total, precision: 3);
        }

        [Theory]
        [InlineData('.', '0')]
        [InlineData('.', '5')]
        [InlineData('.', '9')]
        public void GetPunctuationMultiplier_DecimalNumbers_DoNotTriggerSentencePause(char mark, char nextDigit)
        {
            float mult = TypewriterCadenceCalculator.GetPunctuationMultiplier(mark, nextDigit);
            Assert.Equal(1f, mult);
        }

        [Theory]
        [InlineData(',', '0')]
        [InlineData(',', '5')]
        public void GetPunctuationMultiplier_DigitSeparatorCommas_DoNotTriggerCommaPause(char mark, char nextDigit)
        {
            float mult = TypewriterCadenceCalculator.GetPunctuationMultiplier(mark, nextDigit);
            Assert.Equal(1f, mult);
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
            var timings = TypewriterCadenceCalculator.CalculateTimings(line, baseSpeed: 0.01f, commaMultiplier: 4f, sentenceMultiplier: 8f);

            // Find ',' at index 8 and '.' at index 12
            var commaTiming = timings[8];
            var dotTiming = timings[12];
            var exTiming = timings[15];

            Assert.Equal(',', commaTiming.Character);
            Assert.Equal(1f, commaTiming.Multiplier);
            Assert.False(commaTiming.IsPunctuationPause);

            Assert.Equal('.', dotTiming.Character);
            Assert.Equal(1f, dotTiming.Multiplier);
            Assert.False(dotTiming.IsPunctuationPause);

            Assert.Equal('!', exTiming.Character);
            Assert.Equal(8f, exTiming.Multiplier);
            Assert.True(exTiming.IsPunctuationPause);
        }
    }
}
