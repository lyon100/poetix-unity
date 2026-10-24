namespace PoetixSDK.Core
{

    /// <summary>Determines how multiple <see cref="Condition"/>s within a <see cref="Conditional"/> are combined.</summary>
    public enum ConditionLogic
    {
        /// <summary>All conditions must be satisfied (logical AND).</summary>
        And,

        /// <summary>At least one condition must be satisfied (logical OR).</summary>
        Or
    }
}
