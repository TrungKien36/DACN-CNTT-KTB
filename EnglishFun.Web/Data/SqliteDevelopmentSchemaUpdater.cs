using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace EnglishFun.Web.Data;

public static class SqliteDevelopmentSchemaUpdater
{
    public static async Task ApplyAsync(AppDbContext db, IHostEnvironment env)
    {
        // Fail closed: require explicit Development environment; null or non-Development does not authorize mutation
        if (env == null || !env.IsDevelopment())
        {
            return;
        }

        if (!db.Database.IsSqlite())
        {
            return;
        }

        var script = db.Database.GenerateCreateScript();

        // Transform CREATE TABLE -> CREATE TABLE IF NOT EXISTS
        var transformed = Regex.Replace(
            script,
            @"\bCREATE\s+TABLE\b(?!\s+IF\s+NOT\s+EXISTS)",
            "CREATE TABLE IF NOT EXISTS",
            RegexOptions.IgnoreCase
        );

        // Transform CREATE UNIQUE INDEX -> CREATE UNIQUE INDEX IF NOT EXISTS
        transformed = Regex.Replace(
            transformed,
            @"\bCREATE\s+UNIQUE\s+INDEX\b(?!\s+IF\s+NOT\s+EXISTS)",
            "CREATE UNIQUE INDEX IF NOT EXISTS",
            RegexOptions.IgnoreCase
        );

        // Transform CREATE INDEX -> CREATE INDEX IF NOT EXISTS
        transformed = Regex.Replace(
            transformed,
            @"\bCREATE\s+INDEX\b(?!\s+IF\s+NOT\s+EXISTS)",
            "CREATE INDEX IF NOT EXISTS",
            RegexOptions.IgnoreCase
        );

        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            await db.Database.ExecuteSqlRawAsync(transformed);
            // Existing Development SQLite databases need additive columns as well as new tables.
            // Empty stamps deliberately invalidate reset links issued before this upgrade.
            var hasResetStampColumn = await db.Database.SqlQueryRaw<int>(
                "SELECT COUNT(*) AS Value FROM pragma_table_info('PasswordResetTokens') WHERE name = 'SecurityStampAtIssue'")
                .SingleAsync();
            if (hasResetStampColumn == 0)
            {
                await db.Database.ExecuteSqlRawAsync(
                    "ALTER TABLE PasswordResetTokens ADD COLUMN SecurityStampAtIssue TEXT NOT NULL DEFAULT ''");
            }

            var hasCoachJobTopicId = await db.Database.SqlQueryRaw<int>(
                "SELECT COUNT(*) AS Value FROM pragma_table_info('CoachJobs') WHERE name = 'TopicId'")
                .SingleAsync();
            if (hasCoachJobTopicId == 0)
            {
                await db.Database.ExecuteSqlRawAsync(
                    "ALTER TABLE CoachJobs ADD COLUMN TopicId TEXT NULL");
            }

            var hasPlacementMode = await db.Database.SqlQueryRaw<int>(
                "SELECT COUNT(*) AS Value FROM pragma_table_info('Placements') WHERE name = 'Mode'")
                .SingleAsync();
            if (hasPlacementMode == 0)
            {
                await db.Database.ExecuteSqlRawAsync(
                    "ALTER TABLE Placements ADD COLUMN Mode TEXT NOT NULL DEFAULT 'standard'");
            }

            var hasPlacementQuestionStart = await db.Database.SqlQueryRaw<int>(
                "SELECT COUNT(*) AS Value FROM pragma_table_info('Placements') WHERE name = 'QuestionStartedAtUtc'")
                .SingleAsync();
            if (hasPlacementQuestionStart == 0)
            {
                await db.Database.ExecuteSqlRawAsync(
                    "ALTER TABLE Placements ADD COLUMN QuestionStartedAtUtc TEXT NULL");
            }

            await transaction.CommitAsync();
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            throw new InvalidOperationException(
                $"SqliteDevelopmentSchemaUpdater failed: SQLite schema update encountered an incompatibility and was rolled back safely without deleting the database: {ex.Message}",
                ex
            );
        }
    }
}
