namespace EpisodeAnalyzer.Models;

public sealed class DetectedFlag
{
    public int FlagDefinitionId { get; init; }
    public string? MatchedText { get; init; }
    public int OccurrenceCount { get; init; }
}
