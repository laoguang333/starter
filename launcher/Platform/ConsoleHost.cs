namespace Launcher.Platform;

using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Launcher.Logging;

internal static class ConsoleHost
{
    private const uint AttachParentProcess = 0xFFFFFFFF;

    public static void TryAttachToParentConsole()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        try
        {
            if (AttachConsole(AttachParentProcess))
            {
                AppLogger.Info("ConsoleHost: 已附加到父控制台");
                return;
            }

            var error = Marshal.GetLastWin32Error();
            const int ErrorAccessDenied = 5;
            if (error == ErrorAccessDenied)
            {
                // 已经附加到控制台，忽略。
                return;
            }
            AppLogger.Info($"ConsoleHost: 附加控制台失败 Win32Error={error}");
        }
        catch (DllNotFoundException)
        {
            // 在非 Windows 平台不会发生，忽略。
        }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool AttachConsole(uint dwProcessId);
}
