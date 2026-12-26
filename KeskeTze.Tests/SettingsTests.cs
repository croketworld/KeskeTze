using KeskeTze.Core;

namespace KeskeTze.Tests;

public sealed class SettingsTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    private string File => _folder.File(Path.Combine("new", "settings.json"));

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void WithoutAFileItGivesTheFirstOnes()
    {
        var file = new SettingsFile(File);
        Assert.Same(Settings.Default, file.Load());
        Assert.Null(file.Problem);
    }

    [Fact]
    public void WhatIsSavedIsReadAgain()
    {
        var file = new SettingsFile(File);
        file.Save(new([" notepad ", "", "Fax", "NOTEPAD"], ThemeChoice.Dark, "en"));
        var read = file.Load();
        Assert.Equal(["Fax", "notepad"], read.Blacklist);
        Assert.Equal((ThemeChoice.Dark, "en"), (read.Theme, read.Language));
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(File)!));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("")]
    [InlineData("""{"Theme":"Pink"}""")]
    public void ABrokenFileIsKeptAndTold(string text)
    {
        var path = _folder.File("settings.json");
        System.IO.File.WriteAllText(path, text);
        var file = new SettingsFile(path);
        Assert.Same(Settings.Default, file.Load());
        Assert.NotNull(file.Problem);
        Assert.Equal(text, System.IO.File.ReadAllText(path + ".broken"));
    }

    [Fact]
    public void MissingAndImpossibleValuesAreReplaced()
    {
        var path = _folder.File("settings.json");
        System.IO.File.WriteAllText(path, """{"Blacklist":[null,"Fax"],"Theme":7}""");
        var read = new SettingsFile(path).Load();
        Assert.Equal(["Fax"], read.Blacklist);
        Assert.Equal(ThemeChoice.System, read.Theme);
        System.IO.File.WriteAllText(path, "{}");
        Assert.Empty(new SettingsFile(path).Load().Blacklist);
    }

    [Fact]
    public void TheBlacklistFindsOnlyWhatRunsAndCanBeStopped()
    {
        var settings = new Settings(["calc.exe", "csrss", "Themes", "cola de impresión"]);
        Assert.Equal(["90", "91", "Spooler"], settings.FindUnwanted(FakeSystem.WithExamples().Items).Select(static item => item.Id));
    }
}
