namespace Launcher.Platform;

using System;
using System.Diagnostics;
using Microsoft.Win32;

internal static class AutoLaunchHelper
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Launcher";

    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        if (key is null)
        {
            return false;
        }

        var expected = BuildExecutableCommand();
        var current = key.GetValue(ValueName) as string;
        return string.Equals(current, expected, StringComparison.OrdinalIgnoreCase);
    }

    public static void Enable()
    {
        var command = BuildExecutableCommand();
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);
        key.SetValue(ValueName, command, RegistryValueKind.String);
    }

    public static void Disable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
        if (key is null)
        {
            return;
        }

        try
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
        catch (ArgumentException)
        {
            // 缺少键值时忽略。
        }
    }

    private static string BuildExecutableCommand()
    {
        var processPath = Environment.ProcessPath
            ?? Process.GetCurrentProcess().MainModule?.FileName
            ?? throw new InvalidOperationException("无法获取当前进程路径，开机自启配置失败。");
        return $"\"{processPath}\"";
    }
}
