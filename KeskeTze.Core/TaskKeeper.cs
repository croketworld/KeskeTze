namespace KeskeTze.Core;

/// <summary>Lists the tasks and stops the chosen ones, without touching what Windows needs.</summary>
/// <param name="system">The computer.</param>
/// <param name="log">Where every attempt is written.</param>
public sealed class TaskKeeper(ISystemTasks system, StopLog log)
{
    /// <summary>How many tasks can be stopped without asking.</summary>
    public const int MaximumWithoutAsking = 3;

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>Gets a value indicating whether the program has administrator permission.</summary>
    public bool IsElevated => system.IsElevated;

    /// <summary>Gets the reason why the last work could not be written in the log, or null.</summary>
    public string? LogProblem => log.Problem;

    /// <summary>Chooses the tasks to show.</summary>
    /// <param name="items">All the tasks.</param>
    /// <param name="text">Text that they must have, or nothing for all of them.</param>
    /// <param name="hideCritical">Whether the critical ones are left out.</param>
    /// <returns>The chosen ones, in order.</returns>
    public static IReadOnlyList<TaskItem> Filter(IEnumerable<TaskItem> items, string? text, bool hideCritical) =>
        [.. items
            .Where(item => !(hideCritical && item.IsCritical) && item.Matches(text))
            .OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(item => item.Id.Length)
            .ThenBy(item => item.Id, StringComparer.OrdinalIgnoreCase)];

    /// <summary>Reads the tasks without stopping the window.</summary>
    /// <param name="kind">Which ones.</param>
    /// <returns>All of them.</returns>
    public Task<IReadOnlyList<TaskItem>> ReadAsync(TaskKind kind) => Task.Run(() => system.Read(kind));

    /// <summary>Reads what is known about a task.</summary>
    /// <param name="item">The task.</param>
    /// <returns>What is known.</returns>
    public Task<TaskDetails> DescribeAsync(TaskItem item) => Task.Run(() => system.Describe(item));

    /// <summary>Finds the running services that would stop together with the chosen ones.</summary>
    /// <param name="items">The chosen tasks.</param>
    /// <returns>The other services, without repeating.</returns>
    public Task<IReadOnlyList<string>> FindDependentsAsync(IReadOnlyList<TaskItem> items) => Task.Run<IReadOnlyList<string>>(() =>
        [.. items
            .Where(static item => item is { Kind: TaskKind.Service, IsCritical: false })
            .SelectMany(system.GetRunningDependents)
            .Where(dependent => !items.Any(item => item.Key == dependent.Key))
            .Select(static dependent => dependent.Name)
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .Order(StringComparer.CurrentCultureIgnoreCase)]);

    /// <summary>Stops the tasks one after another and writes down each one.</summary>
    /// <param name="items">The tasks.</param>
    /// <param name="withDependents">Whether the user agreed to stop also the services that need them.</param>
    /// <param name="progress">Receives how many are done.</param>
    /// <param name="cancellationToken">Leaves the rest without stopping.</param>
    /// <returns>How each one ended.</returns>
    public Task<IReadOnlyList<StopResult>> StopAsync(IReadOnlyList<TaskItem> items, bool withDependents = false, IProgress<int>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        return Task.Run<IReadOnlyList<StopResult>>(
            () =>
            {
                List<StopResult> results = [];
                var chosen = items.Select(static item => item.Key).ToHashSet();
                foreach (var item in SortByNeed(items, chosen))
                {
                    var result = cancellationToken.IsCancellationRequested ? new StopResult(item, StopOutcome.Cancelled) : Stop(item, chosen, withDependents);
                    log.Write(result);
                    results.Add(result);
                    progress?.Report(results.Count);
                }

                return results;
            },
            CancellationToken.None);
    }

    /// <summary>A service that others of the list need goes after them.</summary>
    private IEnumerable<TaskItem> SortByNeed(IReadOnlyList<TaskItem> items, HashSet<string> chosen) =>
        items.Any(static item => item.Kind == TaskKind.Service)
            ? items.OrderBy(item => item.Kind == TaskKind.Service ? system.GetRunningDependents(item).Count(other => chosen.Contains(other.Key)) : 0).ToList()
            : items;

    private StopResult Stop(TaskItem item, HashSet<string> chosen, bool withDependents)
    {
        // The list of names is looked at again: the mark of the item could come from somewhere else.
        if (item.IsCritical || CriticalTasks.Contains(item.Kind, item.Kind == TaskKind.Service ? item.Id : item.Name))
            return new(item, StopOutcome.Protected);
        if (!system.IsElevated)
            return new(item, StopOutcome.NeedsElevation);
        return FindBlocker(item, chosen, withDependents) ?? system.StopTask(item, withDependents, Patience);
    }

    private StopResult? FindBlocker(TaskItem item, HashSet<string> chosen, bool withDependents)
    {
        if (item.Kind != TaskKind.Service)
            return null;
        var dependents = system.GetRunningDependents(item);
        if (dependents.Any(static dependent => dependent.IsCritical))
            return new(item, StopOutcome.Protected);
        var others = withDependents ? [] : dependents.Where(dependent => !chosen.Contains(dependent.Key)).ToList();
        return others.Count == 0 ? null : new(item, StopOutcome.HasDependents, string.Join(", ", others.Select(static dependent => dependent.Name)));
    }
}
