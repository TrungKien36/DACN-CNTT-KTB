using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Threading.RateLimiting;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

// ============================================================================
// 1. CẤU HÌNH HỆ THỐNG & THƯ MỤC DỮ LIỆU (App_Data)
// ============================================================================
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
var builder = WebApplication.CreateBuilder(args);
builder.Configuration
    .AddJsonFile("appsettings.Local.json", optional: true)
    .AddEnvironmentVariables();

var dataDirectory = builder.Configuration["Database:DataDirectory"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data");
Directory.CreateDirectory(dataDirectory);

var dbProvider = builder.Configuration["Database:Provider"];
var isPostgres = string.Equals(dbProvider, "Postgres", StringComparison.OrdinalIgnoreCase)
    || string.Equals(dbProvider, "PostgreSql", StringComparison.OrdinalIgnoreCase);
string? normalizedPostgresConn = null;
if (isPostgres)
{
    var configuredConn = builder.Configuration.GetConnectionString("EnglishFun");
    var rawConn = !string.IsNullOrWhiteSpace(configuredConn)
        ? configuredConn
        : builder.Configuration["DATABASE_URL"];
    if (string.IsNullOrWhiteSpace(rawConn))
    {
        throw new InvalidOperationException("Chưa cấu hình chuỗi kết nối PostgreSQL (ConnectionStrings:EnglishFun hoặc DATABASE_URL).");
    }
    normalizedPostgresConn = PostgresConnectionHelper.NormalizeConnectionString(rawConn);
}

// ============================================================================
// 2. ĐĂNG KÝ DỊCH VỤ BẢO MẬT (CSRF, Data Protection) & NGHIỆP VỤ (DI Container)
// ============================================================================
builder.Services.AddSingleton(HtmlEncoder.Create(UnicodeRanges.All));
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

var dataProtection = builder.Services.AddDataProtection()
    .SetApplicationName("EnglishFun.Mvc");
if (isPostgres)
{
    builder.Services.Configure<KeyManagementOptions>(options =>
        options.XmlRepository = new PostgresDataProtectionXmlRepository(normalizedPostgresConn!));
}
else
{
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(dataDirectory, "keys")));
}

builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton(TimeProvider.System);

// Các Service nghiệp vụ chính của hệ thống
builder.Services.AddScoped<CurrentUser>();
builder.Services.AddScoped<LearningService>();          // Lộ trình bài học, Tim, XP, Kiểm tra đầu vào CAT12
builder.Services.AddScoped<GamificationService>();      // Nhiệm vụ hằng ngày (Daily Quests), Danh hiệu & Huy hiệu Game hóa
builder.Services.AddScoped<WordSprintService>();        // Mini-game Đua Từ 60 Giây & Bảng xếp hạng kỷ lục riêng (độc lập XP)
builder.Services.AddScoped<ShopService>();              // Cửa hàng Xu Game hóa (Hồi tim, Bùa đóng băng Streak, Vé AI Coach, Rương XP)
builder.Services.AddScoped<VocabularyService>();        // Kho từ vựng, Sổ từ cá nhân, Tra từ nhanh Click-to-Translate
builder.Services.AddScoped<ReviewService>();            // Ôn tập từ vựng lặp lại cách quãng (SRS)
builder.Services.AddScoped<GrammarService>();           // Chủ điểm ngữ pháp & bài tập
builder.Services.AddScoped<PracticeExamService>();      // Bộ đề luyện thi có tính giờ
builder.Services.AddScoped<HistoryService>();           // Tổng hợp lịch sử học tập đa phân hệ
builder.Services.AddMemoryCache();
builder.Services.AddScoped<IAuthMailService, AuthMailService>(); // Gửi mail khôi phục mật khẩu (Preview / Webhook HTTPS / SMTP)
builder.Services.AddScoped<CoachQueueService>();        // Hàng đợi, Nonce chống gửi trùng & Hạn mức ngày cho AI Coach
builder.Services.AddHttpClient("EmailWebhook", client => client.Timeout = TimeSpan.FromSeconds(15));
builder.Services.AddHttpClient<CoachService>(client => client.Timeout = TimeSpan.FromSeconds(120));
builder.Services.AddHostedService<CoachWorker>();       // Background Worker chấm bài Writing/Speaking bất đồng bộ

// ============================================================================
// 3. XÁC THỰC COOKIE & KIỂM TRA SECURITY STAMP (Thu hồi phiên khi đổi mật khẩu)
// ============================================================================
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "EnglishFun.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Denied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;

        options.Events.OnValidatePrincipal = async context =>
        {
            var id = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var stamp = context.Principal?.FindFirst("SecurityStamp")?.Value;
            var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();

            if (!Guid.TryParse(id, out var userId) || !await db.Users.AnyAsync(u => u.Id == userId))
            {
                context.RejectPrincipal();
                return;
            }

            var sec = await db.AccountSecurities.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId);
            if (sec == null || string.IsNullOrEmpty(stamp) || sec.SecurityStamp != stamp)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync();
            }
        };
    });

builder.Services.AddAuthorization();

// ============================================================================
// 4. GIỚI HẠN TẦN SUẤT GỬI YÊU CẦU (Rate Limiting chống Brute-force & Spam AI)
// ============================================================================
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

        var retrySeconds = 60;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            retrySeconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
        }

        context.HttpContext.Response.Headers.RetryAfter = retrySeconds.ToString();

        if (context.HttpContext.Request.Headers.Accept.ToString().Contains("application/json") ||
            context.HttpContext.Request.Headers.XRequestedWith == "XMLHttpRequest")
        {
            context.HttpContext.Response.ContentType = "application/json; charset=utf-8";
            await context.HttpContext.Response.WriteAsJsonAsync(new
            {
                error = "Bạn đã gửi quá nhiều yêu cầu trong thời gian ngắn. Vui lòng thử lại sau.",
                retryAfter = retrySeconds
            }, cancellationToken);
        }
    };

    // Giới hạn đăng nhập/đăng ký: tối đa 20 lần / 15 phút theo IP
    options.AddPolicy("auth", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "local",
            _ => new() { PermitLimit = 20, Window = TimeSpan.FromMinutes(15) }));

    // Giới hạn gửi bài AI Coach: tối đa 8 lần / 1 phút theo UserId (không áp dụng cho GET polling)
    options.AddPolicy("coach", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "anonymous",
            _ => new() { PermitLimit = 8, Window = TimeSpan.FromMinutes(1) }));
});

// ============================================================================
// 5. KẾT NỐI CƠ SỞ DỮ LIỆU (SQLite cục bộ, SQL Server hoặc PostgreSQL)
// ============================================================================
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (string.Equals(dbProvider, "SqlServer", StringComparison.OrdinalIgnoreCase))
    {
        options.UseSqlServer(builder.Configuration.GetConnectionString("EnglishFun"));
    }
    else if (isPostgres)
    {
        options.UseNpgsql(normalizedPostgresConn!);
    }
    else
    {
        options.UseSqlite("Data Source=" + Path.Combine(dataDirectory, "demo.db"));
    }
});

// ============================================================================
// 6. MIDDLEWARE PIPELINE & KHỞI TẠO DỮ LIỆU MẪU (SeedData)
// ============================================================================
var app = builder.Build();
var forwardedOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
    ForwardLimit = null
};
forwardedOptions.KnownIPNetworks.Clear();
forwardedOptions.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedOptions);
app.UseExceptionHandler("/Home/Error");

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseWhen(
        context => !context.Request.Path.StartsWithSegments("/health"),
        branch => branch.UseHttpsRedirection());
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapGet("/health", async (AppDbContext db) =>
{
    try
    {
        return await db.Database.CanConnectAsync()
            ? Results.Ok(new { status = "ok" })
            : Results.StatusCode(503);
    }
    catch
    {
        return Results.StatusCode(503);
    }
});

app.MapGet("/health/ready", async (AppDbContext db, IConfiguration config, IWebHostEnvironment env) =>
{
    try
    {
        if (!await db.Database.CanConnectAsync()) return Results.StatusCode(503);
        var baseUrl = config["Ai:BaseUrl"];
        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri)) return Results.StatusCode(503);
            if (!env.IsDevelopment() && uri.Scheme != Uri.UriSchemeHttps) return Results.StatusCode(503);
        }
        return Results.Ok(new { status = "ready" });
    }
    catch
    {
        return Results.StatusCode(503);
    }
});

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (db.Database.IsSqlite())
    {
        await db.Database.EnsureCreatedAsync();
        if (app.Environment.IsDevelopment())
        {
            await SqliteDevelopmentSchemaUpdater.ApplyAsync(db, app.Environment);
        }
    }
    else if (db.Database.IsNpgsql())
    {
        await db.Database.EnsureCreatedAsync();
    }
    else
    {
        var applyMigrations = builder.Configuration.GetValue<bool>("Database:ApplyMigrations", false);
        if (applyMigrations)
        {
            await db.Database.MigrateAsync();
        }
    }

    var isDemoSeed = app.Environment.IsDevelopment()
        && builder.Configuration.GetValue<bool>("Database:Demo")
        && db.Database.IsSqlite();

    await SeedData.InitializeAsync(db, isDemoSeed, builder.Configuration);
}

app.Run();

public partial class Program { }
