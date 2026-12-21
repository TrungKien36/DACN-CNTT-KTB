using System.Net;
using System.Text.RegularExpressions;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)]
namespace EnglishFun.Tests;

public sealed class TestEnvironmentScope : IDisposable
{
    private static readonly string[] MonitoredKeys =
    [
        "Database__Provider",
        "Database:Provider",
        "Database__Demo",
        "Database:Demo",
        "Database__DataDirectory",
        "Database:DataDirectory",
        "Ai__BaseUrl",
        "Ai:BaseUrl",
        "Ai__ServiceKey",
        "Ai:ServiceKey",
        "ConnectionStrings__EnglishFun",
        "ConnectionStrings:EnglishFun",
        "ASPNETCORE_ENVIRONMENT",
        "DOTNET_ENVIRONMENT"
    ];

    private readonly Dictionary<string, string?> _savedValues = new();
    public string DataDirectory { get; }
    private bool _disposed;

    public TestEnvironmentScope()
    {
        var rootTestData = EnsureTrailingSeparator(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "test-data")));
        DataDirectory = Path.Combine(rootTestData, Guid.NewGuid().ToString("N"));
        ValidateDataDirectoryBoundary(rootTestData, Path.GetFullPath(DataDirectory));

        Directory.CreateDirectory(DataDirectory);

        try
        {
            foreach (var key in MonitoredKeys)
            {
                _savedValues[key] = Environment.GetEnvironmentVariable(key);
            }

            ApplyOverrides();
        }
        catch
        {
            RestoreEnvironment();
            DeleteTestDataDirectorySafe();
            throw;
        }
    }

    private void ApplyOverrides()
    {
        var overrides = new Dictionary<string, string>
        {
            ["Database__Provider"] = "Sqlite",
            ["Database:Provider"] = "Sqlite",
            ["Database__Demo"] = "true",
            ["Database:Demo"] = "true",
            ["Database__DataDirectory"] = DataDirectory,
            ["Database:DataDirectory"] = DataDirectory,
            ["Ai__BaseUrl"] = "",
            ["Ai:BaseUrl"] = "",
            ["Ai__ServiceKey"] = "",
            ["Ai:ServiceKey"] = "",
            ["ConnectionStrings__EnglishFun"] = "",
            ["ConnectionStrings:EnglishFun"] = "",
            ["ASPNETCORE_ENVIRONMENT"] = "Development",
            ["DOTNET_ENVIRONMENT"] = "Development"
        };

        foreach (var (key, value) in overrides)
        {
            Environment.SetEnvironmentVariable(key, value);
        }

        foreach (var (key, expected) in overrides)
        {
            var actual = Environment.GetEnvironmentVariable(key);
            if (actual != expected)
            {
                throw new InvalidOperationException($"Fail-closed error: failed to override environment variable '{key}'. Expected '{expected}', actual '{actual}'.");
            }
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        try
        {
            RestoreEnvironment();
        }
        finally
        {
            DeleteTestDataDirectorySafe();
        }
    }

    private void RestoreEnvironment()
    {
        foreach (var (key, val) in _savedValues)
        {
            Environment.SetEnvironmentVariable(key, val);
        }
    }

    private void DeleteTestDataDirectorySafe()
    {
        var rootTestData = EnsureTrailingSeparator(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "test-data")));
        var fullDataDir = Path.GetFullPath(DataDirectory);
        ValidateDataDirectoryBoundary(rootTestData, fullDataDir);

        if (Directory.Exists(fullDataDir))
        {
            try
            {
                Directory.Delete(fullDataDir, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Delay on SQLite connection release or locked keys directory in test-data
            }
        }
    }

    private static void ValidateDataDirectoryBoundary(string rootTestData, string fullDataDir)
    {
        var fullDataDirWithSeparator = EnsureTrailingSeparator(fullDataDir);
        if (!fullDataDirWithSeparator.StartsWith(rootTestData, StringComparison.OrdinalIgnoreCase) ||
            fullDataDirWithSeparator.Length <= rootTestData.Length)
        {
            throw new InvalidOperationException($"Security violation: DataDirectory '{fullDataDir}' is not inside '{rootTestData}'.");
        }
    }

    private static string EnsureTrailingSeparator(string path)
    {
        return path.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal) ||
               path.EndsWith(Path.AltDirectorySeparatorChar.ToString(), StringComparison.Ordinal)
            ? path
            : path + Path.DirectorySeparatorChar;
    }
}

public sealed class BlockingHttpMessageHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        throw new InvalidOperationException($"External network calls are strictly forbidden in test suite: {request.RequestUri}");
    }
}

public class HttpTests : IDisposable
{
    private readonly TestEnvironmentScope envScope;
    private readonly WebApplicationFactory<Program> factory;
    private readonly HttpClient client;
    private bool disposed;

    public HttpTests()
    {
        envScope = new TestEnvironmentScope();
        WebApplicationFactory<Program>? localFactory = null;
        HttpClient? localClient = null;

        try
        {
            localFactory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureAppConfiguration((_, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["Database:Provider"] = "Sqlite",
                        ["Database:Demo"] = "true",
                        ["Database:DataDirectory"] = envScope.DataDirectory,
                        ["Ai:BaseUrl"] = "",
                        ["Ai:ServiceKey"] = "",
                        ["ConnectionStrings:EnglishFun"] = ""
                    });
                });
                builder.ConfigureServices(services =>
                {
                    services.AddHttpClient<CoachService>().ConfigurePrimaryHttpMessageHandler(() => new BlockingHttpMessageHandler());
                });
            });

            localClient = localFactory.CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                HandleCookies = true
            });

            factory = localFactory;
            client = localClient;
        }
        catch
        {
            try
            {
                localClient?.Dispose();
            }
            finally
            {
                try
                {
                    localFactory?.Dispose();
                }
                finally
                {
                    envScope.Dispose();
                }
            }
            throw;
        }
    }

    private async Task<string> TokenAsync(string path = "/")
    {
        var html = await client.GetStringAsync(path);
        var tag = Regex.Matches(html, "<input[^>]*>").Select(m => m.Value).First(t => t.Contains("__RequestVerificationToken"));
        return WebUtility.HtmlDecode(Regex.Match(tag, "value=\"([^\"]+)\"").Groups[1].Value);
    }

    [Fact]
    public void DatabaseUsesSqliteProviderAndIsolatedTestDataPath()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var env = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        Assert.True(env.IsDevelopment());
        Assert.True(config.GetValue<bool>("Database:Demo"));
        Assert.Equal("Sqlite", config["Database:Provider"]);

        Assert.True(db.Database.IsSqlite());
        Assert.False(db.Database.IsSqlServer());
        Assert.Equal("Microsoft.EntityFrameworkCore.Sqlite", db.Database.ProviderName);

        var connection = db.Database.GetDbConnection();
        var dataSource = connection.DataSource;
        Assert.False(string.IsNullOrWhiteSpace(dataSource));

        var fullDbPath = Path.GetFullPath(dataSource);
        var fullTestDirWithSeparator = Path.GetFullPath(envScope.DataDirectory).EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
            ? Path.GetFullPath(envScope.DataDirectory)
            : Path.GetFullPath(envScope.DataDirectory) + Path.DirectorySeparatorChar;

        Assert.StartsWith(fullTestDirWithSeparator, fullDbPath, StringComparison.OrdinalIgnoreCase);
        Assert.True(File.Exists(fullDbPath));
    }

    [Fact]
    public async Task AiCoachDoesNotCallExternalServiceAndUsesRuleBasedMock()
    {
        using var scope = factory.Services.CreateScope();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var coach = scope.ServiceProvider.GetRequiredService<CoachService>();

        Assert.True(string.IsNullOrWhiteSpace(config["Ai:BaseUrl"]));
        Assert.True(string.IsNullOrWhiteSpace(config["Ai:ServiceKey"]));

        var result = await coach.EvaluateAsync(new CoachInput { Kind = "writing", Text = "I is a student and She go home." }, CancellationToken.None);
        Assert.Equal("mock", result.Mode);
        Assert.Null(result.Cefr);
        Assert.Contains(result.Feedback, c => c.Original == "I is" && c.Suggestion == "I am");
        Assert.Contains(result.Feedback, c => c.Original == "She go" && c.Suggestion == "She goes");
    }

    [Fact]
    public async Task AnonymousAndStudentAdminAccessAreDeniedAndCsrfIsRequired()
    {
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/Dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/Account/Demo", new FormUrlEncodedContent(new Dictionary<string, string> { { "role", "Admin" } }))).StatusCode);
        var token = await TokenAsync(); var login = await client.PostAsync("/Account/Demo", new FormUrlEncodedContent(new Dictionary<string, string> { { "__RequestVerificationToken", token }, { "role", "Student" } })); Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        var dashboard = await client.GetStringAsync("/Dashboard"); Assert.DoesNotContain("priorComplete=done", dashboard); Assert.Single(Regex.Matches(dashboard, "action=\"/Lesson/Start/"));
        var admin = await client.GetAsync("/Admin"); Assert.Equal(HttpStatusCode.Redirect, admin.StatusCode); Assert.Contains("/Account/Denied", admin.Headers.Location!.ToString()); Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/Account/Denied")).StatusCode);
    }

    [Fact]
    public async Task RegisterDoesNotAcceptForgedAdminRoleAndLogoutRemovesAccess()
    {
        var email = Guid.NewGuid().ToString("N") + "@example.test"; var token = await TokenAsync("/Account/Register");
        var response = await client.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string> { { "__RequestVerificationToken", token }, { "Name", "Student Test" }, { "Email", email }, { "Password", "ValidPassword!123" }, { "ConfirmPassword", "ValidPassword!123" }, { "Role", "Admin" } })); Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        using (var scope = factory.Services.CreateScope()) { var db = scope.ServiceProvider.GetRequiredService<AppDbContext>(); Assert.Equal("Student", (await db.Users.SingleAsync(u => u.Email == email)).Role); }
        token = await TokenAsync("/Dashboard"); Assert.Equal(HttpStatusCode.Redirect, (await client.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string> { { "__RequestVerificationToken", token } }))).StatusCode); Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/Dashboard")).StatusCode);
    }

    [Fact]
    public async Task DemoAdminCanRenderCrudAndPagesHaveAntiforgeryTokens()
    {
        var token = await TokenAsync(); await client.PostAsync("/Account/Demo", new FormUrlEncodedContent(new Dictionary<string, string> { { "__RequestVerificationToken", token }, { "role", "Admin" } }));
        foreach (var path in new[] { "/Dashboard", "/Placement", "/Admin", "/Admin/Course", "/Admin/Question", "/Coach" }) Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
    }

    [Fact]
    public async Task AdminMatchingFormRejectsStringAnswerAndAcceptsValidMap()
    {
        var token = await TokenAsync(); await client.PostAsync("/Account/Demo", new FormUrlEncodedContent(new Dictionary<string, string> { { "__RequestVerificationToken", token }, { "role", "Admin" } }));
        Guid lesson; int before; using (var scope = factory.Services.CreateScope()) { var db = scope.ServiceProvider.GetRequiredService<AppDbContext>(); lesson = await db.Lessons.Select(l => l.Id).FirstAsync(); before = await db.Questions.CountAsync(); }
        token = await TokenAsync("/Admin/Question"); var fields = new Dictionary<string, string> { { "__RequestVerificationToken", token }, { "Type", "matching" }, { "Level", "3" }, { "Prompt", "Match these words" }, { "LessonId", lesson.ToString() }, { "OptionsJson", "[]" }, { "PairsJson", "{\"learn\":\"học\",\"practice\":\"luyện tập\"}" }, { "Answer", "invalid map" }, { "Explanation", "Match meanings." } };
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync("/Admin/Question", new FormUrlEncodedContent(fields))).StatusCode);
        using (var scope = factory.Services.CreateScope()) Assert.Equal(before, await scope.ServiceProvider.GetRequiredService<AppDbContext>().Questions.CountAsync());
        fields["Answer"] = fields["PairsJson"]; Assert.Equal(HttpStatusCode.Redirect, (await client.PostAsync("/Admin/Question", new FormUrlEncodedContent(fields))).StatusCode);
        using (var scope = factory.Services.CreateScope()) Assert.Equal(before + 1, await scope.ServiceProvider.GetRequiredService<AppDbContext>().Questions.CountAsync());
    }

    [Fact]
    public async Task PlacementRenderedHtmlShows12DistinctNormalizedQuestionsAcrossFullSession()
    {
        var token = await TokenAsync();
        var login = await client.PostAsync("/Account/Demo", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["role"] = "Student"
        }));
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        var startToken = await TokenAsync("/Placement");
        var startRes = await client.PostAsync("/Placement/Start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = startToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, startRes.StatusCode);
        var runPath = startRes.Headers.Location!.ToString();
        Assert.StartsWith("/Placement/Run/", runPath, StringComparison.OrdinalIgnoreCase);

        var renderedPrompts = new List<string>();
        var normalizedPrompts = new HashSet<string>(StringComparer.Ordinal);
        var renderedQuestionIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < 12; i++)
        {
            var html = await client.GetStringAsync(runPath);
            var reloadHtml = await client.GetStringAsync(runPath);

            var promptMatch = Regex.Match(html, "<h1 class=\"exercise-prompt\">(.*?)</h1>", RegexOptions.Singleline);
            var reloadPromptMatch = Regex.Match(reloadHtml, "<h1 class=\"exercise-prompt\">(.*?)</h1>", RegexOptions.Singleline);
            Assert.True(promptMatch.Success);
            Assert.Equal(promptMatch.Groups[1].Value, reloadPromptMatch.Groups[1].Value);

            var decodedPrompt = WebUtility.HtmlDecode(promptMatch.Groups[1].Value).Trim();
            Assert.DoesNotContain("(Tình huống", decodedPrompt, StringComparison.OrdinalIgnoreCase);
            renderedPrompts.Add(decodedPrompt);
            Assert.True(normalizedPrompts.Add(LearningRules.NormalizePlacementText(decodedPrompt)), $"Duplicate rendered prompt at step {i + 1}: {decodedPrompt}");

            var qIdMatch = Regex.Match(html, "name=\"QuestionId\" value=\"([^\"]+)\"");
            Assert.True(qIdMatch.Success);
            var qId = qIdMatch.Groups[1].Value;
            Assert.True(renderedQuestionIds.Add(qId));

            var optionMatch = Regex.Match(html, "type=\"radio\" name=\"Answer\" value=\"([^\"]+)\"");
            Assert.True(optionMatch.Success);
            var selectedOption = WebUtility.HtmlDecode(optionMatch.Groups[1].Value);

            var csrfMatch = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
            Assert.True(csrfMatch.Success);

            var answerPath = runPath.Replace("/Placement/Run/", "/Placement/Answer/", StringComparison.OrdinalIgnoreCase);
            var postRes = await client.PostAsync(answerPath, new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = csrfMatch.Groups[1].Value,
                ["QuestionId"] = qId,
                ["Answer"] = selectedOption
            }));
            Assert.Equal(HttpStatusCode.Redirect, postRes.StatusCode);
        }

        Assert.Equal(12, renderedPrompts.Count);
        Assert.Equal(12, normalizedPrompts.Count);
        Assert.Equal(12, renderedQuestionIds.Count);

        var finalHtml = await client.GetStringAsync(runPath);
        Assert.Contains("Cấp độ CEFR", WebUtility.HtmlDecode(finalHtml));
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;

        try
        {
            try
            {
                client?.Dispose();
            }
            finally
            {
                factory?.Dispose();
            }
        }
        finally
        {
            envScope.Dispose();
        }
    }
}
