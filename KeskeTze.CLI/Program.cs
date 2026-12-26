using System.Text;
using KeskeTze.CLI;
using KeskeTze.Core;

Console.OutputEncoding = Encoding.UTF8;
using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    // The task that is being stopped is finished and written down. The rest are left alone.
    e.Cancel = !stop.IsCancellationRequested;
    stop.Cancel();
};
var settings = new SettingsFile(SettingsFile.DefaultPath).Load();
Local.TryUse(settings.Language);
var system = OperatingSystem.IsWindows() ? new WindowsTasks() : null;
try
{
    return await new ConsoleApp(system, settings, Console.In, Console.Out, Console.Error).RunAsync(args, stop.Token).ConfigureAwait(false);
}
catch (OperationCanceledException)
{
    return 1;
}
