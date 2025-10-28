namespace Launcher.Search.SearchSources;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Launcher.Search;

internal abstract class SourceAdapter
{
    public abstract string Name { get; }

    public virtual Task InitializeAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public abstract Task<IReadOnlyList<SearchEntry>> SearchAsync(SearchRequest request);
}
