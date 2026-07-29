using DbUp;
using DbUp.Engine;

namespace FinStat.Mcp.Data;

public interface IDatabaseMigrator
{
    void MigrateAndSeed();
}

/// <summary>
/// The single owner of schema lifecycle: applies embedded /Sql/Schema then /Sql/Seed scripts,
/// each group journaled separately. Runs at server startup for now; deliberately isolated behind
/// this seam so it can be extracted into a standalone migrator container later (ADR-0004).
/// </summary>
public sealed class DbUpDatabaseMigrator(string connectionString, ILogger<DbUpDatabaseMigrator> logger) : IDatabaseMigrator
{
    public void MigrateAndSeed()
    {
        Run("Schema", "schema_versions");
        Run("Seed", "seed_versions");
    }

    private void Run(string scriptGroup, string journalTable)
    {
        UpgradeEngine upgrader = DeployChanges.To
            .PostgresqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(
                typeof(DbUpDatabaseMigrator).Assembly,
                name => name.StartsWith($"FinStat.Mcp.Sql.{scriptGroup}.", StringComparison.Ordinal))
            .JournalToPostgresqlTable("public", journalTable)
            .WithTransactionPerScript()
            .LogToConsole()
            .Build();

        DatabaseUpgradeResult result = upgrader.PerformUpgrade();
        if (!result.Successful)
        {
            throw new InvalidOperationException(
                $"Database migration failed in script group '{scriptGroup}': {result.Error?.Message}", result.Error);
        }

        logger.LogInformation("{Group}: {Count} script(s) applied", scriptGroup, result.Scripts.Count());
    }
}
