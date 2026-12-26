using System.Diagnostics;
using System.Globalization;
using System.Runtime.Versioning;
using KeskeTze.Core;

namespace KeskeTze.Tests;

/// <summary>Reads the real computer. It only ends processes that the test itself has started.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsTasksTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);
    private readonly WindowsTasks _windows = new();

    private static Process StartPing() =>
        Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "ping.exe"), "-n 60 127.0.0.1") { CreateNoWindow = true, RedirectStandardOutput = true })!;

    private TaskItem Find(Process process) =>
        _windows.Read(TaskKind.Process).Single(item => item.Id == process.Id.ToString(CultureInfo.InvariantCulture));

    [OnlyOnWindowsFact]
    public void ItReadsTheProcesses()
    {
        var items = _windows.Read(TaskKind.Process);
        Assert.True(items.Single(static item => item.Id == "4").IsCritical);
        Assert.True(items.Count >= System.Diagnostics.Process.GetProcesses().Length * 9 / 10, "Processes are missing.");
        Assert.Contains(items, static item => item.Name == "csrss" && item.IsCritical);
        var own = items.Single(static item => item.Id == Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
        Assert.True(own.IsCritical, "The program must not end itself.");
        Assert.True(own.MemoryMB > 1);
        Assert.Equal(TaskState.Running, own.State);
        Assert.NotNull(own.Started);
    }

    [OnlyOnWindowsFact]
    public void ItReadsAndExplainsTheServices()
    {
        var items = _windows.Read(TaskKind.Service);
        var rpc = items.Single(static item => item.Id.Equals("RpcSs", StringComparison.OrdinalIgnoreCase));
        Assert.Equal((TaskState.Running, true), (rpc.State, rpc.IsCritical));
        var details = _windows.Describe(rpc);
        Assert.False(string.IsNullOrWhiteSpace(details.Description));
        Assert.EndsWith("rpcss.dll", details.Path, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Microsoft", details.Company, StringComparison.Ordinal);
        Assert.True(details.Services is not { Count: 0 }, "Many services need it, although Windows can refuse to say which.");
    }

    [OnlyOnWindowsFact]
    public void ItEndsAProcessAndExplainsItBefore()
    {
        using var ping = StartPing();
        try
        {
            var item = Find(ping);
            var details = _windows.Describe(item);
            Assert.EndsWith("ping.exe", details.Path, StringComparison.OrdinalIgnoreCase);
            Assert.False(string.IsNullOrWhiteSpace(details.Description));
            Assert.Equal(StopOutcome.Stopped, _windows.StopTask(item, false, Patience).Outcome);
            Assert.True(ping.HasExited);
            Assert.Equal(StopOutcome.NotFound, _windows.StopTask(item, false, Patience).Outcome);
        }
        finally
        {
            ping.Kill();
        }
    }

    [OnlyOnWindowsFact]
    public void ANumberThatNowBelongsToAnotherProcessIsNotEnded()
    {
        using var ping = StartPing();
        try
        {
            var item = Find(ping);
            Assert.Equal(StopOutcome.NotFound, _windows.StopTask(item with { Started = item.Started!.Value.AddMinutes(-5) }, false, Patience).Outcome);
            Assert.Equal(StopOutcome.NotFound, _windows.StopTask(item with { Name = "other" }, false, Patience).Outcome);
            Assert.False(ping.HasExited);
        }
        finally
        {
            ping.Kill();
        }
    }

    [OnlyOnWindowsFact]
    public void AServiceThatDoesNotExistIsNotFound()
    {
        var item = new TaskItem(TaskKind.Service, "KeskeTzeNoExiste", "x", TaskState.Running);
        Assert.Empty(_windows.GetRunningDependents(item));
        Assert.Null(_windows.Describe(item).Description);
        Assert.Equal(StopOutcome.NotFound, _windows.StopTask(item, false, Patience).Outcome);
    }

    [DisposableWindowsFact]
    public void ItStopsARealService()
    {
        var item = _windows.Read(TaskKind.Service).First(static item => item is { State: TaskState.Running, IsCritical: false, Id: "Themes" or "Spooler" or "WSearch" or "SysMain" });
        Assert.Equal(StopOutcome.Stopped, _windows.StopTask(item, false, Patience).Outcome);
        Assert.Equal(TaskState.Stopped, _windows.Read(TaskKind.Service).Single(other => other.Id == item.Id).State);
        Assert.Equal(StopOutcome.NotFound, _windows.StopTask(item, false, Patience).Outcome);
    }
}
