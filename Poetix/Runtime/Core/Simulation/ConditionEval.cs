namespace Poetix.Core
{

    /// <summary>
    /// Captures the boolean outcome and a human-readable expression string
    /// produced when evaluating a set of <see cref="Condition"/>s.
    /// </summary>
    public class ConditionEval
    {
        /// <summary>Gets or sets <see langword="true"/> when all conditions in the set were satisfied.</summary>
        public bool Result { get; set; }

        /// <summary>Gets or sets a formatted string representation of the evaluated expression, for debugging.</summary>
        public string Expression { get; set; } = string.Empty;
    }
}
