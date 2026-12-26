using KeskeTze.Core;

namespace KeskeTze.CLI;

/// <summary>The arguments of the console program, already checked.</summary>
internal sealed record CommandLine
{
    public Command Command { get; private set; }

    public TaskKind Kind { get; init; }

    /// <summary>Gets the names or identifiers to explain or to stop.</summary>
    public IReadOnlyList<string> Targets { get; init; } = [];

    public string? Search { get; init; }

    public bool ShowCritical { get; init; }

    public bool Json { get; init; }

    public bool Yes { get; init; }

    public bool WithDependents { get; init; }

    public bool Silent { get; init; }

    public string? OutputPath { get; init; }

    public string? LogPath { get; init; }

    /// <summary>Reads the arguments. The language is changed at once, so that the errors use it.</summary>
    /// <exception cref="ArgumentException">An argument is wrong.</exception>
    public static CommandLine Parse(IReadOnlyList<string> arguments)
    {
        var line = new CommandLine();
        for (var index = 0; index < arguments.Count; index++)
            line = line.With(arguments, ref index);

        if (line.Silent && line.Command != Command.Stop)
            throw new ArgumentException(Local.T("--silent necesita --stop.", "--silent needs --stop."));
        if (line.Json && line.Command != Command.List)
            throw new ArgumentException(Local.T("--json necesita --list.", "--json needs --list."));
        return line;
    }

    /// <summary>Makes the request of a choice of the menu, with the rest of the options as they are.</summary>
    public CommandLine For(Command command, TaskKind kind, string? text) => this with
    {
        Command = command,
        Kind = kind,
        Search = command == Command.List ? text : null,
        Targets = command == Command.List || text is null ? [] : [text]
    };

    private CommandLine With(IReadOnlyList<string> arguments, ref int index) => arguments[index] switch
    {
        "--menu" => Choose(Command.Menu),
        "-h" or "--help" => Choose(Command.Help),
        "--version" => Choose(Command.Version),
        "--support" => Choose(Command.Support),
        "--list" => Choose(Command.List) with { Kind = ReadKind(ValueAfter(arguments, ref index)) },
        "--details" => Choose(Command.Details) with { Targets = [.. Targets, ValueAfter(arguments, ref index)] },
        "--stop" => Choose(Command.Stop) with { Targets = [.. Targets, ValueAfter(arguments, ref index)] },
        "--services" => this with { Kind = TaskKind.Service },
        "--search" => this with { Search = ValueAfter(arguments, ref index) },
        "--all" => this with { ShowCritical = true },
        "--json" => this with { Json = true },
        "--yes" => this with { Yes = true },
        "--with-dependents" => this with { WithDependents = true },
        "--silent" => this with { Silent = true },
        "--output" => this with { OutputPath = ValueAfter(arguments, ref index) },
        "--log" => this with { LogPath = ValueAfter(arguments, ref index) },
        "--lang" => UseLanguage(ValueAfter(arguments, ref index)),
        var other => throw new ArgumentException(Local.T($"No conozco «{other}».", $"I do not know “{other}”."))
    };

    private CommandLine Choose(Command command)
    {
        // Two different orders at once could stop something that the user only wanted to see.
        if (Command != Command.Menu && Command != command)
            throw new ArgumentException(Local.T("Pide una sola cosa cada vez.", "Ask for only one thing at a time."));
        return this with { Command = command };
    }

    private CommandLine UseLanguage(string language) => Local.TryUse(language)
        ? this
        : throw new ArgumentException(Local.T($"No hay textos en «{language}». Usa es o en.", $"There are no texts in “{language}”. Use es or en."));

    private static TaskKind ReadKind(string text) => text switch
    {
        "processes" => TaskKind.Process,
        "services" => TaskKind.Service,
        _ => throw new ArgumentException(Local.T($"No puedo listar «{text}». Usa processes o services.", $"I cannot list “{text}”. Use processes or services."))
    };

    private static string ValueAfter(IReadOnlyList<string> arguments, ref int index)
    {
        var name = arguments[index];
        index++;
        return index < arguments.Count && !arguments[index].StartsWith("--", StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(arguments[index])
            ? arguments[index].Trim()
            : throw new ArgumentException(Local.T($"Falta el valor de {name}.", $"The value of {name} is missing."));
    }
}
