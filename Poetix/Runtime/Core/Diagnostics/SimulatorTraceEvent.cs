using System;

namespace Poetix.Core
{
    /// <summary>
    /// Categorises the type of trace event emitted during dialogue simulation.
    /// </summary>
    public enum SimulatorTraceType
    {
        LineExecuted,
        LineSkipped,
        LineFastForwarded,
        AutoChoiceSelected,
        ChoiceSelected,
        ConditionEvaluated,
        VariableMutated
    }

    /// <summary>
    /// Represents a detailed trace record of a simulation step, condition evaluation,
    /// skipped line, or auto-choice transition for live developer diagnostics.
    /// </summary>
    public class SimulatorTraceEvent
    {
        public SimulatorTraceType Type { get; set; }
        public string BeatName { get; set; } = string.Empty;
        public string BeatId { get; set; } = string.Empty;
        public string? LineId { get; set; }
        public string? ChoiceId { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? Reason { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.Now;

        public override string ToString()
        {
            string timeStr = Timestamp.ToString("HH:mm:ss");
            string reasonStr = string.IsNullOrEmpty(Reason) ? "" : $" | Reason: {Reason}";
            string beatStr = !string.IsNullOrEmpty(BeatName) ? $" [{BeatName}]" : (!string.IsNullOrEmpty(BeatId) ? $" [{BeatId}]" : "");
            return $"[{timeStr}] [{Type}]{beatStr} {Message}{reasonStr}";
        }
    }
}
