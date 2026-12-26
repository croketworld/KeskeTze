namespace KeskeTze.Core;

/// <summary>Finds the file in the command line of a service.</summary>
public static class CommandPath
{
    /// <summary>Takes away the quotes, the arguments and the old ways of writing the folder of Windows.</summary>
    /// <param name="commandLine">Command line.</param>
    /// <param name="windowsFolder">Folder of Windows.</param>
    /// <returns>The file, or null if there is none.</returns>
    public static string? GetFile(string? commandLine, string windowsFolder)
    {
        var text = commandLine?.Trim() ?? string.Empty;
        if (text.Length == 0)
            return null;
        if (text[0] == '"')
            return text[1..].Split('"')[0] is { Length: > 0 } quoted ? quoted : null;

        // Without quotes, a space can be part of the folder: the file ends at its extension.
        foreach (var extension in new[] { ".exe", ".dll", ".sys" })
        {
            var end = text.IndexOf(extension, StringComparison.OrdinalIgnoreCase) + extension.Length;
            if (end >= extension.Length && (end == text.Length || char.IsWhiteSpace(text[end])))
            {
                text = text[..end];
                break;
            }
        }

        text = text.StartsWith(@"\??\", StringComparison.Ordinal) ? text[4..] : text;
        if (text.StartsWith(@"\SystemRoot\", StringComparison.OrdinalIgnoreCase))
            return windowsFolder + text[11..];
        return text.StartsWith(@"system32\", StringComparison.OrdinalIgnoreCase) ? $@"{windowsFolder}\{text}" : text;
    }
}
