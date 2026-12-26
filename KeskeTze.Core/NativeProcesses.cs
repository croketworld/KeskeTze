using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace KeskeTze.Core;

/// <summary>What .NET does not say about a process.</summary>
[SupportedOSPlatform("windows")]
internal static partial class NativeProcesses
{
    private const uint QueryLimitedInformation = 0x1000;

    /// <summary>Says whether Windows stops if the process ends.</summary>
    public static bool IsCritical(int id)
    {
        using var process = OpenProcess(QueryLimitedInformation, false, id);
        return !process.IsInvalid && IsProcessCritical(process, out var isCritical) && isCritical;
    }

    /// <summary>Gives the file of the process, or null without permission.</summary>
    public static string? GetFile(int id)
    {
        using var process = OpenProcess(QueryLimitedInformation, false, id);
        var text = new char[32768];
        var length = text.Length;
        return !process.IsInvalid && QueryFullProcessImageName(process, 0, text, ref length) ? new string(text, 0, length) : null;
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial SafeProcessHandle OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, int id);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsProcessCritical(SafeProcessHandle process, [MarshalAs(UnmanagedType.Bool)] out bool isCritical);

    [LibraryImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool QueryFullProcessImageName(SafeProcessHandle process, uint options, [Out] char[] text, ref int length);
}
