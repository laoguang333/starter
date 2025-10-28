namespace Launcher.Search;

using System.Threading;

public sealed class SearchRequest
{
    public SearchRequest(string query, CancellationToken cancellationToken)
    {
        Query = query;
        CancellationToken = cancellationToken;
    }

    public string Query { get; }

    public CancellationToken CancellationToken { get; }

    public string? CommandPrefix { get; init; }

    public int MaxResults { get; init; }
}
