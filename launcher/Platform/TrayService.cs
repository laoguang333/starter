namespace Launcher.Platform;

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class TrayService : IDisposable
{
    private bool _initialized;
    private NotifyIcon? _notifyIcon;
    private ContextMenuStrip? _contextMenu;
    private ToolStripMenuItem? _headerItem;
    private ToolStripMenuItem? _showMenuItem;
    private ToolStripMenuItem? _configureMenuItem;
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

        _contextMenu = new ContextMenuStrip
        {
            Renderer = new TrayMenuRenderer(),
            ShowImageMargin = false,
            Padding = new Padding(6, 8, 6, 8),
            BackColor = Color.FromArgb(30, 30, 30),
            ForeColor = Color.FromArgb(230, 230, 230),
            Font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point),
        };

        _headerItem = new ToolStripMenuItem(GetProcessDisplayName())
        {
            Enabled = false,
            ForeColor = Color.FromArgb(160, 160, 160),
            Padding = new Padding(4, 4, 4, 8),
        };

        _showMenuItem = new ToolStripMenuItem("显示")
        {
            Padding = new Padding(4, 4, 4, 4),
        };
        _showMenuItem.Click += OnShowMenuItemClick;
        _configureMenuItem = new ToolStripMenuItem("设置…")
        {
            Padding = new Padding(4, 4, 4, 4),
        };
        _configureMenuItem.Click += OnConfigureMenuItemClick;
        _exitMenuItem = new ToolStripMenuItem("退出")
        {
            Padding = new Padding(4, 4, 4, 4),
        };
        _exitMenuItem.Click += OnExitMenuItemClick;
        _contextMenu.Items.Add(_headerItem);
        _contextMenu.Items.Add(new ToolStripSeparator());
        _contextMenu.Items.Add(_showMenuItem);
        _contextMenu.Items.Add(_configureMenuItem);
        _contextMenu.Items.Add(new ToolStripSeparator());
        _contextMenu.Items.Add(_exitMenuItem);

        _notifyIcon = new NotifyIcon
        {
            Text = _headerItem.Text,
            Icon = CreateTrayIcon(),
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

        if (_headerItem is not null)
        {
            _headerItem.Dispose();
            _headerItem = null;
        }

        if (_showMenuItem is not null)
        {
            _showMenuItem.Click -= OnShowMenuItemClick;
            _showMenuItem.Dispose();
            _showMenuItem = null;
        }

        if (_configureMenuItem is not null)
        {
            _configureMenuItem.Click -= OnConfigureMenuItemClick;
            _configureMenuItem.Dispose();
            _configureMenuItem = null;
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

    private void OnConfigureMenuItemClick(object? sender, EventArgs e)
    {
        OnConfigureRequested();
    }

    private void OnExitMenuItemClick(object? sender, EventArgs e)
    {
        OnExitRequested();
    }

    private static string GetProcessDisplayName()
    {
        var processName = AppDomain.CurrentDomain.FriendlyName;
        var trayText = Path.GetFileNameWithoutExtension(processName);
        return string.IsNullOrWhiteSpace(trayText) ? processName : trayText;
    }

    private static Icon CreateTrayIcon()
    {
        const int size = 32;
        using var bitmap = new Bitmap(size, size);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, size - 1, size - 1);
            using var brush = new LinearGradientBrush(
                rect,
                Color.FromArgb(92, 204, 255),
                Color.FromArgb(72, 146, 255),
                135f);
            graphics.FillEllipse(brush, rect);

            using var pen = new Pen(Color.FromArgb(20, 20, 20), 1f);
            graphics.DrawEllipse(pen, rect);

            using var font = new Font("Segoe UI Semibold", size * 0.42f, FontStyle.Bold, GraphicsUnit.Pixel);
            var text = "L";
            var textSize = graphics.MeasureString(text, font);
            var textPoint = new PointF(
                (size - textSize.Width) / 2f,
                (size - textSize.Height) / 2f - 1f);
            using var textBrush = new SolidBrush(Color.White);
            graphics.DrawString(text, font, textBrush, textPoint);
        }

        var hIcon = bitmap.GetHicon();
        try
        {
            using var icon = Icon.FromHandle(hIcon);
            return (Icon)icon.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    private sealed class TrayMenuRenderer : ToolStripProfessionalRenderer
    {
        public TrayMenuRenderer()
            : base(new TrayMenuColorTable())
        {
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (!e.Item.Enabled)
            {
                e.TextColor = Color.FromArgb(150, 150, 150);
            }

            base.OnRenderItemText(e);
        }
    }

    private sealed class TrayMenuColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Color.FromArgb(32, 32, 32);

        public override Color MenuBorder => Color.FromArgb(45, 45, 45);

        public override Color MenuItemBorder => Color.FromArgb(60, 120, 255);

        public override Color MenuItemSelected => Color.FromArgb(55, 55, 55);

        public override Color MenuItemSelectedGradientBegin => MenuItemSelected;

        public override Color MenuItemSelectedGradientEnd => MenuItemSelected;

        public override Color SeparatorDark => Color.FromArgb(60, 60, 60);

        public override Color ImageMarginGradientBegin => ToolStripDropDownBackground;

        public override Color ImageMarginGradientMiddle => ToolStripDropDownBackground;

        public override Color ImageMarginGradientEnd => ToolStripDropDownBackground;
    }
}
