namespace Launcher.Configuration;

using System;
using System.IO;

internal sealed class ConfigPaths
{
    public ConfigPaths(string rootDirectory, string configFileName, string databaseFileName)
    {
        RootDirectory = rootDirectory;
        ConfigFile = Path.Combine(rootDirectory, configFileName);
        DatabaseFile = Path.Combine(rootDirectory, databaseFileName);
    }

    public string RootDirectory { get; }

    public string ConfigFile { get; }

    public string DatabaseFile { get; }

    public static ConfigPaths CreateDefault()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var root = Path.Combine(appData, "Launcher");
        return new ConfigPaths(root, "settings.json", "history.db");
    }
}
