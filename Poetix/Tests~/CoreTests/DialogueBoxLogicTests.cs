using System.Collections.Generic;
using System.Linq;

using PoetixSDK.Core;
using PoetixSDK.Core.Typewriter;

using Xunit;

namespace PoetixSDK.Tests
{
    public class AutoAdvanceCalculatorTests
    {
        [Fact]
        public void GetDelay_IsBasePlusPerLetter()
        {
            // The default: 1 s plus 0.05 s per letter, so a 40-letter line stays up 3 s.
            Assert.Equal(3f, AutoAdvanceCalculator.GetDelay(40, 1f, 0.05f), 3);
        }

        [Fact]
        public void GetDelay_EmptyLine_WaitsTheBaseDelay()
        {
            Assert.Equal(1f, AutoAdvanceCalculator.GetDelay(0, 1f, 0.05f), 3);
        }

        [Fact]
        public void GetDelay_NegativeInputs_AreTreatedAsZero()
        {
            Assert.Equal(0f, AutoAdvanceCalculator.GetDelay(-5, -1f, -0.05f), 3);
        }
    }

    public class ChoiceDisplayBuilderTests
    {
        private static SimChoice Choice(string id, bool? conditionMet = null, string expression = "") => new SimChoice
        {
            Id = id,
            Text = "Text " + id,
            ConditionEval = conditionMet == null ? null : new ConditionEval { Result = conditionMet.Value, Expression = expression },
        };

        [Fact]
        public void SelectableChoices_GetConsecutiveNumberHints()
        {
            var entries = ChoiceDisplayBuilder.Build(new[] { Choice("a"), Choice("b") }, includeLocked: false, numberFormat: "[{0}] ");

            Assert.Equal(new[] { "[1] Text a", "[2] Text b" }, entries.Select(e => e.Label));
            Assert.All(entries, e => Assert.False(e.IsLocked));
        }

        [Fact]
        public void LockedChoices_AreLeftOut_UnlessIncluded_AndDoNotUseANumber()
        {
            var choices = new[] { Choice("a"), Choice("locked", conditionMet: false, expression: "gold >= 10"), Choice("c") };

            var hidden = ChoiceDisplayBuilder.Build(choices, includeLocked: false, numberFormat: "[{0}] ");
            Assert.Equal(new[] { "a", "c" }, hidden.Select(e => e.Id));

            var shown = ChoiceDisplayBuilder.Build(choices, includeLocked: true, numberFormat: "[{0}] ");
            Assert.Equal(new[] { "[1] Text a", "Text locked", "[2] Text c" }, shown.Select(e => e.Label));
            Assert.True(shown[1].IsLocked);
            Assert.Equal("gold >= 10", shown[1].LockReason);
        }

        [Fact]
        public void NoFormat_MeansNoNumberHints()
        {
            var entries = ChoiceDisplayBuilder.Build(new[] { Choice("a") }, includeLocked: false, numberFormat: null);

            Assert.Equal("Text a", entries[0].Label);
        }

        [Fact]
        public void OnlyTheFirstNineChoices_GetNumbers()
        {
            var choices = Enumerable.Range(1, 10).Select(i => Choice(i.ToString())).ToList();

            var entries = ChoiceDisplayBuilder.Build(choices, includeLocked: false, numberFormat: "{0}. ");

            Assert.Equal("9. Text 9", entries[8].Label);
            Assert.Equal("Text 10", entries[9].Label);
        }

        [Fact]
        public void MalformedFormat_FallsBackToAPlainPrefix()
        {
            var entries = ChoiceDisplayBuilder.Build(new[] { Choice("a") }, includeLocked: false, numberFormat: "{0");

            Assert.Equal("[1] Text a", entries[0].Label);
        }

        [Theory]
        [InlineData(1, "I")]
        [InlineData(4, "IV")]
        [InlineData(9, "IX")]
        [InlineData(14, "XIV")]
        [InlineData(1994, "MCMXCIV")]
        public void RomanNumerals(int number, string expected)
        {
            Assert.Equal(expected, ChoiceDisplayBuilder.Numeral(number, ChoiceNumerals.Roman));
            Assert.Equal(number.ToString(), ChoiceDisplayBuilder.Numeral(number, ChoiceNumerals.Arabic));
        }

        [Fact]
        public void Entries_CarryTheirNumberKey_EvenWithoutAHint()
        {
            var choices = new[] { Choice("a"), Choice("locked", conditionMet: false), Choice("c") };
            var entries = ChoiceDisplayBuilder.Build(choices, includeLocked: true, numberFormat: null);
            Assert.Equal(new[] { 1, 0, 2 }, entries.Select(e => e.Number));
            Assert.Equal("Text a", entries[0].Label);
        }

        [Fact]
        public void Hint_CanUseRomanNumeralsAndAColor()
        {
            var entries = ChoiceDisplayBuilder.Build(new[] { Choice("a"), Choice("b") }, false, "{0}. ", ChoiceNumerals.Roman, "#C0392B");
            Assert.Equal("<color=#C0392B>II. </color>Text b", entries[1].Label);
        }

        [Fact]
        public void NullChoices_GiveNoEntries()
        {
            Assert.Empty(ChoiceDisplayBuilder.Build(null, includeLocked: true, numberFormat: "[{0}] "));
            Assert.Empty(ChoiceDisplayBuilder.Build(new List<SimChoice>(), includeLocked: true, numberFormat: "[{0}] "));
        }
    }
}
