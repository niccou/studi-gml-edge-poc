namespace GmlEdge.Cli;

/// <summary>Exit codes of the application (EN-09, FR-017).</summary>
public enum ExitCode
{
    /// <summary>Everything worked, even if some rows or points were ignored.</summary>
    Success = 0,

    /// <summary>Invalid command or parameter, or unexpected error.</summary>
    InvalidUsageOrUnexpectedError = 1,

    /// <summary>The low-emission zone module failed.</summary>
    ZoneFailure = 2,

    /// <summary>The Safety module failed.</summary>
    SafetyFailure = 3,

    /// <summary>Both modules failed.</summary>
    BothFailures = 4,
}
