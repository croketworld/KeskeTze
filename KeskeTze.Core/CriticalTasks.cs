using System.Collections.Frozen;

namespace KeskeTze.Core;

/// <summary>What Windows cannot live without. Ending one of these restarts the computer or closes the session.</summary>
public static class CriticalTasks
{
    private static readonly FrozenSet<string> Processes = FrozenSet.Create(
        StringComparer.OrdinalIgnoreCase,
        "Idle", "System", "Secure System", "Registry", "Memory Compression", "smss", "csrss", "wininit", "services", "lsass", "lsaiso", "winlogon", "fontdrvhost", "dwm");

    private static readonly FrozenSet<string> Services = FrozenSet.Create(
        StringComparer.OrdinalIgnoreCase,
        "RpcSs", "RpcEptMapper", "DcomLaunch", "LSM", "SamSs", "PlugPlay", "Power", "BrokerInfrastructure", "SystemEventsBroker", "CoreMessagingRegistrar", "EventLog", "ProfSvc", "UserManager", "gpsvc");

    /// <summary>Says whether a task is known to be critical.</summary>
    /// <param name="kind">What it is.</param>
    /// <param name="name">Name of the process, or short name of the service.</param>
    /// <returns>Whether it is.</returns>
    public static bool Contains(TaskKind kind, string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return kind == TaskKind.Service
            ? Services.Contains(name)
            : Processes.Contains(name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name);
    }
}
