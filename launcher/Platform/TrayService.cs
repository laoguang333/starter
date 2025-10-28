namespace Launcher.Platform;

using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

internal sealed class TrayService : IDisposable
{
    private bool _initialized;
    private NotifyIcon? _notifyIcon;
    private ContextMenuStrip? _contextMenu;
    private ToolStripMenuItem? _showMenuItem;
    private ToolStripMenuItem? _exitMenuItem;

    public event EventHandler? ShowRequested;

    public event EventHandler? ConfigureRequested;

    public event EventHandler? ExitRequested;

    public void Initialize()
    {
        if (_initialized)
        {
            return;
        }

        _contextMenu = new ContextMenuStrip();
        _showMenuItem = new ToolStripMenuItem("显示");
        _showMenuItem.Click += OnShowMenuItemClick;
        _exitMenuItem = new ToolStripMenuItem("退出");
        _exitMenuItem.Click += OnExitMenuItemClick;
        _contextMenu.Items.Add(_showMenuItem);
        _contextMenu.Items.Add(new ToolStripSeparator());
        _contextMenu.Items.Add(_exitMenuItem);

        var processName = AppDomain.CurrentDomain.FriendlyName;
        var trayText = Path.GetFileNameWithoutExtension(processName);
        if (string.IsNullOrWhiteSpace(trayText))
        {
            trayText = processName;
        }

        _notifyIcon = new NotifyIcon
        {
            Text = trayText,
            Icon = SystemIcons.Application,
            Visible = true,
            ContextMenuStrip = _contextMenu,
        };
        _notifyIcon.MouseDoubleClick += OnNotifyIconMouseDoubleClick;

        _initialized = true;
    }

    public void Dispose()
    {
        if (!_initialized)
        {
            return;
        }

        _initialized = false;

        if (_notifyIcon is not null)
        {
            _notifyIcon.MouseDoubleClick -= OnNotifyIconMouseDoubleClick;
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _notifyIcon = null;
        }

        if (_showMenuItem is not null)
        {
            _showMenuItem.Click -= OnShowMenuItemClick;
            _showMenuItem.Dispose();
            _showMenuItem = null;
        }

        if (_exitMenuItem is not null)
        {
            _exitMenuItem.Click -= OnExitMenuItemClick;
            _exitMenuItem.Dispose();
            _exitMenuItem = null;
        }

        if (_contextMenu is not null)
        {
            _contextMenu.Dispose();
            _contextMenu = null;
        }
    }

    internal void OnShowRequested()
    {
        ShowRequested?.Invoke(this, EventArgs.Empty);
    }

    internal void OnConfigureRequested()
    {
        ConfigureRequested?.Invoke(this, EventArgs.Empty);
    }

    internal void OnExitRequested()
    {
        ExitRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnNotifyIconMouseDoubleClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            OnShowRequested();
        }
    }

    private void OnShowMenuItemClick(object? sender, EventArgs e)
    {
        OnShowRequested();
    }

    private void OnExitMenuItemClick(object? sender, EventArgs e)
    {
        OnExitRequested();
    }
}
