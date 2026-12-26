namespace KeskeTze.Core;

/// <summary>What is known about a task, to decide whether it can be stopped.</summary>
/// <param name="Item">The task.</param>
/// <param name="Description">What it is for, in the words of its author.</param>
/// <param name="Company">Who made it.</param>
/// <param name="Path">Its file.</param>
/// <param name="Services">For a process, the services inside of it. For a service, the running ones that need it. Null if Windows does not allow to read them.</param>
public sealed record TaskDetails(TaskItem Item, string? Description, string? Company, string? Path, IReadOnlyList<string>? Services);
