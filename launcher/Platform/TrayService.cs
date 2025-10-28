namespace Launcher.Platform;

using System;

public sealed class TrayService : IDisposable
{
    private bool _initialized;

    public event EventHandler? ShowRequested;

    public event EventHandler? ConfigureRequested;

    public event EventHandler? ExitRequested;

    public void Initialize()
    {
        if (_initialized)
        {
            return;
        }

        // TODO: 实例化托盘图标并绑定菜单事件。
        _initialized = true;
    }

    public void Dispose()
    {
        if (!_initialized)
        {
            return;
        }

        _initialized = false;
        // TODO: 释放托盘资源。
    }

    public void RaiseShowRequested()
    {
        ShowRequested?.Invoke(this, EventArgs.Empty);
    }

    public void RaiseConfigureRequested()
    {
        ConfigureRequested?.Invoke(this, EventArgs.Empty);
    }

    public void RaiseExitRequested()
    {
        ExitRequested?.Invoke(this, EventArgs.Empty);
    }
}
