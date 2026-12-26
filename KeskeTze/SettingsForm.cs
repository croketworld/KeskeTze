using System.Diagnostics.CodeAnalysis;
using KeskeTze.Core;

namespace KeskeTze;

/// <summary>Window with the blacklist, the colours and the language.</summary>
[SuppressMessage("Reliability", "CA2213", Justification = "The form's control hierarchy disposes these child controls.")]
internal sealed class SettingsForm : Form
{
    private readonly TextBox _blacklist = new() { Name = "txtBlacklist", Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill };
    private readonly ComboBox _theme = new() { Name = "comboTheme", DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly ComboBox _language = new() { Name = "comboLanguage", DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly Button _support = new() { Name = "btnSupport", AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Button _accept = new() { Name = "btnAccept", AutoSize = true, DialogResult = DialogResult.OK };
    private readonly Button _cancel = new() { Name = "btnCancel", AutoSize = true, DialogResult = DialogResult.Cancel };
    private readonly Settings _settings;

    /// <summary>Creates the window.</summary>
    /// <param name="settings">The current settings.</param>
    /// <param name="showSupport">Opens the page to report a problem.</param>
    public SettingsForm(Settings settings, Action showSupport)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(showSupport);
        _settings = settings;

        // Until the end, so that the scale of the screen also reaches the controls.
        SuspendLayout();
        Name = "SettingsForm";
        Text = Local.T("Configuración", "Settings");
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = MaximizeBox = ShowInTaskbar = false;
        ClientSize = new Size(480, 440);
        AcceptButton = _accept;
        CancelButton = _cancel;
        _support.Text = Local.T("&Informar de un problema", "&Report a problem");
        _accept.Text = Local.T("&Guardar", "&Save");
        _cancel.Text = Local.T("Cancelar", "Cancel");
        _blacklist.Text = string.Join(Environment.NewLine, settings.Blacklist);
        _theme.Items.AddRange([Local.T("Como Windows", "Same as Windows"), Local.T("Claro", "Light"), Local.T("Oscuro", "Dark")]);
        _theme.SelectedIndex = (int)settings.Theme;
        _language.Items.AddRange(["Español", "English"]);
        _language.SelectedIndex = Local.IsSpanish ? 0 : 1;
        _support.Click += (_, _) => showSupport();
        BuildLayout();
        ResumeLayout(performLayout: false);
        PerformLayout();
    }

    /// <summary>Gets what the user has chosen.</summary>
    public Settings GetChosen() => new(Settings.CleanNames(_blacklist.Lines), (ThemeChoice)_theme.SelectedIndex, ChosenLanguage);

    /// <summary>Gets the language. Without a change, a user who follows Windows goes on doing it.</summary>
    private string? ChosenLanguage => _language.SelectedIndex == (Local.IsSpanish ? 0 : 1) ? _settings.Language : _language.SelectedIndex == 0 ? "es" : "en";

    [SuppressMessage("Reliability", "CA2000", Justification = "The parent controls own and dispose them.")]
    private void BuildLayout()
    {
        var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Margin = Padding.Empty };
        buttons.Controls.AddRange([_cancel, _accept]);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2, RowCount = 5 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var style in new RowStyle[] { new(SizeType.AutoSize), new(SizeType.Percent, 100), new(SizeType.AutoSize), new(SizeType.AutoSize), new(SizeType.AutoSize) })
            root.RowStyles.Add(style);
        var title = MakeLabel(Local.T("&Lista negra: procesos y servicios que no quieres, uno por línea. Se verán en rojo.", "&Blacklist: processes and services that you do not want, one per line. They are shown in red."));
        title.MaximumSize = new Size(450, 0);
        root.Controls.Add(title, 0, 0);
        root.SetColumnSpan(title, 2);
        root.Controls.Add(_blacklist, 0, 1);
        root.SetColumnSpan(_blacklist, 2);
        root.Controls.Add(MakeLabel(Local.T("&Colores (al volver a abrir):", "&Colours (when opened again):")), 0, 2);
        root.Controls.Add(_theme, 1, 2);
        root.Controls.Add(MakeLabel(Local.T("I&dioma:", "Lan&guage:")), 0, 3);
        root.Controls.Add(_language, 1, 3);
        root.Controls.Add(_support, 0, 4);
        root.Controls.Add(buttons, 1, 4);
        Controls.Add(root);
    }

    private static Label MakeLabel(string text) => new() { Text = text, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 3, 6) };
}
