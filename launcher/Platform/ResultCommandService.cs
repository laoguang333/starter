namespace Launcher.Platform;

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using Launcher.Logging;

internal static class ResultCommandService
{
    public static void Open(string target)
    {
        if (string.IsNullOrWhiteSpace(target))
        {
            AppLogger.Warn("ResultCommandService: Open 目标为空");
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = target,
                UseShellExecute = true,
            });
        }
        catch (Win32Exception ex)
        {
            AppLogger.Error($"ResultCommandService: 打开 {target} 失败", ex);
        }
        catch (InvalidOperationException ex)
        {
            AppLogger.Error($"ResultCommandService: 打开 {target} 失败", ex);
        }
    }

    public static void OpenContainingFolder(string target)
    {
        if (string.IsNullOrWhiteSpace(target))
        {
            return;
        }

        try
        {
            var normalized = File.Exists(target) || Directory.Exists(target)
                ? Path.GetFullPath(target)
                : target;
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"/select,\"{normalized}\"",
                UseShellExecute = true,
            });
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            AppLogger.Error($"ResultCommandService: 打开所在文件夹失败 {target}", ex);
        }
    }

    public static void OpenWith(string target)
    {
        if (string.IsNullOrWhiteSpace(target))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "rundll32.exe",
                Arguments = $"shell32.dll,OpenAs_RunDLL \"{target}\"",
                UseShellExecute = false,
            });
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            AppLogger.Error($"ResultCommandService: 打开方式失败 {target}", ex);
        }
    }

    public static void Copy(string target)
    {
        if (string.IsNullOrWhiteSpace(target))
        {
            return;
        }

        try
        {
            if (File.Exists(target) || Directory.Exists(target))
            {
                var files = new System.Collections.Specialized.StringCollection { target };
                var dataObject = new DataObject();
                dataObject.SetFileDropList(files);
                Clipboard.SetDataObject(dataObject, true);
            }
            else
            {
                Clipboard.SetText(target);
            }
        }
        catch (ExternalException ex)
        {
            AppLogger.Error($"ResultCommandService: 复制失败 {target}", ex);
        }
        catch (InvalidOperationException ex)
        {
            AppLogger.Error($"ResultCommandService: 复制失败 {target}", ex);
        }
    }

    public static void CopyPath(string target)
    {
        if (string.IsNullOrWhiteSpace(target))
        {
            return;
        }

        try
        {
            Clipboard.SetText(target);
        }
        catch (ExternalException ex)
        {
            AppLogger.Error($"ResultCommandService: 复制路径失败 {target}", ex);
        }
        catch (InvalidOperationException ex)
        {
            AppLogger.Error($"ResultCommandService: 复制路径失败 {target}", ex);
        }
    }
}
