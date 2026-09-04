using System;
using System.Collections.Generic;
using DialogueSystem.Core;
using Xunit;

namespace DialogueSystem.Tests
{
    public class CommandParserTests
    {
        [Fact]
        public void ExtractCommands_NoCommands_ReturnsRawTextIntact()
        {
            string raw = "Hello, adventurer! How fares the journey?";
            string clean = CommandParser.ExtractCommands(raw, out var commands);

            Assert.Equal(raw, clean);
            Assert.Empty(commands);
        }

        [Fact]
        public void ExtractCommands_NullOrEmpty_ReturnsEmpty()
        {
            string clean1 = CommandParser.ExtractCommands(null, out var cmd1);
            Assert.Equal(string.Empty, clean1);
            Assert.Empty(cmd1);

            string clean2 = CommandParser.ExtractCommands("", out var cmd2);
            Assert.Equal(string.Empty, clean2);
            Assert.Empty(cmd2);
        }

        [Fact]
        public void ExtractCommands_SingleCommandWithoutArgs_ExtractsAndCleansText()
        {
            string raw = "<<open_gate>>";
            string clean = CommandParser.ExtractCommands(raw, out var commands);

            Assert.Equal(string.Empty, clean);
            Assert.Single(commands);
            Assert.Equal("open_gate", commands[0].Name);
            Assert.Empty(commands[0].Args);
        }

        [Fact]
        public void ExtractCommands_PositionalArguments_ParsedCorrectly()
        {
            string raw = "<<give_gold 50 100>> Take this money.";
            string clean = CommandParser.ExtractCommands(raw, out var commands);

            Assert.Equal("Take this money.", clean);
            Assert.Single(commands);
            Assert.Equal("give_gold", commands[0].Name);
            Assert.Equal(new[] { "50", "100" }, commands[0].Args);
        }

        [Fact]
        public void ExtractCommands_QuotedArguments_PreservesSpacesInsideQuotes()
        {
            string raw = "<<toast \"Quest Completed!\" 'You saved the village'>> Farewell!";
            string clean = CommandParser.ExtractCommands(raw, out var commands);

            Assert.Equal("Farewell!", clean);
            Assert.Single(commands);
            Assert.Equal("toast", commands[0].Name);
            Assert.Equal(2, commands[0].Args.Length);
            Assert.Equal("Quest Completed!", commands[0].Args[0]);
            Assert.Equal("You saved the village", commands[0].Args[1]);
        }

        [Fact]
        public void ExtractCommands_MultipleInlineCommands_ExtractsAllInOrder()
        {
            string raw = "<<emotion happy>><<sfx cheer>> I am so pleased! <<camera shake 0.5>>";
            string clean = CommandParser.ExtractCommands(raw, out var commands);

            Assert.Equal("I am so pleased!", clean);
            Assert.Equal(3, commands.Count);

            Assert.Equal("emotion", commands[0].Name);
            Assert.Equal(new[] { "happy" }, commands[0].Args);

            Assert.Equal("sfx", commands[1].Name);
            Assert.Equal(new[] { "cheer" }, commands[1].Args);

            Assert.Equal("camera", commands[2].Name);
            Assert.Equal(new[] { "shake", "0.5" }, commands[2].Args);
        }

        [Fact]
        public void ExtractCommands_InlineMiddleOfSentence_NormalizesWhitespace()
        {
            string raw = "Hello <<sfx chime>> traveler, welcome to our village!";
            string clean = CommandParser.ExtractCommands(raw, out var commands);

            Assert.Equal("Hello traveler, welcome to our village!", clean);
            Assert.Single(commands);
            Assert.Equal("sfx", commands[0].Name);
        }

        [Fact]
        public void DialogueCommand_EqualityAndFormatting()
        {
            var cmd1 = new DialogueCommand("sfx", new[] { "fanfare" });
            var cmd2 = new DialogueCommand("SFX", new[] { "fanfare" });
            var cmd3 = new DialogueCommand("sfx", new[] { "explosion" });

            Assert.Equal(cmd1, cmd2);
            Assert.NotEqual(cmd1, cmd3);
            Assert.Equal("<<sfx fanfare>>", cmd1.ToString());
            Assert.Equal(cmd1.GetHashCode(), cmd2.GetHashCode());
        }
    }
}
