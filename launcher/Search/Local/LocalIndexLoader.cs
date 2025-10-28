namespace Launcher.Search.Local;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Launcher.Configuration;
using Launcher.Logging;

internal sealed class LocalIndexLoader
{
    private static readonly string[] SupportedExtensions =
    {
        ".lnk",
        ".url",
        ".exe",
        ".appref-ms",
        ".bat",
        ".cmd",
        ".ps1",
    };

    private UserConfig _config;
    private readonly string _userDesktop;
    private readonly string _commonDesktop;
    private readonly string _userStartMenu;
    private readonly string _commonStartMenu;

    public LocalIndexLoader(UserConfig config)
    {
        _config = config;
        _userDesktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        _commonDesktop = Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
        _userStartMenu = Environment.GetFolderPath(Environment.SpecialFolder.StartMenu);
        _commonStartMenu = Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu);
    }

    public void UpdateConfig(UserConfig config)
    {
        Volatile.Write(ref _config, config);
    }

    public Task<LocalIndexEntry[]> LoadAsync(CancellationToken cancellationToken)
    {
        var snapshot = Volatile.Read(ref _config);
        return Task.Run(() => BuildIndex(snapshot, cancellationToken), cancellationToken);
    }

    private LocalIndexEntry[] BuildIndex(UserConfig config, CancellationToken cancellationToken)
    {
        var targets = ResolveTargets(config);
        AppLogger.Info($"LocalIndexLoader: 开始索引，目标目录 {targets.Count}");
        var options = new EnumerationOptions
        {
            IgnoreInaccessible = true,
            RecurseSubdirectories = true,
            ReturnSpecialDirectories = false,
            AttributesToSkip = FileAttributes.System | FileAttributes.Temporary,
        };

        var results = new List<LocalIndexEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var target in targets)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!Directory.Exists(target.Path))
            {
                AppLogger.Info($"LocalIndexLoader: 目录不存在 {target.Path}");
                continue;
            }

            try
            {
                foreach (var file in Directory.EnumerateFiles(target.Path, "*", options))
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (!IsSupported(file))
                    {
                        continue;
                    }

                    if (!seen.Add(file))
                    {
                        continue;
                    }

                    results.Add(CreateEntry(file, target.Label));
                }
            }
            catch (IOException ex)
            {
                AppLogger.Error($"LocalIndexLoader: 读取目录失败 {target.Path}", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                AppLogger.Error($"LocalIndexLoader: 无权访问目录 {target.Path}", ex);
            }
        }

        AppLogger.Info($"LocalIndexLoader: 完成索引，共 {results.Count} 条");
        return results.ToArray();
    }

    private List<TargetDirectory> ResolveTargets(UserConfig config)
    {
        var directories = new List<TargetDirectory>();
        var configured = config.Search.IndexDirectories;
        if (configured.Count > 0)
        {
            foreach (var entry in configured)
            {
                if (string.IsNullOrWhiteSpace(entry))
                {
                    continue;
                }

                var expanded = Environment.ExpandEnvironmentVariables(entry.Trim());
                if (string.IsNullOrWhiteSpace(expanded))
                {
                    continue;
                }

                directories.Add(new TargetDirectory(expanded, DetermineLabel(expanded)));
            }
        }
        else
        {
            AddDefaultTarget(_userDesktop, "桌面");
            AddDefaultTarget(_commonDesktop, "桌面");
            AddDefaultTarget(_userStartMenu, "开始菜单");
            AddDefaultTarget(_commonStartMenu, "开始菜单");
        }

        var distinct = new Dictionary<string, TargetDirectory>(StringComparer.OrdinalIgnoreCase);
        foreach (var target in directories)
        {
            try
            {
                var normalized = Path.GetFullPath(target.Path);
                if (!distinct.ContainsKey(normalized))
                {
                    distinct[normalized] = target with { Path = normalized };
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                // 跳过无法规范化的路径。
            }
        }

        return distinct.Values.ToList();

        void AddDefaultTarget(string path, string label)
        {
            if (!string.IsNullOrWhiteSpace(path))
            {
                directories.Add(new TargetDirectory(path, label));
            }
        }
    }

    private string DetermineLabel(string path)
    {
        if (IsSamePath(path, _userDesktop) || IsSamePath(path, _commonDesktop))
        {
            return "桌面";
        }

        if (IsSamePath(path, _userStartMenu) || IsSamePath(path, _commonStartMenu))
        {
            return "开始菜单";
        }

        var trimmed = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var name = Path.GetFileName(trimmed);
        return string.IsNullOrWhiteSpace(name) ? trimmed : name;
    }

    private static bool IsSupported(string filePath)
    {
        var extension = Path.GetExtension(filePath);
        if (string.IsNullOrEmpty(extension))
        {
            return false;
        }

        foreach (var candidate in SupportedExtensions)
        {
            if (extension.Equals(candidate, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsSamePath(string left, string right)
    {
        if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
        {
            return false;
        }

        try
        {
            return string.Equals(Path.GetFullPath(left), Path.GetFullPath(right), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static LocalIndexEntry CreateEntry(string fullPath, string label)
    {
        var fileName = Path.GetFileNameWithoutExtension(fullPath);
        var displayName = string.IsNullOrWhiteSpace(fileName) ? Path.GetFileName(fullPath) ?? fullPath : fileName;
        return new LocalIndexEntry(fullPath, displayName, label);
    }

    private record struct TargetDirectory(string Path, string Label);
}
