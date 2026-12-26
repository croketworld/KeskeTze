using System.Text.Json;
using System.Text.Json.Serialization;

namespace KeskeTze.Core;

/// <summary>Keeps the settings in a file.</summary>
/// <param name="path">The file.</param>
public sealed class SettingsFile(string path)
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

    /// <summary>Gets the usual file of the user.</summary>
    public static string DefaultPath => InFolder("settings.json");

    /// <summary>Gets the usual log of the user.</summary>
    public static string DefaultLogPath => InFolder("stopped.log");

    /// <summary>Gets why the file could not be read, or null. The broken file is kept with another name.</summary>
    public string? Problem { get; private set; }

    /// <summary>Reads the settings. Without a file, or with a broken one, it gives the ones of a new user.</summary>
    /// <returns>The settings.</returns>
    public Settings Load()
    {
        Problem = null;
        if (!File.Exists(path))
            return Settings.Default;
        try
        {
            var settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(path), Options) ?? throw new JsonException("null");
            return settings with
            {
                Blacklist = Settings.CleanNames((settings.Blacklist ?? []).OfType<string>()),
                Theme = Enum.IsDefined(settings.Theme) ? settings.Theme : ThemeChoice.System
            };
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            Problem = exception.Message;
            KeepBroken(exception);
            return Settings.Default;
        }
    }

    /// <summary>Writes the settings.</summary>
    /// <param name="settings">The settings.</param>
    /// <exception cref="IOException">The file cannot be written.</exception>
    /// <exception cref="UnauthorizedAccessException">There is no permission to write it.</exception>
    public void Save(Settings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var partial = path + ".part";
        File.WriteAllText(partial, JsonSerializer.Serialize(settings with { Blacklist = Settings.CleanNames(settings.Blacklist) }, Options));
        File.Move(partial, path, overwrite: true);
    }

    private static string InFolder(string name) =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CroketWorld", "KeskeTze", name);

    private void KeepBroken(Exception reason)
    {
        if (reason is not JsonException)
            return;
        try
        {
            File.Copy(path, path + ".broken", overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Problem = $"{Problem} {exception.Message}";
        }
    }
}
