using System.Diagnostics;

namespace KeskeTze.Tests;

/// <summary>The real console program with the real browser.</summary>
public sealed class RealConsoleTests
{
    private const string Page = "https://github.com/croketworld/KeskeTze/issues/new";

    [DisposableWindowsFact]
    public void SupportOpensTheBrowser() => RealBrowser.AssertOpens(Page, static () => Run("--support", string.Empty));

    [DisposableWindowsFact]
    public void TheMenuOpensTheBrowser() => RealBrowser.AssertOpens(Page, static () => Run(string.Empty, $"9{Environment.NewLine}0{Environment.NewLine}"));

    private static void Run(string arguments, string answers)
    {
        var start = new ProcessStartInfo("dotnet", $"\"{Path.Combine(AppContext.BaseDirectory, "KeskeTze.CLI.dll")}\" {arguments}") { CreateNoWindow = true, RedirectStandardInput = true };
        using var process = Process.Start(start)!;
        process.StandardInput.Write(answers);
        process.StandardInput.Close();
        Assert.True(process.WaitForExit(30_000), "The console program did not end.");
        Assert.Equal(0, process.ExitCode);
    }
}