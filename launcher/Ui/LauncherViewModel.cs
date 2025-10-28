namespace Launcher.Ui;

using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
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
    private string _query = string.Empty;
    private CancellationTokenSource? _searchCts;
    private SearchEntry? _selectedResult;
    private bool _isDetailPanelVisible;
    private string _detailTitle = string.Empty;
    private string _detailSubtitle = string.Empty;
    private string _detailDescription = string.Empty;
    private LauncherViewMode _currentViewMode = LauncherViewMode.Normal;
    private string _commandTargetName = string.Empty;
    private string _commandTargetPath = string.Empty;

    public LauncherViewModel(
        SearchHub searchHub,
        UserConfig config,
        System.Windows.Threading.Dispatcher dispatcher,
        ResultLauncher resultLauncher)
    {
        _searchHub = searchHub;
        _config = config;
        _dispatcher = dispatcher;
        _resultLauncher = resultLauncher;
        Results.CollectionChanged += OnResultsCollectionChanged;
    }

    public ObservableCollection<SearchEntry> Results { get; } = new();

    public ObservableCollection<CommandOption> CommandOptions { get; } = new();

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
            ExitCommandMode();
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
                ClearDetailPanel();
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

    public LauncherViewMode CurrentViewMode
    {
        get => _currentViewMode;
        set
        {
            if (_currentViewMode == value)
            {
                return;
            }

            _currentViewMode = value;
            OnPropertyChanged();
        }
    }

    public string CommandTargetName
    {
        get => _commandTargetName;
        private set
        {
            if (_commandTargetName == value)
            {
                return;
            }

            _commandTargetName = value;
            OnPropertyChanged();
        }
    }

    public string CommandTargetPath
    {
        get => _commandTargetPath;
        private set
        {
            if (_commandTargetPath == value)
            {
                return;
            }

            _commandTargetPath = value;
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

        if (CurrentViewMode != LauncherViewMode.Normal)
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

    public void EnterCommandMode()
    {
        if (SelectedResult is null)
        {
            return;
        }

        var entry = SelectedResult;
        CommandOptions.Clear();

        var path = entry.LaunchArgument ?? entry.Description ?? entry.Id;
        CommandTargetPath = path;
        CommandTargetName = string.IsNullOrWhiteSpace(entry.Title)
            ? entry.Id
            : entry.Title;

        CommandOptions.Add(CommandOption.Create("打开", () =>
        {
            if (!_resultLauncher.Launch(entry))
            {
                ResultCommandService.Open(path);
            }
        }));

        if (IsFileSystemPath(path))
        {
            CommandOptions.Add(CommandOption.Create("打开文件所在的文件夹", () => ResultCommandService.OpenContainingFolder(path)));
            CommandOptions.Add(CommandOption.Create("打开方式", () => ResultCommandService.OpenWith(path)));
        }

        CommandOptions.Add(CommandOption.Create("复制", () => ResultCommandService.Copy(path)));
        CommandOptions.Add(CommandOption.Create("复制路径", () => ResultCommandService.CopyPath(path)));

        IsDetailPanelVisible = false;
        CurrentViewMode = LauncherViewMode.CommandPalette;
    }

    public void ExitCommandMode()
    {
        if (CurrentViewMode == LauncherViewMode.CommandPalette)
        {
            CurrentViewMode = LauncherViewMode.Normal;
        }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "保持 ViewModel 实例 API 一致性")]
    public void ExecuteCommand(CommandOption option)
    {
        option?.Command.Execute(null);
    }

    public void ClearDetailPanel()
    {
        IsDetailPanelVisible = false;
        SelectedDetailTitle = string.Empty;
        SelectedDetailSubtitle = string.Empty;
        SelectedDetailDescription = string.Empty;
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
                ClearDetailPanel();
            });
            return;
        }

        var cts = new CancellationTokenSource();
        _searchCts = cts;

        try
        {
            var results = await _searchHub.QueryAsync(input, _config.Search.MaxResults, cts.Token).ConfigureAwait(false);
            await _dispatcher.InvokeAsync(() =>
            {
                Results.Clear();
                foreach (var entry in results)
                {
                    Results.Add(entry);
                }

                SelectedResult = Results.FirstOrDefault();
                ClearDetailPanel();
                ExitCommandMode();
            });
        }
        catch (OperationCanceledException)
        {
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
        if (CurrentViewMode != LauncherViewMode.Normal)
        {
            return;
        }

        if (Results.Count == 0)
        {
            SelectedResult = null;
            return;
        }

        var currentIndex = SelectedResult is null ? -1 : Results.IndexOf(SelectedResult);
        SelectedResult = currentIndex < Results.Count - 1
            ? Results[currentIndex + 1]
            : Results.Last();
    }

    public void SelectPreviousResult()
    {
        if (CurrentViewMode != LauncherViewMode.Normal)
        {
            return;
        }

        if (Results.Count == 0)
        {
            SelectedResult = null;
            return;
        }

        var currentIndex = SelectedResult is null ? Results.Count : Results.IndexOf(SelectedResult);
        SelectedResult = currentIndex > 0
            ? Results[currentIndex - 1]
            : Results.First();
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private void OnResultsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(HasResults));
    }

    private static bool IsFileSystemPath(string? candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate))
        {
            return false;
        }

        if (Uri.TryCreate(candidate, UriKind.Absolute, out var uri))
        {
            return uri.IsFile;
        }

        return Path.IsPathRooted(candidate);
    }
}
