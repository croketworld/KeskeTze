using KeskeTze.Core;

namespace KeskeTze;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var file = new SettingsFile(SettingsFile.DefaultPath);
        var settings = file.Load();
        Local.TryUse(settings.Language);
        Application.SetColorMode(settings.Theme switch
        {
            ThemeChoice.Light => SystemColorMode.Classic,
            ThemeChoice.Dark => SystemColorMode.Dark,
            _ => SystemColorMode.System
        });
        using var form = new MainForm(new TaskKeeper(new WindowsTasks(), new StopLog(SettingsFile.DefaultLogPath)), file, settings);
        Application.Run(form);
    }
}
