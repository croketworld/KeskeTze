namespace KeskeTze.Core;

/// <summary>How the request to stop a task ended.</summary>
public enum StopOutcome
{
    /// <summary>It was stopped.</summary>
    Stopped,

    /// <summary>Windows needs it, so nothing was done.</summary>
    Protected,

    /// <summary>It had already ended.</summary>
    NotFound,

    /// <summary>Windows did not allow it.</summary>
    AccessDenied,

    /// <summary>The program needs administrator permission, so nothing was tried.</summary>
    NeedsElevation,

    /// <summary>Other services need it and the user did not agree to stop them, so nothing was done.</summary>
    HasDependents,

    /// <summary>It was still running when the time was over.</summary>
    TimedOut,

    /// <summary>The service does not accept to be stopped, or something else went wrong.</summary>
    Failed,

    /// <summary>The user stopped the work before its turn.</summary>
    Cancelled
}
