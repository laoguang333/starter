namespace Launcher.Platform;

using System;
using Launcher.Configuration;

internal sealed class HotkeyService : IDisposable
{
    private readonly ConfigManager _configManager;

    public HotkeyService(ConfigManager configManager)
    {
        _configManager = configManager;
        _configManager.ConfigurationChanged += OnConfigurationChanged;
    }

    public event EventHandler? Activated;

    public string? RegisteredGesture { get; private set; }

    public void Register(UserConfig config)
    {
        if (!config.Hotkey.Enabled)
        {
            return;
        }

        RegisteredGesture = config.Hotkey.Gesture;
        // TODO: 使用 Win32 API 注册全局热键。
    }

    public void Unregister()
    {
        if (RegisteredGesture is null)
        {
            return;
        }

        // TODO: 注销全局热键。
        RegisteredGesture = null;
    }

    public void RaiseActivated()
    {
        Activated?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        _configManager.ConfigurationChanged -= OnConfigurationChanged;
        Unregister();
    }

    private void OnConfigurationChanged(object? sender, ConfigChangedEventArgs args)
    {
        Register(args.Config);
    }
}
