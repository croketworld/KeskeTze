using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace KeskeTze.Core;

/// <summary>What .NET does not say about a service.</summary>
[SupportedOSPlatform("windows")]
internal static partial class NativeServices
{
    private const uint Enumerate = 0x4;
    private const uint QueryConfig = 0x1;
    private const uint Win32Services = 0x30;
    private const uint Active = 0x1;
    private const uint DescriptionLevel = 1;
    private const int NamePointers = 2;
    private const int ProcessIdPosition = 7;

    /// <summary>Gives the description in the language of Windows, or null.</summary>
    public static unsafe string? GetDescription(string service)
    {
        using var manager = OpenManager(null, null, Enumerate);
        if (manager.IsInvalid)
            return null;
        using var handle = OpenService(manager, service, QueryConfig);
        if (handle.IsInvalid)
            return null;
        QueryServiceConfig2(handle, DescriptionLevel, null, 0, out var size);
        if (size == 0)
            return null;
        var buffer = new byte[size];
        fixed (byte* start = buffer)
        {
            var text = QueryServiceConfig2(handle, DescriptionLevel, start, size, out _) ? Marshal.PtrToStringUni(*(nint*)start) : null;
            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }
    }

    /// <summary>Gives the names of the services that run inside of a process.</summary>
    public static unsafe IReadOnlyList<string> GetNamesInside(int processId)
    {
        using var manager = OpenManager(null, null, Enumerate);
        if (manager.IsInvalid)
            return [];
        uint next = 0;
        EnumServices(manager, 0, Win32Services, Active, null, 0, out var size, out _, ref next, null);

        // Another service could start in the meantime.
        size += 4096;
        next = 0;
        var buffer = new byte[size];
        List<string> names = [];
        fixed (byte* start = buffer)
        {
            if (!EnumServices(manager, 0, Win32Services, Active, start, size, out _, out var count, ref next, null))
                return [];

            // Each entry has two pointers to names and nine numbers of 32 bits.
            var entrySize = ((NamePointers * sizeof(nint)) + (9 * sizeof(uint)) + sizeof(nint) - 1) / sizeof(nint) * sizeof(nint);
            for (var index = 0; index < count; index++)
            {
                var entry = start + (index * entrySize);
                var numbers = (uint*)(entry + (NamePointers * sizeof(nint)));
                if (numbers[ProcessIdPosition] == processId && Marshal.PtrToStringUni(((nint*)entry)[1]) is { } name)
                    names.Add(name);
            }
        }

        return [.. names.Order(StringComparer.CurrentCultureIgnoreCase)];
    }

    [LibraryImport("advapi32.dll", EntryPoint = "OpenSCManagerW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial ServiceHandle OpenManager(string? machine, string? database, uint access);

    [LibraryImport("advapi32.dll", EntryPoint = "OpenServiceW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial ServiceHandle OpenService(ServiceHandle manager, string name, uint access);

    [LibraryImport("advapi32.dll", EntryPoint = "QueryServiceConfig2W", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool QueryServiceConfig2(ServiceHandle service, uint level, byte* buffer, uint size, out uint needed);

    [LibraryImport("advapi32.dll", EntryPoint = "EnumServicesStatusExW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool EnumServices(ServiceHandle manager, int level, uint type, uint state, byte* buffer, uint size, out uint needed, out uint count, ref uint next, char* group);
}
