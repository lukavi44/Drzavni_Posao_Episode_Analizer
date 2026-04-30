using System.Text.RegularExpressions;
using EpisodeAnalyzer.Data;
using EpisodeAnalyzer.Models;

namespace EpisodeAnalyzer.Services;

public sealed class FlagDetectionService
{
    private readonly FlagRepository _flagRepository;

    public FlagDetectionService(FlagRepository flagRepository)
    {
        _flagRepository = flagRepository;
    }

    public async Task<IReadOnlyList<DetectedFlag>> DetectFlagsAsync(string transcript)
    {
        var flags = await _flagRepository.GetActiveFlagsAsync();
        var detected = new List<DetectedFlag>();

        foreach (var flag in flags)
        {
            if (string.IsNullOrWhiteSpace(flag.SearchPattern))
            {
                continue;
            }

            if (flag.IsRegex)
            {
                var matches = Regex.Matches(transcript, flag.SearchPattern, RegexOptions.IgnoreCase);
                if (matches.Count > 0)
                {
                    detected.Add(new DetectedFlag
                    {
                        FlagDefinitionId = flag.Id,
                        MatchedText = matches[0].Value,
                        OccurrenceCount = matches.Count
                    });
                }

                continue;
            }

            var escapedPattern = Regex.Escape(flag.SearchPattern);
            var plainMatches = Regex.Matches(transcript, escapedPattern, RegexOptions.IgnoreCase);
            if (plainMatches.Count > 0)
            {
                detected.Add(new DetectedFlag
                {
                    FlagDefinitionId = flag.Id,
                    MatchedText = plainMatches[0].Value,
                    OccurrenceCount = plainMatches.Count
                });
            }
        }

        return detected;
    }
}
