using System;

namespace Poetix.Core
{

    /// <summary>
    /// Configuration options that control the runtime behaviour of <see cref="SceneSimulatorManager"/>
    /// and <see cref="RuntimeBlackboard"/>.
    /// </summary>
    public class SimulatorOptions
    {
        /// <summary>
        /// When <see langword="true"/> (default), unexpected types, missing variables, or malformed
        /// expressions throw exceptions immediately.
        /// When <see langword="false"/>, a <see cref="DiagnosticLevel.Error"/> diagnostic is emitted and the
        /// simulator attempts a safe fallback value to prevent crashes during gameplay.
        /// </summary>
        public bool StrictMode { get; set; } = true;

        /// <summary>
        /// When <see langword="true"/>, <see cref="SceneSimulatorManager.GetNextLineAndApplyResults"/> steps
        /// one raw line at a time (matching the Poetix Web App's <c>manager.ts</c> behavior), returning
        /// unmet-condition lines and empty-text lines directly to the caller without fast-forwarding.
        /// Defaults to <see langword="false"/> (game runtime mode, which skips unmet lines and fast-forwards
        /// empty-text lines).
        /// </summary>
        public bool StepSingleLine { get; set; } = false;

        /// <summary>
        /// Gets or sets a value indicating whether unmet-condition lines and empty-text lines are automatically
        /// skipped/fast-forwarded during <see cref="SceneSimulatorManager.GetNextLineAndApplyResults"/>.
        /// Defaults to <see langword="true"/> (inverse of <see cref="StepSingleLine"/>).
        /// </summary>
        public bool SkipEmptyAndUnmetLines
        {
            get => !StepSingleLine;
            set => StepSingleLine = !value;
        }

        /// <summary>
        /// No longer has any effect. A choice with an empty <see cref="Choice.NextBeatId"/> always ends the path
        /// (matching the Poetix Web App) and <see cref="SceneSimulatorManager.GoToNextBeatAndApplyResults"/> returns
        /// <see cref="EndReason.ChoiceWithoutTarget"/>.
        /// </summary>
        [Obsolete("A choice with no target beat always ends the path now. This option has no effect and will be removed.")]
        public bool AllowEmptyNextBeatIdToEndStory { get; set; } = true;

        /// <summary>
        /// Optional callback invoked whenever a <see cref="SimulatorDiagnostic"/> is emitted.
        /// Use this to route warnings and errors to your own logging pipeline.
        /// </summary>
        public Action<SimulatorDiagnostic>? DiagnosticLogger { get; set; }
    }
}
