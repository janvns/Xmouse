namespace Xmouse.Core.Storage;

public sealed class AppPaths
{
    public AppPaths(string? appDataRoot = null)
    {
        RootDirectory = appDataRoot ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Xmouse");
        SettingsFile = Path.Combine(RootDirectory, "settings.json");
        ScriptsDirectory = Path.Combine(RootDirectory, "scripts");
        LogsDirectory = Path.Combine(RootDirectory, "logs");
    }

    public string RootDirectory { get; }

    public string SettingsFile { get; }

    public string ScriptsDirectory { get; }

    public string LogsDirectory { get; }

    public void EnsureCreated()
    {
        Directory.CreateDirectory(RootDirectory);
        Directory.CreateDirectory(ScriptsDirectory);
        Directory.CreateDirectory(LogsDirectory);
    }
}
