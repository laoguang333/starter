namespace Launcher.Search;

public sealed class SearchEntry
{
    public required string Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Subtitle { get; set; }
        = null;

    public string? Description { get; set; }
        = null;

    public string Source { get; set; } = "Unknown";

    public double Score { get; set; }
        = 0d;

    public string? IconHint { get; set; }
        = null;

    public string? LaunchArgument { get; set; }
        = null;
}
