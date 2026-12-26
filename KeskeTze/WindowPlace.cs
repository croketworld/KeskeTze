namespace KeskeTze;

/// <summary>Keeps the window inside the screen.</summary>
internal static class WindowPlace
{
    /// <summary>Makes a window as small as needed to fit, and moves it only if a part of it would be outside.</summary>
    /// <param name="wanted">Place that the window would have.</param>
    /// <param name="free">Part of the screen that the taskbar leaves free.</param>
    /// <returns>The place that it can have.</returns>
    public static Rectangle Fit(Rectangle wanted, Rectangle free)
    {
        var size = new Size(Math.Min(wanted.Width, free.Width), Math.Min(wanted.Height, free.Height));
        return new Rectangle(
            Math.Clamp(wanted.X, free.Left, free.Right - size.Width),
            Math.Clamp(wanted.Y, free.Top, free.Bottom - size.Height),
            size.Width,
            size.Height);
    }
}
