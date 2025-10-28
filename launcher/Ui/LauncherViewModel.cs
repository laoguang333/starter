namespace Launcher.Ui;

using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Launcher.Configuration;
using Launcher.Logging;
using Launcher.Platform;
using Launcher.Search;

internal sealed class LauncherViewModel : INotifyPropertyChanged
{
    private readonly SearchHub _searchHub;
    private readonly UserConfig _config;
    private readonly System.Windows.Threading.Dispatcher _dispatcher;
    private readonly ResultLauncher _resultLauncher;
    private readonly ResultCommandService _commandService;
    private string _query = string.Empty;
    private CancellationTokenSource? _searchCts;
    private SearchEntry? _selectedResult;
    private bool _isDetailPanelVisible;
    private LauncherViewMode _viewMode = LauncherViewMode.Normal;
    private string _commandTargetName = string.Empty;
    private string _commandTargetPath = string.Empty;
    private string _detailTitle = string.Empty;
    private string _detailSubtitle = string.Empty;
    private string _detailDescription = string.Empty;

    public LauncherViewModel(
        SearchHub searchHub,
        UserConfig config,
        System.Windows.Threading.Dispatcher dispatcher,
        ResultLauncher resultLauncher,
        ResultCommandService commandService)
    {
        _searchHub = searchHub;
        _config = config;
        _dispatcher = dispatcher;
        _resultLauncher = resultLauncher;
        _commandService = commandService;
        CommandOptions = new ObservableCollection<CommandOption>();
        Results.CollectionChanged += OnResultsCollectionChanged;
    }

    public ObservableCollection<SearchEntry> Results { get; } = new();
    public ObservableCollection<CommandOption> CommandOptions { get; private set; }

    public string Query
    {
        get => _query;
        set
        {
            if (_query == value)
            {
                return;
            }

            _query = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsQueryEmpty));
            _ = RefreshResultsAsync(value);
        }
    }

    public SearchEntry? SelectedResult
    {
        get => _selectedResult;
        set
        {
            if (ReferenceEquals(_selectedResult, value))
            {
                return;
            }

            _selectedResult = value;
            OnPropertyChanged();
            if (value is null)
            {
                IsDetailPanelVisible = false;
                SelectedDetailTitle = string.Empty;
                SelectedDetailSubtitle = string.Empty;
                SelectedDetailDescription = string.Empty;
                CommandTargetName = string.Empty;
                CommandTargetPath = string.Empty;
            }
        }
    }

    public bool HasResults => Results.Count > 0;

    public bool IsQueryEmpty => string.IsNullOrWhiteSpace(_query);

    public bool IsDetailPanelVisible
    {
        get => _isDetailPanelVisible;
        set
        {
            if (_isDetailPanelVisible == value)
            {
                return;
            }

            _isDetailPanelVisible = value;
            OnPropertyChanged();
        }
    }

    public string SelectedDetailTitle
    {
        get => _detailTitle;
        set
        {
            if (_detailTitle == value)
            {
                return;
            }

            _detailTitle = value;
            OnPropertyChanged();
        }
    }

    public string SelectedDetailSubtitle
    {
        get => _detailSubtitle;
        set
        {
            if (_detailSubtitle == value)
            {
                return;
            }

            _detailSubtitle = value;
            OnPropertyChanged();
        }
    }

    public string SelectedDetailDescription
    {
        get => _detailDescription;
        set
        {
            if (_detailDescription == value)
            {
                return;
            }

            _detailDescription = value;
            OnPropertyChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool TryLaunchSelected()
    {
        if (SelectedResult is null)
        {
            return false;
        }

        var success = _resultLauncher.Launch(SelectedResult);
        if (success)
        {
            AppLogger.Info($"LauncherViewModel: 启动 {SelectedResult.Title}");
        }

        return success;
    }

    private async Task RefreshResultsAsync(string input)
    {
        var previous = Interlocked.Exchange(ref _searchCts, null);
        if (previous is not null)
        {
            try
            {
                await previous.CancelAsync().ConfigureAwait(false);
            }
            catch (ObjectDisposedException)
            {
                // 旧令牌源已被释放，忽略即可。
            }
            finally
            {
                previous.Dispose();
            }
        }

        if (string.IsNullOrWhiteSpace(input))
        {
            _dispatcher.Invoke(() =>
            {
                Results.Clear();
                SelectedResult = null;
            });
            AppLogger.Info("LauncherViewModel: 空查询，清空结果");
            return;
        }

        var cts = new CancellationTokenSource();
        _searchCts = cts;

        try
        {
            AppLogger.Info($"LauncherViewModel: 执行查询 '{input}'");
            var results = await _searchHub.QueryAsync(input, _config.Search.MaxResults, cts.Token).ConfigureAwait(false);
            await _dispatcher.InvokeAsync(() =>
            {
                Results.Clear();
                foreach (var entry in results)
                {
                    Results.Add(entry);
                }
                SelectedResult = Results.FirstOrDefault();
            });
            AppLogger.Info($"LauncherViewModel: 查询 '{input}' 返回 {Results.Count} 条");
        }
        catch (OperationCanceledException)
        {
            AppLogger.Info($"LauncherViewModel: 查询 '{input}' 被取消");
        }
        finally
        {
            if (ReferenceEquals(_searchCts, cts))
            {
                _searchCts = null;
            }

            cts.Dispose();
        }
    }

    public void SelectNextResult()
    {
        if (Results.Count == 0)
        {
            SelectedResult = null;
            return;
        }

        var currentIndex = SelectedResult is null ? -1 : Results.IndexOf(SelectedResult);
        if (currentIndex < Results.Count - 1)
        {
            SelectedResult = Results[currentIndex + 1];
        }
        else
        {
            SelectedResult = Results.Last();
        }
    }

    public void SelectPreviousResult()
    {
        if (Results.Count == 0)
        {
            SelectedResult = null;
            return;
        }

        var currentIndex = SelectedResult is null ? Results.Count : Results.IndexOf(SelectedResult);
        if (currentIndex > 0)
        {
            SelectedResult = Results[currentIndex - 1];
        }
        else
        {
            SelectedResult = Results.First();
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private void OnResultsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(HasResults));
    }
}
