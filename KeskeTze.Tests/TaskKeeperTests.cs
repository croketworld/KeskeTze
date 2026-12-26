using KeskeTze.Core;

namespace KeskeTze.Tests;

public sealed class TaskKeeperTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();
    private readonly FakeSystem _system = FakeSystem.WithExamples();
    private readonly TaskKeeper _keeper;

    public TaskKeeperTests() => _keeper = new(_system, new StopLog(Log, static () => new DateTime(2026, 12, 25, 10, 0, 0)));

    private string Log => _folder.File("stopped.log");

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void TheFilterHidesTheCriticalOnesAndSorts()
    {
        var processes = _system.Read(TaskKind.Process);
        Assert.Equal(["90", "91", "2000", "1234"], TaskKeeper.Filter(processes, null, hideCritical: true).Select(static item => item.Id));
        Assert.Equal(6, TaskKeeper.Filter(processes, " ", hideCritical: false).Count);
        Assert.Equal(["90", "91"], TaskKeeper.Filter(processes, "CALC", hideCritical: true).Select(static item => item.Id));
        Assert.Empty(TaskKeeper.Filter(processes, "csrss", hideCritical: true));
    }

    [Fact]
    public async Task ItEndsAProcessWaitsTenSecondsAndWritesItDown()
    {
        var results = await _keeper.StopAsync([_system.Get("1234")]);
        Assert.Equal(StopOutcome.Stopped, Assert.Single(results).Outcome);
        Assert.Equal(["1234"], _system.Stopped);
        Assert.Equal(TimeSpan.FromSeconds(10), _system.Patience);
        Assert.Equal("2026-12-25 10:00:00\tProcess\t1234\tnotepad\tStopped\t", Assert.Single(await File.ReadAllLinesAsync(Log)));
    }

    [Theory]
    [InlineData("500")]
    [InlineData("RpcSs")]
    public async Task WhatWindowsNeedsIsNeverStopped(string id)
    {
        // The mark is removed to check that the names are looked at again.
        var results = await _keeper.StopAsync([_system.Get(id) with { IsCritical = false }], withDependents: true);
        Assert.Equal(StopOutcome.Protected, results[0].Outcome);
        Assert.Empty(_system.Stopped);
        Assert.Contains("Protected", await File.ReadAllTextAsync(Log), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AMarkedTaskIsNeverStopped()
    {
        var results = await _keeper.StopAsync([_system.Get("1234") with { IsCritical = true }]);
        Assert.Equal(StopOutcome.Protected, results[0].Outcome);
        Assert.Empty(_system.Stopped);
    }

    [Theory]
    [InlineData("1234")]
    [InlineData("Fax")]
    public async Task WithoutPermissionNothingIsTried(string id)
    {
        _system.IsElevated = false;
        Assert.Equal(StopOutcome.NeedsElevation, (await _keeper.StopAsync([_system.Get(id)]))[0].Outcome);
        Assert.Empty(_system.Stopped);
    }

    [Fact]
    public async Task AServiceThatOthersNeedAsksFirst()
    {
        var spooler = _system.Get("Spooler");
        Assert.Equal(["Fax"], await _keeper.FindDependentsAsync([spooler]));
        var refused = (await _keeper.StopAsync([spooler]))[0];
        Assert.Equal((StopOutcome.HasDependents, "Fax"), (refused.Outcome, refused.Detail));
        Assert.Empty(_system.Stopped);
        Assert.Equal(StopOutcome.Stopped, (await _keeper.StopAsync([spooler], withDependents: true))[0].Outcome);
    }

    [Fact]
    public async Task AServiceGoesAfterTheChosenOnesThatNeedIt()
    {
        TaskItem[] both = [_system.Get("Spooler"), _system.Get("Fax")];
        Assert.Empty(await _keeper.FindDependentsAsync(both));
        Assert.All(await _keeper.StopAsync(both), static result => Assert.Equal(StopOutcome.Stopped, result.Outcome));
        Assert.Equal(["Fax", "Spooler"], _system.Stopped);
    }

    [Fact]
    public async Task AServiceThatACriticalOneNeedsIsNotStopped()
    {
        _system.Dependents["Spooler"] = ["RpcSs"];
        Assert.Equal(StopOutcome.Protected, (await _keeper.StopAsync([_system.Get("Spooler")], withDependents: true))[0].Outcome);
        Assert.Empty(_system.Stopped);
    }

    [Fact]
    public async Task OneFailureDoesNotStopTheRest()
    {
        _system.Outcomes["90"] = StopOutcome.AccessDenied;
        _system.Outcomes["91"] = StopOutcome.TimedOut;
        var results = await _keeper.StopAsync([_system.Get("90"), _system.Get("91"), _system.Get("1234")]);
        Assert.Equal([StopOutcome.AccessDenied, StopOutcome.TimedOut, StopOutcome.Stopped], results.Select(static result => result.Outcome));
        Assert.Equal(3, (await File.ReadAllLinesAsync(Log)).Length);
    }

    [Fact]
    public async Task FiveHundredGoOneByOneAndCanBeCancelled()
    {
        var items = Enumerable.Range(10_000, 500).Select(static id => FakeSystem.Process(id, "copy")).ToList();
        _system.Items.AddRange(items);
        using var stop = new CancellationTokenSource();
        var calls = 0;
        _system.BeforeStop = () =>
        {
            if (++calls == 200)
                stop.Cancel();
        };
        var results = await _keeper.StopAsync(items, cancellationToken: stop.Token);
        Assert.Equal(500, results.Count);
        Assert.Equal(200, results.Count(static result => result.Outcome == StopOutcome.Stopped));
        Assert.Equal(300, results.Count(static result => result.Outcome == StopOutcome.Cancelled));
        Assert.Equal(200, _system.Stopped.Count);
    }

    [Fact]
    public async Task ALogThatCannotBeWrittenIsTold()
    {
        var keeper = new TaskKeeper(_system, new StopLog(_folder.Path));
        Assert.Equal(StopOutcome.Stopped, (await keeper.StopAsync([_system.Get("1234")]))[0].Outcome);
        Assert.NotNull(keeper.LogProblem);
    }

    [Fact]
    public async Task ABigLogStartsAgainAndKeepsTheOldOne()
    {
        await File.WriteAllTextAsync(Log, new string('x', (1024 * 1024) + 1));
        await _keeper.StopAsync([_system.Get("1234")]);
        Assert.Single(await File.ReadAllLinesAsync(Log));
        Assert.True(File.Exists(Log + ".1"));
    }
}
