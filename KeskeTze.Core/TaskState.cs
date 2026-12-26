namespace KeskeTze.Core;

/// <summary>What a task is doing.</summary>
public enum TaskState
{
    /// <summary>It is running.</summary>
    Running,

    /// <summary>It is not running.</summary>
    Stopped,

    /// <summary>It is waiting until somebody lets it go on.</summary>
    Suspended,

    /// <summary>It is starting, stopping or changing in another way.</summary>
    Changing
}
