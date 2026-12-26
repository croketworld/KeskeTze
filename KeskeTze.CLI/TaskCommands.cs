using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using KeskeTze.Core;

namespace KeskeTze.CLI;

/// <summary>Shows, explains and stops tasks from the console.</summary>
internal sealed class TaskCommands(TaskKeeper keeper, Settings settings, TextReader input, TextWriter output, TextWriter error)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<int> RunAsync(CommandLine line, CancellationToken cancellationToken)
    {
        var items = await keeper.ReadAsync(line.Kind).ConfigureAwait(false);
        if (line.Command == Command.List)
        {
            var shown = TaskKeeper.Filter(items, line.Search, !line.ShowCritical);
            await ShowAsync(line, line.Json ? JsonSerializer.Serialize(shown, JsonOptions) : MakeTable(line.Kind, shown)).ConfigureAwait(false);
            return ConsoleApp.Success;
        }

        // Every name is looked for before anything is stopped: a wrong one leaves everything as it was.
        List<TaskItem> chosen = [];
        foreach (var target in line.Targets)
        {
            var found = items.Where(item => item.Id == target || item.IsNamed(target)).ToList();
            if (found.Count == 0)
            {
                await error.WriteLineAsync(Local.T($"Error: no encuentro «{target}».", $"Error: I cannot find “{target}”.")).ConfigureAwait(false);
                return ConsoleApp.Failed;
            }

            chosen.AddRange(found);
        }

        chosen = [.. chosen.DistinctBy(static item => item.Key)];
        return line.Command == Command.Details
            ? await ExplainAsync(line, chosen).ConfigureAwait(false)
            : await StopAsync(line, chosen, cancellationToken).ConfigureAwait(false);
    }

    private string MakeTable(TaskKind kind, IReadOnlyList<TaskItem> items)
    {
        var isProcess = kind == TaskKind.Process;
        var idTitle = isProcess ? "PID" : Local.T("Servicio", "Service");
        var width = Math.Max(idTitle.Length, items.Select(static item => item.Id.Length).DefaultIfEmpty().Max());
        var stateWidth = Enum.GetValues<TaskState>().Max(static state => Texts.Of(state).Length);
        var text = new StringBuilder();
        text.AppendLine(CultureInfo.CurrentCulture, $"  {idTitle.PadRight(width)}  {Local.T("Estado", "State").PadRight(stateWidth)}  {(isProcess ? $"{"MB",9}  " : string.Empty)}{Local.T("Nombre", "Name")}");
        var unwanted = settings.FindUnwanted(items).Select(static item => item.Key).ToHashSet();
        foreach (var item in items)
        {
            var mark = item.IsCritical ? '*' : unwanted.Contains(item.Key) ? '!' : ' ';
            var memory = isProcess ? $"{item.MemoryMB ?? 0,9:N1}  " : string.Empty;
            text.AppendLine(CultureInfo.CurrentCulture, $"{mark} {item.Id.PadRight(width)}  {Texts.Of(item.State).PadRight(stateWidth)}  {memory}{item.Name}");
        }

        text.Append(Local.T($"Total: {items.Count}", $"Total: {items.Count}"));
        if (items.Any(static item => item.IsCritical))
            text.AppendLine().Append(Local.T("* Windows lo necesita: no se puede terminar.", "* Windows needs it: it cannot be ended."));
        if (unwanted.Count > 0)
            text.AppendLine().Append(Local.T("! Está en tu lista negra.", "! It is in your blacklist."));
        return text.ToString();
    }

    private async Task<int> ExplainAsync(CommandLine line, IReadOnlyList<TaskItem> chosen)
    {
        List<string> texts = [];
        foreach (var item in chosen)
            texts.Add(Texts.Of(await keeper.DescribeAsync(item).ConfigureAwait(false)));
        await ShowAsync(line, string.Join($"{Environment.NewLine}{Environment.NewLine}", texts)).ConfigureAwait(false);
        return ConsoleApp.Success;
    }

    private async Task<int> StopAsync(CommandLine line, IReadOnlyList<TaskItem> chosen, CancellationToken cancellationToken)
    {
        if (!await IsAgreedAsync(line, chosen, cancellationToken).ConfigureAwait(false))
        {
            await error.WriteLineAsync(Local.T("No se ha terminado nada.", "Nothing was ended.")).ConfigureAwait(false);
            return ConsoleApp.Failed;
        }

        var withDependents = line.WithDependents;
        var dependents = withDependents || !keeper.IsElevated ? [] : await keeper.FindDependentsAsync(chosen).ConfigureAwait(false);
        if (dependents.Count > 0 && !line.Silent)
            withDependents = await AskAsync(Local.T($"También se detendrán: {string.Join(", ", dependents)}. ¿Seguir?", $"These will stop too: {string.Join(", ", dependents)}. Go on?"), cancellationToken).ConfigureAwait(false);

        var results = await keeper.StopAsync(chosen, withDependents, cancellationToken: cancellationToken).ConfigureAwait(false);
        await ReportAsync(line, results).ConfigureAwait(false);
        return results.All(static result => result.Outcome is StopOutcome.Stopped or StopOutcome.NotFound) ? ConsoleApp.Success : ConsoleApp.Failed;
    }

    private async Task<bool> IsAgreedAsync(CommandLine line, IReadOnlyList<TaskItem> chosen, CancellationToken cancellationToken)
    {
        if (line.Yes || chosen.Count <= TaskKeeper.MaximumWithoutAsking)
            return true;
        if (line.Silent)
        {
            await error.WriteLineAsync(Local.T($"Error: son {chosen.Count}. Añade --yes para terminarlos sin preguntar.", $"Error: there are {chosen.Count}. Add --yes to end them without asking.")).ConfigureAwait(false);
            return false;
        }

        var names = string.Join(", ", chosen.Select(static item => $"{item.Name} ({item.Id})"));
        return await AskAsync(Local.T($"Vas a terminar {chosen.Count}: {names}. ¿Seguir?", $"You are going to end {chosen.Count}: {names}. Go on?"), cancellationToken).ConfigureAwait(false);
    }

    private async Task ReportAsync(CommandLine line, IReadOnlyList<StopResult> results)
    {
        foreach (var result in results)
        {
            var isFine = result.Outcome is StopOutcome.Stopped or StopOutcome.NotFound;
            if (!isFine || !line.Silent)
                await (isFine ? output : error).WriteLineAsync(Describe(result)).ConfigureAwait(false);
        }

        if (keeper.LogProblem is { } problem)
            await error.WriteLineAsync(Local.T("No se puede escribir el registro: ", "The log cannot be written: ") + problem).ConfigureAwait(false);
        await SaveAsync(line, string.Join(Environment.NewLine, results.Select(Describe))).ConfigureAwait(false);
    }

    private static string Describe(StopResult result) => $"{result.Item.Name} ({result.Item.Id}): {Texts.Of(result)}";

    private async Task ShowAsync(CommandLine line, string text)
    {
        await output.WriteLineAsync(text).ConfigureAwait(false);
        await SaveAsync(line, text).ConfigureAwait(false);
    }

    private static Task SaveAsync(CommandLine line, string text) =>
        line.OutputPath is null ? Task.CompletedTask : File.WriteAllTextAsync(line.OutputPath, text + Environment.NewLine, CancellationToken.None);

    private async Task<bool> AskAsync(string question, CancellationToken cancellationToken)
    {
        await output.WriteAsync($"{question} {Local.T("(s/n)", "(y/n)")} ").ConfigureAwait(false);
        var answer = (await input.ReadAnswerAsync(cancellationToken).ConfigureAwait(false))?.ToUpperInvariant();
        return answer is "S" or "SÍ" or "SI" or "Y" or "YES";
    }
}
