using Dapper;
using EpisodeAnalyzer.Models;

namespace EpisodeAnalyzer.Data;

public sealed class FlagRepository
{
    private readonly Database _database;

    public FlagRepository(Database database)
    {
        _database = database;
    }

    public async Task<IReadOnlyList<FlagDefinition>> GetActiveFlagsAsync()
    {
        const string sql = """
                           SELECT Id, Name, SearchPattern, IsRegex, IsActive
                           FROM FlagDefinitions
                           WHERE IsActive = 1
                           ORDER BY Id;
                           """;

        using var connection = _database.CreateConnection();
        var rows = await connection.QueryAsync<FlagDefinition>(sql);
        return rows.ToList();
    }
}
