namespace Launcher.Configuration;

using System;
using System.Collections.Generic;

internal sealed class UserConfig
{
    public string Version { get; set; } = "1.0.0";

    public WindowOptions Window { get; set; } = new();

    public HotkeyOptions Hotkey { get; set; } = new();

    public SearchOptions Search { get; set; } = new();

    public StartupOptions Startup { get; set; } = new();

    internal sealed class WindowOptions
    {
        public double Width { get; set; } = 600;

        public double Height { get; set; } = 160;

        public bool RememberPosition { get; set; }

        public double? Top { get; set; }

        public double? Left { get; set; }
    }

    internal sealed class HotkeyOptions
    {
        public string Gesture { get; set; } = "Alt+Space";

        public bool Enabled { get; set; } = true;
    }

    internal sealed class SearchOptions
    {
        public int MaxResults { get; set; } = 200;

        public IReadOnlyList<string> Sources { get; set; } = new List<string> { "Local", "Everything" };

        public IReadOnlyList<string> IndexDirectories { get; set; }
            = Array.Empty<string>();
    }

    internal sealed class StartupOptions
    {
        public bool LaunchOnSystemStartup { get; set; }
    }
}
