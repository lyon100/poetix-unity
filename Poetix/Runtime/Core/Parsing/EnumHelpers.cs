using System;

namespace Poetix.Core
{

    public static class EnumHelpers
    {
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

        public static StoryVarType ParseStoryVarType(string? val)
        {
            if (TryParseStoryVarType(val, out var result))
            {
                return result;
            }
            throw new FormatException($"Invalid StoryVarType: '{val}'");
        }

        [Obsolete("Use TryParseStoryVarType or ParseStoryVarType instead.")]
        public static StoryVarType ParseStoryVarType(string? val, bool strict)
            => strict ? ParseStoryVarType(val) : (TryParseStoryVarType(val, out var r) ? r : StoryVarType.String);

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

        public static ConditionOperator ParseConditionOperator(string? val)
        {
            if (TryParseConditionOperator(val, out var result))
            {
                return result;
            }
            throw new FormatException($"Invalid ConditionOperator: '{val}'");
        }

        [Obsolete("Use TryParseConditionOperator or ParseConditionOperator instead.")]
        public static ConditionOperator ParseConditionOperator(string? val, bool strict)
            => strict ? ParseConditionOperator(val) : (TryParseConditionOperator(val, out var r) ? r : ConditionOperator.Equals);

        public static bool TryParseResultAction(string? val, out ResultAction result)
        {
            switch (val?.ToLowerInvariant())
            {
                case "set":
                    result = ResultAction.Set;
                    return true;
                case "add" or "increment":
                    result = ResultAction.Add;
                    return true;
                case "subtract" or "decrement":
                    result = ResultAction.Subtract;
                    return true;
                default:
                    result = default;
                    return false;
            }
        }

        public static ResultAction ParseResultAction(string? val)
        {
            if (TryParseResultAction(val, out var result))
            {
                return result;
            }
            throw new FormatException($"Invalid ResultAction: '{val}'");
        }

        [Obsolete("Use TryParseResultAction or ParseResultAction instead.")]
        public static ResultAction ParseResultAction(string? val, bool strict)
            => strict ? ParseResultAction(val) : (TryParseResultAction(val, out var r) ? r : ResultAction.Set);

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

        public static ConditionLogic ParseConditionLogic(string? val)
        {
            if (TryParseConditionLogic(val, out var result))
            {
                return result;
            }
            throw new FormatException($"Invalid ConditionLogic: '{val}'");
        }

        [Obsolete("Use TryParseConditionLogic or ParseConditionLogic instead.")]
        public static ConditionLogic ParseConditionLogic(string? val, bool strict)
            => strict ? ParseConditionLogic(val) : (TryParseConditionLogic(val, out var r) ? r : ConditionLogic.And);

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
    }
}
