using System.ComponentModel;
using KeskeTze.Core;
using KeskeTze.Tests;

namespace KeskeTze.Window.Tests;

/// <summary>What happens at the limits: odd texts, keys, sizes and things that go wrong.</summary>
public sealed partial class WindowTests
{
    /// <summary>White over the blue that Windows uses for what is chosen gives a little less than 4.5.</summary>
    private const double WindowsSelection = 4.4;

    private static readonly string[] MainControls = ["btnTabProcesos", "btnTabServicios", "btnConfig", "txtBuscar", "btnRefresh", "gridMonitor", "btnKillSelected", "chkHideCritical", "lblSelectionInfo", "lblStatusMessage"];

    [Theory]
    [InlineData("MÚSICA", "2000")]
    [InlineData("  notepad.exe  ", "1234")]
    [InlineData("200", "2000")]
    public void TheSearchUnderstandsOtherWaysToWrite(string text, string expected)
    {
        using var window = Open();
        window.Write(window.Main, "txtBuscar", text);
        Assert.Equal([expected], Shown(window));
    }

    [Fact]
    public void ControlAndFGoesToTheSearchAndChoosesItsText()
    {
        using var window = Open();
        window.Write(window.Main, "txtBuscar", "calc");
        window.TypeWithControl(window.Main, "gridMonitor", Keys.F);
        Assert.Equal((true, "calc"), window.Read(() => WindowDriver.Find<TextBox>(window.Main, "txtBuscar") is var box ? (box.Focused, box.SelectedText) : default));
    }

    [Fact]
    public void TheLettersWithAltWork()
    {
        using var window = Open();
        window.TypeWithAlt(window.Main, "gridMonitor", 's');
        window.Until(() => Shown(window).Contains("Spooler"), "the services");
        window.TypeWithAlt(window.Main, "gridMonitor", 'p');
        window.Until(() => Shown(window).Contains("1234"), "the processes");
        window.TypeWithAlt(window.Main, "gridMonitor", 'o');
        window.Until(() => Shown(window).Contains("500"), "the critical ones");
        window.TypeWithAlt(window.Main, "gridMonitor", 'o');
        window.Until(() => !Shown(window).Contains("500"), "the critical ones to hide");
    }

    [Fact]
    public void ARefreshKeepsTicksAndOrder()
    {
        using var window = Open();
        window.ClickTitle("colId");
        window.ClickCell("1234", "colSelected");
        window.ClickCell("91", "colSelected");
        _system.Items.RemoveAll(static item => item.Id == "91");
        _system.Items.Add(FakeSystem.Process(100, "nuevo"));
        window.Press(window.Main, "btnRefresh");
        window.Until(() => Shown(window).Contains("100"), "the new process");
        Assert.Equal(["90", "100", "1234", "2000"], Shown(window));
        Assert.Equal("Elementos seleccionados: 1", Text(window, "lblSelectionInfo"));
    }

    [Theory]
    [InlineData(StopOutcome.AccessDenied, "Error: Acceso denegado (notepad).", true)]
    [InlineData(StopOutcome.TimedOut, "sigue en marcha después de 10 segundos", true)]
    [InlineData(StopOutcome.Failed, "Error: motivo", true)]
    [InlineData(StopOutcome.NotFound, "Ya no estaba en marcha (notepad).", false)]
    public void WhatCannotBeEndedIsTold(StopOutcome outcome, string text, bool isError)
    {
        _system.Outcomes["1234"] = outcome;
        using var window = Open();
        var normal = window.Read(() => WindowDriver.Find<Label>(window.Main, "lblStatusMessage").ForeColor);
        window.ClickCell("1234", "colSelected");
        window.Press(window.Main, "btnKillSelected");
        WaitForStatus(window, text);
        Assert.Equal(isError, window.Read(() => WindowDriver.Find<Label>(window.Main, "lblStatusMessage").ForeColor) != normal);
    }

    [Fact]
    public void TheBlacklistIsShownInRedAtOnce()
    {
        using var window = Open();
        var form = OpenSettings(window);
        window.Write(form, "txtBlacklist", $" calc.exe {Environment.NewLine}{Environment.NewLine}CALC{Environment.NewLine}no-existe");
        window.Press(form, "btnAccept");
        WaitForStatus(window, "Configuración guardada.");
        var red = window.Read(() => WindowDriver.Find<TaskGrid>(window.Main, "gridMonitor").Rows.Cast<DataGridViewRow>()
            .Where(static row => row.DefaultCellStyle.BackColor == Color.Firebrick).Select(static row => ((TaskItem)row.Tag!).Id).ToArray());
        Assert.Equal(["90", "91"], red);
        window.Picture(window.Main, "lista-negra-es");
    }

    [Fact]
    public void SettingsThatCannotBeSavedAreTold()
    {
        Directory.CreateDirectory(SettingsPath);
        using var window = Open(ready: false);
        var form = OpenSettings(window);
        window.Press(form, "btnAccept");
        WaitForStatus(window, "No se puede guardar la configuración");
    }

    [Fact]
    public void ALogThatCannotBeWrittenIsTold()
    {
        Directory.CreateDirectory(_folder.File("carpeta"));
        using var window = Open(log: "carpeta");
        window.ClickCell("1234", "colSelected");
        window.Press(window.Main, "btnKillSelected");
        WaitForStatus(window, "No se puede escribir el registro");
        Assert.Equal(["1234"], _system.Stopped);
    }

    [Fact]
    public void WithoutABrowserTheAddressIsShown()
    {
        _openPage = static _ => throw new Win32Exception(2);
        using var window = Open();
        var form = OpenSettings(window);
        window.Press(form, "btnSupport");
        Assert.Contains("/KeskeTze/issues/new", window.Answer(DialogResult.OK), StringComparison.Ordinal);
    }

    [Fact]
    public void ClosingStopsTheWork()
    {
        _system.Items.AddRange(Enumerable.Range(10_000, 500).Select(static id => FakeSystem.Process(id, "copia")));
        _system.Delay = TimeSpan.FromMilliseconds(20);
        using var window = Open();
        window.Write(window.Main, "txtBuscar", "copia");
        window.ClickTitle("colSelected");
        window.Press(window.Main, "btnKillSelected");
        window.Answer(DialogResult.Yes);
        WaitForStatus(window, "de 500...");
        window.Main.BeginInvoke(window.Main.Close);
        window.WaitForExit();
        var stopped = _system.Stopped.Count;
        Thread.Sleep(300);
        Assert.InRange(_system.Stopped.Count, 1, 499);
        Assert.InRange(_system.Stopped.Count - stopped, 0, 1);
    }

    [Fact]
    public void FiveHundredAreEnded()
    {
        _system.Items.AddRange(Enumerable.Range(10_000, 500).Select(static id => FakeSystem.Process(id, "copia")));
        using var window = Open();
        window.Write(window.Main, "txtBuscar", "copia");
        window.ClickTitle("colSelected");
        window.Press(window.Main, "btnKillSelected");
        window.Answer(DialogResult.Yes);
        WaitForStatus(window, "Terminados: 500 de 500.");
        Assert.Empty(Shown(window));
    }

    [Fact]
    public void TheButtonWithTheFocusIsMarked()
    {
        using var window = Open();
        foreach (var name in new[] { "btnRefresh", "btnKillSelected", "btnTabProcesos", "btnTabServicios", "btnConfig" })
        {
            var sizes = window.Read(() =>
            {
                var button = WindowDriver.Find<Button>(window.Main, name);
                WindowDriver.Find<Control>(window.Main, "txtBuscar").Focus();
                var before = button.FlatAppearance.BorderSize;
                button.Focus();
                return (before, button.FlatAppearance.BorderSize);
            });
            Assert.Equal((1, 3), sizes);
        }
    }

    [Theory]
    [InlineData(SystemColorMode.Classic)]
    [InlineData(SystemColorMode.Dark)]
    public void TheTextsAreReadableInEveryColour(SystemColorMode mode)
    {
        Application.SetColorMode(mode);
        try
        {
            using var window = Open();
            window.ClickCell("1234", "colSelected");
            window.Picture(window.Main, $"colores-{mode}");
            window.Read(() =>
            {
                Assert.All(MainControls.Where(static name => name != "gridMonitor").Select(name => WindowDriver.Find<Control>(window.Main, name)), static control => AssertReadable(control.Name, control.ForeColor, control.BackColor));
                var style = WindowDriver.Find<TaskGrid>(window.Main, "gridMonitor").Rows[0].Cells["colName"].InheritedStyle;
                AssertReadable("the rows", style.ForeColor, style.BackColor);
                AssertReadable("the chosen row", style.SelectionForeColor, style.SelectionBackColor, WindowsSelection);
                var sections = (InUse: WindowDriver.Find<Button>(window.Main, "btnTabProcesos").BackColor, Other: WindowDriver.Find<Button>(window.Main, "btnTabServicios").BackColor);
                Assert.True(Contrast(sections.InUse, sections.Other) >= 1.5, $"The section in use looks like the other: {sections}");
                return true;
            });
        }
        finally
        {
            Application.SetColorMode(SystemColorMode.Classic);
        }
    }

    /// <summary>The contrast that WCAG asks for in normal text.</summary>
    private static void AssertReadable(string name, Color text, Color back, double minimum = 4.5)
    {
        var contrast = Contrast(text, back);
        Assert.True(contrast >= minimum, $"{name}: contrast {contrast:N1}, {text} on {back}");
    }

    private static double Contrast(Color one, Color other) =>
        (Math.Max(Luminance(one), Luminance(other)) + 0.05) / (Math.Min(Luminance(one), Luminance(other)) + 0.05);

    private static double Luminance(Color colour)
    {
        static double Linear(byte value) => value / 255.0 is var part && part <= 0.04045 ? part / 12.92 : Math.Pow((part + 0.055) / 1.055, 2.4);
        return (0.2126 * Linear(colour.R)) + (0.7152 * Linear(colour.G)) + (0.0722 * Linear(colour.B));
    }

    [Fact]
    public void ItOpensInsideTheScreen()
    {
        using var window = Open(ready: false);
        window.Read(() =>
        {
            Assert.True(Screen.FromControl(window.Main).WorkingArea.Contains(window.Main.Bounds), $"The window is at {window.Main.Bounds}");
            return true;
        });
    }

    [Theory]
    [InlineData("es", false)]
    [InlineData("en", false)]
    [InlineData("es", true)]
    public void EverythingFits(string language, bool maximized)
    {
        new SettingsFile(SettingsPath).Save(Settings.Default with { Language = language });
        using var window = Open(ready: false);
        window.Until(() => Shown(window).Length == 4, "the processes");
        window.Read(() =>
        {
            window.Main.Size = window.Main.MinimumSize;
            window.Main.WindowState = maximized ? FormWindowState.Maximized : FormWindowState.Normal;
            return true;
        });
        window.Picture(window.Main, maximized ? "maximizada" : $"minima-{language}");
        window.Read(() =>
        {
            var places = MainControls.Select(name => WindowDriver.Find<Control>(window.Main, name)).Select(control => (control.Name, control.PreferredSize, Place: window.Main.RectangleToClient(control.RectangleToScreen(control.ClientRectangle)))).ToList();
            foreach (var (name, _, place) in places)
            {
                Assert.True(window.Main.ClientRectangle.Contains(place), $"{name} is outside: {place}");
                Assert.All(places.Where(other => other.Name != name), other => Assert.False(other.Place.IntersectsWith(place), $"{name} covers {other.Name}"));
            }

            Assert.All(places.Where(static item => item.Name.StartsWith("btn", StringComparison.Ordinal)), static item => Assert.True(item.PreferredSize.Width <= item.Place.Width + 8, $"The text of {item.Name} is cut"));
            return true;
        });
    }
}