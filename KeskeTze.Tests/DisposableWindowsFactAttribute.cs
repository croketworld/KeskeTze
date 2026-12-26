namespace KeskeTze.Tests;

/// <summary>A test that stops real services. It only runs where KESKETZE_DISPOSABLE_WINDOWS is 1, such as Windows Sandbox.</summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class DisposableWindowsFactAttribute : FactAttribute
{
    public DisposableWindowsFactAttribute()
    {
        if (!OperatingSystem.IsWindows() || Environment.GetEnvironmentVariable("KESKETZE_DISPOSABLE_WINDOWS") != "1")
            Skip = "It stops real services: only in a Windows that is thrown away.";
    }
}
