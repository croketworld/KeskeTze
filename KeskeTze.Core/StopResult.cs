namespace KeskeTze.Core;

/// <summary>How the request to stop a task ended.</summary>
/// <param name="Item">The task.</param>
/// <param name="Outcome">How it ended.</param>
/// <param name="Detail">What Windows said, if something went wrong.</param>
public sealed record StopResult(TaskItem Item, StopOutcome Outcome, string? Detail = null);
