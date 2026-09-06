using System;

namespace Poetix.Core
{

    public static class EnumHelpers
    {
        public static StoryVarType ParseStoryVarType(string? val, bool strict)
        {
            return val?.ToLowerInvariant() switch
            {
                "number" => StoryVarType.Number,
                "boolean" => StoryVarType.Boolean,
                "string" => StoryVarType.String,
                _ => strict ? throw new FormatException($"Invalid StoryVarType: {val}") : StoryVarType.String
            };
        }

        public static ConditionOperator ParseConditionOperator(string? val, bool strict)
        {
            return val switch
            {
                "==" => ConditionOperator.Equals,
                "!=" => ConditionOperator.NotEquals,
                ">" => ConditionOperator.GreaterThan,
                ">=" => ConditionOperator.GreaterThanOrEquals,
                "<" => ConditionOperator.LessThan,
                "<=" => ConditionOperator.LessThanOrEquals,
                _ => strict ? throw new FormatException($"Invalid ConditionOperator: {val}") : ConditionOperator.Equals
            };
        }

        public static ResultAction ParseResultAction(string? val, bool strict)
        {
            return val?.ToLowerInvariant() switch
            {
                "set" => ResultAction.Set,
                "add" or "increment" => ResultAction.Add,
                "subtract" or "decrement" => ResultAction.Subtract,
                _ => strict ? throw new FormatException($"Invalid ResultAction: {val}") : ResultAction.Set
            };
        }

        public static ConditionLogic ParseConditionLogic(string? val, bool strict)
        {
            return val switch
            {
                "&&" => ConditionLogic.And,
                "||" => ConditionLogic.Or,
                _ => strict ? throw new FormatException($"Invalid ConditionLogic: {val}") : ConditionLogic.And
            };
        }

        public static string Symbol(this ConditionOperator op) => op switch
        {
            ConditionOperator.Equals => "==",
            ConditionOperator.NotEquals => "!=",
            ConditionOperator.GreaterThan => ">",
            ConditionOperator.GreaterThanOrEquals => ">=",
            ConditionOperator.LessThan => "<",
            ConditionOperator.LessThanOrEquals => "<=",
            _ => "=="
        };
    }
}
