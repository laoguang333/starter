namespace Launcher.Search;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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
        var safeMaxResults = Math.Max(1, maxResults);
        var request = new SearchRequest(route.Payload, cancellationToken)
        {
            CommandPrefix = route.CommandPrefix,
            MaxResults = safeMaxResults,
        };

        var aggregated = new List<SearchEntry>();
        foreach (var source in SelectSources(route))
        {
            var entries = await source.SearchAsync(request).ConfigureAwait(false);
            aggregated.AddRange(entries);
        }

        if (aggregated.Count == 0)
        {
            return Array.Empty<SearchEntry>();
        }

        return _ranking.Rank(aggregated, safeMaxResults);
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
