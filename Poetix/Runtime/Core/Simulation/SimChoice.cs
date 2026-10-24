using System.Collections.Generic;

namespace PoetixSDK.Core
{

    /// <summary>
    /// A choice presented to the player at the end of a <see cref="Beat"/>,
    /// along with its condition evaluation result and variable mutation expressions.
    /// </summary>
    public class SimChoice
    {
        /// <summary>Gets or sets the unique choice identifier.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the display text shown to the player.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets any interpolation issues encountered when formatting <see cref="Text"/>.
        /// </summary>
        public List<InterpolationIssue> InterpolationIssues { get; set; } = new();

        /// <summary>Gets or sets the result of evaluating this choice's conditions, or <see langword="null"/> if there are no conditions.</summary>
        public ConditionEval? ConditionEval { get; set; }

        /// <summary>Gets or sets human-readable descriptions of each variable mutation this choice applies.</summary>
        public List<string> ResultsExpressions { get; set; } = new();

        /// <summary>Gets or sets structured descriptions of each variable mutation this choice applies.</summary>
        public List<SimResult> Results { get; set; } = new();

        /// <summary>Gets or sets the target beat ID that selecting this choice transitions to.</summary>
        public string NextBeatId { get; set; } = string.Empty;
    }
}
