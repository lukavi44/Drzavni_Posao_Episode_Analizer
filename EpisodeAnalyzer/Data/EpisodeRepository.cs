using Dapper;
using EpisodeAnalyzer.Models;

namespace EpisodeAnalyzer.Data;

public sealed class EpisodeRepository
{
    private readonly Database _database;

    public EpisodeRepository(Database database)
    {
        _database = database;
    }

    public async Task<int> InsertEpisodeAsync(string youtubeUrl, string? title, string? transcript)
    {
        const string sql = """
                           INSERT INTO Episodes (YoutubeUrl, Title, FullTranscript)
                           VALUES (@YoutubeUrl, @Title, @FullTranscript);

                           SELECT CAST(SCOPE_IDENTITY() AS INT);
                           """;

        using var connection = _database.CreateConnection();
        return await connection.ExecuteScalarAsync<int>(sql, new
        {
            YoutubeUrl = youtubeUrl,
            Title = title,
            FullTranscript = transcript
        });
    }

    public async Task<Episode?> GetLatestByYoutubeUrlAsync(string youtubeUrl)
    {
        const string sql = """
                           SELECT TOP 1 Id, YoutubeUrl, Title, FullTranscript
                           FROM Episodes
                           WHERE YoutubeUrl = @YoutubeUrl
                           ORDER BY Id DESC;
                           """;

        using var connection = _database.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<Episode>(sql, new { YoutubeUrl = youtubeUrl });
    }

    public async Task<Episode?> GetByIdAsync(int episodeId)
    {
        const string sql = """
                           SELECT Id, YoutubeUrl, Title, FullTranscript
                           FROM Episodes
                           WHERE Id = @EpisodeId;
                           """;

        using var connection = _database.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<Episode>(sql, new { EpisodeId = episodeId });
    }

    public async Task<IReadOnlyList<EpisodeFlagReportItem>> GetFlagReportAsync(int episodeId)
    {
        const string sql = """
                           SELECT fd.Name AS FlagName,
                                  ef.OccurrenceCount,
                                  ef.MatchedText
                           FROM EpisodeFlags ef
                           INNER JOIN FlagDefinitions fd ON fd.Id = ef.FlagDefinitionId
                           WHERE ef.EpisodeId = @EpisodeId
                           ORDER BY ef.OccurrenceCount DESC, fd.Name;
                           """;

        using var connection = _database.CreateConnection();
        var rows = await connection.QueryAsync<EpisodeFlagReportItem>(sql, new { EpisodeId = episodeId });
        return rows.ToList();
    }

    public async Task SaveEpisodeFlagsAsync(int episodeId, IReadOnlyList<DetectedFlag> flags)
    {
        if (flags.Count == 0)
        {
            return;
        }

        const string sql = """
                           IF NOT EXISTS (
                               SELECT 1
                               FROM EpisodeFlags
                               WHERE EpisodeId = @EpisodeId
                                 AND FlagDefinitionId = @FlagDefinitionId
                           )
                           BEGIN
                               INSERT INTO EpisodeFlags (EpisodeId, FlagDefinitionId, MatchedText, OccurrenceCount)
                               VALUES (@EpisodeId, @FlagDefinitionId, @MatchedText, @OccurrenceCount);
                           END
                           ELSE
                           BEGIN
                               UPDATE EpisodeFlags
                               SET MatchedText = @MatchedText,
                                   OccurrenceCount = @OccurrenceCount
                               WHERE EpisodeId = @EpisodeId
                                 AND FlagDefinitionId = @FlagDefinitionId;
                           END
                           """;

        using var connection = _database.CreateConnection();
        foreach (var flag in flags)
        {
            await connection.ExecuteAsync(sql, new
            {
                EpisodeId = episodeId,
                FlagDefinitionId = flag.FlagDefinitionId,
                MatchedText = flag.MatchedText,
                OccurrenceCount = flag.OccurrenceCount
            });
        }
    }
}
