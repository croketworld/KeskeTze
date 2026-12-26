using System.Globalization;
using KeskeTze.Core;
using KeskeTze.Tests;

namespace KeskeTze.Window.Tests;

/// <summary>Goes through the steps of the user guide. With KESKETZE_PICTURES it also saves its pictures.</summary>
public sealed partial class WindowTests
{
    [Theory]
    [InlineData("es")]
    [InlineData("en")]
    public void TheStepsOfTheGuideWork(string language)
    {
        // The window takes the way to write numbers from the thread that opens it.
        CultureInfo.CurrentCulture = new CultureInfo(language == "es" ? "es-ES" : "en-GB");
        FillLikeAComputer(language == "es");
        new SettingsFile(SettingsPath).Save(Settings.Default with { Language = language, Blacklist = [language == "es" ? "tostador" : "toaster"] });
        using var window = Open(ready: false);
        window.Until(() => Shown(window).Length > 10, "the processes");
        window.Read(() => window.Main.ClientSize = new Size(1080, 600));
        window.ClickCell("7312", "colSelected");
        window.Picture(window.Main, $"guia-procesos-{language}");

        window.ClickCell("7312", "colSelected");
        window.Press(window.Main, "chkHideCritical");
        window.Write(window.Main, "txtBuscar", "lsass");
        window.ClickCell("880", "colSelected");
        window.Press(window.Main, "btnKillSelected");
        WaitForStatus(window, language == "es" ? "Acción bloqueada: proceso vital" : "Action blocked: vital process");
        window.Picture(window.Main, $"guia-bloqueado-{language}");

        window.Write(window.Main, "txtBuscar", "");
        window.Press(window.Main, "chkHideCritical");
        window.Press(window.Main, "btnTabServicios");
        window.Until(() => Shown(window).Contains("Spooler"), "the services");
        window.Picture(window.Main, $"guia-servicios-{language}");

        var form = OpenSettings(window);
        window.Picture(form, $"guia-configuracion-{language}");
        window.Press(form, "btnCancel");
        window.Until(() => !Application.OpenForms.OfType<SettingsForm>().Any(), "the settings to close");
        Assert.Empty(_system.Stopped);
    }

    private void FillLikeAComputer(bool isSpanish)
    {
        _system.Items.Clear();
        _system.Items.AddRange(
        [
            FakeSystem.Process(4, "System", 0.1, isCritical: true),
            FakeSystem.Process(880, "lsass", 24.3, isCritical: true),
            FakeSystem.Process(5120, "explorer", 184.6),
            FakeSystem.Process(6044, "msedge", 212.9),
            FakeSystem.Process(6188, "msedge", 96.4),
            FakeSystem.Process(6204, "msedge", 41.7),
            FakeSystem.Process(7312, "notepad", 38.2),
            FakeSystem.Process(7404, "mspaint", 57.5),
            FakeSystem.Process(8016, "OneDrive", 88.1),
            FakeSystem.Process(8232, "SnippingTool", 44),
            FakeSystem.Process(8300, isSpanish ? "tostador" : "toaster", 12.8),
            FakeSystem.Process(8412, "Widgets", 63.9),
            FakeSystem.Process(9024, "WindowsTerminal", 71.2),
            FakeSystem.Service("RpcSs", isSpanish ? "Llamada a procedimiento remoto (RPC)" : "Remote Procedure Call (RPC)", isCritical: true),
            FakeSystem.Service("Spooler", isSpanish ? "Cola de impresión" : "Print Spooler"),
            FakeSystem.Service("Fax", "Fax", TaskState.Stopped),
            FakeSystem.Service("SysMain", "SysMain"),
            FakeSystem.Service("Themes", isSpanish ? "Temas" : "Themes"),
            FakeSystem.Service("WSearch", "Windows Search"),
            FakeSystem.Service("bthserv", isSpanish ? "Servicio de compatibilidad con Bluetooth" : "Bluetooth Support Service"),
            FakeSystem.Service("TabletInputService", isSpanish ? "Servicio de Panel de escritura a mano y teclado táctil" : "Touch Keyboard and Handwriting Panel Service", TaskState.Stopped)
        ]);
    }
}