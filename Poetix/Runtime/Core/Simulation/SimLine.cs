using System;
using System.Collections.Generic;

namespace PoetixSDK.Core
{
    /// <summary>
    /// Describes an unresolved or ambiguous <c>{{variable}}</c> token encountered during text interpolation.
    /// </summary>
    public sealed class InterpolationIssue : IEquatable<InterpolationIssue>
    {
        /// <summary>Issue type indicating no blackboard variable has the referenced name.</summary>
        public const string MissingVariable = "missing-variable";

        /// <summary>Issue type indicating more than one blackboard variable shares the referenced name.</summary>
        public const string AmbiguousVariable = "ambiguous-variable";

        /// <summary>Gets or sets the issue type (<see cref="MissingVariable"/> or <see cref="AmbiguousVariable"/>).</summary>
        public string Type { get; set; } = string.Empty;

        /// <summary>Gets or sets the trimmed variable name referenced inside <c>{{...}}</c>.</summary>
        public string VariableName { get; set; } = string.Empty;

        /// <inheritdoc />
        public bool Equals(InterpolationIssue? other)
        {
            if (other is null) return false;
            return string.Equals(Type, other.Type, StringComparison.Ordinal)
                && string.Equals(VariableName, other.VariableName, StringComparison.Ordinal);
        }

        /// <inheritdoc />
        public override bool Equals(object? obj) => obj is InterpolationIssue other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => HashCode.Combine(Type, VariableName);
    }

    /// <summary>
    /// The result of interpolating <c>{{variable}}</c> tokens against the blackboard.
    /// </summary>
    public sealed class InterpolationResult
    {
        /// <summary>Gets or sets the interpolated text with resolved tokens replaced and unresolved tokens preserved.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets the deduplicated list of interpolation issues encountered.</summary>
        public List<InterpolationIssue> Issues { get; set; } = new();
    }

    /// <summary>
    /// The output produced by <see cref="SceneSimulatorManager.GetNextLineAndApplyResults"/>.
    /// Contains the spoken text, available choices, and diagnostic context for the current step.
    /// </summary>
    public class SimLine
    {
        /// <summary>Gets or sets the unique ID of the line in the story graph.</summary>
        public string LineId { get; set; } = string.Empty;

        /// <summary>The ID of the character speaking this line, or empty for a line with no character. Show <see cref="SpeakerName"/> to players, never the ID.</summary>
        public string CharacterId { get; set; } = string.Empty;

        /// <summary>
        /// The speaking character's name from the story, ready to show. Empty for a line with no character (no name is
        /// shown then) and for a character the story no longer has.
        /// </summary>
        public string SpeakerName { get; set; } = string.Empty;

        /// <summary>Gets or sets the dialogue text to display to the player.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets any interpolation issues encountered when formatting <see cref="Text"/>.
        /// </summary>
        public List<InterpolationIssue> InterpolationIssues { get; set; } = new();

        /// <summary>Gets or sets <see langword="true"/> when this is the last line in the current beat.</summary>
        public bool IsLastLine { get; set; }

        /// <summary>
        /// Gets or sets the list of choices available after this line.
        /// Non-empty only when <see cref="IsLastLine"/> is <see langword="true"/> and the beat is a manual-choice beat.
        /// </summary>
        public List<SimChoice> Choices { get; set; } = new();

        /// <summary>
        /// Gets a value indicating whether at least one choice in <see cref="Choices"/> has no condition or has a condition that evaluated to <see langword="true"/>.
        /// </summary>
        public bool HasValidChoices => Choices != null && Choices.Exists(c => c != null && (c.ConditionEval?.Result ?? true));

        /// <summary>Gets or sets the result of evaluating this line's conditions, or <see langword="null"/> if there are no conditions.</summary>
        public ConditionEval? ConditionEval { get; set; }

        /// <summary>Gets or sets human-readable descriptions of each variable mutation applied when this line was shown.</summary>
        public List<string> ResultsExpressions { get; set; } = new();

        /// <summary>Gets or sets structured descriptions of each variable mutation applied when this line was shown.</summary>
        public List<SimResult> Results { get; set; } = new();
    }

    /// <summary>
    /// Structured representation of a blackboard variable mutation declared on a line or choice.
    /// </summary>
    public class SimResult
    {
        /// <summary>Gets or sets the unique ID of the blackboard variable mutated by this result.</summary>
        public string VarId { get; set; } = string.Empty;

        /// <summary>Gets or sets the display name of the blackboard variable mutated by this result.</summary>
        public string VarName { get; set; } = string.Empty;

        /// <summary>Gets or sets the mutation action (<c>"set"</c>, <c>"increment"</c>, or <c>"decrement"</c>).</summary>
        public string Action { get; set; } = string.Empty;

        /// <summary>Gets or sets the operand value applied by this mutation.</summary>
        public StoryValue Value { get; set; } = StoryValue.FromString(string.Empty);
    }
}
