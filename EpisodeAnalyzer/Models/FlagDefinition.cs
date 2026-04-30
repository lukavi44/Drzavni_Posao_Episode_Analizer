namespace EpisodeAnalyzer.Models;

public sealed class FlagDefinition
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string SearchPattern { get; init; } = string.Empty;
    public bool IsRegex { get; init; }
    public bool IsActive { get; init; }
}
