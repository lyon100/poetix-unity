namespace PoetixSDK.Core
{

    /// <summary>
    /// An immutable diagnostic message emitted during story simulation or validation,
    /// enriched with optional context about the beat, line, choice, or variable that caused it.
    /// </summary>
    public readonly struct SimulatorDiagnostic
    {
        /// <summary>Gets the severity level of this diagnostic.</summary>
        public DiagnosticLevel Level { get; }

        /// <summary>Gets the human-readable diagnostic message.</summary>
        public string Message { get; }

        /// <summary>Gets the human-readable name of the beat where the issue occurred, if applicable.</summary>
        public string? BeatName { get; }

        /// <summary>Gets the ID of the beat where the issue occurred, if applicable.</summary>
        public string? BeatId { get; }

        /// <summary>Gets the ID of the line where the issue occurred, if applicable.</summary>
        public string? LineId { get; }

        /// <summary>Gets the ID of the choice where the issue occurred, if applicable.</summary>
        public string? ChoiceId { get; }

        /// <summary>Gets the ID of the story variable involved, if applicable.</summary>
        public string? StoryVarId { get; }

        /// <summary>
        /// Initializes a new <see cref="SimulatorDiagnostic"/>.
        /// </summary>
        /// <param name="level">Severity of the diagnostic.</param>
        /// <param name="message">Human-readable description of the issue.</param>
        /// <param name="beatName">Optional human-readable beat context.</param>
        /// <param name="lineId">Optional line context.</param>
        /// <param name="choiceId">Optional choice context.</param>
        /// <param name="storyVarId">Optional story-variable context.</param>
        /// <param name="beatId">Optional beat ID context for backward compatibility.</param>
        public SimulatorDiagnostic(
            DiagnosticLevel level,
            string message,
            string? beatName = null,
            string? lineId = null,
            string? choiceId = null,
            string? storyVarId = null,
            string? beatId = null)
        {
            Level = level;
            Message = message;
            BeatName = beatName;
            BeatId = beatId ?? beatName;
            LineId = lineId;
            ChoiceId = choiceId;
            StoryVarId = storyVarId;
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            var ctx = string.Empty;
            string? displayBeat = !string.IsNullOrEmpty(BeatName) ? BeatName : BeatId;
            if (!string.IsNullOrEmpty(displayBeat)) ctx += $" [Beat: {displayBeat}]";
            if (!string.IsNullOrEmpty(LineId)) ctx += $" [Line: {LineId}]";
            if (!string.IsNullOrEmpty(ChoiceId)) ctx += $" [Choice: {ChoiceId}]";
            if (!string.IsNullOrEmpty(StoryVarId)) ctx += $" [Var: {StoryVarId}]";
            return $"[{Level.ToString().ToUpperInvariant()}]{ctx} {Message}";
        }
    }
}
