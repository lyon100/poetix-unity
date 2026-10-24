using System.Collections.Generic;

namespace PoetixSDK.Core
{
    /// <summary>
    /// Represents a single evaluated condition clause within a <see cref="ConditionEval"/>.
    /// </summary>
    public class ConditionClause
    {
        /// <summary>Gets or sets the display name of the blackboard variable referenced by this condition.</summary>
        public string VarName { get; set; } = string.Empty;

        /// <summary>Gets or sets the runtime value of the variable at the moment of evaluation.</summary>
        public StoryValue CurrentValue { get; set; } = StoryValue.FromString(string.Empty);

        /// <summary>Gets or sets the comparison operator symbol (e.g. <c>==</c>, <c>!=</c>, <c>&gt;</c>, <c>&gt;=</c>, <c>&lt;</c>, <c>&lt;=</c>).</summary>
        public string Operator { get; set; } = string.Empty;

        /// <summary>Gets or sets the target value compared against <see cref="CurrentValue"/>.</summary>
        public StoryValue Value { get; set; } = StoryValue.FromString(string.Empty);

        /// <summary>Gets or sets <see langword="true"/> when this individual clause evaluated to true.</summary>
        public bool Result { get; set; }
    }

    /// <summary>
    /// Captures the boolean outcome, a human-readable expression string, and structured clause details
    /// produced when evaluating a set of <see cref="Condition"/>s.
    /// </summary>
    public class ConditionEval
    {
        /// <summary>Gets or sets <see langword="true"/> when the condition set was satisfied.</summary>
        public bool Result { get; set; }

        /// <summary>Gets or sets a formatted string representation of the evaluated expression, for debugging.</summary>
        public string Expression { get; set; } = string.Empty;

        /// <summary>Gets or sets the boolean logic connector combining clauses (<c>"&amp;&amp;"</c> or <c>"||"</c>).</summary>
        public string Logic { get; set; } = "&&";

        /// <summary>Gets or sets the individual clause evaluations that formed this condition evaluation.</summary>
        public List<ConditionClause> Clauses { get; set; } = new();
    }
}
