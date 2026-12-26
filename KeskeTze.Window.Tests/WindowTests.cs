using KeskeTze.Core;
using KeskeTze.Tests;

namespace KeskeTze.Window.Tests;

/// <summary>Uses every control of the window as a person would, with a computer that only exists in the tests.</summary>
public sealed partial class WindowTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();
    private readonly FakeSystem _system = FakeSystem.WithExamples();
    private readonly List<string> _pages = [];

    private Action<string>? _openPage;

    private string SettingsPath => _folder.File("settings.json");

    public void Dispose() => _folder.Dispose();

    private WindowDriver Open(bool ready = true, string log = "log.txt")
    {
        var window = new WindowDriver(() =>
        {
            var file = new SettingsFile(SettingsPath);
            var settings = file.Load();
            Local.TryUse(settings.Language ?? "es");
            return new MainForm(new TaskKeeper(_system, new StopLog(_folder.File(log))), file, settings) { OpenPage = _openPage ?? _pages.Add };
        });
        if (ready)
            WaitForStatus(window, "Listo.");
        return window;
    }

    private static string Text(WindowDriver window, string name) => window.Read(() => WindowDriver.Find<Control>(window.Main, name).Text);

    private static void WaitForStatus(WindowDriver window, string text)
    {
        try
        {
            window.Until(() => Text(window, "lblStatusMessage").Contains(text, StringComparison.Ordinal), text);
        }
        catch (TimeoutException exception)
        {
            throw new TimeoutException($"{exception.Message} The window says: {Text(window, "lblStatusMessage")} {Text(window, "lblSelectionInfo")}", exception);
        }
    }

    private static string[] Shown(WindowDriver window) => window.Read(() =>
        WindowDriver.Find<TaskGrid>(window.Main, "gridMonitor").Rows.Cast<DataGridViewRow>().Select(static row => ((TaskItem)row.Tag!).Id).ToArray());

    private static SettingsForm OpenSettings(WindowDriver window)
    {
        window.Press(window.Main, "btnConfig");
        SettingsForm? form = null;
        window.Until(() => (form = Application.OpenForms.OfType<SettingsForm>().FirstOrDefault(static form => form.Visible)) is not null, "the settings");
        return form!;
    }

    [Fact]
    public void TheSearchFiltersWhileTyping()
    {
        using var window = Open();
        Assert.Equal(["90", "91", "2000", "1234"], Shown(window));
        window.Picture(window.Main, "procesos-es");
        window.Write(window.Main, "txtBuscar", "CALC");
        Assert.Equal(["90", "91"], Shown(window));
        window.Write(window.Main, "txtBuscar", "123");
        Assert.Equal(["1234"], Shown(window));
        window.Write(window.Main, "txtBuscar", "zzz");
        Assert.Empty(Shown(window));
        window.Write(window.Main, "txtBuscar", "");
        window.Press(window.Main, "chkHideCritical");
        Assert.Equal(6, Shown(window).Length);
    }

    [Fact]
    public void ATickedProcessIsEnded()
    {
        using var window = Open();
        window.ClickCell("1234", "colSelected");
        Assert.Equal("Elementos seleccionados: 1", Text(window, "lblSelectionInfo"));
        window.Press(window.Main, "btnKillSelected");
        WaitForStatus(window, "Proceso terminado (notepad).");
        Assert.Equal(["1234"], _system.Stopped);
        Assert.Equal(["90", "91", "2000"], Shown(window));
        Assert.Equal("Elementos seleccionados: 0", Text(window, "lblSelectionInfo"));
    }

    [Fact]
    public void NothingHappensWithoutTicks()
    {
        using var window = Open();
        window.Press(window.Main, "btnKillSelected");
        WaitForStatus(window, "Marca antes");
        Assert.Empty(_system.Stopped);
    }

    [Fact]
    public void MoreThanThreeAskFirst()
    {
        using var window = Open();
        foreach (var id in new[] { "90", "91", "2000", "1234" })
            window.ClickCell(id, "colSelected");
        window.Press(window.Main, "btnKillSelected");
        Assert.Contains("notepad (1234)", window.Answer(DialogResult.No), StringComparison.Ordinal);
        Assert.Empty(_system.Stopped);
        window.Press(window.Main, "btnKillSelected");
        window.Answer(DialogResult.Yes);
        WaitForStatus(window, "Terminados: 4 de 4.");
        Assert.Equal(4, _system.Stopped.Count);
    }

    [Fact]
    public void WhatTheFilterHidesIsNamedBeforeEndingIt()
    {
        using var window = Open();
        window.ClickCell("1234", "colSelected");
        window.Write(window.Main, "txtBuscar", "calc");
        Assert.Contains("(1 sin mostrar)", Text(window, "lblSelectionInfo"), StringComparison.Ordinal);
        window.Press(window.Main, "btnKillSelected");
        Assert.Contains("notepad (1234)", window.Answer(DialogResult.No), StringComparison.Ordinal);
        Assert.Empty(_system.Stopped);
    }

    [Fact]
    public void AVitalProcessIsBlockedInRed()
    {
        using var window = Open();
        window.Press(window.Main, "chkHideCritical");
        window.ClickCell("500", "colSelected");
        window.Press(window.Main, "btnKillSelected");
        WaitForStatus(window, "Acción bloqueada: proceso vital");
        Assert.Equal(ColorTranslator.FromHtml("#D32F2F").ToArgb(), window.Read(() => WindowDriver.Find<Label>(window.Main, "lblStatusMessage").ForeColor.ToArgb()));
        Assert.Empty(_system.Stopped);
        window.Picture(window.Main, "bloqueado-es");
    }

    [Fact]
    public void TheServicesHaveTheirSectionAndWarnOfTheOthers()
    {
        using var window = Open();
        window.Press(window.Main, "btnTabServicios");
        WaitForStatus(window, "Listo.");
        Assert.Equal(["Spooler", "Fax", "Themes"], Shown(window));
        Assert.False(window.Read(() => WindowDriver.Find<TaskGrid>(window.Main, "gridMonitor").Columns["colMemory"]!.Visible));
        window.Picture(window.Main, "servicios-es");
        window.ClickCell("Spooler", "colSelected");
        window.Press(window.Main, "btnKillSelected");
        Assert.Contains("Fax", window.Answer(DialogResult.Yes), StringComparison.Ordinal);
        WaitForStatus(window, "Servicio detenido (Cola de impresión).");
        window.Press(window.Main, "btnTabProcesos");
        window.Until(() => Shown(window).Contains("1234"), "the processes");
    }

    [Fact]
    public void ADoubleClickAndEnterExplain()
    {
        using var window = Open();
        window.ClickCell("1234", "colName", twice: true);
        Assert.Contains("Para qué sirve notepad", window.Answer(DialogResult.OK), StringComparison.Ordinal);
        window.Type(window.Main, "gridMonitor", Keys.Enter);
        Assert.Contains("Para qué sirve", window.Answer(DialogResult.OK), StringComparison.Ordinal);
        Assert.Empty(_system.Stopped);
    }

    [Fact]
    public void TheKeysWork()
    {
        using var window = Open();
        window.Type(window.Main, "gridMonitor", Keys.Space);
        Assert.Equal("Elementos seleccionados: 1", Text(window, "lblSelectionInfo"));
        Assert.True(window.Read(() => WindowDriver.Find<Label>(window.Main, "lblSelectionInfo") is var label && label.Height < label.Font.Height * 2), "The number of ticks does not fit in a line.");

        // In the search box, the key only deletes text.
        window.Type(window.Main, "txtBuscar", Keys.Delete);
        Assert.Empty(_system.Stopped);
        window.Type(window.Main, "gridMonitor", Keys.Delete);
        window.Until(() => _system.Stopped.Count == 1, "the end of the process");
        WaitForStatus(window, "Proceso terminado");

        _system.Items.Add(FakeSystem.Process(77, "nuevo"));
        window.Type(window.Main, "gridMonitor", Keys.F5);
        window.Until(() => Shown(window).Contains("77"), "the new process");
    }

    [Fact]
    public void ATitleSortsByNumberAndTheOrderStays()
    {
        using var window = Open();
        window.ClickTitle("colId");
        Assert.Equal(["90", "91", "1234", "2000"], Shown(window));
        window.Press(window.Main, "btnRefresh");
        WaitForStatus(window, "Listo.");
        Assert.Equal(["90", "91", "1234", "2000"], Shown(window));
    }

    [Fact]
    public void TheTitleOfTheBoxesTicksOnlyWhatIsShown()
    {
        using var window = Open();
        window.Write(window.Main, "txtBuscar", "calc");
        window.ClickTitle("colSelected");
        Assert.Equal("Elementos seleccionados: 2", Text(window, "lblSelectionInfo"));
        window.ClickTitle("colSelected");
        Assert.Equal("Elementos seleccionados: 0", Text(window, "lblSelectionInfo"));
    }

    [Fact]
    public void ALongWorkDoesNotFreezeAndCanBeCancelled()
    {
        _system.Items.AddRange(Enumerable.Range(10_000, 500).Select(static id => FakeSystem.Process(id, "copia")));
        _system.Delay = TimeSpan.FromMilliseconds(20);
        using var window = Open();
        window.Write(window.Main, "txtBuscar", "copia");
        window.ClickTitle("colSelected");
        Assert.Equal("Elementos seleccionados: 500", Text(window, "lblSelectionInfo"));
        window.Press(window.Main, "btnKillSelected");
        Assert.Contains("y 485 más", window.Answer(DialogResult.Yes), StringComparison.Ordinal);
        WaitForStatus(window, "de 500...");
        Assert.Equal("Cancelar", Text(window, "btnKillSelected"));
        window.Press(window.Main, "btnKillSelected");
        WaitForStatus(window, "Cancelado");
        Assert.InRange(_system.Stopped.Count, 1, 499);
    }

    [Fact]
    public void TheSettingsAreKept()
    {
        using (var window = Open())
        {
            var form = OpenSettings(window);
            window.Picture(form, "configuracion-es");
            window.Write(form, "txtBlacklist", $"calc{Environment.NewLine}CALC");
            window.Choose(form, "comboTheme", "Oscuro");
            window.Choose(form, "comboLanguage", "English");
            window.Press(form, "btnSupport");
            window.Until(() => _pages.Count == 1, "the page");
            window.Press(form, "btnAccept");
            WaitForStatus(window, "Settings saved.");
            Assert.Equal("End Selection", Text(window, "btnKillSelected"));
            window.Picture(window.Main, "procesos-en");
        }

        var saved = new SettingsFile(SettingsPath).Load();
        Assert.Equal(["calc"], saved.Blacklist);
        Assert.Equal((ThemeChoice.Dark, "en"), (saved.Theme, saved.Language));
        Assert.EndsWith("/KeskeTze/issues/new", _pages[0], StringComparison.Ordinal);
    }

    [Fact]
    public void CancelledSettingsChangeNothing()
    {
        using var window = Open();
        var form = OpenSettings(window);
        window.Write(form, "txtBlacklist", "calc");
        window.Press(form, "btnCancel");
        window.Until(() => !Application.OpenForms.OfType<SettingsForm>().Any(), "the settings to close");
        Assert.False(File.Exists(SettingsPath));
    }

    [Fact]
    public void WithoutPermissionItOnlyShows()
    {
        _system.IsElevated = false;
        using var window = Open(ready: false);
        WaitForStatus(window, "solo puedes mirar");
        window.ClickCell("1234", "colSelected");
        window.Press(window.Main, "btnKillSelected");
        WaitForStatus(window, "como administrador");
        Assert.Empty(_system.Stopped);
    }

    [Fact]
    public void ABrokenSettingsFileIsTold()
    {
        File.WriteAllText(SettingsPath, "{");
        using var window = Open(ready: false);
        WaitForStatus(window, "No se puede leer la configuración");
        Assert.True(File.Exists(SettingsPath + ".broken"));
    }

    [Fact]
    public void AnErrorWhileReadingIsTold()
    {
        _system.ReadError = new InvalidOperationException("roto");
        using var window = Open(ready: false);
        WaitForStatus(window, "Error: roto");
        _system.ReadError = null;
        window.Press(window.Main, "btnRefresh");
        WaitForStatus(window, "Listo.");
    }

    [Fact]
    public void TheTabKeyGoesInTheAgreedOrder()
    {
        using var window = Open();
        string[] order = ["txtBuscar", "btnRefresh", "gridMonitor", "btnKillSelected"];
        var visited = window.Read(() =>
        {
            List<string> names = [];
            Control current = WindowDriver.Find<Control>(window.Main, order[0]);
            for (var index = 0; index < order.Length; index++)
            {
                names.Add(current.Name);
                current = window.Main.GetNextControl(current, forward: true)!;
                while (!current.TabStop || !current.CanSelect)
                    current = window.Main.GetNextControl(current, forward: true)!;
            }

            return names;
        });
        Assert.Equal(order, visited);
    }
}
