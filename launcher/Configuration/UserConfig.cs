namespace Launcher.Configuration;

using System;
using System.Collections.Generic;

public sealed class UserConfig
{
    public string Version { get; set; } = "1.0.0";

    public WindowOptions Window { get; set; } = new();

    public HotkeyOptions Hotkey { get; set; } = new();

    public SearchOptions Search { get; set; } = new();

    public StartupOptions Startup { get; set; } = new();

    public sealed class WindowOptions
    {
        public double Width { get; set; } = 600;

        public double Height { get; set; } = 360;

        public bool RememberPosition { get; set; } = false;

        public double? Top { get; set; }
            = null;

        public double? Left { get; set; }
            = null;
    }

    public sealed class HotkeyOptions
    {
        public string Gesture { get; set; } = "Ctrl+L";

        public bool Enabled { get; set; } = true;
    }

    public sealed class SearchOptions
    {
        public int MaxResults { get; set; } = 50;

        public IReadOnlyList<string> Sources { get; set; } = new List<string> { "Everything" };

        public IReadOnlyList<string> IndexDirectories { get; set; }
            = Array.Empty<string>();
    }

    public sealed class StartupOptions
    {
        public bool LaunchOnSystemStartup { get; set; } = false;
    }
}
