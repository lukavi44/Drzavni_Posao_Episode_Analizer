namespace EpisodeAnalyzer.Models;

public sealed class Episode
{
    public int Id { get; init; }
    public string YoutubeUrl { get; init; } = string.Empty;
    public string? Title { get; init; }
    public string? FullTranscript { get; init; }
}
