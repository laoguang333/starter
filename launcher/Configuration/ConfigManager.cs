namespace Launcher.Configuration;

using System;
using System.IO;
using System.Text.Json;

public sealed class ConfigManager
{
    private readonly ConfigPaths _paths;
    private readonly JsonSerializerOptions _serializerOptions;

    public ConfigManager(ConfigPaths paths)
    {
        _paths = paths;
        _serializerOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
            AllowTrailingCommas = true,
        };
    }

    public event EventHandler<UserConfig>? ConfigurationChanged;

    public UserConfig Load()
    {
        Directory.CreateDirectory(_paths.RootDirectory);
        if (!File.Exists(_paths.ConfigFile))
        {
            var created = CreateDefaultConfig();
            Save(created);
            return created;
        }

        try
        {
            using var stream = File.OpenRead(_paths.ConfigFile);
            var config = JsonSerializer.Deserialize<UserConfig>(stream, _serializerOptions);
            return config ?? CreateDefaultConfig();
        }
        catch (Exception ex) when (ex is JsonException or IOException)
        {
            var backup = _paths.ConfigFile + ".broken";
            try
            {
                File.Copy(_paths.ConfigFile, backup, overwrite: true);
            }
            catch (IOException)
            {
                // 忽略备份失败，不影响重置逻辑。
            }

            var fallback = CreateDefaultConfig();
            Save(fallback);
            return fallback;
        }
    }

    public void Save(UserConfig config)
    {
        Directory.CreateDirectory(_paths.RootDirectory);
        var json = JsonSerializer.Serialize(config, _serializerOptions);
        File.WriteAllText(_paths.ConfigFile, json);
        ConfigurationChanged?.Invoke(this, config);
    }

    public UserConfig CreateDefaultConfig() => new();
}
