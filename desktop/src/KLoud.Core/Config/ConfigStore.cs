using System.Text.Json;
using System.Text.Json.Serialization;

namespace KLoud.Core.Config;

/// <summary>Salva e carica la configurazione in %APPDATA%\K-Loud\config.json.</summary>
public static class ConfigStore
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string DefaultPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "K-Loud", "config.json");

    public static AppConfig Load(string? path = null)
    {
        path ??= DefaultPath;
        AppConfig config;
        try
        {
            config = File.Exists(path)
                ? JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(path), JsonOptions) ?? new AppConfig()
                : new AppConfig();
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            // File corrotto: lo conserva per diagnosi e riparte dai default.
            TryBackup(path);
            config = new AppConfig();
        }
        config.Normalize();
        return config;
    }

    public static void Save(AppConfig config, string? path = null)
    {
        path ??= DefaultPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(config, JsonOptions));
        File.Move(tmp, path, overwrite: true);
    }

    private static void TryBackup(string path)
    {
        try
        {
            if (File.Exists(path)) File.Copy(path, path + ".bak", overwrite: true);
        }
        catch (IOException)
        {
        }
    }
}
