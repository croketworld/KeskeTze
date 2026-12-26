namespace KeskeTze;

/// <summary>Makes it easy to see which button has the focus.</summary>
internal static class FocusMark
{
    /// <summary>Draws a thick border around the button while it has the focus.</summary>
    public static Button WithFocusMark(this Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 1;
        button.GotFocus += static (sender, _) => ((Button)sender!).FlatAppearance.BorderSize = 3;
        button.LostFocus += static (sender, _) => ((Button)sender!).FlatAppearance.BorderSize = 1;
        return button;
    }
}
