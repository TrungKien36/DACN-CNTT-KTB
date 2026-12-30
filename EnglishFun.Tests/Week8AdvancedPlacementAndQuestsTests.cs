using System.Net;
using System.Text.RegularExpressions;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishFun.Tests;

public class Week8AdvancedPlacementAndQuestsTests : IDisposable
{
    private readonly TestEnvironmentScope _envScope;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private bool _disposed;

    public Week8AdvancedPlacementAndQuestsTests()
    {
        _envScope = new TestEnvironmentScope();
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Database:Provider"] = "Sqlite",
                    ["Database:Demo"] = "true",
                    ["Database:DataDirectory"] = _envScope.DataDirectory,
                    ["Ai:BaseUrl"] = "",
                    ["Ai:ServiceKey"] = "",
                    ["Ai:LocalOllamaUrl"] = "",
                    ["ConnectionStrings:EnglishFun"] = "",
                    ["Smtp:UsePreview"] = "true",
                    ["Smtp:Host"] = "",
                    ["Smtp:Username"] = "",
                    ["Smtp:Password"] = ""
                });
            });
            builder.ConfigureServices(services =>
            {
                services.AddHttpClient<CoachService>().ConfigurePrimaryHttpMessageHandler(() => new BlockingHttpMessageHandler());
            });
        });

        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
    }

    private sealed class MutableTimeProvider(DateTimeOffset start) : TimeProvider
    {
        private DateTimeOffset _now = start;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan delta) => _now = _now.Add(delta);
    }

    private static async Task<(SqliteConnection Conn, AppDbContext Db, Guid UserId, MutableTimeProvider Clock)> CreateIsolatedDbAsync()
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var cfg = new ConfigurationBuilder().Build();
        await SeedData.InitializeAsync(db, demo: true, cfg);
        var user = await db.Users.SingleAsync(u => u.Email == "student@demo.local");
        user.Cefr = "A1";
        user.Xp = 0;
        await db.SaveChangesAsync();
        return (conn, db, user.Id, new MutableTimeProvider(new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public async Task AdvancedPlacement_ServesOnlyB2ToC2_UnlocksC2WhenAced_AndDropsToA1WhenGuessedWrong()
    {
        var (conn, db, userId, clock) = await CreateIsolatedDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var learning = new LearningService(db, clock);

        // 1. User guesses randomly (all wrong) in Advanced mode -> anti-cheat drops to A1 (never gifts high rank)
        var failSession = await learning.StartPlacementAsync(userId, "advanced");
        Assert.Equal("advanced", failSession.Mode);
        Assert.Equal(5, failSession.Level);

        for (var i = 0; i < 12; i++)
        {
            var q = await db.Questions.FindAsync(failSession.QuestionId);
            Assert.NotNull(q);
            Assert.True(q!.Level >= 4, $"Advanced mode must only serve B2-C2 (L4-L6), got L{q.Level}");
            await learning.AnswerPlacementAsync(userId, failSession.Id, q.Id, "__wrong_guess__");
            await db.Entry(failSession).ReloadAsync();
        }

        Assert.Equal(1, failSession.ResultLevel); // A1
        var userAfterFail = await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId);
        Assert.Equal("A1", userAfterFail.Cefr);

        // 2. Skilled learner answers all 12 B2-C2 questions correctly within time limit -> unlocks C2
        var passSession = await learning.StartPlacementAsync(userId, "advanced");
        for (var i = 0; i < 12; i++)
        {
            var q = await db.Questions.FindAsync(passSession.QuestionId);
            Assert.NotNull(q);
            Assert.True(q!.Level >= 4);
            clock.Advance(TimeSpan.FromSeconds(5));
            await learning.AnswerPlacementAsync(userId, passSession.Id, q.Id, q.Answer);
            await db.Entry(passSession).ReloadAsync();
        }

        Assert.Equal(6, passSession.ResultLevel); // C2
        var userAfterPass = await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId);
        Assert.Equal("C2", userAfterPass.Cefr);
    }

    [Fact]
    public async Task AdvancedPlacement_ServerTimerMarksLateAnswerIncorrectEvenIfChoiceMatches()
    {
        var (conn, db, userId, clock) = await CreateIsolatedDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var learning = new LearningService(db, clock);
        var session = await learning.StartPlacementAsync(userId, "advanced");
        var firstQ = await db.Questions.FindAsync(session.QuestionId);
        Assert.NotNull(firstQ);

        // Exceed 20s + 3s server grace period
        clock.Advance(TimeSpan.FromSeconds(25));
        await learning.AnswerPlacementAsync(userId, session.Id, firstQ!.Id, firstQ.Answer);

        var recorded = await db.PlacementAnswers.SingleAsync(a => a.SessionId == session.Id);
        Assert.False(recorded.Correct);
    }

    [Fact]
    public async Task DailyLoginQuest_IsImmediatelyClaimableOncePerDay_AndResetsNextDay()
    {
        var (conn, db, userId, clock) = await CreateIsolatedDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var gamification = new GamificationService(db, clock);
        var user = await db.Users.SingleAsync(u => u.Id == userId);

        // 1. Login quest is immediately completed and claimable (+10 XP / +10 Coins)
        var summaryDay1 = await gamification.GetSummaryAsync(user);
        Assert.Equal(4, summaryDay1.DailyQuests.Count);
        var loginQuest = summaryDay1.DailyQuests.Single(q => q.Key == GamificationService.QuestDailyLogin);
        Assert.True(loginQuest.IsCompleted);
        Assert.False(loginQuest.IsClaimed);
        Assert.Equal(10, loginQuest.XpReward);

        // 2. Claim once on day 1 -> succeeds, +10 XP & +10 Coins (50 -> 60)
        var claim1 = await gamification.ClaimDailyQuestAsync(userId, GamificationService.QuestDailyLogin);
        Assert.True(claim1.Success);
        Assert.Equal(10, claim1.XpAwarded);
        Assert.Equal(10, (await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId)).Xp);
        Assert.Equal(60, (await db.UserWallets.AsNoTracking().SingleAsync(w => w.UserId == userId)).Coins);

        // 3. Duplicate claim same day -> rejected
        var duplicate = await gamification.ClaimDailyQuestAsync(userId, GamificationService.QuestDailyLogin);
        Assert.False(duplicate.Success);
        Assert.Equal(10, (await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId)).Xp);
        Assert.Equal(60, (await db.UserWallets.AsNoTracking().SingleAsync(w => w.UserId == userId)).Coins);

        // 4. Advance to next day -> resets and can be claimed again (+10 XP, +10 Coins)
        clock.Advance(TimeSpan.FromDays(1));
        var summaryDay2 = await gamification.GetSummaryAsync(await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId));
        var loginQuestDay2 = summaryDay2.DailyQuests.Single(q => q.Key == GamificationService.QuestDailyLogin);
        Assert.True(loginQuestDay2.IsCompleted);
        Assert.False(loginQuestDay2.IsClaimed);

        var claim2 = await gamification.ClaimDailyQuestAsync(userId, GamificationService.QuestDailyLogin);
        Assert.True(claim2.Success);
        Assert.Equal(10, claim2.XpAwarded);
        Assert.Equal(20, (await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId)).Xp);
        Assert.Equal(70, (await db.UserWallets.AsNoTracking().SingleAsync(w => w.UserId == userId)).Coins);
    }

    [Fact]
    public async Task DailyQuests_RejectUnfinishedClaim_AwardXpOnce_AndBlockDuplicateClaim()
    {
        var (conn, db, userId, clock) = await CreateIsolatedDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var gamification = new GamificationService(db, clock);

        // 1. Before completing quest -> claim rejected
        var beforeClaim = await gamification.ClaimDailyQuestAsync(userId, GamificationService.QuestDailySkill);
        Assert.False(beforeClaim.Success);

        // 2. Complete a grammar attempt today -> QuestDailySkill becomes claimable
        var topic = await db.GrammarTopics.FirstAsync();
        db.GrammarAttempts.Add(new GrammarAttempt
        {
            UserId = userId,
            TopicId = topic.Id,
            Nonce = Guid.NewGuid().ToString("N"),
            Score = 5,
            Total = 5,
            Percentage = 100,
            AnswersJson = "{}",
            CreatedAt = clock.GetUtcNow().UtcDateTime
        });
        await db.SaveChangesAsync();

        var user = await db.Users.SingleAsync(u => u.Id == userId);
        var summary = await gamification.GetSummaryAsync(user);
        var skillQuest = summary.DailyQuests.Single(q => q.Key == GamificationService.QuestDailySkill);
        Assert.True(skillQuest.IsCompleted);
        Assert.False(skillQuest.IsClaimed);

        // 3. Claim reward -> succeeds, awards +20 XP and logs XpEvent + DailyQuestClaim
        var claim1 = await gamification.ClaimDailyQuestAsync(userId, GamificationService.QuestDailySkill);
        Assert.True(claim1.Success);
        Assert.Equal(20, claim1.XpAwarded);

        var reloadedUser = await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId);
        Assert.Equal(20, reloadedUser.Xp);
        Assert.Equal(1, await db.DailyQuestClaims.CountAsync(c => c.UserId == userId));
        Assert.Equal(1, await db.XpEvents.CountAsync(e => e.UserId == userId && e.Amount == 20));

        // 4. Duplicate claim same day -> rejected
        var claim2 = await gamification.ClaimDailyQuestAsync(userId, GamificationService.QuestDailySkill);
        Assert.False(claim2.Success);
        Assert.Equal(20, (await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId)).Xp);
    }

    [Fact]
    public async Task HttpPages_RenderAdvancedPlacementModes_C1Course_AndDashboardGamificationHub()
    {
        // Login demo student
        var homeHtml = await _client.GetStringAsync("/");
        var tokenTag = Regex.Matches(homeHtml, "<input[^>]*>").Select(m => m.Value).First(t => t.Contains("__RequestVerificationToken"));
        var csrf = WebUtility.HtmlDecode(Regex.Match(tokenTag, "value=\"([^\"]+)\"").Groups[1].Value);

        var loginRes = await _client.PostAsync("/Account/Demo", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf,
            ["role"] = "Student"
        }));
        Assert.Equal(HttpStatusCode.Redirect, loginRes.StatusCode);

        // 1. Placement page shows both Standard and Advanced modes
        var placementHtml = WebUtility.HtmlDecode(await _client.GetStringAsync("/Placement"));
        Assert.Contains("Đánh giá thích ứng tiêu chuẩn", placementHtml);
        Assert.Contains("Thử thách vượt cấp nâng cao", placementHtml);

        // 2. Dashboard renders Gamification Hub, Daily Quests, Badges, and C1 Course
        var dashHtml = WebUtility.HtmlDecode(await _client.GetStringAsync("/Dashboard"));
        Assert.Contains("HẠNG HỌC VIÊN", dashHtml);
        Assert.Contains("Điểm danh mỗi ngày", dashHtml);
        Assert.Contains("Khởi động ngày mới", dashHtml);
        Assert.Contains("Thử sức kỹ năng", dashHtml);
        Assert.Contains("Chinh phục AI & Từ vựng", dashHtml);
        Assert.Contains("Huy hiệu thành tựu", dashHtml);
        Assert.Contains("Tiếng Anh Chuyên ngành & Học thuật C1", dashHtml);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _client.Dispose();
        _factory.Dispose();
        _envScope.Dispose();
    }
}
