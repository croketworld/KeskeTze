using System.ComponentModel;
using System.Globalization;
using KeskeTze.Core;

namespace KeskeTze;

/// <summary>The list of tasks, with a box to choose each one.</summary>
internal sealed class TaskGrid : DataGridView
{
    private const int CheckColumn = 0;
    private readonly HashSet<string> _checked = [];

    public TaskGrid()
    {
        DoubleBuffered = true;
        ReadOnly = true;
        AllowUserToAddRows = false;
        AllowUserToDeleteRows = false;
        AllowUserToResizeRows = false;
        RowHeadersVisible = false;
        MultiSelect = false;
        StandardTab = true;
        SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        BorderStyle = BorderStyle.FixedSingle;

        // In dark, Windows writes in black over the blue of the chosen row.
        if (Application.IsDarkModeEnabled)
            DefaultCellStyle.SelectionForeColor = ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White;
        Columns.Add(new DataGridViewCheckBoxColumn { Name = "colSelected", FillWeight = 6, SortMode = DataGridViewColumnSortMode.NotSortable });
        AddTextColumn("colId", 16);
        AddTextColumn("colName", 42);
        AddTextColumn("colState", 13);
        AddTextColumn("colMemory", 13).DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight, Format = "N1" };
        AddTextColumn("colCritical", 10);
        CellClick += (_, e) => ToggleClicked(e);
        ColumnHeaderMouseClick += (_, e) => ToggleShown(e.ColumnIndex);
        CellDoubleClick += (_, e) => ExplainClicked(e);
    }

    /// <summary>The user ticked or unticked a task.</summary>
    public event EventHandler? CheckedChanged;

    /// <summary>The user wants to know what a task is.</summary>
    public event EventHandler<TaskItem>? DetailsWanted;

    /// <summary>Gets the keys of the ticked tasks, also the ones that the filter hides.</summary>
    [Browsable(false)]
    public IReadOnlySet<string> CheckedKeys => _checked;

    /// <summary>Writes the titles in the current language.</summary>
    public void ApplyTexts(TaskKind kind)
    {
        Columns["colSelected"]!.HeaderText = Local.T("✓", "✓");
        Columns["colSelected"]!.ToolTipText = Local.T("Seleccionado. Pulsa aquí para marcar o desmarcar todos los que se ven.", "Selected. Click here to tick or untick all the ones shown.");
        Columns["colId"]!.HeaderText = kind == TaskKind.Process ? "PID" : Local.T("Servicio", "Service");
        Columns["colName"]!.HeaderText = Local.T("Nombre", "Name");
        Columns["colState"]!.HeaderText = Local.T("Estado", "State");
        Columns["colMemory"]!.HeaderText = Local.T("Memoria (MB)", "Memory (MB)");
        Columns["colMemory"]!.Visible = kind == TaskKind.Process;
        Columns["colCritical"]!.HeaderText = Local.T("Crítico", "Critical");
    }

    /// <summary>Shows the tasks. The order, the place and the current row stay as they were.</summary>
    public void Show(IReadOnlyList<TaskItem> items, IReadOnlySet<string> unwanted)
    {
        var current = (CurrentRow?.Tag as TaskItem)?.Key;
        var first = Math.Max(FirstDisplayedScrollingRowIndex, 0);
        SuspendLayout();
        Rows.Clear();
        if (items.Count > 0)
            Rows.AddRange([.. items.Select(item => MakeRow(item, unwanted.Contains(item.Key)))]);
        if (SortedColumn is { } column)
            Sort(column, SortOrder == SortOrder.Descending ? ListSortDirection.Descending : ListSortDirection.Ascending);
        ResumeLayout();
        if (Rows.Count == 0)
            return;
        FirstDisplayedScrollingRowIndex = Math.Min(first, Rows.Count - 1);
        if (Rows.Cast<DataGridViewRow>().FirstOrDefault(row => ((TaskItem)row.Tag!).Key == current) is { } same)
            CurrentCell = same.Cells[CheckColumn];
    }

    /// <summary>Forgets the ticks of the tasks that do not exist any more.</summary>
    public void KeepChecked(IEnumerable<TaskItem> items)
    {
        _checked.IntersectWith(items.Select(static item => item.Key));
        CheckedChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space && CurrentRow is { } row)
        {
            Toggle(row);
            e.Handled = true;
            return;
        }

        if (e.KeyCode == Keys.Enter && CurrentRow?.Tag is TaskItem item)
        {
            DetailsWanted?.Invoke(this, item);
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    /// <inheritdoc />
    protected override void OnKeyUp(KeyEventArgs e)
    {
        // A box counts the release of the space bar as a click, which would undo the tick.
        if (e.KeyCode == Keys.Space)
        {
            e.Handled = true;
            return;
        }

        base.OnKeyUp(e);
    }

    private DataGridViewTextBoxColumn AddTextColumn(string name, float weight)
    {
        var column = new DataGridViewTextBoxColumn { Name = name, FillWeight = weight, SortMode = DataGridViewColumnSortMode.Automatic };
        Columns.Add(column);
        return column;
    }

    private DataGridViewRow MakeRow(TaskItem item, bool isUnwanted)
    {
        var row = new DataGridViewRow { Tag = item };

        // The number of a process is kept as a number, so that 9 goes before 10.
        object id = item.Kind == TaskKind.Process ? int.Parse(item.Id, CultureInfo.InvariantCulture) : item.Id;
        row.CreateCells(this, _checked.Contains(item.Key), id, item.Name, Texts.Of(item.State), item.MemoryMB ?? 0d, item.IsCritical ? Local.T("Sí", "Yes") : Local.T("No", "No"));
        if (isUnwanted)
        {
            row.DefaultCellStyle.ForeColor = Color.White;
            row.DefaultCellStyle.BackColor = Color.Firebrick;
        }

        return row;
    }

    private void ToggleClicked(DataGridViewCellEventArgs e)
    {
        if (e.RowIndex >= 0 && e.ColumnIndex == CheckColumn)
            Toggle(Rows[e.RowIndex]);
    }

    private void ExplainClicked(DataGridViewCellEventArgs e)
    {
        if (e.RowIndex >= 0 && e.ColumnIndex != CheckColumn && Rows[e.RowIndex].Tag is TaskItem item)
            DetailsWanted?.Invoke(this, item);
    }

    /// <summary>A click on the title of the boxes ticks all the tasks shown, or unticks them if all of them were ticked.</summary>
    private void ToggleShown(int column)
    {
        if (column != CheckColumn || Rows.Count == 0)
            return;
        var keys = Rows.Cast<DataGridViewRow>().Select(static row => ((TaskItem)row.Tag!).Key).ToList();
        var mustTick = !keys.TrueForAll(_checked.Contains);
        if (mustTick)
            _checked.UnionWith(keys);
        else
            _checked.ExceptWith(keys);
        foreach (DataGridViewRow row in Rows)
            row.Cells[CheckColumn].Value = mustTick;
        CheckedChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Toggle(DataGridViewRow row)
    {
        var key = ((TaskItem)row.Tag!).Key;
        var isChecked = _checked.Add(key);
        if (!isChecked)
            _checked.Remove(key);
        row.Cells[CheckColumn].Value = isChecked;
        CheckedChanged?.Invoke(this, EventArgs.Empty);
    }
}
