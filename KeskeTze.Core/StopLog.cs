using System.Globalization;

namespace KeskeTze.Core;

/// <summary>Writes in a file every attempt to stop a task.</summary>
/// <param name="path">The file.</param>
/// <param name="now">Gives the time.</param>
public sealed class StopLog(string path, Func<DateTime>? now = null)
{
    private const long MaximumBytes = 1024 * 1024;

    /// <summary>Gets the file.</summary>
    public string FilePath => path;

    /// <summary>Gets why the last attempt could not be written, or null.</summary>
    public string? Problem { get; private set; }

    /// <summary>Adds an attempt.</summary>
    /// <param name="result">The attempt.</param>
    public void Write(StopResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var time = (now?.Invoke() ?? DateTime.Now).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        var detail = result.Detail?.ReplaceLineEndings(" ");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            if (File.Exists(path) && new FileInfo(path).Length > MaximumBytes)
                File.Move(path, path + ".1", overwrite: true);
            File.AppendAllText(path, $"{time}\t{result.Item.Kind}\t{result.Item.Id}\t{result.Item.Name}\t{result.Outcome}\t{detail}{Environment.NewLine}");
            Problem = null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            Problem = exception.Message;
        }
    }
}
