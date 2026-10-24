using System;

namespace PoetixSDK.Core
{

    /// <summary>
    /// Utility methods for parsing and formatting story condition operators, logic gates, and variable types.
    /// </summary>
    public static class EnumHelpers
    {
        /// <summary>Attempts to parse a string into a <see cref="StoryVarType"/>.</summary>
        /// <param name="val">The string representation of the variable type.</param>
        /// <param name="result">The parsed type if successful; otherwise default.</param>
        /// <returns>True if parsing succeeded; otherwise false.</returns>
        public static bool TryParseStoryVarType(string? val, out StoryVarType result)
        {
            switch (val?.ToLowerInvariant())
            {
                case "number":
                    result = StoryVarType.Number;
                    return true;
                case "boolean":
                    result = StoryVarType.Boolean;
                    return true;
                case "string":
                    result = StoryVarType.String;
                    return true;
                default:
                    result = default;
                    return false;
            }
        }

        /// <summary>Parses a string into a <see cref="StoryVarType"/>, throwing <see cref="FormatException"/> on invalid inputs.</summary>
        /// <param name="val">The string representation of the variable type.</param>
        /// <returns>The parsed <see cref="StoryVarType"/>.</returns>
        /// <exception cref="FormatException">Thrown when <paramref name="val"/> is invalid.</exception>
        public static StoryVarType ParseStoryVarType(string? val)
        {
            if (TryParseStoryVarType(val, out var result))
            {
                return result;
            }
            throw new FormatException($"Invalid StoryVarType: '{val}'");
        }

        /// <summary>Attempts to parse a string symbol into a <see cref="ConditionOperator"/>.</summary>
        /// <param name="val">The operator symbol string (e.g. "==", "!=", "&gt;", "&lt;", "&gt;=", "&lt;=").</param>
        /// <param name="result">The parsed operator if successful; otherwise default.</param>
        /// <returns>True if parsing succeeded; otherwise false.</returns>
        public static bool TryParseConditionOperator(string? val, out ConditionOperator result)
        {
            switch (val)
            {
                case "==":
                    result = ConditionOperator.Equals;
                    return true;
                case "!=":
                    result = ConditionOperator.NotEquals;
                    return true;
                case ">":
                    result = ConditionOperator.GreaterThan;
                    return true;
                case ">=":
                    result = ConditionOperator.GreaterThanOrEquals;
                    return true;
                case "<":
                    result = ConditionOperator.LessThan;
                    return true;
                case "<=":
                    result = ConditionOperator.LessThanOrEquals;
                    return true;
                default:
                    result = default;
                    return false;
            }
        }

        /// <summary>Parses an operator symbol string into a <see cref="ConditionOperator"/>.</summary>
        /// <param name="val">The operator symbol string.</param>
        /// <returns>The parsed <see cref="ConditionOperator"/>.</returns>
        /// <exception cref="FormatException">Thrown when <paramref name="val"/> is invalid.</exception>
        public static ConditionOperator ParseConditionOperator(string? val)
        {
            if (TryParseConditionOperator(val, out var result))
            {
                return result;
            }
            throw new FormatException($"Invalid ConditionOperator: '{val}'");
        }

        /// <summary>Attempts to parse a result action string into a <see cref="ResultAction"/>.</summary>
        /// <param name="val">The action name string ("set", "increment", "decrement").</param>
        /// <param name="result">The parsed action if successful; otherwise default.</param>
        /// <returns>True if parsing succeeded; otherwise false.</returns>
        public static bool TryParseResultAction(string? val, out ResultAction result)
        {
            switch (val?.ToLowerInvariant())
            {
                case "set":
                    result = ResultAction.Set;
                    return true;
                case "increment":
                    result = ResultAction.Increment;
                    return true;
                case "decrement":
                    result = ResultAction.Decrement;
                    return true;
                default:
                    result = default;
                    return false;
            }
        }

        /// <summary>Parses an action string into a <see cref="ResultAction"/>.</summary>
        /// <param name="val">The action name string.</param>
        /// <returns>The parsed <see cref="ResultAction"/>.</returns>
        /// <exception cref="FormatException">Thrown when <paramref name="val"/> is invalid.</exception>
        public static ResultAction ParseResultAction(string? val)
        {
            if (TryParseResultAction(val, out var result))
            {
                return result;
            }
            throw new FormatException($"Invalid ResultAction: '{val}'");
        }

        /// <summary>Attempts to parse a condition logic operator ("&amp;&amp;" or "||") into a <see cref="ConditionLogic"/>.</summary>
        /// <param name="val">The logic operator string.</param>
        /// <param name="result">The parsed logic gate if successful; otherwise default.</param>
        /// <returns>True if parsing succeeded; otherwise false.</returns>
        public static bool TryParseConditionLogic(string? val, out ConditionLogic result)
        {
            switch (val)
            {
                case "&&":
                    result = ConditionLogic.And;
                    return true;
                case "||":
                    result = ConditionLogic.Or;
                    return true;
                default:
                    result = default;
                    return false;
            }
        }

        /// <summary>Parses a logic operator string into a <see cref="ConditionLogic"/>.</summary>
        /// <param name="val">The logic operator string ("&amp;&amp;" or "||").</param>
        /// <returns>The parsed <see cref="ConditionLogic"/>.</returns>
        /// <exception cref="FormatException">Thrown when <paramref name="val"/> is invalid.</exception>
        public static ConditionLogic ParseConditionLogic(string? val)
        {
            if (TryParseConditionLogic(val, out var result))
            {
                return result;
            }
            throw new FormatException($"Invalid ConditionLogic: '{val}'");
        }

        /// <summary>Returns the canonical string symbol for the specified <see cref="ConditionOperator"/>.</summary>
        /// <param name="op">The condition operator.</param>
        /// <returns>The operator symbol (e.g. "==", "!=", "&gt;", "&lt;").</returns>
        public static string Symbol(this ConditionOperator op) => op switch
        {
            ConditionOperator.Equals => "==",
            ConditionOperator.NotEquals => "!=",
            ConditionOperator.GreaterThan => ">",
            ConditionOperator.GreaterThanOrEquals => ">=",
            ConditionOperator.LessThan => "<",
            ConditionOperator.LessThanOrEquals => "<=",
            _ => throw new ArgumentOutOfRangeException(nameof(op), op, $"Unsupported ConditionOperator: {op}")
        };

        /// <summary>Returns the canonical string name for the specified <see cref="ResultAction"/>.</summary>
        /// <param name="action">The result action.</param>
        /// <returns>The canonical action name ("set", "increment", "decrement").</returns>
        public static string Symbol(this ResultAction action) => action switch
        {
            ResultAction.Set => "set",
            ResultAction.Increment => "increment",
            ResultAction.Decrement => "decrement",
            _ => throw new ArgumentOutOfRangeException(nameof(action), action, $"Unsupported ResultAction: {action}")
        };
    }
}
