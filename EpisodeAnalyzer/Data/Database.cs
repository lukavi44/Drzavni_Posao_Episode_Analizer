using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace EpisodeAnalyzer.Data;

public sealed class Database
{
    private readonly string _connectionString;
    private readonly SqlConnectionStringBuilder _connectionStringBuilder;

    public Database(string connectionString)
    {
        _connectionString = connectionString;
        _connectionStringBuilder = new SqlConnectionStringBuilder(connectionString);
    }

    public IDbConnection CreateConnection() => new SqlConnection(_connectionString);

    public async Task EnsureSchemaAsync()
    {
        await EnsureDatabaseExistsAsync();

        using var connection = CreateConnection();
        await connection.ExecuteAsync("""
                                      IF OBJECT_ID('dbo.SchemaMigrations', 'U') IS NULL
                                      BEGIN
                                          CREATE TABLE SchemaMigrations (
                                              Id INT IDENTITY PRIMARY KEY,
                                              MigrationName NVARCHAR(255) NOT NULL UNIQUE,
                                              AppliedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
                                          );
                                      END;
                                      """);

        var appliedMigrations = (await connection.QueryAsync<string>("SELECT MigrationName FROM SchemaMigrations;"))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var migrationsDirectory = ResolveMigrationsDirectory();
        var migrationFiles = Directory
            .GetFiles(migrationsDirectory, "*.sql")
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var migrationFile in migrationFiles)
        {
            var migrationName = Path.GetFileName(migrationFile);
            if (appliedMigrations.Contains(migrationName))
            {
                continue;
            }

            var sql = await File.ReadAllTextAsync(migrationFile);
            connection.Open();
            using var transaction = connection.BeginTransaction();
            await connection.ExecuteAsync(sql, transaction: transaction);
            await connection.ExecuteAsync(
                "INSERT INTO SchemaMigrations (MigrationName) VALUES (@MigrationName);",
                new { MigrationName = migrationName },
                transaction: transaction);
            transaction.Commit();
            connection.Close();
        }
    }

    private async Task EnsureDatabaseExistsAsync()
    {
        var databaseName = _connectionStringBuilder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new InvalidOperationException("Connection string must include a database name (Initial Catalog).");
        }

        var masterBuilder = new SqlConnectionStringBuilder(_connectionString)
        {
            InitialCatalog = "master"
        };

        var safeDatabaseName = databaseName.Replace("]", "]]", StringComparison.Ordinal);
        var sql = $"""
                   IF DB_ID(N'{databaseName.Replace("'", "''", StringComparison.Ordinal)}') IS NULL
                   BEGIN
                       EXEC('CREATE DATABASE [{safeDatabaseName}]');
                   END;
                   """;

        await using var masterConnection = new SqlConnection(masterBuilder.ConnectionString);
        await masterConnection.ExecuteAsync(sql);
    }

    private static string ResolveMigrationsDirectory()
    {
        var fromWorkingDirectory = Path.Combine(Directory.GetCurrentDirectory(), "Data", "Sql", "Migrations");
        if (Directory.Exists(fromWorkingDirectory))
        {
            return fromWorkingDirectory;
        }

        var fromOutputDirectory = Path.Combine(AppContext.BaseDirectory, "Data", "Sql", "Migrations");
        if (Directory.Exists(fromOutputDirectory))
        {
            return fromOutputDirectory;
        }

        throw new DirectoryNotFoundException(
            $"Could not find migrations directory. Checked: '{fromWorkingDirectory}' and '{fromOutputDirectory}'.");
    }
}
