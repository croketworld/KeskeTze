using System.Collections.Concurrent;
using KeskeTze.Core;

namespace KeskeTze.Tests;

/// <summary>A computer that only exists in the tests. Nothing real is ever stopped.</summary>
internal sealed class FakeSystem : ISystemTasks
{
    private readonly ConcurrentQueue<string> _stopped = new();

    public List<TaskItem> Items { get; } = [];

    /// <summary>Gets, for each service, the short names of the ones that need it.</summary>
    public Dictionary<string, string[]> Dependents { get; } = [];

    /// <summary>Gets how the attempt with each identifier ends. The rest are stopped.</summary>
    public Dictionary<string, StopOutcome> Outcomes { get; } = [];

    public bool IsElevated { get; set; } = true;

    public Exception? ReadError { get; set; }

    public TimeSpan Delay { get; set; }

    public Action? BeforeStop { get; set; }

    public TimeSpan Patience { get; private set; }

    public IReadOnlyList<string> Stopped => [.. _stopped];

    public static FakeSystem WithExamples()
    {
        var system = new FakeSystem();
        system.Items.AddRange(
        [
            Process(4, "System", isCritical: true),
            Process(500, "csrss", isCritical: true),
            Process(1234, "notepad", 12.5),
            Process(90, "calc", 30),
            Process(91, "calc", 31),
            Process(2000, "Música", 5),
            Service("Spooler", "Cola de impresión"),
            Service("Fax", "Fax"),
            Service("RpcSs", "Llamada a procedimiento remoto", isCritical: true),
            Service("Themes", "Temas", TaskState.Stopped)
        ]);
        system.Dependents["Spooler"] = ["Fax"];
        return system;
    }

    public static TaskItem Process(int id, string name, double memory = 1, bool isCritical = false) =>
        new(TaskKind.Process, $"{id}", name, TaskState.Running, memory, isCritical, new DateTime(2026, 1, 2, 3, 4, 5));

    public static TaskItem Service(string id, string name, TaskState state = TaskState.Running, bool isCritical = false) =>
        new(TaskKind.Service, id, name, state, IsCritical: isCritical);

    public TaskItem Get(string id) => Items.Single(item => item.Id == id);

    public IReadOnlyList<TaskItem> Read(TaskKind kind) => ReadError is null ? [.. Items.Where(item => item.Kind == kind)] : throw ReadError;

    public TaskDetails Describe(TaskItem item) => new(item, $"Para qué sirve {item.Name}", "CroketWorld", @"C:\app.exe", []);

    public IReadOnlyList<TaskItem> GetRunningDependents(TaskItem service) =>
        Dependents.TryGetValue(service.Id, out var ids) ? [.. Items.Where(item => ids.Contains(item.Id) && item.State != TaskState.Stopped)] : [];

    public StopResult StopTask(TaskItem item, bool withDependents, TimeSpan patience)
    {
        BeforeStop?.Invoke();
        Thread.Sleep(Delay);
        Patience = patience;
        if (item.Kind == TaskKind.Service && !withDependents && GetRunningDependents(item).Count > 0)
            return new(item, StopOutcome.HasDependents, "Windows");
        _stopped.Enqueue(item.Id);
        var outcome = Outcomes.GetValueOrDefault(item.Id, StopOutcome.Stopped);
        if (outcome == StopOutcome.Stopped)
            Items.RemoveAll(other => other.Key == item.Key);
        return new(item, outcome, outcome == StopOutcome.Failed ? "motivo" : null);
    }
}
