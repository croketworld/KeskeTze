using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.Versioning;
using System.ServiceProcess;
using Microsoft.Win32;
using ServiceTimeoutException = System.ServiceProcess.TimeoutException;

namespace KeskeTze.Core;

/// <summary>The processes and services of this computer.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsTasks : ISystemTasks
{
    private const int AccessDenied = 5;
    private const int ServiceDoesNotExist = 1060;
    private const int DependentServicesRunning = 1051;
    private const int ServiceNotActive = 1062;
    private const double BytesPerMegabyte = 1024 * 1024;

    /// <inheritdoc />
    public bool IsElevated => Environment.IsPrivilegedProcess;

    /// <inheritdoc />
    public IReadOnlyList<TaskItem> Read(TaskKind kind) => kind == TaskKind.Process ? ReadProcesses() : ReadServices();

    /// <inheritdoc />
    public TaskDetails Describe(TaskItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Kind == TaskKind.Service)
        {
            var path = FindServiceFile(item.Id);
            return new(item, NativeServices.GetDescription(item.Id), ReadVersion(path)?.CompanyName, path, ReadRunningDependents(item.Id)?.Select(static service => service.Name).ToList());
        }

        var id = int.Parse(item.Id, CultureInfo.InvariantCulture);
        var file = NativeProcesses.GetFile(id);
        var version = ReadVersion(file);
        return new(item, NullIfEmpty(version?.FileDescription), NullIfEmpty(version?.CompanyName), file, NativeServices.GetNamesInside(id));
    }

    /// <inheritdoc />
    public IReadOnlyList<TaskItem> GetRunningDependents(TaskItem service)
    {
        ArgumentNullException.ThrowIfNull(service);

        // If they cannot be read, Windows itself refuses to stop a service that others need.
        return ReadRunningDependents(service.Id) ?? [];
    }

    /// <inheritdoc />
    public StopResult StopTask(TaskItem item, bool withDependents, TimeSpan patience)
    {
        ArgumentNullException.ThrowIfNull(item);
        try
        {
            return item.Kind == TaskKind.Process ? EndProcess(item, patience) : StopService(item, withDependents, patience);
        }
        catch (ServiceTimeoutException)
        {
            return new(item, StopOutcome.TimedOut);
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception)
        {
            var code = (exception as Win32Exception ?? exception.InnerException as Win32Exception)?.NativeErrorCode;
            return code switch
            {
                AccessDenied => new(item, StopOutcome.AccessDenied),
                ServiceDoesNotExist or ServiceNotActive => new(item, StopOutcome.NotFound),
                DependentServicesRunning => new(item, StopOutcome.HasDependents, string.Join(", ", GetRunningDependents(item).Select(static service => service.Name))),
                null when item.Kind == TaskKind.Process => new(item, Exists(item) ? StopOutcome.AccessDenied : StopOutcome.NotFound),
                _ => new(item, StopOutcome.Failed, (exception.InnerException ?? exception).Message)
            };
        }
    }

    /// <summary>Gives null if Windows does not allow to read them.</summary>
    private static List<TaskItem>? ReadRunningDependents(string service)
    {
        using var controller = new ServiceController(service);
        try
        {
            return ToItems(controller.DependentServices.Where(static dependent => dependent.Status != ServiceControllerStatus.Stopped));
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception)
        {
            return null;
        }
    }

    private static bool Exists(TaskItem item) => ReadProcesses().Exists(other => other.Id == item.Id && other.IsNamed(item.Name));

    private static List<TaskItem> ReadProcesses()
    {
        List<TaskItem> items = [];
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                if (TryRead(process) is { } item)
                    items.Add(item);
            }
        }

        return items;
    }

    private static TaskItem? TryRead(Process process)
    {
        try
        {
            var name = process.ProcessName;
            var isCritical = process.Id == Environment.ProcessId || CriticalTasks.Contains(TaskKind.Process, name) || NativeProcesses.IsCritical(process.Id);
            return new(TaskKind.Process, process.Id.ToString(CultureInfo.InvariantCulture), name, IsSuspended(process) ? TaskState.Suspended : TaskState.Running, process.WorkingSet64 / BytesPerMegabyte, isCritical, ReadStart(process));
        }
        catch (InvalidOperationException)
        {
            // It ended while the list was being read.
            return null;
        }
    }

    private static DateTime? ReadStart(Process process)
    {
        try
        {
            return process.StartTime;
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            // Without permission, .NET says that the process has ended, although it is still running.
            return null;
        }
    }

    private static bool IsSuspended(Process process)
    {
        var threads = process.Threads.Cast<ProcessThread>().ToList();
        return threads.Count > 0 && threads.TrueForAll(static thread => thread is { ThreadState: System.Diagnostics.ThreadState.Wait, WaitReason: ThreadWaitReason.Suspended });
    }

    private static List<TaskItem> ReadServices()
    {
        var controllers = ServiceController.GetServices();
        try
        {
            return ToItems(controllers);
        }
        finally
        {
            foreach (var controller in controllers)
                controller.Dispose();
        }
    }

    private static List<TaskItem> ToItems(IEnumerable<ServiceController> controllers) =>
        [.. controllers.Select(static controller => new TaskItem(TaskKind.Service, controller.ServiceName, controller.DisplayName, ToState(controller.Status), IsCritical: CriticalTasks.Contains(TaskKind.Service, controller.ServiceName)))];

    private static TaskState ToState(ServiceControllerStatus status) => status switch
    {
        ServiceControllerStatus.Running => TaskState.Running,
        ServiceControllerStatus.Stopped => TaskState.Stopped,
        ServiceControllerStatus.Paused => TaskState.Suspended,
        _ => TaskState.Changing
    };

    private static StopResult EndProcess(TaskItem item, TimeSpan patience)
    {
        Process process;
        try
        {
            process = Process.GetProcessById(int.Parse(item.Id, CultureInfo.InvariantCulture));
        }
        catch (ArgumentException)
        {
            return new(item, StopOutcome.NotFound);
        }

        using (process)
        {
            // Windows could have given the same number to another process since the list was read.
            if (!process.ProcessName.Equals(item.Name, StringComparison.OrdinalIgnoreCase) || (item.Started is not null && ReadStart(process) != item.Started))
                return new(item, StopOutcome.NotFound);
            if (process.Id == Environment.ProcessId || NativeProcesses.IsCritical(process.Id))
                return new(item, StopOutcome.Protected);
            process.Kill();
            return new(item, process.WaitForExit(patience) ? StopOutcome.Stopped : StopOutcome.TimedOut);
        }
    }

    private static StopResult StopService(TaskItem item, bool withDependents, TimeSpan patience)
    {
        var clock = Stopwatch.StartNew();
        using var service = new ServiceController(item.Id);
        if (service.Status == ServiceControllerStatus.Stopped)
            return new(item, StopOutcome.NotFound);

        // Windows gives the ones that need it in the order in which they have to be stopped.
        foreach (var dependent in withDependents ? service.DependentServices : [])
            StopAndWait(dependent, clock, patience);
        StopAndWait(service, clock, patience);
        return new(item, StopOutcome.Stopped);
    }

    private static void StopAndWait(ServiceController service, Stopwatch clock, TimeSpan patience)
    {
        if (service.Status == ServiceControllerStatus.Stopped)
            return;
        if (service.Status != ServiceControllerStatus.StopPending)
        {
            if (!service.CanStop)
                throw new InvalidOperationException(Local.T($"El servicio «{service.DisplayName}» no admite que lo detengan.", $"The service “{service.DisplayName}” does not accept to be stopped."));
            service.Stop(stopDependentServices: false);
        }

        var left = patience - clock.Elapsed;
        service.WaitForStatus(ServiceControllerStatus.Stopped, left > TimeSpan.Zero ? left : TimeSpan.Zero);
    }

    private static string? FindServiceFile(string service)
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\{service}");
            using var parameters = key?.OpenSubKey("Parameters");

            // Most services of Windows are a library inside of svchost.exe.
            var command = parameters?.GetValue("ServiceDll") as string ?? key?.GetValue("ServiceDll") as string ?? key?.GetValue("ImagePath") as string;
            return CommandPath.GetFile(command, Environment.GetFolderPath(Environment.SpecialFolder.Windows));
        }
        catch (Exception exception) when (exception is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return null;
        }
    }

    private static FileVersionInfo? ReadVersion(string? path)
    {
        try
        {
            return path is null ? null : FileVersionInfo.GetVersionInfo(path);
        }
        catch (Exception exception) when (exception is IOException or ArgumentException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string? NullIfEmpty(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
