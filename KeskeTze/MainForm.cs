using System.ComponentModel;
using System.Diagnostics;
using KeskeTze.Core;

namespace KeskeTze;

/// <summary>Shows the processes and services, explains them and stops the ticked ones.</summary>
internal sealed partial class MainForm : Form
{
    private const string SupportUrl = "https://github.com/croketworld/KeskeTze/issues/new";
    private const int NamesInQuestion = 15;

    private readonly TaskKeeper _keeper;
    private readonly SettingsFile _file;
    private Settings _settings;
    private TaskKind _kind;
    private IReadOnlyList<TaskItem> _items = [];
    private CancellationTokenSource? _stopping;
    private int _reading;

    /// <summary>Creates the window.</summary>
    /// <param name="keeper">Lists and stops the tasks.</param>
    /// <param name="file">Where the settings are kept.</param>
    /// <param name="settings">The current settings.</param>
    public MainForm(TaskKeeper keeper, SettingsFile file, Settings settings)
    {
        ArgumentNullException.ThrowIfNull(keeper);
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(settings);
        (_keeper, _file, _settings) = (keeper, file, settings);
        BuildLayout();
        ApplyTexts();
        MarkSection();

        _search.TextChanged += (_, _) => ShowItems();
        _hideCritical.CheckedChanged += (_, _) => ShowItems();
        _grid.CheckedChanged += (_, _) => ShowSelection();
        _grid.DetailsWanted += async (_, item) => await ExplainAsync(item).ConfigureAwait(true);
        _refresh.Click += async (_, _) => await RefreshAsync().ConfigureAwait(true);
        _kill.Click += async (_, _) => await StopOrCancelAsync().ConfigureAwait(true);
        _processes.Click += async (_, _) => await ChangeSectionAsync(TaskKind.Process).ConfigureAwait(true);
        _services.Click += async (_, _) => await ChangeSectionAsync(TaskKind.Service).ConfigureAwait(true);
        _config.Click += (_, _) => ChangeSettings();
        FormClosing += (_, _) => _stopping?.Cancel();
        Shown += async (_, _) => await StartAsync().ConfigureAwait(true);
    }

    /// <summary>Opens a web page as the user and not as administrator: Explorer, which is already open, does it. The tests change it.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Action<string> OpenPage { get; set; } = static address => Process.Start("explorer.exe", $"\"{address}\"").Dispose();

    /// <inheritdoc />
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var free = Screen.FromControl(this).WorkingArea;
        MinimumSize = new Size(Math.Min(MinimumSize.Width, free.Width), Math.Min(MinimumSize.Height, free.Height));
        Bounds = WindowPlace.Fit(Bounds, free);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.F5:
                _refresh.PerformClick();
                return true;
            case Keys.Control | Keys.F:
                _search.Focus();
                _search.SelectAll();
                return true;
            case Keys.Delete when !_search.Focused && _stopping is null:
                _kill.PerformClick();
                return true;
            default:
                return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    private async Task StartAsync()
    {
        await RefreshAsync().ConfigureAwait(true);
        if (_file.Problem is { } problem)
            ShowStatus(Local.T($"No se puede leer la configuración, se usa la inicial: {problem}", $"The settings cannot be read, so the first ones are used: {problem}"), isError: true);
        else if (!_keeper.IsElevated)
            ShowStatus(Local.T("Sin permiso de administrador solo puedes mirar.", "Without administrator permission you can only look."), isError: true);
    }

    private async Task ChangeSectionAsync(TaskKind kind)
    {
        if (_stopping is not null || _kind == kind)
            return;
        _kind = kind;
        _items = [];
        _grid.KeepChecked([]);
        ShowItems();
        ApplyTexts();
        MarkSection();
        await RefreshAsync().ConfigureAwait(true);
    }

    private async Task RefreshAsync()
    {
        ShowStatus(Local.T("Leyendo...", "Reading..."));
        if (await TryReadAsync().ConfigureAwait(true))
            ShowStatus(Local.T("Listo.", "Ready."));
    }

    private async Task<bool> TryReadAsync()
    {
        // Only the last reading counts: another section could be chosen before it ends.
        var turn = ++_reading;
        try
        {
            var items = await _keeper.ReadAsync(_kind).ConfigureAwait(true);
            if (turn != _reading || IsDisposed)
                return false;
            _items = items;
            _grid.KeepChecked(items);
            ShowItems();
            return true;
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            if (turn == _reading && !IsDisposed)
                ShowStatus($"Error: {exception.Message}", isError: true);
            return false;
        }
    }

    private void ShowItems()
    {
        _grid.Show(TaskKeeper.Filter(_items, _search.Text, _hideCritical.Checked), _settings.FindUnwanted(_items).Select(static item => item.Key).ToHashSet());
        ShowSelection();
    }

    private void ShowSelection()
    {
        var hidden = CountHidden();
        var text = Local.T($"Elementos seleccionados: {_grid.CheckedKeys.Count}", $"Selected items: {_grid.CheckedKeys.Count}");
        _selection.Text = hidden == 0 ? text : $"{text} {Local.T($"({hidden} sin mostrar)", $"({hidden} not shown)")}";
    }

    private int CountHidden() =>
        _grid.CheckedKeys.Count - TaskKeeper.Filter(_items, _search.Text, _hideCritical.Checked).Count(item => _grid.CheckedKeys.Contains(item.Key));

    private void ShowStatus(string text, bool isError = false)
    {
        _status.Text = text;
        _status.ForeColor = isError ? ErrorStatusColour : NormalStatusColour;
    }

    private async Task ExplainAsync(TaskItem item)
    {
        var details = await _keeper.DescribeAsync(item).ConfigureAwait(true);
        if (!IsDisposed)
            MessageBox.Show(this, Texts.Of(details), item.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private async Task StopOrCancelAsync()
    {
        if (_stopping is not null)
        {
            await _stopping.CancelAsync().ConfigureAwait(true);
            return;
        }

        var chosen = _items.Where(item => _grid.CheckedKeys.Contains(item.Key)).ToList();
        if (chosen.Count == 0)
        {
            ShowStatus(Local.T("Marca antes lo que quieres terminar.", "First tick what you want to end."), isError: true);
            return;
        }

        using var stopping = new CancellationTokenSource();
        SetStopping(stopping);
        IReadOnlyList<StopResult>? results = null;
        try
        {
            results = await AskAndStopAsync(chosen, stopping.Token).ConfigureAwait(true);
        }
        finally
        {
            SetStopping(null);
        }

        if (results is null || IsDisposed)
            return;
        await TryReadAsync().ConfigureAwait(true);
        ShowResults(results);
    }

    private async Task<IReadOnlyList<StopResult>?> AskAndStopAsync(List<TaskItem> chosen, CancellationToken cancellationToken)
    {
        // The ones that the filter hides are easy to forget, so they are always named.
        if ((chosen.Count > TaskKeeper.MaximumWithoutAsking || CountHidden() > 0) && !Ask(Local.T($"Vas a terminar {chosen.Count}:", $"You are going to end {chosen.Count}:"), chosen.Select(static item => $"{item.Name} ({item.Id})")))
            return null;
        var dependents = _keeper.IsElevated ? await _keeper.FindDependentsAsync(chosen).ConfigureAwait(true) : [];
        if (IsDisposed || (dependents.Count > 0 && !Ask(Local.T("Otros servicios los necesitan y también se detendrán:", "Other services need them and will stop too:"), dependents)))
            return null;
        var progress = new Progress<int>(done =>
        {
            if (_stopping is not null && !IsDisposed)
                ShowStatus(Local.T($"Terminando: {done} de {chosen.Count}...", $"Ending: {done} of {chosen.Count}..."));
        });
        ShowStatus(Local.T("Terminando...", "Ending..."));
        return await _keeper.StopAsync(chosen, dependents.Count > 0, progress, cancellationToken).ConfigureAwait(true);
    }

    private bool Ask(string question, IEnumerable<string> names)
    {
        var all = names.ToList();
        var rest = all.Count > NamesInQuestion ? Local.T($"{Environment.NewLine}y {all.Count - NamesInQuestion} más", $"{Environment.NewLine}and {all.Count - NamesInQuestion} more") : string.Empty;
        var text = $"{question}{Environment.NewLine}{Environment.NewLine}{string.Join(Environment.NewLine, all.Take(NamesInQuestion))}{rest}{Environment.NewLine}{Environment.NewLine}{Local.T("¿Seguir?", "Go on?")}";
        return MessageBox.Show(this, text, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    }

    private void SetStopping(CancellationTokenSource? stopping)
    {
        _stopping = stopping;
        if (IsDisposed)
            return;
        _processes.Enabled = _services.Enabled = _config.Enabled = _refresh.Enabled = _grid.Enabled = stopping is null;
        _kill.Text = stopping is null ? Local.T("Terminar Selección", "End Selection") : Local.T("Cancelar", "Cancel");
    }

    private void ShowResults(IReadOnlyList<StopResult> results)
    {
        var text = Texts.Summary(results);
        if (_keeper.LogProblem is { } problem)
            text += $" {Local.T("No se puede escribir el registro: ", "The log cannot be written: ")}{problem}";
        ShowStatus(text, _keeper.LogProblem is not null || results.Any(static result => result.Outcome is not (StopOutcome.Stopped or StopOutcome.NotFound)));
    }

    private void ChangeSettings()
    {
        using var form = new SettingsForm(_settings, ShowSupport);
        if (form.ShowDialog(this) != DialogResult.OK)
            return;
        var chosen = form.GetChosen();
        try
        {
            _file.Save(chosen);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            ShowStatus(Local.T("No se puede guardar la configuración: ", "The settings cannot be saved: ") + exception.Message, isError: true);
            return;
        }

        _settings = chosen;
        Local.TryUse(chosen.Language);
        ApplyTexts();
        ShowItems();
        ShowStatus(Local.T("Configuración guardada.", "Settings saved."));
    }

    private void ShowSupport()
    {
        try
        {
            OpenPage(SupportUrl);
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            MessageBox.Show(this, SupportUrl, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
