using System.Net;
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
using Microsoft.Extensions.Logging.Abstractions;

namespace EnglishFun.Tests;

public class Week9GamificationShopTests : IDisposable
{
    private readonly TestEnvironmentScope _envScope;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private bool _disposed;

    public Week9GamificationShopTests()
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

    private static async Task<(SqliteConnection Conn, AppDbContext Db, Guid UserId, MutableClock Clock, ShopService Shop)> CreateIsolatedAsync(int initialCoins = 200)
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var cfg = new ConfigurationBuilder().Build();
        await SeedData.InitializeAsync(db, demo: true, cfg);
        var user = await db.Users.SingleAsync(u => u.Email == "student@demo.local");
        user.Hearts = 2;
        user.Streak = 4;
        user.Xp = 100;
        var now = new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc);
        user.HeartUpdatedAt = now;
        user.LastStudyDay = now.Date;
        db.UserWallets.Add(new UserWallet
        {
            UserId = user.Id,
            Coins = initialCoins,
            StreakFreezes = 0,
            UpdatedAtUtc = now
        });
        await db.SaveChangesAsync();

        var clock = new MutableClock(new DateTimeOffset(now, TimeSpan.Zero));
        var dp = DataProtectionProvider.Create("EnglishFun.Tests.Shop");
        var coachQueue = new CoachQueueService(db, cfg, clock, dp, NullLogger<CoachQueueService>.Instance);
        var shop = new ShopService(db, clock, coachQueue);
        return (conn, db, user.Id, clock, shop);
    }

    [Fact]
    public async Task Shop_HeartRefill_StreakFreeze_AndStreakProtectionWorkCorrectly()
    {
        var (conn, db, userId, clock, shop) = await CreateIsolatedAsync(initialCoins: 200);
        await using var _ = conn;
        await using var __ = db;

        // 1. Buy Heart Refill (2 -> 5 hearts, -30 Coins)
        var heartRes = await shop.PurchaseAsync(userId, ShopService.ItemHeartRefill);
        Assert.True(heartRes.Success);

        var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId);
        var wallet = await db.UserWallets.AsNoTracking().SingleAsync(w => w.UserId == userId);
        Assert.Equal(5, user.Hearts);
        Assert.Equal(170, wallet.Coins);

        // Buying again at 5/5 hearts must be rejected
        var heartAgain = await shop.PurchaseAsync(userId, ShopService.ItemHeartRefill);
        Assert.False(heartAgain.Success);

        // 2. Buy Streak Freeze (-50 Coins, StreakFreezes = 1)
        var freezeRes = await shop.PurchaseAsync(userId, ShopService.ItemStreakFreeze);
        Assert.True(freezeRes.Success);

        var trackedUser = await db.Users.SingleAsync(u => u.Id == userId);
        var trackedWallet = await db.UserWallets.SingleAsync(w => w.UserId == userId);
        Assert.Equal(1, trackedWallet.StreakFreezes);
        Assert.Equal(120, trackedWallet.Coins);

        // 3. Skip 1 full day (2 days later) -> StreakFreeze automatically protects and grows Streak (4 -> 5, Freezes 1 -> 0)
        clock.Advance(TimeSpan.FromDays(2));
        LearningRules.Study(trackedUser, clock.GetUtcNow().UtcDateTime, trackedWallet);
        Assert.Equal(5, trackedUser.Streak);
        Assert.Equal(0, trackedWallet.StreakFreezes);
    }

    [Fact]
    public async Task Shop_CoachExtraQuota_AndDailyMysteryBoxEnforceLimits()
    {
        var (conn, db, userId, clock, shop) = await CreateIsolatedAsync(initialCoins: 200);
        await using var _ = conn;
        await using var __ = db;

        // 1. Coach Extra Quota rejected when 0 slots used today
        var noSlotRes = await shop.PurchaseAsync(userId, ShopService.ItemCoachExtraQuota);
        Assert.False(noSlotRes.Success);

        // Add 1 used coach quota slot today -> now purchasing Extra Quota removes it
        var job = new CoachJob
        {
            UserId = userId,
            Nonce = Guid.NewGuid().ToString("N"),
            Kind = "writing",
            Exam = "general",
            InputText = "Sample essay text for quota test."
        };
        db.CoachJobs.Add(job);
        db.CoachQuotaSlots.Add(new CoachQuotaSlot
        {
            UserId = userId,
            JobId = job.Id,
            DateUtc = clock.GetUtcNow().UtcDateTime.Date,
            SlotIndex = 1
        });
        await db.SaveChangesAsync();

        var quotaRes = await shop.PurchaseAsync(userId, ShopService.ItemCoachExtraQuota);
        Assert.True(quotaRes.Success);
        Assert.Equal(0, await db.CoachQuotaSlots.CountAsync(s => s.UserId == userId));

        // 2. Mystery XP Box works once per day (+25..+60 XP, -60 Coins) and blocks 2nd open same day
        var xpBefore = (await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId)).Xp;
        var box1 = await shop.PurchaseAsync(userId, ShopService.ItemMysteryXp);
        Assert.True(box1.Success);

        var xpAfter = (await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId)).Xp;
        Assert.InRange(xpAfter - xpBefore, 25, 60);

        var box2 = await shop.PurchaseAsync(userId, ShopService.ItemMysteryXp);
        Assert.False(box2.Success);
        Assert.Equal(2, await db.ShopPurchaseLogs.CountAsync(p => p.UserId == userId));
    }

    [Fact]
    public async Task HttpShopPage_RendersWalletAndProcessesStreakFreezePurchase()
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

        var shopHtml = WebUtility.HtmlDecode(await _client.GetStringAsync("/Shop"));
        Assert.Contains("Cửa hàng Xu EnglishFun", shopHtml);
        Assert.Contains("Bùa Đóng Băng Streak", shopHtml);
        Assert.Contains("50 Xu", shopHtml);

        var buyCsrfTag = Regex.Matches(shopHtml, "<input[^>]*>").Select(m => m.Value).First(t => t.Contains("__RequestVerificationToken"));
        var buyCsrf = WebUtility.HtmlDecode(Regex.Match(buyCsrfTag, "value=\"([^\"]+)\"").Groups[1].Value);

        var buyRes = await _client.PostAsync("/Shop/Buy", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = buyCsrf,
            ["itemKey"] = ShopService.ItemStreakFreeze
        }));
        Assert.Equal(HttpStatusCode.Redirect, buyRes.StatusCode);

        var shopAfter = WebUtility.HtmlDecode(await _client.GetStringAsync("/Shop"));
        Assert.Contains("1 / 3 bùa", shopAfter);
        Assert.Contains("Lịch sử đổi vật phẩm gần đây", shopAfter);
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
