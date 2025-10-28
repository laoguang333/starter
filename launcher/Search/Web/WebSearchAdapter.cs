namespace Launcher.Search.Web;

using System;
using System.Collections.Generic;
using System.Net;
using System.Globalization;
using System.Threading.Tasks;
using Launcher.Search.SearchSources;
using Launcher.Search;

internal sealed class WebSearchAdapter : SourceAdapter
{
    private readonly IReadOnlyDictionary<string, WebSearchCommand> _commands;

    public WebSearchAdapter(IReadOnlyDictionary<string, WebSearchCommand> commands)
    {
        _commands = commands;
    }

    public override string Name => "Web";

    public override Task<IReadOnlyList<SearchEntry>> SearchAsync(SearchRequest request)
    {
        if (request.CommandPrefix is null
            || !_commands.TryGetValue(request.CommandPrefix, out var command))
        {
            return Task.FromResult<IReadOnlyList<SearchEntry>>(Array.Empty<SearchEntry>());
        }

        var payload = request.CommandPayload;
        if (string.IsNullOrWhiteSpace(payload))
        {
            return Task.FromResult<IReadOnlyList<SearchEntry>>(Array.Empty<SearchEntry>());
        }

        var query = payload.Trim();
        if (query.Length == 0)
        {
            return Task.FromResult<IReadOnlyList<SearchEntry>>(Array.Empty<SearchEntry>());
        }

        var encoded = Uri.EscapeDataString(query);
        var url = string.Format(CultureInfo.InvariantCulture, command.UrlTemplate, encoded);
        var title = $"{command.DisplayName} 搜索：{query}";

        var entry = new SearchEntry
        {
            Id = $"{command.Provider}:{query}",
            Title = title,
            Subtitle = command.Provider,
            Description = url,
            Source = command.Provider,
            Score = 180,
            LaunchArgument = url,
        };

        return Task.FromResult<IReadOnlyList<SearchEntry>>(new[] { entry });
    }
}
