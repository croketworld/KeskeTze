using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using KeskeTze.Core;

// All the windows of a process share the language and the list of open forms.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace KeskeTze.Window.Tests;

/// <summary>Opens the program and uses it as a person would: every click is a mouse message for its control, or the real mouse if <see cref="RealMouse.IsAllowed"/>.</summary>
internal sealed partial class WindowDriver : IDisposable
{
    private const uint MouseMove = 0x200, ButtonDown = 0x201, ButtonUp = 0x202, DoubleClick = 0x203, Command = 0x111;
    private const uint KeyDown = 0x100, KeyUp = 0x101, LetterWithAlt = 0x106, KeepPlaceAndFocus = 0x13;
    private const nint AltIsDown = 0x20000001;
    private const nint AlwaysOnTop = -1, NotAlwaysOnTop = -2;
    private const int MessageText = 0xFFFF;
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private readonly Thread _thread;
    private readonly TaskCompletionSource _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly int _processId = Environment.ProcessId;

    public WindowDriver(Func<MainForm> create)
    {
        _thread = new Thread(() =>
        {
#pragma warning disable CA1031 // Any failure of the program must reach the test.
            try
            {
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                Application.EnableVisualStyles();
                using var form = create();
                Application.Run(form);
                _finished.SetResult();
            }
            catch (Exception exception)
            {
                _finished.SetException(exception);
            }
#pragma warning restore CA1031
        });
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
        MainForm? main = null;
        Until(() => (main = Application.OpenForms.OfType<MainForm>().FirstOrDefault(static form => form.IsHandleCreated && form.Visible)) is not null, "the main window");
        Main = main!;
    }

    public MainForm Main { get; }

    public T Read<T>(Func<T> read) => (T)Main.Invoke(read);

    public static T Find<T>(Control root, string name) where T : Control => root.Controls.Find(name, searchAllChildren: true).OfType<T>().Single();

    public void Until(Func<bool> condition, string what, int seconds = 20)
    {
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed.TotalSeconds < seconds)
        {
            if (_finished.Task.IsFaulted)
                _finished.Task.GetAwaiter().GetResult();
            try
            {
                if (condition())
                    return;
            }
            catch (InvalidOperationException) { /* The windows changed while they were being read. */ }
            Thread.Sleep(50);
        }

        throw new TimeoutException($"Waited in vain for: {what}.");
    }

    public void Press(Form form, string button)
    {
        var control = Find<Control>(form, button);
        Until(() => Read(() => control.Visible && control.Enabled), button);
        PostClick(Read(() => control.Handle), Read(() => Middle(control.ClientRectangle)));
    }

    public void Write(Form form, string box, string text) => Read(() =>
    {
        var control = Find<TextBox>(form, box);
        Assert.True(control.Enabled, box);
        control.Focus();
        control.Text = text;
        return true;
    });

    public void Choose(Form form, string combo, string option) => Read(() =>
    {
        var control = Find<ComboBox>(form, combo);
        control.SelectedIndex = control.FindStringExact(option);
        Assert.Equal(option, control.Text);
        return true;
    });

    /// <summary>Waits for a message of Windows, presses one of its buttons and gives its text.</summary>
    public string Answer(DialogResult button)
    {
        var dialog = Dialog(MessageText);
        var texts = new StringBuilder();
        NativeMethods.EnumChildWindows(dialog, (child, _) => { texts.AppendLine(TextOf(child)); return true; }, 0);

        // When OK is the only button, Windows gives it the number of Cancel.
        var number = NativeMethods.GetDlgItem(dialog, (int)button) != 0 ? button : DialogResult.Cancel;
        NativeMethods.PostMessage(dialog, Command, (int)number, 0);
        Until(() => !NativeMethods.IsWindow(dialog), "the message to close");
        return texts.ToString();
    }

    /// <summary>Presses a key in a control.</summary>
    public void Type(Form form, string control, Keys key)
    {
        var handle = Read(() =>
        {
            var found = Find<Control>(form, control);
            found.Focus();
            return found.Handle;
        });
        NativeMethods.PostMessage(handle, KeyDown, (int)key, 1);
        NativeMethods.PostMessage(handle, KeyUp, (int)key, unchecked((int)0xC0000001));
        Thread.Sleep(200);
    }

    /// <summary>Presses a key together with Ctrl.</summary>
    public void TypeWithControl(Form form, string control, Keys key)
    {
        HoldControl(0x80);
        Type(form, control, key);
        HoldControl(0);
    }

    /// <summary>Presses a letter together with Alt.</summary>
    public void TypeWithAlt(Form form, string control, char letter)
    {
        var handle = Read(() => Find<Control>(form, control).Handle);
        NativeMethods.PostMessage(handle, LetterWithAlt, letter, AltIsDown);
        Thread.Sleep(200);
    }

    private void HoldControl(byte state) => Read(() =>
    {
        var keys = new byte[256];
        keys[(int)Keys.ControlKey] = state;
        return NativeMethods.SetKeyboardState(keys);
    });

    /// <summary>Saves a picture of a window if the variable KESKETZE_PICTURES names a folder.</summary>
    public void Picture(Form form, string name)
    {
        if (Environment.GetEnvironmentVariable("KESKETZE_PICTURES") is not { Length: > 0 } folder)
            return;
        Thread.Sleep(300);
        Read(() =>
        {
            form.Refresh();
            using var picture = new Bitmap(form.Width, form.Height);
            form.DrawToBitmap(picture, new Rectangle(Point.Empty, form.Size));
            picture.Save(Path.Combine(folder, name + ".png"), ImageFormat.Png);
            return true;
        });
    }

    public void WaitForExit()
    {
        Assert.True(_finished.Task.Wait(Patience), "The program did not end.");
        Assert.True(_thread.Join(Patience));
    }

    public void Dispose()
    {
        if (!_thread.IsAlive || !Main.IsHandleCreated)
            return;
        Main.BeginInvoke(() =>
        {
            foreach (var form in Application.OpenForms.Cast<Form>().Where(form => form != Main).ToArray())
                form.Close();
            Main.Close();
        });
        _thread.Join(Patience);
    }

    /// <summary>Waits for a dialog of Windows that has a control.</summary>
    private nint Dialog(int control)
    {
        nint found = 0;
        Until(() =>
        {
            NativeMethods.EnumWindows((window, _) =>
            {
                _ = NativeMethods.GetWindowThreadProcessId(window, out var owner);
                var name = new char[16];
                var length = NativeMethods.GetClassName(window, name, name.Length);
                if (owner == _processId && NativeMethods.IsWindowVisible(window) && name.AsSpan(0, length).SequenceEqual("#32770") && NativeMethods.GetDlgItem(window, control) != 0)
                    found = window;
                return true;
            }, 0);
            return found != 0;
        }, "a dialog");
        return found;
    }

    private static string TextOf(nint window)
    {
        var text = new char[1024];
        return new string(text, 0, NativeMethods.GetWindowText(window, text, text.Length));
    }

    private static Point Middle(Rectangle bounds) => new(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);

    /// <summary>Windows Forms ignores a click where another window covers the control, so the form goes to the front first.</summary>
    private void Uncover(nint window, Point point)
    {
        var onScreen = Read(() => Control.FromHandle(window)!.PointToScreen(point));
        nint At() => NativeMethods.WindowFromPoint(onScreen);
        if (At() == window)
            return;

        // First above everything and then above the other normal windows, so that it does not cover its own dialogs.
        var form = Read(() => Control.FromHandle(window)!.FindForm()?.Handle ?? window);
        NativeMethods.SetWindowPos(form, AlwaysOnTop, 0, 0, 0, 0, KeepPlaceAndFocus);
        NativeMethods.SetWindowPos(form, NotAlwaysOnTop, 0, 0, 0, 0, KeepPlaceAndFocus);
        Until(() => At() == window, $"a control to be uncovered at {onScreen}. It is under: {TextOf(At())}", 5);
    }

    public void ClickCell(string id, string column, bool twice = false)
    {
        var (handle, point) = Read(() =>
        {
            var grid = Find<TaskGrid>(Main, "gridMonitor");
            var row = grid.Rows.Cast<DataGridViewRow>().Single(row => ((TaskItem)row.Tag!).Id == id);
            grid.FirstDisplayedScrollingRowIndex = row.Index;
            return (grid.Handle, Middle(grid.GetCellDisplayRectangle(grid.Columns[column]!.Index, row.Index, cutOverflow: true)));
        });
        PostClick(handle, point, twice);
    }

    public void ClickTitle(string column)
    {
        var (handle, point) = Read(() =>
        {
            var grid = Find<TaskGrid>(Main, "gridMonitor");
            return (grid.Handle, Middle(grid.GetCellDisplayRectangle(grid.Columns[column]!.Index, -1, cutOverflow: true)));
        });
        PostClick(handle, point);
    }

    private void PostClick(nint window, Point point, bool twice = false)
    {
        Uncover(window, point);
        if (RealMouse.IsAllowed)
        {
            RealMouse.Click(Read(() => Control.FromHandle(window)!.PointToScreen(point)), twice);
            return;
        }

        nint position = (point.Y << 16) | (point.X & 0xFFFF);
        (uint Message, nint Keys)[] click = [(MouseMove, 0), (ButtonDown, 1), (ButtonUp, 0)];
        (uint Message, nint Keys)[] messages = twice ? [.. click, (DoubleClick, 1), (ButtonUp, 0)] : click;

        // The real pointer is somewhere else, so Windows soon says that the mouse has left, and the list drops a click if it hears it halfway.
        // Sent one after another from the thread of the window, nothing gets in between. Nobody waits here, because a click may open a dialog.
        Main.BeginInvoke(() => Array.ForEach(messages, message => NativeMethods.SendMessage(window, message.Message, message.Keys, position)));

        Thread.Sleep(200);
    }

    private static partial class NativeMethods
    {
        internal delegate bool Each(nint window, nint data);

        [DllImport("user32.dll")] internal static extern bool EnumWindows(Each each, nint data);
        [DllImport("user32.dll")] internal static extern bool EnumChildWindows(nint parent, Each each, nint data);
        [DllImport("user32.dll")] internal static extern int GetWindowThreadProcessId(nint window, out int processId);
        [DllImport("user32.dll")] internal static extern bool SetKeyboardState(byte[] keys);
        [DllImport("user32.dll")] internal static extern bool IsWindowVisible(nint window);
        [DllImport("user32.dll")] internal static extern bool IsWindow(nint window);
        [DllImport("user32.dll")] internal static extern nint GetDlgItem(nint dialog, int id);
        [DllImport("user32.dll", EntryPoint = "PostMessageW")] internal static extern bool PostMessage(nint window, uint message, nint first, nint second);
        [DllImport("user32.dll", EntryPoint = "SendMessageW")] internal static extern nint SendMessage(nint window, uint message, nint first, nint second);
        [DllImport("user32.dll")] internal static extern nint WindowFromPoint(Point point);
        [DllImport("user32.dll")] internal static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint options);
        [DllImport("user32.dll", EntryPoint = "GetClassNameW", CharSet = CharSet.Unicode)] internal static extern int GetClassName(nint window, [Out] char[] name, int length);
        [DllImport("user32.dll", EntryPoint = "GetWindowTextW", CharSet = CharSet.Unicode)] internal static extern int GetWindowText(nint window, [Out] char[] text, int length);
    }
}
