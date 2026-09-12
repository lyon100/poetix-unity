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
        /// Optional callback invoked whenever a <see cref="SimulatorDiagnostic"/> is emitted.
        /// Use this to route warnings and errors to your own logging pipeline.
        /// </summary>
        public Action<SimulatorDiagnostic>? DiagnosticLogger { get; set; }
    }
}
