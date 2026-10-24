namespace PoetixSDK.Core
{

    /// <summary>
    /// Actions applied to blackboard variables when evaluating story results.
    /// </summary>
    public enum ResultAction
    {
        /// <summary>Direct assignment (=).</summary>
        Set,
        /// <summary>Numeric increment (+=).</summary>
        Increment,
        /// <summary>Numeric decrement (-=).</summary>
        Decrement
    }
}
