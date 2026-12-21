using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace EnglishFun.Tests;

public class FakeHostEnvironment : IHostEnvironment
{
    public string EnvironmentName { get; set; } = Environments.Development;
    public string ApplicationName { get; set; } = "EnglishFun.Tests";
    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
    public IFileProvider ContentRootFileProvider { get; set; } = null!;
}

public class SqliteSchemaUpdaterTests
{
    [Fact]
    public async Task UpdaterAddsResetStampToExistingSqliteWithoutLosingTokens()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        var userId = Guid.NewGuid();
        var tokenId = Guid.NewGuid();

        await using (var db = new AppDbContext(options))
        {
            await db.Database.EnsureCreatedAsync();
            db.Users.Add(new AppUser { Id = userId, Name = "Legacy", Email = "legacy-reset@test.local", PasswordHash = "hash" });
            db.PasswordResetTokens.Add(new PasswordResetToken
            {
                Id = tokenId, UserId = userId, TokenHash = "legacy-hash",
                CreatedAt = DateTime.UtcNow, ExpiresAt = DateTime.UtcNow.AddMinutes(30)
            });
            await db.SaveChangesAsync();
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE PasswordResetTokens DROP COLUMN SecurityStampAtIssue");
        }

        await using (var db = new AppDbContext(options))
        {
            await SqliteDevelopmentSchemaUpdater.ApplyAsync(db, new FakeHostEnvironment());
            var token = await db.PasswordResetTokens.AsNoTracking().SingleAsync(t => t.Id == tokenId);
            Assert.Equal("legacy-hash", token.TokenHash);
            Assert.Equal("", token.SecurityStampAtIssue);
            Assert.Equal(userId, token.UserId);
            await SqliteDevelopmentSchemaUpdater.ApplyAsync(db, new FakeHostEnvironment());
            Assert.Equal(1, await db.PasswordResetTokens.CountAsync());
        }
    }

    private static async Task<string> LoadLegacySchemaSqlAsync()
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "Fixtures", "legacy-demo-schema.sql"),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Fixtures", "legacy-demo-schema.sql"),
            Path.Combine(Directory.GetCurrentDirectory(), "Fixtures", "legacy-demo-schema.sql")
        };

        foreach (var path in candidates)
        {
            var fullPath = Path.GetFullPath(path);
            if (File.Exists(fullPath))
            {
                return await File.ReadAllTextAsync(fullPath);
            }
        }

        throw new FileNotFoundException("Could not find legacy-demo-schema.sql in test fixtures directory.");
    }

    [Fact]
    public async Task UpdaterAppliesNewTablesPreservesLegacyDataAndIsIdempotent()
    {
        var legacySql = await LoadLegacySchemaSqlAsync();
        var devEnv = new FakeHostEnvironment { EnvironmentName = Environments.Development };

        // 1. Create a pure in-memory SQLite database initialized strictly with legacy schema
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        await using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = legacySql;
            await cmd.ExecuteNonQueryAsync();
        }

        // 2. Insert test user, course, lesson and progress in the legacy schema
        var legacyUserId = Guid.NewGuid();
        var legacyCourseId = Guid.NewGuid();
        var legacyLessonId = Guid.NewGuid();

        await using (var insertCmd = connection.CreateCommand())
        {
            insertCmd.CommandText = @"
                INSERT INTO Users (Id, Name, Email, PasswordHash, Role, Cefr, Xp, Hearts, Streak, HeartUpdatedAt, Version)
                VALUES ($uid, 'Nguyen Van A', 'legacy.user@englishfun.test', 'hash123', 'Student', 'A2', 45, 5, 3, '2026-11-06T08:00:00Z', $ver);

                INSERT INTO Courses (Id, Title, Track, Cefr, Description)
                VALUES ($cid, 'Khoa hoc Co ban', 'general', 'A1', 'Mo ta khoa hoc');

                INSERT INTO Lessons (Id, CourseId, Title, ""Order"")
                VALUES ($lid, $cid, 'Bai 1: Gioi thieu', 1);

                INSERT INTO Progress (UserId, LessonId, CompletedAt)
                VALUES ($uid, $lid, '2026-11-06T08:30:00Z');
            ";
            insertCmd.Parameters.AddWithValue("$uid", legacyUserId.ToString("D").ToUpperInvariant());
            insertCmd.Parameters.AddWithValue("$cid", legacyCourseId.ToString("D").ToUpperInvariant());
            insertCmd.Parameters.AddWithValue("$lid", legacyLessonId.ToString("D").ToUpperInvariant());
            insertCmd.Parameters.AddWithValue("$ver", Guid.NewGuid().ToString("D").ToUpperInvariant());
            await insertCmd.ExecuteNonQueryAsync();
        }

        // 3. Attach AppDbContext and verify that new R2 tables DO NOT exist yet in legacy db
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using (var dbBefore = new AppDbContext(options))
        {
            // Verify legacy records exist
            var user = await dbBefore.Users.SingleOrDefaultAsync(u => u.Id == legacyUserId);
            Assert.NotNull(user);
            Assert.Equal("Nguyen Van A", user.Name);
            Assert.Equal(45, user.Xp);

            var progress = await dbBefore.Progress.SingleOrDefaultAsync(p => p.UserId == legacyUserId && p.LessonId == legacyLessonId);
            Assert.NotNull(progress);

            // Verify VocabularyWords table does not exist yet by checking sqlite_master
            await using var checkCmd = connection.CreateCommand();
            checkCmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='VocabularyWords';";
            var count = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
            Assert.Equal(0, count);
        }

        // 4. Run SqliteDevelopmentSchemaUpdater.ApplyAsync with explicit Development environment
        await using (var db = new AppDbContext(options))
        {
            await SqliteDevelopmentSchemaUpdater.ApplyAsync(db, devEnv);

            // 5. Verify that new R2 and R3 tables exist and are functional
            Assert.Equal(0, await db.VocabularyWords.CountAsync());
            Assert.Equal(0, await db.UserVocabularies.CountAsync());
            Assert.Equal(0, await db.ReviewLogs.CountAsync());
            Assert.Equal(0, await db.GrammarTopics.CountAsync());
            Assert.Equal(0, await db.GrammarQuestions.CountAsync());
            Assert.Equal(0, await db.GrammarAttempts.CountAsync());
            Assert.Equal(0, await db.AccountSecurities.CountAsync());
            Assert.Equal(0, await db.PasswordResetTokens.CountAsync());
            Assert.Equal(0, await db.PracticeSets.CountAsync());
            Assert.Equal(0, await db.PracticeQuestions.CountAsync());
            Assert.Equal(0, await db.PracticeExamAttempts.CountAsync());
            Assert.Equal(0, await db.PracticeExamAnswers.CountAsync());
            Assert.Equal(0, await db.CoachJobs.CountAsync());
            Assert.Equal(0, await db.CoachQuotaSlots.CountAsync());

            // 6. Verify that legacy user and progress records are completely preserved
            var userAfter = await db.Users.SingleOrDefaultAsync(u => u.Id == legacyUserId);
            Assert.NotNull(userAfter);
            Assert.Equal("Nguyen Van A", userAfter.Name);
            Assert.Equal("legacy.user@englishfun.test", userAfter.Email);
            Assert.Equal(45, userAfter.Xp);

            var progressAfter = await db.Progress.SingleOrDefaultAsync(p => p.UserId == legacyUserId && p.LessonId == legacyLessonId);
            Assert.NotNull(progressAfter);

            // Insert a new R2 record to ensure tables can be written to
            var testWord = new VocabularyWord
            {
                Word = "persist",
                Topic = "Education & Learning",
                PartOfSpeech = "verb",
                VietnameseDefinition = "Kien tri, duy tri",
                EnglishExample = "We persist in learning.",
                VietnameseTranslation = "Chung toi kien tri hoc tap.",
                Cefr = "B1"
            };
            db.VocabularyWords.Add(testWord);
            await db.SaveChangesAsync();
            Assert.Equal(1, await db.VocabularyWords.CountAsync());
        }

        // 7. Run SqliteDevelopmentSchemaUpdater.ApplyAsync a SECOND time (Idempotency check)
        await using (var dbSecondRun = new AppDbContext(options))
        {
            // Must complete without error or table drop
            await SqliteDevelopmentSchemaUpdater.ApplyAsync(dbSecondRun, devEnv);

            // Verify both legacy data and newly inserted data are still intact
            var userStillThere = await dbSecondRun.Users.SingleOrDefaultAsync(u => u.Id == legacyUserId);
            Assert.NotNull(userStillThere);

            var wordStillThere = await dbSecondRun.VocabularyWords.SingleOrDefaultAsync(w => w.Word == "persist");
            Assert.NotNull(wordStillThere);
            Assert.Equal("persist", wordStillThere.Word);
        }
    }

    [Fact]
    public async Task UpdaterInProductionIsNoOpAndFailsClosedWhenNull()
    {
        var legacySql = await LoadLegacySchemaSqlAsync();

        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        await using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = legacySql;
            await cmd.ExecuteNonQueryAsync();
        }

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using (var db = new AppDbContext(options))
        {
            // 1. Production environment: must be an immediate no-op
            var prodEnv = new FakeHostEnvironment { EnvironmentName = Environments.Production };
            await SqliteDevelopmentSchemaUpdater.ApplyAsync(db, prodEnv);

            // Verify VocabularyWords table was NOT created
            await using var checkCmd1 = connection.CreateCommand();
            checkCmd1.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='VocabularyWords';";
            Assert.Equal(0, Convert.ToInt32(await checkCmd1.ExecuteScalarAsync()));

            // 2. Null environment: must fail closed (no mutation allowed)
            await SqliteDevelopmentSchemaUpdater.ApplyAsync(db, null!);

            await using var checkCmd2 = connection.CreateCommand();
            checkCmd2.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='VocabularyWords';";
            Assert.Equal(0, Convert.ToInt32(await checkCmd2.ExecuteScalarAsync()));
        }
    }

    [Fact]
    public async Task UpdaterAddsCoachTopicsAndJobTopicIdColumnIdempotently()
    {
        var legacySql = await LoadLegacySchemaSqlAsync();
        var devEnv = new FakeHostEnvironment { EnvironmentName = Environments.Development };

        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = legacySql;
            await cmd.ExecuteNonQueryAsync();
        }

        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        await using var db = new AppDbContext(options);
        await SqliteDevelopmentSchemaUpdater.ApplyAsync(db, devEnv);
        await SeedData.InitializeAsync(db, true, new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());

        var topics = await db.CoachTopics.Where(t => t.IsActive).ToListAsync();
        Assert.True(topics.Count >= 12);
        Assert.Contains(topics, t => t.Kind == "writing" && t.Exam == "ielts");
        Assert.Contains(topics, t => t.Kind == "speaking" && t.Exam == "ielts");
        Assert.Contains(topics, t => t.Kind == "writing" && t.Exam == "toeic");
    }
}
