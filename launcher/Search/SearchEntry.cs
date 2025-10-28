namespace Launcher.Search;

[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "CA1515:Consider making type internal",
    Justification = "WPF 数据绑定需要公开模型类型。")]
public sealed class SearchEntry
{
    public required string Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Subtitle { get; set; }

    public string? Description { get; set; }

    public string Source { get; set; } = "Unknown";

    public double Score { get; set; }

    public string? IconHint { get; set; }

    public string? LaunchArgument { get; set; }
}
