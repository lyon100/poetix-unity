namespace PoetixSDK.Core
{

    /// <summary>Represents a diagnostic severity level.</summary>
    public enum DiagnosticLevel
    {
        /// <summary>Non-fatal issue; simulation can continue.</summary>
        Warning,

        /// <summary>Fatal issue that prevented correct execution.</summary>
        Error
    }
}
