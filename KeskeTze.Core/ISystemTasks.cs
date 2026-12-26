namespace KeskeTze.Core;

/// <summary>The processes and services of the computer. Tests replace it, so that they never stop anything.</summary>
public interface ISystemTasks
{
    /// <summary>Gets a value indicating whether the program has administrator permission.</summary>
    bool IsElevated { get; }

    /// <summary>Reads the processes or the services.</summary>
    /// <param name="kind">Which ones.</param>
    /// <returns>All of them.</returns>
    IReadOnlyList<TaskItem> Read(TaskKind kind);

    /// <summary>Reads what is known about a task.</summary>
    /// <param name="item">The task.</param>
    /// <returns>What is known.</returns>
    TaskDetails Describe(TaskItem item);

    /// <summary>Gives the running services that need another one.</summary>
    /// <param name="service">The service.</param>
    /// <returns>Those services, also the indirect ones.</returns>
    IReadOnlyList<TaskItem> GetRunningDependents(TaskItem service);

    /// <summary>Ends a process or stops a service, and waits for it.</summary>
    /// <param name="item">The task.</param>
    /// <param name="withDependents">Whether the services that need it are stopped first.</param>
    /// <param name="patience">How long to wait.</param>
    /// <returns>How it ended.</returns>
    StopResult StopTask(TaskItem item, bool withDependents, TimeSpan patience);
}
