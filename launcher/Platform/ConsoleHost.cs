namespace Launcher.Platform;

using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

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
                return;
            }

            var error = Marshal.GetLastWin32Error();
            const int ErrorAccessDenied = 5;
            if (error == ErrorAccessDenied)
            {
                // 已经附加到控制台，忽略。
                return;
            }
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
