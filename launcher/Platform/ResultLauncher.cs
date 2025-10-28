namespace Launcher.Platform;

using System;
using System.ComponentModel;
using System.Diagnostics;
using Launcher.History;
using Launcher.Logging;
using Launcher.Search;

internal sealed class ResultLauncher
{
    private readonly HistoryStore _historyStore;

    public ResultLauncher(HistoryStore historyStore)
    {
        _historyStore = historyStore;
    }

    public bool Launch(SearchEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var target = entry.LaunchArgument ?? entry.Description ?? entry.Id;
        if (string.IsNullOrWhiteSpace(target))
        {
            AppLogger.Warn($"ResultLauncher: LaunchArgument 缺失，无法启动 {entry.Title}");
            return false;
        }

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = target,
                UseShellExecute = true,
            };

            Process.Start(startInfo);
            _historyStore.RecordLaunch(entry);
            AppLogger.Info($"ResultLauncher: 已启动 {target}");
            return true;
        }
        catch (Win32Exception ex)
        {
            AppLogger.Error($"ResultLauncher: 启动 {target} 失败", ex);
            return false;
        }
        catch (InvalidOperationException ex)
        {
            AppLogger.Error($"ResultLauncher: 启动 {target} 失败", ex);
            return false;
        }
        catch (PlatformNotSupportedException ex)
        {
            AppLogger.Error($"ResultLauncher: 启动 {target} 失败", ex);
            return false;
        }
    }
}
