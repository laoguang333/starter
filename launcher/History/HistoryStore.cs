namespace Launcher.History;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using Launcher.Configuration;
using Launcher.Search;

internal sealed class HistoryStore
{
    private readonly ConfigPaths _paths;
    private readonly ConcurrentDictionary<string, HistoryRecord> _records = new();

    public HistoryStore(ConfigPaths paths)
    {
        _paths = paths;
    }

    public string DatabasePath => _paths.DatabaseFile;

    public void Initialize()
    {
        Directory.CreateDirectory(_paths.RootDirectory);
        if (!File.Exists(DatabasePath))
        {
            using var _ = File.Create(DatabasePath);
        }

        // TODO: 后续替换为真实的 SQLite 初始化逻辑。
    }

    public void RecordLaunch(SearchEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.Id))
        {
            return;
        }

        _records.AddOrUpdate(entry.Id,
            _ => new HistoryRecord
            {
                Id = entry.Id,
                LaunchCount = 1,
                LastLaunchedAtUtc = DateTime.UtcNow,
            },
            (_, existing) =>
            {
                existing.LaunchCount += 1;
                existing.LastLaunchedAtUtc = DateTime.UtcNow;
                return existing;
            });
    }

    public HistorySnapshot CaptureSnapshot()
    {
        return new HistorySnapshot(_records.Values);
    }
}

internal sealed class HistoryRecord
{
    public required string Id { get; set; }

    public int LaunchCount { get; set; }

    public DateTime LastLaunchedAtUtc { get; set; }
}

internal sealed class HistorySnapshot
{
    public HistorySnapshot(IEnumerable<HistoryRecord> records)
    {
        Records = records;
    }

    public IEnumerable<HistoryRecord> Records { get; }
}
