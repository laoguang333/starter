namespace Launcher.Search.Everything;

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Launcher.Logging;
using Launcher.Search;
using Launcher.Search.SearchSources;

internal sealed class EverythingAdapter : SourceAdapter
{
    private readonly object _sync = new();
    private bool _initialized;
    private bool _available = true;

    public override string Name => "Everything";

    public override Task InitializeAsync(CancellationToken cancellationToken)
    {
        lock (_sync)
        {
            if (_initialized)
            {
                return Task.CompletedTask;
            }

            try
            {
                EverythingNative.EnsureLoaded();
                _initialized = true;
                AppLogger.Info("EverythingAdapter: SDK 加载完成");
            }
            catch (DllNotFoundException ex)
            {
                _available = false;
                AppLogger.Error($"EverythingAdapter: 找不到 Everything SDK 动态库，{ex.Message}");
                throw;
            }
            catch (BadImageFormatException ex)
            {
                _available = false;
                AppLogger.Error($"EverythingAdapter: Everything SDK 架构不匹配，{ex.Message}");
                throw;
            }
        }

        return Task.CompletedTask;
    }

    public override Task<IReadOnlyList<SearchEntry>> SearchAsync(SearchRequest request)
    {
        if (!_initialized)
        {
            throw new InvalidOperationException("EverythingAdapter 尚未初始化");
        }

        if (!_available || string.IsNullOrWhiteSpace(request.Query))
        {
            return Task.FromResult<IReadOnlyList<SearchEntry>>(Array.Empty<SearchEntry>());
        }

        request.CancellationToken.ThrowIfCancellationRequested();

        if (!EverythingNative.IsDatabaseLoaded())
        {
            AppLogger.Warn("EverythingAdapter: Everything 数据库尚未加载或服务未运行");
            return Task.FromResult<IReadOnlyList<SearchEntry>>(Array.Empty<SearchEntry>());
        }

        var query = request.Query.Trim();
        if (string.IsNullOrEmpty(query))
        {
            return Task.FromResult<IReadOnlyList<SearchEntry>>(Array.Empty<SearchEntry>());
        }

        var maxResults = Math.Max(1, request.MaxResults);
        var fetchLimit = (uint)Math.Max(maxResults * 2, 50);

        lock (_sync)
        {
            request.CancellationToken.ThrowIfCancellationRequested();

            EverythingNative.ConfigureSearch(
                query,
                fetchLimit,
                EverythingNative.RequestFlags.FileName
                | EverythingNative.RequestFlags.Path
                | EverythingNative.RequestFlags.FullPathAndFileName,
                EverythingNative.Sort.NameAscending);

            if (!EverythingNative.Query(true))
            {
                var error = EverythingNative.GetLastError();
                AppLogger.Warn($"EverythingAdapter: 查询失败，错误代码={error}");
                return Task.FromResult<IReadOnlyList<SearchEntry>>(Array.Empty<SearchEntry>());
            }

            var total = Math.Min((int)EverythingNative.GetNumResults(), maxResults);
            if (total <= 0)
            {
                return Task.FromResult<IReadOnlyList<SearchEntry>>(Array.Empty<SearchEntry>());
            }

            var results = new List<SearchEntry>(total);
            for (uint index = 0; index < total; index++)
            {
                request.CancellationToken.ThrowIfCancellationRequested();

                if (!EverythingNative.TryGetResultFullPath(index, out var fullPath)
                    || string.IsNullOrWhiteSpace(fullPath))
                {
                    continue;
                }

                var fileName = EverythingNative.GetResultFileName(index);
                if (string.IsNullOrWhiteSpace(fileName))
                {
                    fileName = Path.GetFileName(fullPath);
                }

                var baseScore = 25 - (int)index;
                if (baseScore < 5)
                {
                    baseScore = 5;
                }

                results.Add(new SearchEntry
                {
                    Id = fullPath,
                    Title = fileName,
                    Subtitle = "Everything",
                    Description = fullPath,
                    Source = "Everything",
                    Score = baseScore,
                    IconHint = fullPath,
                    LaunchArgument = fullPath,
                });
            }

            AppLogger.Info($"EverythingAdapter: 查询 '{query}' 命中 {results.Count} 条");
            return Task.FromResult<IReadOnlyList<SearchEntry>>(results);
        }
    }
}
