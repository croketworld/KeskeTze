namespace KeskeTze.Core;

/// <summary>What the user has chosen.</summary>
/// <param name="Blacklist">Names of the processes and services that the user does not want.</param>
/// <param name="Theme">Colours of the window.</param>
/// <param name="Language">Language, or null for the one of Windows.</param>
public sealed record Settings(IReadOnlyList<string> Blacklist, ThemeChoice Theme = ThemeChoice.System, string? Language = null)
{
    /// <summary>Gets the settings of a new user.</summary>
    public static Settings Default { get; } = new([]);

    /// <summary>Cleans a list of names: without empty or repeated ones.</summary>
    /// <param name="names">The names.</param>
    /// <returns>The list.</returns>
    public static IReadOnlyList<string> CleanNames(IEnumerable<string> names) =>
        [.. names.Select(static name => name.Trim()).Where(static name => name.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Finds the tasks that the user does not want and that can be stopped.</summary>
    /// <param name="items">Tasks.</param>
    /// <returns>The ones in the list that are running.</returns>
    public IReadOnlyList<TaskItem> FindUnwanted(IEnumerable<TaskItem> items) =>
        [.. items.Where(item => !item.IsCritical && item.State != TaskState.Stopped && Blacklist.Any(item.IsNamed))];
}
