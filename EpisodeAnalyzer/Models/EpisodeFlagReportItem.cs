namespace EpisodeAnalyzer.Models;

public sealed class EpisodeFlagReportItem
{
    public string FlagName { get; init; } = string.Empty;
    public int OccurrenceCount { get; init; }
    public string? MatchedText { get; init; }
}
