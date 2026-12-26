using System.Text.Json;
using KeskeTze.CLI;
using KeskeTze.Core;

namespace KeskeTze.Tests;

public sealed class ConsoleAppTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();
    private readonly FakeSystem _system = FakeSystem.WithExamples();
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();
    private readonly List<string> _pages = [];

    private string Log => _folder.File("log.txt");

    public void Dispose()
    {
        _folder.Dispose();
        _output.Dispose();
        _error.Dispose();
    }

    private async Task<int> RunAsync(string input, params string[] arguments)
    {
        using var reader = new StringReader(input);
        var app = new ConsoleApp(_system, new Settings(["calc"]), reader, _output, _error) { OpenPage = _pages.Add };
        return await app.RunAsync(["--lang", "es", "--log", Log, .. arguments]);
    }

    [Fact]
    public async Task TheListHidesWhatWindowsNeedsAndMarksTheBlacklist()
    {
        Assert.Equal(0, await RunAsync("", "--list", "processes"));
        var text = _output.ToString();
        Assert.Contains("notepad", text, StringComparison.Ordinal);
        Assert.Contains("! 90 ", text, StringComparison.Ordinal);
        Assert.DoesNotContain("csrss", text, StringComparison.Ordinal);
        Assert.Contains("Total: 4", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AllShowsTheCriticalOnes()
    {
        Assert.Equal(0, await RunAsync("", "--list", "services", "--all", "--search", "procedimiento"));
        Assert.Contains("* RpcSs", _output.ToString(), StringComparison.Ordinal);
        Assert.Contains("Total: 1", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task JsonAndTheOutputFileHaveTheSame()
    {
        var file = _folder.File("list.json");
        Assert.Equal(0, await RunAsync("", "--list", "processes", "--search", "música", "--json", "--output", file));
        using var json = JsonDocument.Parse(await File.ReadAllTextAsync(file));
        Assert.Equal("Música", json.RootElement[0].GetProperty("name").GetString());
        Assert.Equal("Process", json.RootElement[0].GetProperty("kind").GetString());
        Assert.False(json.RootElement[0].TryGetProperty("key", out _));
        Assert.Equal(_output.ToString(), await File.ReadAllTextAsync(file));
    }

    [Fact]
    public async Task ItExplainsAProcessAndAService()
    {
        Assert.Equal(0, await RunAsync("", "--details", "notepad.exe"));
        Assert.Contains("Para qué sirve notepad", _output.ToString(), StringComparison.Ordinal);
        Assert.Equal(0, await RunAsync("", "--details", "Spooler", "--services"));
        Assert.Contains("Para qué sirve Cola de impresión", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ItEndsByNameAndByNumber()
    {
        Assert.Equal(0, await RunAsync("", "--stop", "calc", "--stop", "1234", "--stop", "90"));
        Assert.Equal(["90", "91", "1234"], _system.Stopped);
        Assert.Contains("notepad (1234): Proceso terminado", _output.ToString(), StringComparison.Ordinal);
        Assert.Equal(3, (await File.ReadAllLinesAsync(Log)).Length);
    }

    [Fact]
    public async Task AWrongNameLeavesEverythingAsItWas()
    {
        Assert.Equal(1, await RunAsync("", "--stop", "calc", "--stop", "nada"));
        Assert.Contains("no encuentro «nada»", _error.ToString(), StringComparison.Ordinal);
        Assert.Empty(_system.Stopped);
    }

    [Theory]
    [InlineData("s", 0, 4)]
    [InlineData("sí", 0, 4)]
    [InlineData("\uFEFFs", 0, 4)]
    [InlineData("n", 1, 0)]
    [InlineData("", 1, 0)]
    public async Task MoreThanThreeAskFirst(string answer, int code, int stopped)
    {
        Assert.Equal(code, await RunAsync(answer, "--stop", "calc", "--stop", "notepad", "--stop", "música"));
        Assert.Equal(stopped, _system.Stopped.Count);
    }

    [Fact]
    public async Task SilentNeverAsks()
    {
        string[] four = ["--silent", "--stop", "calc", "--stop", "notepad", "--stop", "música"];
        Assert.Equal(1, await RunAsync("s", four));
        Assert.Contains("--yes", _error.ToString(), StringComparison.Ordinal);
        Assert.Empty(_system.Stopped);
        Assert.Equal(0, await RunAsync("", [.. four, "--yes"]));
        Assert.Equal(4, _system.Stopped.Count);
        Assert.Empty(_output.ToString());
    }

    [Theory]
    [InlineData("s", 0, "Spooler")]
    [InlineData("n", 1, null)]
    public async Task AServiceThatOthersNeedAsksFirst(string answer, int code, string? stopped)
    {
        Assert.Equal(code, await RunAsync(answer, "--services", "--stop", "spooler"));
        Assert.Contains("También se detendrán: Fax", _output.ToString(), StringComparison.Ordinal);
        Assert.Equal(stopped, _system.Stopped.SingleOrDefault());
    }

    [Fact]
    public async Task SilentNeedsTheOptionForTheDependents()
    {
        Assert.Equal(1, await RunAsync("s", "--services", "--stop", "spooler", "--silent"));
        Assert.Empty(_system.Stopped);
        Assert.Equal(0, await RunAsync("", "--services", "--stop", "spooler", "--silent", "--with-dependents"));
        Assert.Equal(["Spooler"], _system.Stopped);
    }

    [Fact]
    public async Task ProblemsGoToTheErrorsWithTheirCode()
    {
        Assert.Equal(1, await RunAsync("", "--stop", "csrss"));
        Assert.Contains("Acción bloqueada: proceso vital", _error.ToString(), StringComparison.Ordinal);
        _system.IsElevated = false;
        Assert.Equal(1, await RunAsync("", "--stop", "notepad"));
        Assert.Contains("como administrador", _error.ToString(), StringComparison.Ordinal);
        _system.ReadError = new InvalidOperationException("roto");
        Assert.Equal(1, await RunAsync("", "--list", "processes"));
        Assert.Contains("Error: roto", _error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnOutputFileThatCannotBeWrittenIsAnError()
    {
        Assert.Equal(1, await RunAsync("", "--list", "processes", "--output", _folder.Path));
        Assert.StartsWith("Error: ", _error.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--nada")]
    [InlineData("--list")]
    [InlineData("--list", "todo")]
    [InlineData("--stop")]
    [InlineData("--stop", " ")]
    [InlineData("--stop", "--yes")]
    [InlineData("--silent")]
    [InlineData("--json")]
    [InlineData("--lang", "fr")]
    [InlineData("--list", "processes", "--stop", "calc")]
    [InlineData("--details", "calc", "--stop", "calc")]
    public async Task WrongUseStopsNothing(params string[] arguments)
    {
        Assert.Equal(2, await RunAsync("", arguments));
        Assert.Contains("--help", _error.ToString(), StringComparison.Ordinal);
        Assert.Empty(_system.Stopped);
    }

    [Fact]
    public async Task TheMenuDoesEverything()
    {
        var input = string.Join('\n', "\uFEFF1", "note", "2", "", "3", "calc", "4", "Fax", "5", "notepad", "6", "Fax", "5", "", "7", "9", "x", "8", "1", "note", "0");
        Assert.Equal(0, await RunAsync(input));
        var text = _output.ToString();
        Assert.Equal(["1234", "Fax"], _system.Stopped);
        Assert.Contains("Para qué sirve calc", text, StringComparison.Ordinal);
        Assert.Contains("Para qué sirve Fax", text, StringComparison.Ordinal);
        Assert.Contains("--with-dependents", text, StringComparison.Ordinal);
        Assert.Contains("Elige un número del 0 al 9.", text, StringComparison.Ordinal);
        Assert.Contains("1. See the processes", text, StringComparison.Ordinal);
        Assert.Equal([ConsoleApp.SupportUrl], _pages);
        Assert.Empty(_error.ToString());
    }

    [Fact]
    public async Task TheEndOfTheInputLeavesTheMenu() => Assert.Equal(0, await RunAsync("", "--menu"));

    [Fact]
    public async Task WithoutWindowsItOnlyHelps()
    {
        using var reader = new StringReader("");
        var app = new ConsoleApp(null, Settings.Default, reader, _output, _error);
        Assert.Equal(0, await app.RunAsync(["--lang", "en", "--help"]));
        Assert.Contains("USAGE", _output.ToString(), StringComparison.Ordinal);
        Assert.Equal(0, await app.RunAsync(["--version"]));
        Assert.Contains("KeskeTze 0.0.1", _output.ToString(), StringComparison.Ordinal);
        Assert.Equal(1, await app.RunAsync(["--lang", "en", "--list", "processes"]));
        Assert.Contains("only works on Windows", _error.ToString(), StringComparison.Ordinal);
    }
}
