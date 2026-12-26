using System.ComponentModel;
using System.Diagnostics;
using KeskeTze.Core;

namespace KeskeTze.CLI;

/// <summary>The console program: it only reads what the user asks for and shows the results.</summary>
/// <param name="system">The computer, or <see langword="null"/> if it is not Windows.</param>
/// <param name="settings">What the user chose in the window.</param>
/// <param name="input">Where the user types.</param>
/// <param name="output">Where the results go.</param>
/// <param name="error">Where the errors go.</param>
internal sealed class ConsoleApp(ISystemTasks? system, Settings settings, TextReader input, TextWriter output, TextWriter error)
{
    public const string SupportUrl = "https://github.com/croketworld/KeskeTze/issues/new";
    public const int Success = 0;
    public const int Failed = 1;
    public const int WrongUse = 2;

    /// <summary>Opens a web page. The tests change it.</summary>
    public Action<string> OpenPage { get; init; } = static address => Process.Start(new ProcessStartInfo(address) { UseShellExecute = true })?.Dispose();

    public async Task<int> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken = default)
    {
        CommandLine line;
        try
        {
            line = CommandLine.Parse(arguments);
        }
        catch (ArgumentException exception)
        {
            await error.WriteLineAsync($"Error: {exception.Message} {Local.T("Consulta --help.", "See --help.")}").ConfigureAwait(false);
            return WrongUse;
        }

        if (line.Command == Command.Menu)
            return await RunMenuAsync(line, cancellationToken).ConfigureAwait(false);
        return await RunCommandAsync(line, cancellationToken).ConfigureAwait(false);
    }

    private async Task<int> RunCommandAsync(CommandLine line, CancellationToken cancellationToken)
    {
        switch (line.Command)
        {
            case Command.Help:
                await output.WriteLineAsync(ConsoleTexts.Help).ConfigureAwait(false);
                return Success;
            case Command.Version:
                await output.WriteLineAsync($"KeskeTze {ConsoleTexts.Version}").ConfigureAwait(false);
                return Success;
            case Command.Support:
                await ShowSupportAsync().ConfigureAwait(false);
                return Success;
        }

        if (system is null)
        {
            await error.WriteLineAsync(Local.T("Error: solo funciona en Windows.", "Error: it only works on Windows.")).ConfigureAwait(false);
            return Failed;
        }

        var keeper = new TaskKeeper(system, new StopLog(line.LogPath ?? SettingsFile.DefaultLogPath));
        try
        {
            return await new TaskCommands(keeper, settings, input, output, error).RunAsync(line, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            await error.WriteLineAsync($"Error: {exception.Message}").ConfigureAwait(false);
            return Failed;
        }
    }

    private async Task<int> RunMenuAsync(CommandLine line, CancellationToken cancellationToken)
    {
        while (true)
        {
            await output.WriteLineAsync(ConsoleTexts.Menu).ConfigureAwait(false);
            var choice = await AskAsync("> ", cancellationToken).ConfigureAwait(false);

            // The end of the input also leaves the menu.
            if (choice is null or "0")
                return Success;

            // The language goes back when an async method ends, so it is changed here.
            if (choice == "8")
                Local.TryUse(Local.IsSpanish ? "en" : "es");
            else
                await RunChoiceAsync(line, choice, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task RunChoiceAsync(CommandLine line, string choice, CancellationToken cancellationToken)
    {
        switch (choice)
        {
            case "1" or "2":
                var search = await AskAsync(Local.T("Texto o número que buscas (Intro para todos): ", "Text or number to look for (Enter for all): "), cancellationToken).ConfigureAwait(false);
                await RunMenuCommandAsync(line, Command.List, choice == "1", search, cancellationToken).ConfigureAwait(false);
                break;
            case "3" or "4":
                await RunMenuCommandAsync(line, Command.Details, choice == "3", await AskTargetAsync(cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
                break;
            case "5" or "6":
                await RunMenuCommandAsync(line, Command.Stop, choice == "5", await AskTargetAsync(cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
                break;
            case "7":
                await output.WriteLineAsync(ConsoleTexts.Help).ConfigureAwait(false);
                break;
            case "9":
                await ShowSupportAsync().ConfigureAwait(false);
                break;
            default:
                await output.WriteLineAsync(Local.T("Elige un número del 0 al 9.", "Choose a number from 0 to 9.")).ConfigureAwait(false);
                break;
        }
    }

    private async Task RunMenuCommandAsync(CommandLine line, Command command, bool isProcess, string? text, CancellationToken cancellationToken)
    {
        if (command != Command.List && string.IsNullOrEmpty(text))
            return;
        var request = line.For(command, isProcess ? TaskKind.Process : TaskKind.Service, text);
        await RunCommandAsync(request, cancellationToken).ConfigureAwait(false);
    }

    private Task<string?> AskTargetAsync(CancellationToken cancellationToken) =>
        AskAsync(Local.T("Nombre o número (Intro para volver): ", "Name or number (Enter to go back): "), cancellationToken);

    private async Task<string?> AskAsync(string question, CancellationToken cancellationToken)
    {
        await output.WriteAsync(question).ConfigureAwait(false);
        return await input.ReadAnswerAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task ShowSupportAsync()
    {
        await output.WriteLineAsync(SupportUrl).ConfigureAwait(false);
        try
        {
            OpenPage(SupportUrl);
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or PlatformNotSupportedException)
        {
            // Without a browser, the address is already on the screen.
        }
    }
}
