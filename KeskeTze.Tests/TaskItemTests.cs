using KeskeTze.Core;

namespace KeskeTze.Tests;

public sealed class TaskItemTests
{
    [Theory]
    [InlineData("NOTE", true)]
    [InlineData("23", true)]
    [InlineData(" pad ", true)]
    [InlineData("notepad.exe", true)]
    [InlineData("", true)]
    [InlineData(null, true)]
    [InlineData("word", false)]
    public void ItIsFoundByNameOrNumber(string? text, bool expected) =>
        Assert.Equal(expected, FakeSystem.Process(1234, "notepad").Matches(text));

    [Theory]
    [InlineData("Notepad.EXE", true)]
    [InlineData(" notepad ", true)]
    [InlineData("note", false)]
    [InlineData("1234", false)]
    public void AProcessIsNamedWithOrWithoutItsExtension(string name, bool expected) =>
        Assert.Equal(expected, FakeSystem.Process(1234, "notepad").IsNamed(name));

    [Theory]
    [InlineData("spooler", true)]
    [InlineData("cola de impresión", true)]
    [InlineData("spooler.exe", false)]
    public void AServiceHasTwoNames(string name, bool expected) =>
        Assert.Equal(expected, FakeSystem.Service("Spooler", "Cola de impresión").IsNamed(name));

    [Fact]
    public void ANewProcessWithTheSameNumberIsAnotherTask()
    {
        var item = FakeSystem.Process(1234, "notepad");
        Assert.NotEqual(item.Key, (item with { Started = item.Started!.Value.AddSeconds(1) }).Key);
        Assert.Equal(item.Key, (item with { MemoryMB = 99 }).Key);
    }

    [Theory]
    [InlineData("smss")]
    [InlineData("CSRSS")]
    [InlineData("wininit.exe")]
    [InlineData("services")]
    [InlineData("lsass")]
    public void WhatWindowsNeedsIsCritical(string name) => Assert.True(CriticalTasks.Contains(TaskKind.Process, name));

    [Fact]
    public void ProcessesAndServicesHaveTheirOwnLists()
    {
        Assert.True(CriticalTasks.Contains(TaskKind.Service, "rpcss"));
        Assert.False(CriticalTasks.Contains(TaskKind.Process, "rpcss"));
        Assert.False(CriticalTasks.Contains(TaskKind.Service, "csrss"));
        Assert.False(CriticalTasks.Contains(TaskKind.Process, "notepad"));
    }
}
