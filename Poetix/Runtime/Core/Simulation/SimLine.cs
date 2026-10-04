using System.Collections.Generic;

namespace Poetix.Core
{

    /// <summary>
    /// The output produced by <see cref="SceneSimulatorManager.GetNextLineAndApplyResults"/>.
    /// Contains the spoken text, available choices, and diagnostic context for the current step.
    /// </summary>
    public class SimLine
    {
        /// <summary>Gets or sets the unique ID of the line in the story graph.</summary>
        public string LineId { get; set; } = string.Empty;

        /// <summary>Gets or sets the ID of the character speaking this line.</summary>
        public string CharId { get; set; } = string.Empty;

        /// <summary>Gets or sets the dialogue text to display to the player.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets <see langword="true"/> when this is the last line in the current beat.</summary>
        public bool IsLastLine { get; set; }

        /// <summary>
        /// Gets or sets the list of choices available after this line.
        /// Non-empty only when <see cref="IsLastLine"/> is <see langword="true"/> and the beat is a manual-choice beat.
        /// </summary>
        public List<SimChoice> Choices { get; set; } = new();

        /// <summary>Gets or sets the result of evaluating this line's conditions, or <see langword="null"/> if there are no conditions.</summary>
        public ConditionEval? ConditionEval { get; set; }

        /// <summary>Gets or sets human-readable descriptions of each variable mutation applied when this line was shown.</summary>
        public List<string> ResultsExpressions { get; set; } = new();
    }
}
