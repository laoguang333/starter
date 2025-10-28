namespace Launcher.Ui;

using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Launcher.Configuration;
using Launcher.Search;

internal sealed class LauncherViewModel : INotifyPropertyChanged
{
    private readonly SearchHub _searchHub;
    private readonly UserConfig _config;
    private string _query = string.Empty;
    private CancellationTokenSource? _searchCts;
    private SearchEntry? _selectedResult;

    public LauncherViewModel(SearchHub searchHub, UserConfig config)
    {
        _searchHub = searchHub;
        _config = config;
        Results.CollectionChanged += OnResultsCollectionChanged;
    }

    public ObservableCollection<SearchEntry> Results { get; } = new();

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
        }
    }

    public bool HasResults => Results.Count > 0;

    public bool IsQueryEmpty => string.IsNullOrWhiteSpace(_query);

    public event PropertyChangedEventHandler? PropertyChanged;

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
            var dispatcher = Application.Current?.Dispatcher;
            dispatcher?.Invoke(() =>
            {
                Results.Clear();
                SelectedResult = null;
            });
            return;
        }

        var cts = new CancellationTokenSource();
        _searchCts = cts;

        try
        {
            var results = await _searchHub.QueryAsync(input, _config.Search.MaxResults, cts.Token).ConfigureAwait(false);
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher is null)
            {
                return;
            }

            dispatcher.Invoke(() =>
            {
                Results.Clear();
                foreach (var entry in results)
                {
                    Results.Add(entry);
                }
                SelectedResult = Results.FirstOrDefault();
            });
        }
        catch (OperationCanceledException)
        {
            // 忽略取消。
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
