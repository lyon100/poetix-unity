using System;

namespace PoetixSDK.Core
{
    /// <summary>
    /// Categorises the type of trace event emitted during dialogue simulation.
    /// </summary>
    public enum SimulatorTraceType
    {
        /// <summary>Emitted when a dialogue line is successfully executed and presented.</summary>
        LineExecuted,
        /// <summary>Emitted when a dialogue line is skipped because its condition evaluated to false.</summary>
        LineSkipped,
        /// <summary>Emitted when a dialogue line is skipped via user fast-forward or skip command.</summary>
        LineFastForwarded,
        /// <summary>Emitted when an autoChoice transition is automatically triggered.</summary>
        AutoChoiceSelected,
        /// <summary>Emitted when an explicit choice is selected.</summary>
        ChoiceSelected,
        /// <summary>Emitted when a conditional block is evaluated.</summary>
        ConditionEvaluated,
        /// <summary>Emitted when a blackboard variable value is mutated by a result.</summary>
        VariableMutated
    }

    /// <summary>
    /// Represents a detailed trace record of a simulation step, condition evaluation,
    /// skipped line, or auto-choice transition for live developer diagnostics.
    /// </summary>
    public class SimulatorTraceEvent
    {
        /// <summary>The category of the trace event.</summary>
        public SimulatorTraceType Type { get; set; }

        /// <summary>The display name of the beat where the event occurred.</summary>
        public string BeatName { get; set; } = string.Empty;

        /// <summary>The unique ID of the beat where the event occurred.</summary>
        public string BeatId { get; set; } = string.Empty;

        /// <summary>The identifier of the line associated with this event, if applicable.</summary>
        public string? LineId { get; set; }

        /// <summary>The identifier of the choice associated with this event, if applicable.</summary>
        public string? ChoiceId { get; set; }

        /// <summary>Human-readable diagnostic description of what occurred.</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>Optional reasoning or condition evaluation details.</summary>
        public string? Reason { get; set; }

        /// <summary>Timestamp when this trace event was emitted.</summary>
        public DateTime Timestamp { get; set; } = DateTime.Now;

        /// <summary>Formats the trace event into a readable log string.</summary>
        /// <returns>Formatted log string.</returns>
        public override string ToString()
        {
            string timeStr = Timestamp.ToString("HH:mm:ss");
            string reasonStr = string.IsNullOrEmpty(Reason) ? "" : $" | Reason: {Reason}";
            string beatStr = !string.IsNullOrEmpty(BeatName) ? $" [{BeatName}]" : (!string.IsNullOrEmpty(BeatId) ? $" [{BeatId}]" : "");
            return $"[{timeStr}] [{Type}]{beatStr} {Message}{reasonStr}";
        }
    }
}
