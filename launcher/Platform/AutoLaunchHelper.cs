namespace Launcher.Platform;

using System;

internal static class AutoLaunchHelper
{
    public static bool IsEnabled()
    {
        // TODO: 读取注册表，判断是否已设置开机自启。
        return false;
    }

    public static void Enable()
    {
        // TODO: 写入注册表，实现开机自启。
    }

    public static void Disable()
    {
        // TODO: 移除开机自启配置。
    }
}
