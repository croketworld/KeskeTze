using System.Diagnostics;
using System.Globalization;
using System.ServiceProcess;
using KeskeTze.Core;
using KeskeTze.Tests;
using TimeoutException = System.TimeoutException;

namespace KeskeTze.Window.Tests;

/// <summary>The real program with the real processes, services, mouse and browser. Only in a Windows that is thrown away.</summary>
public sealed class RealWindowsTests : IDisposable
{
    private const string Page = "https://github.com/croketworld/KeskeTze/issues/new";
    private const string TaskName = "KeskeTzeTest";

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    private WindowDriver Open()
    {
        var window = new WindowDriver(() =>
        {
            Local.TryUse("es");
            return new MainForm(new TaskKeeper(new WindowsTasks(), new StopLog(_folder.File("log.txt"))), new SettingsFile(_folder.File("settings.json")), Settings.Default with { Language = "es" });
        });
        WaitForStatus(window, "Listo.");
        return window;
    }

    private static void WaitForStatus(WindowDriver window, string text)
    {
        string Status() => window.Read(() => WindowDriver.Find<Control>(window.Main, "lblStatusMessage").Text);
        try
        {
            window.Until(() => Status().Contains(text, StringComparison.Ordinal), text);
        }
        catch (TimeoutException exception)
        {
            throw new TimeoutException($"{exception.Message} The window says: {Status()}", exception);
        }
    }

    private static void Run(string program, string arguments)
    {
        using var process = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, program), arguments) { CreateNoWindow = true })!;
        process.WaitForExit();
        Assert.True(process.ExitCode == 0, $"{program} {arguments}: {process.ExitCode}");
    }

    private static int[] SystemPings() => [.. Process.GetProcessesByName("ping").Where(static process => process.SessionId == 0).Select(static process => process.Id)];

    [DisposableWindowsFact]
    public void AProcessOfTheSystemIsEnded()
    {
        var before = SystemPings();
        Run("schtasks.exe", $"/create /f /tn {TaskName} /sc once /st 00:00 /ru SYSTEM /tr \"ping.exe -n 600 127.0.0.1\"");
        try
        {
            Run("schtasks.exe", $"/run /tn {TaskName}");
            var id = 0;
            Assert.True(SpinWait.SpinUntil(() => (id = SystemPings().Except(before).FirstOrDefault()) != 0, 20_000), "The process of the system did not start.");

            using var window = Open();
            var name = id.ToString(CultureInfo.InvariantCulture);
            window.Write(window.Main, "txtBuscar", name);
            window.ClickCell(name, "colSelected");
            RealProgram.Picture("real-proceso");
            window.Press(window.Main, "btnKillSelected");
            WaitForStatus(window, "Proceso terminado (");
            Assert.DoesNotContain(id, SystemPings());
        }
        finally
        {
            Run("schtasks.exe", $"/delete /f /tn {TaskName}");
        }
    }

    [DisposableWindowsFact]
    public void AServiceIsStopped()
    {
        using var service = new ServiceController("Themes");
        if (service.Status == ServiceControllerStatus.Stopped)
            service.Start();
        service.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20));

        using var window = Open();
        window.Press(window.Main, "btnTabServicios");
        window.Until(() => window.Read(() => WindowDriver.Find<TaskGrid>(window.Main, "gridMonitor").Rows.Count > 20), "the services");
        window.ClickCell("Themes", "colSelected");
        RealProgram.Picture("real-servicio");
        window.Press(window.Main, "btnKillSelected");
        WaitForStatus(window, "Servicio detenido");
        service.Refresh();
        Assert.Equal(ServiceControllerStatus.Stopped, service.Status);
    }

    [DisposableWindowsFact]
    public void AServiceThatDoesNotAcceptItIsLeftAlone()
    {
        // If others need it, the window asks about them before.
        var windows = new WindowsTasks();
        var item = windows.Read(TaskKind.Service).First(item => item is { State: TaskState.Running, IsCritical: false } && !CanStop(item.Id) && windows.GetRunningDependents(item).Count == 0);
        using var window = Open();
        window.Press(window.Main, "btnTabServicios");
        window.Until(() => window.Read(() => WindowDriver.Find<TaskGrid>(window.Main, "gridMonitor").Rows.Count > 20), "the services");
        window.ClickCell(item.Id, "colSelected");
        window.Press(window.Main, "btnKillSelected");
        WaitForStatus(window, "no admite que lo detengan");
        using var service = new ServiceController(item.Id);
        Assert.Equal(ServiceControllerStatus.Running, service.Status);
    }

    private static bool CanStop(string id)
    {
        using var service = new ServiceController(id);
        return service.CanStop;
    }

    [DisposableWindowsFact]
    public void ReportingAProblemOpensTheBrowser()
    {
        using var window = Open();
        window.Press(window.Main, "btnConfig");
        SettingsForm? form = null;
        window.Until(() => (form = Application.OpenForms.OfType<SettingsForm>().FirstOrDefault(static form => form.Visible)) is not null, "the settings");
        RealBrowser.AssertOpens(Page, () => window.Press(form!, "btnSupport"), static () => RealProgram.Picture("real-navegador"));
        window.Press(form!, "btnCancel");
    }

    [DisposableWindowsFact]
    public void TheProgramAsksForPermissionAndShowsTheTasks()
    {
        Assert.Contains("requireAdministrator", File.ReadAllText(RealProgram.FilePath), StringComparison.Ordinal);
        using var program = new RealProgram();
        program.Find("Listo.", "Ready.");
        RealProgram.Picture("real-100");
    }

    [DisposableWindowsFact]
    public void EverythingFitsAt150()
    {
        using var scale = new ScreenScale(150);
        using var program = new RealProgram();
        program.Find("Listo.", "Ready.");
        RealProgram.Picture("real-150");
        Assert.Equal(144, program.Dpi);
        AssertInside(program.Place, program.Controls);

        var button = program.Find("Terminar Selecci", "End Selection").Place;
        Assert.InRange(button.Height, 58, 62);
        RealProgram.Click(program.Find("Servicios de Windows", "Windows &Services").Place);
        program.Find("Listo.", "Ready.");
        RealProgram.Picture("real-150-servicios");

        RealProgram.Click(program.Find("Configuración...", "Se&ttings...").Place);
        var (place, controls) = program.Dialog();
        RealProgram.Picture("real-150-configuracion");
        Assert.True(place.Width >= 480 * 3 / 2, $"The settings are not larger: {place}");
        AssertInside(place, controls);
        RealProgram.Click(controls.Single(static control => control.Text is "Cancelar" or "Cancel").Place);
    }

    private static void AssertInside(Rectangle window, IReadOnlyList<(string Text, Rectangle Place)> controls) =>
        Assert.All(controls, control => Assert.True(window.Contains(control.Place), $"{control.Text} is outside: {control.Place} in {window}"));
}