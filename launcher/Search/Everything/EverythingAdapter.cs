namespace Launcher.Search.Everything;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Launcher.Search;
using Launcher.Search.SearchSources;

internal sealed class EverythingAdapter : SourceAdapter
{
    private readonly object _sync = new();
    private bool _initialized;

    public override string Name => "Everything";

    public override Task InitializeAsync(CancellationToken cancellationToken)
    {
        lock (_sync)
        {
            if (_initialized)
            {
                return Task.CompletedTask;
            }

            // TODO: 在此加载 Everything SDK 并完成初始化。
            _initialized = true;
            return Task.CompletedTask;
        }
    }

    public override Task<IReadOnlyList<SearchEntry>> SearchAsync(SearchRequest request)
    {
        if (!_initialized)
        {
            throw new InvalidOperationException("EverythingAdapter 尚未初始化");
        }

        // TODO: 调用 Everything SDK，返回查询结果。
        return Task.FromResult<IReadOnlyList<SearchEntry>>(Array.Empty<SearchEntry>());
    }
}
