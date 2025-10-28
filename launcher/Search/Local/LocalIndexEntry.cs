namespace Launcher.Search.Local;

using System;
using System.IO;

internal sealed class LocalIndexEntry
{
    public LocalIndexEntry(string fullPath, string displayName, string sourceLabel)
    {
        FullPath = fullPath;
        DisplayName = displayName;
        SourceLabel = sourceLabel;
        NormalizedName = displayName.ToUpperInvariant();
        NormalizedPath = fullPath.ToUpperInvariant();
        Extension = Path.GetExtension(fullPath);
    }

    public string FullPath { get; }

    public string DisplayName { get; }

    public string SourceLabel { get; }

    public string NormalizedName { get; }

    public string NormalizedPath { get; }

    public string? Extension { get; }
}
