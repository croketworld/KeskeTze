using System.Text.Json.Serialization;

namespace KeskeTze.Core;

/// <summary>A process or a service.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Id">Number of the process or short name of the service.</param>
/// <param name="Name">Name that the user sees.</param>
/// <param name="State">What it is doing.</param>
/// <param name="MemoryMB">Memory that it uses. Only processes have it.</param>
/// <param name="IsCritical">Whether Windows needs it. It is never stopped.</param>
/// <param name="Started">When the process started, if it is known. Windows gives the same number again to other processes.</param>
public sealed record TaskItem(TaskKind Kind, string Id, string Name, TaskState State, double? MemoryMB = null, bool IsCritical = false, DateTime? Started = null)
{
    /// <summary>Gets what tells this task from the rest, also after reading the list again.</summary>
    [JsonIgnore]
    public string Key => $"{Kind}|{Id}|{Started?.Ticks}";

    /// <summary>Says whether the task has a text in its name or in its identifier.</summary>
    /// <param name="text">Text. Capital letters make no difference.</param>
    /// <returns>Whether it has it.</returns>
    public bool Matches(string? text)
    {
        var wanted = text?.Trim() ?? string.Empty;
        return Name.Contains(wanted, StringComparison.CurrentCultureIgnoreCase)
            || Id.Contains(wanted, StringComparison.OrdinalIgnoreCase)
            || (Kind == TaskKind.Process && $"{Name}.exe".Contains(wanted, StringComparison.CurrentCultureIgnoreCase));
    }

    /// <summary>Says whether this is the name of the task, with or without .exe.</summary>
    /// <param name="name">Name.</param>
    /// <returns>Whether it is.</returns>
    public bool IsNamed(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var wanted = name.Trim();
        return Name.Equals(wanted, StringComparison.OrdinalIgnoreCase)
            || (Kind == TaskKind.Service
                ? Id.Equals(wanted, StringComparison.OrdinalIgnoreCase)
                : $"{Name}.exe".Equals(wanted, StringComparison.OrdinalIgnoreCase));
    }
}
