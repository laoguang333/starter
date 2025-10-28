namespace Launcher.Platform;

using System;

public sealed class AutoLaunchHelper
{
    public bool IsEnabled()
    {
        // TODO: 读取注册表，判断是否已设置开机自启。
        return false;
    }

    public void Enable()
    {
        // TODO: 写入注册表，实现开机自启。
    }

    public void Disable()
    {
        // TODO: 移除开机自启配置。
    }
}
