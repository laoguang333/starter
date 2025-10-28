using System;
using System.Collections.Generic;
using System.Windows;
using Launcher.Bootstrap;
using Launcher.Configuration;
using Launcher.History;
using Launcher.Platform;
using Launcher.Search;
using Launcher.Search.Everything;
using Launcher.Search.Local;
using Launcher.Search.SearchSources;
using Launcher.Ui;

namespace Launcher;

[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "CA1515:Consider making type internal",
    Justification = "WPF 启动器入口类型必须为 public 以供 XAML 生成代码引用。")]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "CA1001:Types that own disposable fields should be disposable",
    Justification = "资源在 OnExit 中集中释放，生命周期与 WPF Application 一致。")]
public partial class App : Application
{
    private AppBootstrapper? _bootstrapper;
    private ConfigManager? _configManager;
    private UserConfig? _userConfig;
    private HotkeyService? _hotkeyService;
    private TrayService? _trayService;
    private LocalIndexAdapter? _localIndexAdapter;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var configPaths = ConfigPaths.CreateDefault();
        _configManager = new ConfigManager(configPaths);
        _userConfig = _configManager.Load();
        var historyStore = new HistoryStore(configPaths);
        var rankingService = new RankingService(historyStore);
        var commandRouter = new CommandRouter();

        var localIndexLoader = new LocalIndexLoader(_userConfig);
        var localIndexAdapter = new LocalIndexAdapter(localIndexLoader, _configManager);
        _localIndexAdapter = localIndexAdapter;

        var availableSources = new Dictionary<string, SourceAdapter>(StringComparer.OrdinalIgnoreCase)
        {
            ["Local"] = localIndexAdapter,
            ["Everything"] = new EverythingAdapter(),
        };

        var activeSources = new List<SourceAdapter>();
        foreach (var sourceName in _userConfig.Search.Sources)
        {
            if (availableSources.TryGetValue(sourceName, out var adapter) && !activeSources.Contains(adapter))
            {
                activeSources.Add(adapter);
            }
        }

        if (activeSources.Count == 0)
        {
            activeSources.Add(localIndexAdapter);
        }

        var searchHub = new SearchHub(commandRouter, rankingService, activeSources);
        var hotkeyService = new HotkeyService(_configManager);
        hotkeyService.Activated += OnHotkeyActivated;
        _hotkeyService = hotkeyService;

        var trayService = new TrayService();
        trayService.ShowRequested += OnTrayShowRequested;
        trayService.ConfigureRequested += OnTrayConfigureRequested;
        trayService.ExitRequested += OnTrayExitRequested;
        _trayService = trayService;

        _bootstrapper = new AppBootstrapper(_configManager, historyStore, searchHub, hotkeyService, trayService);
        await _bootstrapper.InitializeAsync(_userConfig).ConfigureAwait(true);

        var viewModel = new LauncherViewModel(searchHub, _userConfig);
        var window = new MainWindow
        {
            DataContext = viewModel,
        };

        window.Width = _userConfig.Window.Width;
        window.Height = _userConfig.Window.Height;
        if (_userConfig.Window.RememberPosition
            && _userConfig.Window.Top is double top
            && _userConfig.Window.Left is double left)
        {
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Top = top;
            window.Left = left;
        }

        MainWindow = window;
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotkeyService?.Activated -= OnHotkeyActivated;

        if (_trayService is not null)
        {
            _trayService.ShowRequested -= OnTrayShowRequested;
            _trayService.ConfigureRequested -= OnTrayConfigureRequested;
            _trayService.ExitRequested -= OnTrayExitRequested;
        }

        _localIndexAdapter?.Dispose();

        if (_configManager is not null && _userConfig is not null && MainWindow is Window window)
        {
            _userConfig.Window.Width = window.Width;
            _userConfig.Window.Height = window.Height;
            if (_userConfig.Window.RememberPosition)
            {
                _userConfig.Window.Top = window.Top;
                _userConfig.Window.Left = window.Left;
            }

            _configManager.Save(_userConfig);
        }

        _bootstrapper?.Dispose();
        base.OnExit(e);
    }

    private void OnHotkeyActivated(object? sender, EventArgs e)
    {
        ShowLauncherWindow();
    }

    private void OnTrayShowRequested(object? sender, EventArgs e)
    {
        ShowLauncherWindow();
    }

    private void OnTrayConfigureRequested(object? sender, EventArgs e)
    {
        // TODO: 打开设置界面或配置文件位置。
    }

    private void OnTrayExitRequested(object? sender, EventArgs e)
    {
        Shutdown();
    }

    private void ShowLauncherWindow()
    {
        if (MainWindow is not Window window)
        {
            return;
        }

        if (!window.IsVisible)
        {
            window.Show();
        }

        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }

        window.Activate();
        window.Topmost = true;
        window.Topmost = false;
        window.Focus();
    }
}

