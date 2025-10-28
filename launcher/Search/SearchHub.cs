namespace Launcher.Search;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Launcher.Logging;
using Launcher.Search.SearchSources;

internal sealed class SearchHub
{
    private readonly CommandRouter _router;
    private readonly RankingService _ranking;
    private readonly IReadOnlyList<SourceAdapter> _sources;

    public SearchHub(CommandRouter router, RankingService ranking, IReadOnlyList<SourceAdapter> sources)
    {
        _router = router;
        _ranking = ranking;
        _sources = sources;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        foreach (var source in _sources)
        {
            await source.InitializeAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task<IReadOnlyList<SearchEntry>> QueryAsync(string input, int maxResults, CancellationToken cancellationToken)
    {
        var route = _router.Route(input);
        AppLogger.Info($"SearchHub: Route='{route.CommandPrefix ?? "*"}' Query='{route.Payload}'");
        var safeMaxResults = Math.Max(1, maxResults);
        var searchText = route.Command is not null
            ? (string.IsNullOrWhiteSpace(route.Payload) ? route.RawInput : route.Payload)
            : route.RawInput;

        var request = new SearchRequest(searchText, cancellationToken)
        {
            CommandPrefix = route.CommandPrefix,
            MaxResults = safeMaxResults,
            RawInput = route.RawInput,
            CommandPayload = route.Command is not null ? route.Payload : null,
        };

        var aggregated = new List<SearchEntry>();
        // TODO: 支持分页/懒加载，按来源增量获取结果而非每次全量刷新。
        foreach (var source in SelectSources(route))
        {
            var entries = await source.SearchAsync(request).ConfigureAwait(false);
            AppLogger.Info($"SearchHub: 来源 {source.Name} 返回 {entries.Count} 条");
            aggregated.AddRange(entries);
        }

        if (aggregated.Count == 0)
        {
            return Array.Empty<SearchEntry>();
        }

        var ranked = _ranking.Rank(aggregated, safeMaxResults);
        AppLogger.Info($"SearchHub: 汇总后共 {ranked.Count} 条");
        return ranked;
    }

    private IEnumerable<SourceAdapter> SelectSources(CommandRoute route)
    {
        if (route.Command is null || string.IsNullOrWhiteSpace(route.Command.TargetSource))
        {
            return _sources;
        }

        return _sources.Where(source =>
            string.Equals(source.Name, route.Command.TargetSource, StringComparison.OrdinalIgnoreCase));
    }
}
