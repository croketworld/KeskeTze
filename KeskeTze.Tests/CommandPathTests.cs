using KeskeTze.Core;

namespace KeskeTze.Tests;

public sealed class CommandPathTests
{
    [Theory]
    [InlineData(@"C:\WINDOWS\System32\svchost.exe -k NetworkService -p", @"C:\WINDOWS\System32\svchost.exe")]
    [InlineData(@"C:\Program Files\App\app.exe /argument", @"C:\Program Files\App\app.exe")]
    [InlineData(@"C:\Program Files\App - one\app.exe", @"C:\Program Files\App - one\app.exe")]
    [InlineData(@"""C:\Program Files\App\app.exe"" -x", @"C:\Program Files\App\app.exe")]
    [InlineData(@"\SystemRoot\System32\drivers\x.sys", @"C:\Windows\System32\drivers\x.sys")]
    [InlineData(@"system32\drivers\x.sys", @"C:\Windows\system32\drivers\x.sys")]
    [InlineData(@"\??\C:\x\y.sys", @"C:\x\y.sys")]
    [InlineData(@"C:\folder", @"C:\folder")]
    [InlineData("  ", null)]
    [InlineData(null, null)]
    [InlineData("\"", null)]
    public void ItFindsTheFile(string? command, string? expected) => Assert.Equal(expected, CommandPath.GetFile(command, @"C:\Windows"));
}
