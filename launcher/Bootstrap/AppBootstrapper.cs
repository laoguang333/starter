namespace Launcher.Bootstrap;

using System;
using System.Threading;
using System.Threading.Tasks;
using Launcher.Configuration;
using Launcher.History;
using Launcher.Platform;
using Launcher.Search;

internal sealed class AppBootstrapper : IDisposable
{
    private readonly ConfigManager _configManager;
    private readonly HistoryStore _historyStore;
    private readonly SearchHub _searchHub;
    private readonly HotkeyService _hotkeyService;
    private readonly TrayService _trayService;
    private readonly CancellationTokenSource _lifecycleCts = new();

    public AppBootstrapper(
        ConfigManager configManager,
        HistoryStore historyStore,
        SearchHub searchHub,
        HotkeyService hotkeyService,
        TrayService trayService)
    {
        _configManager = configManager;
        _historyStore = historyStore;
        _searchHub = searchHub;
        _hotkeyService = hotkeyService;
        _trayService = trayService;
    }

    public async Task InitializeAsync(UserConfig config)
    {
        _historyStore.Initialize();
        _trayService.Initialize();
        _hotkeyService.Register(config);
        await _searchHub.InitializeAsync(_lifecycleCts.Token).ConfigureAwait(false);
    }

    public void Dispose()
    {
        _lifecycleCts.Cancel();
        _hotkeyService.Dispose();
        _trayService.Dispose();
        _lifecycleCts.Dispose();
    }
}
