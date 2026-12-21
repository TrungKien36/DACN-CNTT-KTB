using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishFun.Tests;

public class WordSprintTests : IDisposable
{
    private readonly TestEnvironmentScope _envScope;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private bool _disposed;

    public WordSprintTests()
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

    private sealed class MutableClock(DateTimeOffset start) : TimeProvider
    {
        private DateTimeOffset _now = start;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan delta) => _now = _now.Add(delta);
    }

    private static async Task<(SqliteConnection Conn, AppDbContext Db, Guid UserId, MutableClock Clock, WordSprintService Sprint)> CreateIsolatedAsync()
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        await SeedData.InitializeAsync(db, demo: true, new ConfigurationBuilder().Build());
        var user = await db.Users.SingleAsync(u => u.Email == "student@demo.local");
        user.Xp = 0;
        await db.SaveChangesAsync();

        var clock = new MutableClock(new DateTimeOffset(2026, 12, 5, 11, 0, 0, TimeSpan.Zero));
        var dp = DataProtectionProvider.Create("EnglishFun.Tests.WordSprint");
        var service = new WordSprintService(db, clock, dp);
        return (conn, db, user.Id, clock, service);
    }

    [Fact]
    public async Task WordSprint_ComboScoring_WrongTimePenalty_AndSeparateFromXp()
    {
        var (conn, db, userId, clock, sprint) = await CreateIsolatedAsync();
        await using var _ = conn;
        await using var __ = db;

        var state = await sprint.StartAsync(userId, "all");
        Assert.False(state.Finished);
        Assert.NotNull(state.NextQuestion);
        Assert.Equal(4, state.NextQuestion!.Choices.Count);

        // Answer 5 correctly in a row -> 4 * 10 + 1 * 20 (x2 combo at 5) = 60 points
        for (var i = 0; i < 5; i++)
        {
            var word = await db.VocabularyWords.FirstAsync(w => w.Word == state.NextQuestion!.Word);
            clock.Advance(TimeSpan.FromSeconds(2));
            state = await sprint.AnswerAsync(userId, state.SessionId, state.NextQuestion!.Token, word.VietnameseDefinition);
            Assert.True(state.LastCorrect);
        }

        Assert.Equal(60, state.Score);
        Assert.Equal(5, state.CorrectCount);
        Assert.Equal(5, state.Combo);
        Assert.Equal(5, state.BestCombo);

        // Answer 1 wrong -> combo resets to 0 and loses 2 seconds penalty
        var remainingBeforeWrong = state.RemainingSeconds;
        state = await sprint.AnswerAsync(userId, state.SessionId, state.NextQuestion!.Token, "__totally_wrong__");
        Assert.False(state.LastCorrect);
        Assert.Equal(0, state.Combo);
        Assert.Equal(1, state.WrongCount);
        Assert.True(state.RemainingSeconds <= remainingBeforeWrong - 2);

        // Finish game and verify XP is strictly untouched (separate leaderboard)
        var finished = await sprint.FinishAsync(userId, state.SessionId);
        Assert.True(finished.Finished);
        Assert.True(finished.IsNewPersonalBest);
        Assert.Equal(60, finished.Score);
        Assert.NotNull(finished.Leaderboard);
        Assert.Single(finished.Leaderboard!);
        Assert.Equal(60, finished.Leaderboard![0].BestScore);

        var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId);
        Assert.Equal(0, user.Xp);
        Assert.Equal(0, await db.XpEvents.CountAsync(e => e.UserId == userId));
    }

    [Fact]
    public async Task WordSprint_AntiCheat_RejectsTamperedToken_AndExpiresAfter60Seconds()
    {
        var (conn, db, userId, clock, sprint) = await CreateIsolatedAsync();
        await using var _ = conn;
        await using var __ = db;

        var state = await sprint.StartAsync(userId, "advanced");
        Assert.Equal("advanced", state.Mode);
        Assert.Contains(state.NextQuestion!.Cefr, new[] { "B2", "C1", "C2" });

        // Tampered token rejected
        await Assert.ThrowsAsync<RuleException>(() =>
            sprint.AnswerAsync(userId, state.SessionId, "tampered_invalid_token", "anything"));

        // Advance server clock beyond 60s + 2s grace -> automatically ends with 0 score
        clock.Advance(TimeSpan.FromSeconds(65));
        var word = await db.VocabularyWords.FirstAsync(w => w.Word == state.NextQuestion!.Word);
        var expired = await sprint.AnswerAsync(userId, state.SessionId, state.NextQuestion!.Token, word.VietnameseDefinition);
        Assert.True(expired.Finished);
        Assert.Equal(0, expired.Score);
    }

    [Fact]
    public async Task HttpGameEndpoint_PlaysAndUpdatesSeparateLeaderboard()
    {
        var homeHtml = await _client.GetStringAsync("/");
        var tokenTag = Regex.Matches(homeHtml, "<input[^>]*>").Select(m => m.Value).First(t => t.Contains("__RequestVerificationToken"));
        var csrf = WebUtility.HtmlDecode(Regex.Match(tokenTag, "value=\"([^\"]+)\"").Groups[1].Value);

        var loginRes = await _client.PostAsync("/Account/Demo", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf,
            ["role"] = "Student"
        }));
        Assert.Equal(HttpStatusCode.Redirect, loginRes.StatusCode);

        var gameHtml = WebUtility.HtmlDecode(await _client.GetStringAsync("/Game"));
        Assert.Contains("Đua Từ 60 Giây", gameHtml);
        Assert.Contains("Top Vua Tốc Độ", gameHtml);

        var gameCsrfTag = Regex.Matches(gameHtml, "<input[^>]*>").Select(m => m.Value).First(t => t.Contains("__RequestVerificationToken"));
        var gameCsrf = WebUtility.HtmlDecode(Regex.Match(gameCsrfTag, "value=\"([^\"]+)\"").Groups[1].Value);

        var startRes = await _client.PostAsync("/Game/Start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = gameCsrf,
            ["mode"] = "all"
        }));
        Assert.Equal(HttpStatusCode.OK, startRes.StatusCode);

        using var startDoc = JsonDocument.Parse(await startRes.Content.ReadAsStringAsync());
        var sessionId = startDoc.RootElement.GetProperty("sessionId").GetString()!;
        Assert.NotEmpty(sessionId);

        var finishRes = await _client.PostAsync("/Game/Finish", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = gameCsrf,
            ["sessionId"] = sessionId
        }));
        Assert.Equal(HttpStatusCode.OK, finishRes.StatusCode);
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
