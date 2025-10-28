namespace Launcher.Search.Local;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Launcher.Configuration;
using Launcher.Logging;
using Launcher.Search.SearchSources;

internal sealed class LocalIndexAdapter : SourceAdapter, IDisposable
{
    private readonly LocalIndexLoader _loader;
    private readonly ConfigManager _configManager;
    private IReadOnlyList<LocalIndexEntry> _entries = Array.Empty<LocalIndexEntry>();
    private readonly SemaphoreSlim _reloadLock = new(1, 1);
    private bool _initialized;

    public LocalIndexAdapter(LocalIndexLoader loader, ConfigManager configManager)
    {
        _loader = loader;
        _configManager = configManager;
        _configManager.ConfigurationChanged += OnConfigurationChanged;
    }

    public override string Name => "Local";

    public override async Task InitializeAsync(CancellationToken cancellationToken)
    {
        AppLogger.Info("LocalIndexAdapter: 初始化开始");
        await ReloadAsync(cancellationToken).ConfigureAwait(false);
        AppLogger.Info("LocalIndexAdapter: 初始化完成");
        _initialized = true;
    }

    public override Task<IReadOnlyList<SearchEntry>> SearchAsync(SearchRequest request)
    {
        if (!_initialized || string.IsNullOrWhiteSpace(request.Query))
        {
            return Task.FromResult<IReadOnlyList<SearchEntry>>(Array.Empty<SearchEntry>());
        }

        var query = request.Query.Trim();
        var normalized = query.ToUpperInvariant();
        var tokens = normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var maxResults = Math.Max(1, request.MaxResults);
        var snapshot = Volatile.Read(ref _entries);

        var matches = snapshot
            .Select(entry => (entry, score: Score(entry, normalized, tokens)))
            .Where(tuple => tuple.score > 0)
            .OrderByDescending(tuple => tuple.score)
            .ThenBy(tuple => tuple.entry.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .Take(maxResults)
            .Select(tuple => new SearchEntry
            {
                Id = tuple.entry.FullPath,
                Title = tuple.entry.DisplayName,
                Subtitle = tuple.entry.SourceLabel,
                Description = tuple.entry.FullPath,
                Source = tuple.entry.SourceLabel,
                Score = tuple.score,
                IconHint = tuple.entry.FullPath,
                LaunchArgument = tuple.entry.FullPath,
            })
            .ToList();

        AppLogger.Info($"LocalIndexAdapter: 查询 '{query}' 命中 {matches.Count} 条");

        return Task.FromResult<IReadOnlyList<SearchEntry>>(matches);
    }

    private static double Score(LocalIndexEntry entry, string queryNormalized, string[] tokens)
    {
        if (string.IsNullOrEmpty(queryNormalized))
        {
            return 0;
        }

        var score = 0d;

        if (entry.NormalizedName.Equals(queryNormalized, StringComparison.Ordinal))
        {
            score = 120;
        }
        else if (entry.NormalizedName.StartsWith(queryNormalized, StringComparison.Ordinal))
        {
            score = 90 - Math.Min(40, entry.NormalizedName.Length - queryNormalized.Length);
        }
        else if (entry.NormalizedName.Contains(queryNormalized, StringComparison.Ordinal))
        {
            score = 70 - entry.NormalizedName.IndexOf(queryNormalized, StringComparison.Ordinal);
        }
        else if (entry.NormalizedPath.Contains(queryNormalized, StringComparison.Ordinal))
        {
            score = 55 - entry.NormalizedPath.IndexOf(queryNormalized, StringComparison.Ordinal);
        }
        else if (tokens.Length > 1 && tokens.All(token => ContainsToken(entry, token)))
        {
            score = 50 - tokens.Sum(token => TokenOffset(entry, token));
        }
        else if (IsFuzzyMatch(entry.NormalizedName, queryNormalized))
        {
            score = 35;
        }

        if (score > 0 && string.Equals(entry.SourceLabel, "桌面", StringComparison.Ordinal))
        {
            score += 5;
        }

        return Math.Max(0, score);
    }

    private static bool ContainsToken(LocalIndexEntry entry, string token)
    {
        return entry.NormalizedName.Contains(token, StringComparison.Ordinal)
            || entry.NormalizedPath.Contains(token, StringComparison.Ordinal);
    }

    private static int TokenOffset(LocalIndexEntry entry, string token)
    {
        var nameIndex = entry.NormalizedName.IndexOf(token, StringComparison.Ordinal);
        if (nameIndex >= 0)
        {
            return nameIndex;
        }

        var pathIndex = entry.NormalizedPath.IndexOf(token, StringComparison.Ordinal);
        return pathIndex >= 0 ? pathIndex : 10;
    }

    private static bool IsFuzzyMatch(string source, string pattern)
    {
        var position = 0;
        foreach (var ch in pattern)
        {
            var index = source.IndexOf(ch, position);
            if (index < 0)
            {
                return false;
            }

            position = index + 1;
        }

        return true;
    }

    private async Task ReloadAsync(CancellationToken cancellationToken)
    {
        await _reloadLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var loaded = await _loader.LoadAsync(cancellationToken).ConfigureAwait(false);
            Volatile.Write(ref _entries, loaded);
            AppLogger.Info($"LocalIndexAdapter: 索引已刷新，条目 {loaded.Length}");
        }
        finally
        {
            _reloadLock.Release();
        }
    }

    private void OnConfigurationChanged(object? sender, ConfigChangedEventArgs args)
    {
        _loader.UpdateConfig(args.Config);
        _ = Task.Run(async () =>
        {
            try
            {
                await ReloadAsync(CancellationToken.None).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // 配置更新取消时忽略。
            }
        });
    }

    public void Dispose()
    {
        _configManager.ConfigurationChanged -= OnConfigurationChanged;
        _reloadLock.Dispose();
    }
}
