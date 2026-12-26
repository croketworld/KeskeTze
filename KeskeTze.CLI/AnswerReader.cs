namespace KeskeTze.CLI;

/// <summary>Reads what the user answers.</summary>
internal static class AnswerReader
{
    /// <summary>Reads a line without the spaces around it, nor the byte order mark that Windows PowerShell puts before the text that it sends.</summary>
    public static async Task<string?> ReadAnswerAsync(this TextReader input, CancellationToken cancellationToken) =>
        (await input.ReadLineAsync(cancellationToken).ConfigureAwait(false))?.TrimStart('\uFEFF').Trim();
}
