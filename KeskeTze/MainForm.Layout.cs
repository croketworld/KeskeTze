using System.Diagnostics.CodeAnalysis;
using KeskeTze.Core;

namespace KeskeTze;

/// <summary>The controls of the window and where they are.</summary>
[SuppressMessage("Reliability", "CA2213", Justification = "The form's control hierarchy disposes these child controls.")]
internal sealed partial class MainForm
{
    private static readonly Color HeaderColour = ColorTranslator.FromHtml("#2D2D30");
    private static readonly Color DangerColour = ColorTranslator.FromHtml("#D32F2F");
    private static readonly Color StatusColour = ColorTranslator.FromHtml("#EFEFEF");

    private const int SearchWidth = 500;

    private readonly Font _titleFont = new("Segoe UI", 14F, FontStyle.Bold);
    private readonly Label _title = new() { Name = "lblAppTitle", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.White };
    private readonly Button _processes = new Button { Name = "btnTabProcesos", Dock = DockStyle.Top, Height = 40, TabIndex = 6 }.WithFocusMark();
    private readonly Button _services = new Button { Name = "btnTabServicios", Dock = DockStyle.Top, Height = 40, TabIndex = 7 }.WithFocusMark();
    private readonly Button _config = new Button { Name = "btnConfig", Dock = DockStyle.Bottom, Height = 40, TabIndex = 8 }.WithFocusMark();
    private readonly TextBox _search = new() { Name = "txtBuscar", Width = SearchWidth, Anchor = AnchorStyles.Left, TabIndex = 0 };
    private readonly Button _refresh = new Button { Name = "btnRefresh", Size = new Size(120, 40), MinimumSize = new Size(120, 40), TabIndex = 1 }.WithFocusMark();
    private readonly TaskGrid _grid = new() { Name = "gridMonitor", Dock = DockStyle.Fill, TabIndex = 2 };
    private readonly Button _kill = new Button { Name = "btnKillSelected", Size = new Size(168, 40), TabIndex = 3, BackColor = DangerColour, ForeColor = Color.White }.WithFocusMark();
    private readonly CheckBox _hideCritical = new() { Name = "chkHideCritical", AutoSize = true, Checked = true, Anchor = AnchorStyles.Left, TabIndex = 4 };
    private readonly Label _selection = new() { Name = "lblSelectionInfo", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(40, 3, 3, 3) };
    private readonly Label _status = new() { Name = "lblStatusMessage", Dock = DockStyle.Fill, Height = 32, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Margin = Padding.Empty };

    /// <summary>Gets the colour of the section in use. In dark, the one of the header would look like the other button.</summary>
    private static Color SectionColour => Application.IsDarkModeEnabled ? SystemColors.Highlight : HeaderColour;

    private static Color NormalStatusColour => Application.IsDarkModeEnabled ? Color.White : Color.Black;

    private static Color ErrorStatusColour => Application.IsDarkModeEnabled ? Color.LightCoral : DangerColour;

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _titleFont.Dispose();
            _stopping?.Dispose();
        }

        base.Dispose(disposing);
    }

    [SuppressMessage("Reliability", "CA2000", Justification = "The parent controls own and dispose the panels.")]
    private void BuildLayout()
    {
        // Until the end, so that the scale of the screen also reaches the controls.
        SuspendLayout();
        Name = "MainForm";
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1440, 900);
        MinimumSize = new Size(1000, 500);
        KeyPreview = true;
        _title.Font = _titleFont;
        _status.BackColor = Application.IsDarkModeEnabled ? HeaderColour : StatusColour;

        var header = new Panel { Name = "pnlHeader", Dock = DockStyle.Top, Height = 56, BackColor = HeaderColour, Padding = new Padding(24, 0, 24, 0) };
        header.Controls.Add(_title);

        // The last one added to a panel goes first in it.
        var sections = new Panel { Dock = DockStyle.Left, Width = 236, Padding = new Padding(24, 24, 12, 24), TabIndex = 1 };
        sections.Controls.AddRange([_services, new Panel { Dock = DockStyle.Top, Height = 8 }, _processes, _config]);

        var content = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12, 24, 24, 24), ColumnCount = 3, RowCount = 4, TabIndex = 0 };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        foreach (var style in new RowStyle[] { new(SizeType.AutoSize), new(SizeType.Percent, 100), new(SizeType.AutoSize), new(SizeType.AutoSize) })
            content.RowStyles.Add(style);
        content.Controls.Add(_search, 0, 0);
        content.Controls.Add(_refresh, 1, 0);
        content.Controls.Add(_kill, 2, 0);
        content.Controls.Add(_grid, 0, 1);
        content.SetColumnSpan(_grid, 3);
        var summary = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = Padding.Empty, TabIndex = 4 };
        summary.Controls.AddRange([_hideCritical, _selection]);
        content.Controls.Add(summary, 0, 2);
        content.SetColumnSpan(summary, 3);
        content.Controls.Add(_status, 0, 3);
        content.SetColumnSpan(_status, 3);
        content.Layout += (_, _) => FitSearch(content);
        Controls.AddRange([content, sections, header]);
        ResumeLayout(performLayout: false);
        PerformLayout();
    }

    /// <summary>In a small window the search box gives its place to the buttons.</summary>
    private void FitSearch(TableLayoutPanel content)
    {
        var buttons = _refresh.MinimumSize.Width + _refresh.Margin.Horizontal + _kill.Width + _kill.Margin.Horizontal;
        var free = content.ClientSize.Width - content.Padding.Horizontal - buttons - _search.Margin.Horizontal;
        _search.Width = Math.Clamp(free, 1, LogicalToDeviceUnits(SearchWidth));
    }

    private void ApplyTexts()
    {
        Text = _title.Text = Local.T("KeskeTze - Monitor y Gestor", "KeskeTze - Monitor and Manager");
        _processes.Text = Local.T("&Procesos del Sistema", "System &Processes");
        _services.Text = Local.T("&Servicios de Windows", "Windows &Services");
        _config.Text = Local.T("&Configuración...", "Se&ttings...");
        _search.PlaceholderText = Local.T("🔎 Buscar por nombre o PID...", "🔎 Search by name or PID...");
        _search.AccessibleName = Local.T("Buscar", "Search");
        _refresh.Text = Local.T("↻ &Refrescar", "↻ &Refresh");
        _hideCritical.Text = Local.T("&Ocultar procesos críticos del sistema", "Hide critical system pr&ocesses");
        _grid.AccessibleName = Local.T("Procesos o servicios", "Processes or services");
        _kill.Text = _stopping is null ? Local.T("Terminar Selección", "End Selection") : Local.T("Cancelar", "Cancel");
        _grid.ApplyTexts(_kind);
        ShowSelection();
    }

    /// <summary>The section in use has a button of another colour.</summary>
    private void MarkSection()
    {
        foreach (var (button, kind) in new[] { (_processes, TaskKind.Process), (_services, TaskKind.Service) })
        {
            button.BackColor = kind == _kind ? SectionColour : SystemColors.Control;
            button.ForeColor = kind == _kind ? Color.White : SystemColors.ControlText;
        }
    }
}
