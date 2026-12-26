namespace KeskeTze.Core;

/// <summary>Texts that the window and the console share.</summary>
public static class Texts
{
    /// <summary>Gives the name of a state.</summary>
    /// <param name="state">State.</param>
    /// <returns>The text.</returns>
    public static string Of(TaskState state) => state switch
    {
        TaskState.Running => Local.T("En marcha", "Running"),
        TaskState.Stopped => Local.T("Parado", "Stopped"),
        TaskState.Suspended => Local.T("Suspendido", "Suspended"),
        _ => Local.T("Cambiando", "Changing")
    };

    /// <summary>Tells how one attempt ended.</summary>
    /// <param name="result">Attempt.</param>
    /// <returns>The text.</returns>
    public static string Of(StopResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var isService = result.Item.Kind == TaskKind.Service;
        return result.Outcome switch
        {
            StopOutcome.Stopped => isService ? Local.T("Servicio detenido", "Service stopped") : Local.T("Proceso terminado", "Process ended"),
            StopOutcome.Protected => isService ? Local.T("Acción bloqueada: servicio vital", "Action blocked: vital service") : Local.T("Acción bloqueada: proceso vital", "Action blocked: vital process"),
            StopOutcome.NotFound => Local.T("Ya no estaba en marcha", "It was no longer running"),
            StopOutcome.AccessDenied => Local.T("Error: Acceso denegado", "Error: Access denied"),
            StopOutcome.NeedsElevation => Local.T("Error: hay que abrir el programa como administrador", "Error: the program must be opened as administrator"),
            StopOutcome.HasDependents => Local.T($"No se ha detenido: lo necesitan {result.Detail}", $"Not stopped: it is needed by {result.Detail}"),
            StopOutcome.TimedOut => Local.T("Error: sigue en marcha después de 10 segundos", "Error: it is still running after 10 seconds"),
            StopOutcome.Cancelled => Local.T("Cancelado", "Cancelled"),
            _ => $"Error: {result.Detail}"
        };
    }

    /// <summary>Tells how several attempts ended.</summary>
    /// <param name="results">Attempts.</param>
    /// <returns>The text.</returns>
    public static string Summary(IReadOnlyList<StopResult> results)
    {
        ArgumentNullException.ThrowIfNull(results);
        if (results.Count == 1)
            return $"{Of(results[0])} ({results[0].Item.Name}).";
        var stopped = results.Count(static result => result.Outcome == StopOutcome.Stopped);
        var text = Local.T($"Terminados: {stopped} de {results.Count}.", $"Ended: {stopped} of {results.Count}.");
        return results.FirstOrDefault(static result => result.Outcome != StopOutcome.Stopped) is { } other ? $"{text} {other.Item.Name}: {Of(other)}." : text;
    }

    /// <summary>Tells what is known about a task.</summary>
    /// <param name="details">What is known.</param>
    /// <returns>Several lines.</returns>
    public static string Of(TaskDetails details)
    {
        ArgumentNullException.ThrowIfNull(details);
        var item = details.Item;
        var unknown = Local.T("No se sabe", "Not known");
        List<string> lines =
        [
            $"{item.Name} ({item.Id})",
            string.Empty,
            details.Description ?? Local.T("Su autor no explica para qué sirve.", "Its author does not explain what it is for."),
            string.Empty,
            $"{Local.T("Estado", "State")}: {Of(item.State)}",
            $"{Local.T("Fabricante", "Made by")}: {details.Company ?? unknown}",
            $"{Local.T("Archivo", "File")}: {details.Path ?? unknown}"
        ];
        if (item.MemoryMB is { } memory)
            lines.Add($"{Local.T("Memoria", "Memory")}: {memory:N1} MB");
        if (item.Started is { } started)
            lines.Add($"{Local.T("En marcha desde", "Running since")}: {started:g}");
        if (details.Services is not { Count: 0 })
            lines.Add($"{(item.Kind == TaskKind.Service ? Local.T("Lo necesitan", "Needed by") : Local.T("Servicios que contiene", "Services inside"))}: {(details.Services is null ? unknown : string.Join(", ", details.Services))}");
        if (item.IsCritical)
            lines.AddRange([string.Empty, Local.T("Windows lo necesita: no se puede terminar desde aquí.", "Windows needs it: it cannot be ended from here.")]);
        return string.Join(Environment.NewLine, lines);
    }
}
