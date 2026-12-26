namespace KeskeTze.Tests;

/// <summary>A test that needs a real Windows.</summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class OnlyOnWindowsFactAttribute : FactAttribute
{
    public OnlyOnWindowsFactAttribute()
    {
        if (!OperatingSystem.IsWindows())
            Skip = "It needs Windows.";
    }
}
