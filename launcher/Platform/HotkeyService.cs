namespace Launcher.Platform;

using System;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;
using Launcher.Configuration;
using Launcher.Logging;

internal sealed class HotkeyService : IDisposable
{
    private const int HotkeyId = 0x4001;
    private const int WmHotkey = 0x0312;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;
    private const uint ModWin = 0x0008;
    private const uint ModNoRepeat = 0x4000;

    private readonly ConfigManager _configManager;
    private HwndSource? _messageWindow;
    private IntPtr _handle;
    private bool _registered;

    public HotkeyService(ConfigManager configManager)
    {
        _configManager = configManager;
        _configManager.ConfigurationChanged += OnConfigurationChanged;
    }

    public event EventHandler? Activated;

    public string? RegisteredGesture { get; private set; }

    public void Register(UserConfig config)
    {
        Unregister();

        if (!config.Hotkey.Enabled || string.IsNullOrWhiteSpace(config.Hotkey.Gesture))
        {
            return;
        }

        if (!TryParseGesture(config.Hotkey.Gesture, out var modifiers, out var virtualKey))
        {
            AppLogger.Warn($"HotkeyService: 无法解析热键 {config.Hotkey.Gesture}");
            return;
        }

        EnsureMessageWindow();

        if (!RegisterHotKey(_handle, HotkeyId, modifiers, virtualKey))
        {
            var error = Marshal.GetLastWin32Error();
            AppLogger.Error($"HotkeyService: 注册热键失败，错误码={error}");
            return;
        }

        RegisteredGesture = config.Hotkey.Gesture;
        _registered = true;
        AppLogger.Info($"HotkeyService: 已注册热键 {RegisteredGesture}");
    }

    public void Unregister()
    {
        if (!_registered || _handle == IntPtr.Zero)
        {
            RegisteredGesture = null;
            return;
        }

        if (!UnregisterHotKey(_handle, HotkeyId))
        {
            var error = Marshal.GetLastWin32Error();
            AppLogger.Warn($"HotkeyService: 注销热键失败，错误码={error}");
        }

        RegisteredGesture = null;
        _registered = false;
        AppLogger.Info("HotkeyService: 已注销热键");
    }

    public void Dispose()
    {
        _configManager.ConfigurationChanged -= OnConfigurationChanged;
        Unregister();
        if (_messageWindow is not null)
        {
            _messageWindow.RemoveHook(WndProc);
            _messageWindow.Dispose();
            _messageWindow = null;
        }

        _handle = IntPtr.Zero;
        GC.SuppressFinalize(this);
    }

    private void OnConfigurationChanged(object? sender, ConfigChangedEventArgs args)
    {
        Register(args.Config);
    }

    private void EnsureMessageWindow()
    {
        if (_messageWindow is not null)
        {
            _handle = _messageWindow.Handle;
            return;
        }

        var parameters = new HwndSourceParameters("LauncherHotkeyWindow")
        {
            Width = 0,
            Height = 0,
            PositionX = 0,
            PositionY = 0,
            WindowStyle = unchecked((int)0x80000000), // WS_POPUP
            ExtendedWindowStyle = unchecked((int)0x00000080), // WS_EX_TOOLWINDOW
            ParentWindow = new IntPtr(-3), // HWND_MESSAGE
        };

        _messageWindow = new HwndSource(parameters);
        _messageWindow.AddHook(WndProc);
        _handle = _messageWindow.Handle;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            Activated?.Invoke(this, EventArgs.Empty);
            handled = true;
        }

        return IntPtr.Zero;
    }

    private static bool TryParseGesture(string gesture, out uint modifiers, out uint virtualKey)
    {
        modifiers = 0;
        virtualKey = 0;

        try
        {
            var converter = new KeyGestureConverter();
            if (converter.ConvertFromInvariantString(gesture) is not KeyGesture keyGesture)
            {
                return false;
            }

            if (keyGesture.Key == Key.None)
            {
                return false;
            }

            virtualKey = (uint)KeyInterop.VirtualKeyFromKey(keyGesture.Key);
            modifiers = ConvertModifiers(keyGesture.Modifiers) | ModNoRepeat;
            return true;
        }
        catch (NotSupportedException)
        {
            return false;
        }
    }

    private static uint ConvertModifiers(ModifierKeys modifiers)
    {
        uint result = 0;
        if ((modifiers & ModifierKeys.Alt) != 0)
        {
            result |= ModAlt;
        }

        if ((modifiers & ModifierKeys.Control) != 0)
        {
            result |= ModControl;
        }

        if ((modifiers & ModifierKeys.Shift) != 0)
        {
            result |= ModShift;
        }

        if ((modifiers & ModifierKeys.Windows) != 0)
        {
            result |= ModWin;
        }

        return result;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
