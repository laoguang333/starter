namespace Launcher.Search;

using System;
using System.Collections.Generic;
using System.Linq;
using Launcher.History;

internal sealed class RankingService
{
    private readonly HistoryStore _history;

    public RankingService(HistoryStore history)
    {
        _history = history;
    }

    public IReadOnlyList<SearchEntry> Rank(IEnumerable<SearchEntry> entries, int maxResults)
    {
        var snapshot = _history.CaptureSnapshot();
        var historyById = snapshot.Records.ToDictionary(r => r.Id);
        var ranked = entries.Select(entry =>
            {
                historyById.TryGetValue(entry.Id, out var history);
                var score = entry.Score;
                if (history is not null)
                {
                    score += Math.Min(1.0, history.LaunchCount * 0.1);
                    var ageMinutes = (DateTime.UtcNow - history.LastLaunchedAtUtc).TotalMinutes;
                    if (ageMinutes < 60)
                    {
                        score += 0.5;
                    }
                }

                score += GetSourceModifier(entry);

                return (entry, score);
            })
            .OrderByDescending(tuple => tuple.score)
            .ThenBy(tuple => tuple.entry.Title, StringComparer.OrdinalIgnoreCase)
            .Take(maxResults)
            .Select(tuple =>
            {
                tuple.entry.Score = tuple.score;
                return tuple.entry;
            })
            .ToList();

        return ranked;
    }

    private static double GetSourceModifier(SearchEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.Source))
        {
            return 0;
        }

        return entry.Source switch
        {
            "Everything" => -100,
            "桌面" => 10,
            "开始菜单" => 8,
            "Google" => 220,
            "Bing" => 210,
            "Baidu" => 200,
            _ => 0,
        };
    }
}
