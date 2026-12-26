namespace KeskeTze.Tests;

/// <summary>A test that stops real services, moves the mouse or opens the browser. It only runs where KESKETZE_DISPOSABLE_WINDOWS is 1, such as Windows Sandbox or a machine of GitHub.</summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class DisposableWindowsFactAttribute : FactAttribute
{
    public DisposableWindowsFactAttribute()
    {
        if (!OperatingSystem.IsWindows() || Environment.GetEnvironmentVariable("KESKETZE_DISPOSABLE_WINDOWS") != "1")
            Skip = "It uses the real services, mouse or browser: only in a Windows that is thrown away.";
    }
}
