using System.Text.Json;
using Xmouse.Core.Configuration;

namespace Xmouse.Core.Storage;

public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly AppPaths _paths;

    public SettingsStore(AppPaths paths)
    {
        _paths = paths;
    }

    public AppSettings LoadOrCreateDefault()
    {
        _paths.EnsureCreated();

        if (!File.Exists(_paths.SettingsFile))
        {
            var defaultSettings = AppSettings.CreateDefault();
            Save(defaultSettings);
            return defaultSettings;
        }

        try
        {
            var json = File.ReadAllText(_paths.SettingsFile);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions) ?? AppSettings.CreateDefault();
            var previousSchemaVersion = settings.SchemaVersion;
            settings.ApplyMigrations();
            if (previousSchemaVersion != settings.SchemaVersion)
            {
                Save(settings);
            }

            return settings;
        }
        catch
        {
            var backupPath = $"{_paths.SettingsFile}.{DateTimeOffset.Now:yyyyMMddHHmmss}.bak";
            File.Copy(_paths.SettingsFile, backupPath, overwrite: true);
            var defaultSettings = AppSettings.CreateDefault();
            Save(defaultSettings);
            return defaultSettings;
        }
    }

    public void Save(AppSettings settings)
    {
        _paths.EnsureCreated();
        var json = JsonSerializer.Serialize(settings, SerializerOptions);
        File.WriteAllText(_paths.SettingsFile, json);
    }
}
