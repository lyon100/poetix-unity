using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace DialogueSystem.Core
{
    /// <summary>
    /// Parses embedded narrative commands from dialogue text using the standard &lt;&lt;command arg1 arg2&gt;&gt; syntax.
    /// Extracts command definitions and strips command tags to provide clean, presentation-ready dialogue text.
    /// </summary>
    public static class CommandParser
    {
        private static readonly Regex CommandRegex = new(@"<<\s*(.*?)\s*>>", RegexOptions.Compiled);
        private static readonly Regex MultiSpaceRegex = new(@"[ \t]{2,}", RegexOptions.Compiled);

        /// <summary>
        /// Extracts all &lt;&lt;command args&gt;&gt; occurrences from dialogue text.
        /// Returns the cleaned dialogue text with command tags stripped and whitespace normalised.
        /// </summary>
        /// <param name="rawText">The raw dialogue line text containing optional commands.</param>
        /// <param name="commands">The list of parsed <see cref="DialogueCommand"/> instances.</param>
        /// <returns>Dialogue text ready for display, with all command tags removed.</returns>
        public static string ExtractCommands(string? rawText, out List<DialogueCommand> commands)
        {
            commands = new List<DialogueCommand>();
            if (string.IsNullOrEmpty(rawText))
            {
                return string.Empty;
            }

            var matches = CommandRegex.Matches(rawText);
            if (matches.Count == 0)
            {
                return rawText;
            }

            foreach (Match match in matches)
            {
                string content = match.Groups[1].Value.Trim();
                if (string.IsNullOrWhiteSpace(content)) continue;

                var tokens = Tokenize(content);
                if (tokens.Count > 0)
                {
                    string commandName = tokens[0];
                    string[] args = tokens.Count > 1 
                        ? tokens.GetRange(1, tokens.Count - 1).ToArray() 
                        : Array.Empty<string>();

                    commands.Add(new DialogueCommand(commandName, args));
                }
            }

            string clean = CommandRegex.Replace(rawText, " ");
            clean = MultiSpaceRegex.Replace(clean, " ");
            return clean.Trim();
        }

        /// <summary>
        /// Tokenises command content into arguments, respecting quoted substrings ("..." or '...').
        /// </summary>
        public static List<string> Tokenize(string input)
        {
            var tokens = new List<string>();
            if (string.IsNullOrWhiteSpace(input)) return tokens;

            var current = new StringBuilder();
            bool inQuotes = false;
            char quoteChar = '\0';

            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];

                if (inQuotes)
                {
                    if (c == quoteChar)
                    {
                        inQuotes = false;
                    }
                    else
                    {
                        current.Append(c);
                    }
                }
                else
                {
                    if (c == '"' || c == '\'')
                    {
                        inQuotes = true;
                        quoteChar = c;
                    }
                    else if (char.IsWhiteSpace(c))
                    {
                        if (current.Length > 0)
                        {
                            tokens.Add(current.ToString());
                            current.Clear();
                        }
                    }
                    else
                    {
                        current.Append(c);
                    }
                }
            }

            if (current.Length > 0)
            {
                tokens.Add(current.ToString());
            }

            return tokens;
        }
    }
}
