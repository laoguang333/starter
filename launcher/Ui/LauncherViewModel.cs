namespace Launcher.Ui;

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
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

    public LauncherViewModel(SearchHub searchHub, UserConfig config)
    {
        _searchHub = searchHub;
        _config = config;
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
            _ = RefreshResultsAsync(value);
        }
    }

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
            Application.Current?.Dispatcher.Invoke(() => Results.Clear());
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

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
