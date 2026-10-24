using System.Collections.Generic;

namespace PoetixSDK.Core
{

    /// <summary>
    /// Aggregates all errors and warnings produced during story validation.
    /// </summary>
    public class ValidationReport
    {
        /// <summary>Gets <see langword="true"/> when no errors were recorded.</summary>
        public bool IsValid => Errors.Count == 0;

        /// <summary>Gets the list of error-level diagnostics.</summary>
        public List<SimulatorDiagnostic> Errors { get; } = new();

        /// <summary>Gets the list of warning-level diagnostics.</summary>
        public List<SimulatorDiagnostic> Warnings { get; } = new();

        /// <summary>Records a new error diagnostic.</summary>
        public void AddError(string message, string? beatName = null, string? lineId = null, string? choiceId = null, string? storyVarId = null, string? beatId = null)
            => Errors.Add(new SimulatorDiagnostic(DiagnosticLevel.Error, message, beatName: beatName, lineId: lineId, choiceId: choiceId, storyVarId: storyVarId, beatId: beatId));

        /// <summary>Records a new warning diagnostic.</summary>
        public void AddWarning(string message, string? beatName = null, string? lineId = null, string? choiceId = null, string? storyVarId = null, string? beatId = null)
            => Warnings.Add(new SimulatorDiagnostic(DiagnosticLevel.Warning, message, beatName: beatName, lineId: lineId, choiceId: choiceId, storyVarId: storyVarId, beatId: beatId));
    }
}
