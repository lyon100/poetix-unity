namespace PoetixSDK.Core
{

    /// <summary>
    /// Supported comparison operators for story condition evaluation.
    /// </summary>
    public enum ConditionOperator
    {
        /// <summary>Tests equality (==).</summary>
        Equals,
        /// <summary>Tests inequality (!=).</summary>
        NotEquals,
        /// <summary>Tests strictly greater than (&gt;).</summary>
        GreaterThan,
        /// <summary>Tests strictly less than (&lt;).</summary>
        LessThan,
        /// <summary>Tests greater than or equal to (&gt;=).</summary>
        GreaterThanOrEquals,
        /// <summary>Tests less than or equal to (&lt;=).</summary>
        LessThanOrEquals
    }
}
