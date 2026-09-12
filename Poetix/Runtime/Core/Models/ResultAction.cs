namespace Poetix.Core
{

    /// <summary>
    /// Actions applied to blackboard variables when evaluating story results.
    /// </summary>
    public enum ResultAction
    {
        /// <summary>Direct assignment (=).</summary>
        Set,
        /// <summary>Numeric addition or string concatenation (+=).</summary>
        Add,
        /// <summary>Numeric subtraction (-=).</summary>
        Subtract
    }
}
