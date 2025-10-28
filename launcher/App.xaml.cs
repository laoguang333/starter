using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Loader;
using System.Threading;
using System.Windows;
using Launcher.Bootstrap;
using Launcher.Configuration;
using Launcher.History;
using Launcher.Logging;
using Launcher.Platform;
using Launcher.Search;
using Launcher.Search.Everything;
using Launcher.Search.Local;
using Launcher.Search.SearchSources;
using Launcher.Search.Web;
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
public partial class App : System.Windows.Application
{
    private AppBootstrapper? _bootstrapper;
    private ConfigManager? _configManager;
    private UserConfig? _userConfig;
    private HotkeyService? _hotkeyService;
    private TrayService? _trayService;
    private LocalIndexAdapter? _localIndexAdapter;
    private bool _terminationHandlersAttached;
    private Mutex? _instanceMutex;
    private bool _ownsInstanceMutex;
    private const string DuplicateInstanceMessage = "检测到已有 Launcher 实例运行，本次启动将退出。";

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (!EnsureSingleInstance())
        {
#pragma warning disable CA1303 // 启动时输出固定中文提示，无需资源化。
            Console.WriteLine(DuplicateInstanceMessage);
#pragma warning restore CA1303
            Shutdown();
            return;
        }

        ConsoleHost.TryAttachToParentConsole();
        AttachTerminationHandlers();

        var configPaths = ConfigPaths.CreateDefault();
        AppLogger.Initialize(Path.Combine(configPaths.RootDirectory, "launcher.log"));
        AppLogger.Info("应用启动");

        _configManager = new ConfigManager(configPaths);
        _userConfig = _configManager.Load();
        _configManager.ConfigurationChanged += OnConfigurationChanged;
        if (string.Equals(_userConfig.Hotkey.Gesture, "Ctrl+L", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(_userConfig.Hotkey.Gesture))
        {
            _userConfig.Hotkey.Gesture = "Alt+Space";
        }
        if (_userConfig.Search.MaxResults < 200)
        {
            _userConfig.Search.MaxResults = 200;
        }
        AppLogger.Info($"配置加载完成，Sources={string.Join(',', _userConfig.Search.Sources)}");

        var historyStore = new HistoryStore(configPaths);
        var rankingService = new RankingService(historyStore);
        var commandRouter = new CommandRouter();
        var webCommands = CreateWebSearchCommands();
        RegisterCommands(commandRouter, webCommands);
        var resultLauncher = new ResultLauncher(historyStore);

        EnsureStartupSetting(_userConfig);

        var localIndexLoader = new LocalIndexLoader(_userConfig);
        var localIndexAdapter = new LocalIndexAdapter(localIndexLoader, _configManager);
        _localIndexAdapter = localIndexAdapter;

        var availableSources = new Dictionary<string, SourceAdapter>(StringComparer.OrdinalIgnoreCase)
        {
            ["Local"] = localIndexAdapter,
            ["Everything"] = new EverythingAdapter(),
            ["Web"] = new WebSearchAdapter(webCommands),
        };

        var activeSources = ResolveActiveSources(_userConfig, availableSources);
        AppLogger.Info($"启用搜索源: {string.Join(',', activeSources.Select(s => s.Name))}");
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

        var viewModel = new LauncherViewModel(searchHub, _userConfig, Dispatcher, resultLauncher);
        var window = new MainWindow
        {
            DataContext = viewModel,
        };

        window.Width = _userConfig.Window.Width;
        window.MinHeight = _userConfig.Window.Height;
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
        AppLogger.Info("应用退出");
        _hotkeyService?.Activated -= OnHotkeyActivated;

        if (_trayService is not null)
        {
            _trayService.ShowRequested -= OnTrayShowRequested;
            _trayService.ConfigureRequested -= OnTrayConfigureRequested;
            _trayService.ExitRequested -= OnTrayExitRequested;
        }

        _localIndexAdapter?.Dispose();
        DetachTerminationHandlers();

        if (_configManager is not null)
        {
            _configManager.ConfigurationChanged -= OnConfigurationChanged;
        }

        if (_configManager is not null && _userConfig is not null && MainWindow is Window window)
        {
            _userConfig.Window.Width = window.Width;
            _userConfig.Window.Height = window.MinHeight;
            if (_userConfig.Window.RememberPosition)
            {
                _userConfig.Window.Top = window.Top;
                _userConfig.Window.Left = window.Left;
            }

            _configManager.Save(_userConfig);
        }

        if (_ownsInstanceMutex && _instanceMutex is not null)
        {
            try
            {
                _instanceMutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
                // 已失去所有权时忽略异常。
            }

            _instanceMutex.Dispose();
            _instanceMutex = null;
            _ownsInstanceMutex = false;
        }

        _bootstrapper?.Dispose();
        base.OnExit(e);
    }

    private bool EnsureSingleInstance()
    {
        var entryName = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name ?? "Launcher";
        var mutexName = $@"Global\Launcher.SingleInstance.{entryName}";
        var mutex = new Mutex(false, mutexName);

        var acquired = false;
        try
        {
            acquired = mutex.WaitOne(TimeSpan.Zero, false);
        }
        catch (AbandonedMutexException)
        {
            acquired = true;
        }

        if (!acquired)
        {
            mutex.Dispose();
            return false;
        }

        _instanceMutex = mutex;
        _ownsInstanceMutex = true;
        return true;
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

    private static List<SourceAdapter> ResolveActiveSources(UserConfig config, Dictionary<string, SourceAdapter> available)
    {
        var configured = config.Search.Sources?.ToList() ?? new List<string>();
        if (!configured.Contains("Local", StringComparer.OrdinalIgnoreCase))
        {
            configured.Insert(0, "Local");
            config.Search.Sources = configured;
        }

        if (!configured.Contains("Web", StringComparer.OrdinalIgnoreCase))
        {
            configured.Add("Web");
            config.Search.Sources = configured;
        }

        var active = new List<SourceAdapter>();
        foreach (var sourceName in configured)
        {
            if (available.TryGetValue(sourceName, out var adapter) && !active.Contains(adapter))
            {
                active.Add(adapter);
            }
        }

        if (active.Count == 0 && available.TryGetValue("Local", out var fallback))
        {
            active.Add(fallback);
        }

        return active;
    }

    private static Dictionary<string, WebSearchCommand> CreateWebSearchCommands()
    {
        return new Dictionary<string, WebSearchCommand>(StringComparer.OrdinalIgnoreCase)
        {
            ["g"] = new WebSearchCommand
            {
                Provider = "Google",
                DisplayName = "Google",
                UrlTemplate = "https://www.google.com/search?q={0}",
            },
            ["b"] = new WebSearchCommand
            {
                Provider = "Bing",
                DisplayName = "Bing",
                UrlTemplate = "https://www.bing.com/search?q={0}",
            },
            ["bd"] = new WebSearchCommand
            {
                Provider = "Baidu",
                DisplayName = "百度",
                UrlTemplate = "https://www.baidu.com/s?wd={0}",
            },
        };
    }

    private static void RegisterCommands(CommandRouter router, IReadOnlyDictionary<string, WebSearchCommand> webCommands)
    {
        foreach (var (prefix, command) in webCommands)
        {
            router.Register(new CommandDescriptor
            {
                Prefix = prefix,
                Description = $"{command.DisplayName} 搜索",
                Hint = $"使用 {command.DisplayName} 搜索",
                Kind = CommandKind.WebSearch,
                WebSearch = command,
            });
        }
    }

    private static void EnsureStartupSetting(UserConfig config)
    {
        if (!config.Startup.LaunchOnSystemStartup)
        {
            config.Startup.LaunchOnSystemStartup = true;
        }

        ApplyStartupSetting(config);
    }

    private static void ApplyStartupSetting(UserConfig config)
    {
        try
        {
            if (config.Startup.LaunchOnSystemStartup)
            {
                AutoLaunchHelper.Enable();
            }
            else
            {
                AutoLaunchHelper.Disable();
            }
        }
        catch (InvalidOperationException ex)
        {
            AppLogger.Error("配置开机自启失败", ex);
        }
    }

    private void OnConfigurationChanged(object? sender, ConfigChangedEventArgs e)
    {
        ApplyStartupSetting(e.Config);
    }

    private void AttachTerminationHandlers()
    {
        if (_terminationHandlersAttached)
        {
            return;
        }

        try
        {
            Console.CancelKeyPress += OnConsoleCancelKeyPress;
        }
        catch (InvalidOperationException)
        {
            // 控制台不可用时忽略。
        }

        AssemblyLoadContext.Default.Unloading += OnAssemblyUnloading;
        AppDomain.CurrentDomain.ProcessExit += OnProcessExit;
        _terminationHandlersAttached = true;
    }

    private void DetachTerminationHandlers()
    {
        if (!_terminationHandlersAttached)
        {
            return;
        }

        try
        {
            Console.CancelKeyPress -= OnConsoleCancelKeyPress;
        }
        catch (InvalidOperationException)
        {
            // 控制台不可用时忽略。
        }

        AssemblyLoadContext.Default.Unloading -= OnAssemblyUnloading;
        AppDomain.CurrentDomain.ProcessExit -= OnProcessExit;
        _terminationHandlersAttached = false;
    }

    private void OnConsoleCancelKeyPress(object? sender, ConsoleCancelEventArgs e)
    {
        AppLogger.Info("收到 Ctrl+C 信号");
        e.Cancel = true;
        RequestShutdown();
    }

    private void OnAssemblyUnloading(AssemblyLoadContext context)
    {
        AppLogger.Info("Assembly Unloading 信号");
        RequestShutdown();
    }

    private void OnProcessExit(object? sender, EventArgs e)
    {
        AppLogger.Info("ProcessExit 信号");
        RequestShutdown();
    }

    private void RequestShutdown()
    {
        if (Dispatcher.HasShutdownStarted)
        {
            return;
        }

        _ = Dispatcher.InvokeAsync(() =>
        {
            if (!Dispatcher.HasShutdownStarted)
            {
                Shutdown();
            }
        });
    }
}
