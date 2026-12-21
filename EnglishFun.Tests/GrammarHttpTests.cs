using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishFun.Tests;

public class GrammarHttpTests : IDisposable
{
    private readonly TestEnvironmentScope envScope;
    private readonly WebApplicationFactory<Program> factory;
    private readonly HttpClient client;
    private bool disposed;

    public GrammarHttpTests()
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
            try { localClient?.Dispose(); }
            finally
            {
                try { localFactory?.Dispose(); }
                finally { envScope.Dispose(); }
            }
            throw;
        }
    }

    private async Task<string> TokenAsync(HttpClient targetClient, string path = "/")
    {
        var html = await targetClient.GetStringAsync(path);
        var tag = Regex.Matches(html, "<input[^>]*>").Select(m => m.Value).First(t => t.Contains("__RequestVerificationToken"));
        return WebUtility.HtmlDecode(Regex.Match(tag, "value=\"([^\"]+)\"").Groups[1].Value);
    }

    private async Task LoginAsStudentAsync(HttpClient targetClient)
    {
        var token = await TokenAsync(targetClient);
        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["role"] = "Student"
        });
        var response = await targetClient.PostAsync("/Account/Demo", content);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Fact]
    public async Task PracticePageDoesNotLeakAnswersOrExplanationsBeforeSubmit()
    {
        await LoginAsStudentAsync(client);

        Guid topicId;
        List<GrammarQuestion> questions;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var topic = await db.GrammarTopics
                .Include(t => t.Questions)
                .FirstAsync(t => !t.IsArchived && t.Questions.Count > 0);
            topicId = topic.Id;
            questions = topic.Questions.ToList();
        }

        var response = await client.GetAsync($"/Grammar/Practice/{topicId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();

        // Check that prompts and options are displayed
        foreach (var q in questions)
        {
            Assert.Contains(q.Prompt, html);
        }

        // CRITICAL CHECK: Correct answer indicator or explanations MUST NOT appear in practice page HTML
        foreach (var q in questions)
        {
            // The explanation string must NOT be present in practice HTML
            Assert.DoesNotContain(q.Explanation, html);
            // Neither should there be any "is-correct", "correct-answer", or answer leaks
            Assert.DoesNotContain("name=\"Answer\"", html);
            Assert.DoesNotContain($"value=\"{q.Answer}\" class=\"correct\"", html);
        }
    }

    [Fact]
    public async Task ValidSubmitGradesCorrectlySavesSnapshotAndReplayYieldsSameResult()
    {
        await LoginAsStudentAsync(client);

        Guid topicId;
        Guid userId;
        List<GrammarQuestion> questions;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var topic = await db.GrammarTopics
                .Include(t => t.Questions.OrderBy(q => q.Order))
                .FirstAsync(t => !t.IsArchived && t.Questions.Count == 3);
            topicId = topic.Id;
            questions = topic.Questions.ToList();
            userId = (await db.Users.FirstAsync(u => u.Email == "student@demo.local")).Id;
        }

        // Generate practice token with known nonce
        string practiceToken;
        var fixedNonce = "test-grammar-nonce-12345";
        using (var scope = factory.Services.CreateScope())
        {
            var dataProtection = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
            var protector = dataProtection.CreateProtector("EnglishFun.GrammarToken.v1");
            var payload = new GrammarTokenPayload
            {
                UserId = userId,
                TopicId = topicId,
                Nonce = fixedNonce,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddHours(1)
            };
            practiceToken = protector.Protect(JsonSerializer.Serialize(payload));
        }

        var csrf = await TokenAsync(client, $"/Grammar/Topic/{topicId}");

        // Build answers: 2 correct, 1 incorrect
        var formFields = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf,
            ["Token"] = practiceToken,
            [$"Answers[{questions[0].Id}]"] = questions[0].Answer, // Correct
            [$"Answers[{questions[1].Id}]"] = questions[1].Answer, // Correct
            [$"Answers[{questions[2].Id}]"] = "deliberately-wrong-choice" // Incorrect
        };

        // 1. Submit first time
        var submit1 = await client.PostAsync("/Grammar/Submit", new FormUrlEncodedContent(formFields));
        Assert.Equal(HttpStatusCode.Redirect, submit1.StatusCode);
        var location = submit1.Headers.Location!.ToString();
        Assert.Contains("/Grammar/Result/", location);

        var attemptIdMatch = Regex.Match(location, @"/Grammar/Result/([a-f0-9\-]+)", RegexOptions.IgnoreCase);
        Assert.True(attemptIdMatch.Success);
        var attemptId = Guid.Parse(attemptIdMatch.Groups[1].Value);

        // Verify attempt in database
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var attempt = await db.GrammarAttempts.SingleAsync(a => a.Id == attemptId);
            Assert.Equal(2, attempt.Score);
            Assert.Equal(3, attempt.Total);
            Assert.Equal(67, attempt.Percentage);
            Assert.Equal(fixedNonce, attempt.Nonce);
            Assert.Equal(userId, attempt.UserId);
        }

        // 2. Replay with identical token and nonce -> must redirect to the EXACT SAME result snapshot
        csrf = await TokenAsync(client, $"/Grammar/Topic/{topicId}");
        formFields["__RequestVerificationToken"] = csrf;
        var submit2 = await client.PostAsync("/Grammar/Submit", new FormUrlEncodedContent(formFields));
        Assert.Equal(HttpStatusCode.Redirect, submit2.StatusCode);
        Assert.Equal(location, submit2.Headers.Location!.ToString());

        // Verify total attempt count did NOT increase
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var count = await db.GrammarAttempts.CountAsync(a => a.UserId == userId && a.TopicId == topicId && a.Nonce == fixedNonce);
            Assert.Equal(1, count);
        }

        // 3. Result page renders with score, answers and disclaimer
        var resultPage = await client.GetAsync(location);
        Assert.Equal(HttpStatusCode.OK, resultPage.StatusCode);
        var resultHtml = await resultPage.Content.ReadAsStringAsync();

        Assert.Contains("2", resultHtml);
        Assert.Contains("/3", resultHtml);
        Assert.Contains("Giải thích chi tiết", resultHtml);
        Assert.Contains("chứng chỉ", resultHtml); // Disclaimer
    }

    [Fact]
    public async Task SimultaneousSubmitFromTwoContextsReturnsSameAttemptRatherThan500()
    {
        Guid topicId;
        Guid userId;
        Dictionary<Guid, string> answers = new();

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var topic = await db.GrammarTopics
                .Include(t => t.Questions)
                .FirstAsync(t => !t.IsArchived && t.Questions.Count > 0);
            topicId = topic.Id;
            userId = (await db.Users.FirstAsync(u => u.Email == "student@demo.local")).Id;

            foreach (var q in topic.Questions)
            {
                answers[q.Id] = q.Answer;
            }
        }

        string token;
        var nonce = "simultaneous-race-" + Guid.NewGuid().ToString("N");
        using (var scope = factory.Services.CreateScope())
        {
            var dataProtection = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
            var protector = dataProtection.CreateProtector("EnglishFun.GrammarToken.v1");
            token = protector.Protect(JsonSerializer.Serialize(new GrammarTokenPayload
            {
                UserId = userId,
                TopicId = topicId,
                Nonce = nonce,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddHours(1)
            }));
        }

        using var scope1 = factory.Services.CreateScope();
        using var scope2 = factory.Services.CreateScope();

        var svc1 = scope1.ServiceProvider.GetRequiredService<GrammarService>();
        var svc2 = scope2.ServiceProvider.GetRequiredService<GrammarService>();

        // Concurrently submit from two separate DbContext instances
        var task1 = svc1.SubmitPracticeAsync(userId, token, answers, DateTime.UtcNow);
        var task2 = svc2.SubmitPracticeAsync(userId, token, answers, DateTime.UtcNow);

        var (res1, res2) = (await task1, await task2);

        // Both must succeed and return the EXACT SAME attempt ID without throwing 500
        Assert.Null(res1.ErrorMessage);
        Assert.Null(res2.ErrorMessage);
        Assert.NotNull(res1.AttemptId);
        Assert.NotNull(res2.AttemptId);
        Assert.Equal(res1.AttemptId, res2.AttemptId);

        // Verify strictly 1 row in database for this nonce
        using (var checkScope = factory.Services.CreateScope())
        {
            var db = checkScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var count = await db.GrammarAttempts.CountAsync(a => a.UserId == userId && a.TopicId == topicId && a.Nonce == nonce);
            Assert.Equal(1, count);
        }
    }

    [Fact]
    public async Task ReplayAfterTokenExpiryReturnsPriorResultAndDisallowsNewAttempt()
    {
        Guid topicId;
        Guid userId;
        Dictionary<Guid, string> answers = new();

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var topic = await db.GrammarTopics
                .Include(t => t.Questions)
                .FirstAsync(t => !t.IsArchived && t.Questions.Count > 0);
            topicId = topic.Id;
            userId = (await db.Users.FirstAsync(u => u.Email == "student@demo.local")).Id;

            foreach (var q in topic.Questions)
            {
                answers[q.Id] = q.Answer;
            }
        }

        var dataProtection = factory.Services.GetRequiredService<IDataProtectionProvider>();
        var protector = dataProtection.CreateProtector("EnglishFun.GrammarToken.v1");

        var validNonce = "replay-after-expiry-nonce";
        var tokenWithExpiryAt10 = protector.Protect(JsonSerializer.Serialize(new GrammarTokenPayload
        {
            UserId = userId,
            TopicId = topicId,
            Nonce = validNonce,
            CreatedAt = new DateTime(2026, 11, 7, 9, 0, 0, DateTimeKind.Utc),
            ExpiresAt = new DateTime(2026, 11, 7, 10, 0, 0, DateTimeKind.Utc)
        }));

        using var replayScope = factory.Services.CreateScope();
        var grammarSvc = replayScope.ServiceProvider.GetRequiredService<GrammarService>();

        // 1. First submission occurs at 09:30 (valid) -> success
        var (attemptId, err1) = await grammarSvc.SubmitPracticeAsync(
            userId,
            tokenWithExpiryAt10,
            answers,
            new DateTime(2026, 11, 7, 9, 30, 0, DateTimeKind.Utc)
        );
        Assert.Null(err1);
        Assert.NotNull(attemptId);

        // 2. Replay submission occurs at 10:30 (AFTER token expiry) -> must return prior result
        var (replayedId, err2) = await grammarSvc.SubmitPracticeAsync(
            userId,
            tokenWithExpiryAt10,
            answers,
            new DateTime(2026, 11, 7, 10, 30, 0, DateTimeKind.Utc)
        );
        Assert.Null(err2);
        Assert.Equal(attemptId, replayedId);

        // 3. New attempt with an already-expired token and fresh nonce -> must be rejected
        var expiredTokenNewNonce = protector.Protect(JsonSerializer.Serialize(new GrammarTokenPayload
        {
            UserId = userId,
            TopicId = topicId,
            Nonce = "fresh-nonce-never-attempted",
            CreatedAt = new DateTime(2026, 11, 7, 9, 0, 0, DateTimeKind.Utc),
            ExpiresAt = new DateTime(2026, 11, 7, 10, 0, 0, DateTimeKind.Utc)
        }));

        var (failedAttemptId, err3) = await grammarSvc.SubmitPracticeAsync(
            userId,
            expiredTokenNewNonce,
            answers,
            new DateTime(2026, 11, 7, 10, 30, 0, DateTimeKind.Utc)
        );
        Assert.NotNull(err3);
        Assert.Null(failedAttemptId);
        Assert.Contains("hết hạn", err3);
    }

    [Fact]
    public async Task SnapshotResultRemainsStableAfterContentEdits()
    {
        Guid topicId;
        Guid userId;
        Guid questionId;
        string originalExplanation;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var topic = await db.GrammarTopics
                .Include(t => t.Questions)
                .FirstAsync(t => !t.IsArchived && t.Questions.Count > 0);
            topicId = topic.Id;
            userId = (await db.Users.FirstAsync(u => u.Email == "student@demo.local")).Id;

            var q = topic.Questions.First();
            questionId = q.Id;
            originalExplanation = q.Explanation;
        }

        var dataProtection = factory.Services.GetRequiredService<IDataProtectionProvider>();
        var protector = dataProtection.CreateProtector("EnglishFun.GrammarToken.v1");
        var token = protector.Protect(JsonSerializer.Serialize(new GrammarTokenPayload
        {
            UserId = userId,
            TopicId = topicId,
            Nonce = Guid.NewGuid().ToString("N"),
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddHours(1)
        }));

        Guid attemptId;
        using (var scope = factory.Services.CreateScope())
        {
            var svc = scope.ServiceProvider.GetRequiredService<GrammarService>();
            var (id, err) = await svc.SubmitPracticeAsync(userId, token, new Dictionary<Guid, string> { [questionId] = "any" }, DateTime.UtcNow);
            Assert.Null(err);
            attemptId = id!.Value;
        }

        // Edit question content in database afterwards
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var q = await db.GrammarQuestions.FindAsync(questionId);
            q!.Explanation = "MODIFIED EXPLANATION AFTER SUBMISSION";
            q.Prompt = "MODIFIED PROMPT AFTER SUBMISSION";
            await db.SaveChangesAsync();
        }

        // Read result -> must still return the original snapshot explanation, NOT modified
        using (var scope = factory.Services.CreateScope())
        {
            var svc = scope.ServiceProvider.GetRequiredService<GrammarService>();
            var (result, forbidden) = await svc.GetResultAsync(attemptId, userId);
            Assert.False(forbidden);
            Assert.NotNull(result);

            var item = result.Details.First(d => d.QuestionId == questionId);
            Assert.Equal(originalExplanation, item.Explanation);
            Assert.DoesNotContain("MODIFIED", item.Explanation);
        }
    }

    [Fact]
    public async Task ResultPageAndSubmissionEnforceOwnership()
    {
        // 1. Create an attempt owned by User A in database
        Guid attemptOwnedByUserA;
        var userAId = Guid.NewGuid();
        Guid topicId;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            topicId = await db.GrammarTopics.Select(t => t.Id).FirstAsync();

            var userA = new AppUser
            {
                Id = userAId,
                Name = "User A",
                Email = "user.a." + Guid.NewGuid().ToString("N") + "@test.local",
                Role = "Student"
            };
            db.Users.Add(userA);

            var attempt = new GrammarAttempt
            {
                Id = Guid.NewGuid(),
                UserId = userAId,
                TopicId = topicId,
                Nonce = Guid.NewGuid().ToString("N"),
                Score = 3,
                Total = 3,
                Percentage = 100,
                AnswersJson = "[]",
                CreatedAt = DateTime.UtcNow
            };
            db.GrammarAttempts.Add(attempt);
            await db.SaveChangesAsync();
            attemptOwnedByUserA = attempt.Id;
        }

        // 2. Log in as Student (student@demo.local != userA)
        await LoginAsStudentAsync(client);

        // 3. Student tries to access User A's result page -> Redirects to /Account/Denied, which returns 403 Forbidden
        var resultAccess = await client.GetAsync($"/Grammar/Result/{attemptOwnedByUserA}");
        Assert.Equal(HttpStatusCode.Redirect, resultAccess.StatusCode);
        Assert.Contains("/Account/Denied", resultAccess.Headers.Location!.ToString());

        var resultDenied = await client.GetAsync("/Account/Denied");
        Assert.Equal(HttpStatusCode.Forbidden, resultDenied.StatusCode);

        // 4. Student tries to submit a token generated for User A -> Redirects to /Account/Denied, which returns 403 Forbidden
        string tokenForUserA;
        using (var scope = factory.Services.CreateScope())
        {
            var dataProtection = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
            var protector = dataProtection.CreateProtector("EnglishFun.GrammarToken.v1");
            var payload = new GrammarTokenPayload
            {
                UserId = userAId, // User A!
                TopicId = topicId,
                Nonce = Guid.NewGuid().ToString("N"),
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddHours(1)
            };
            tokenForUserA = protector.Protect(JsonSerializer.Serialize(payload));
        }

        var csrf = await TokenAsync(client, "/Grammar");
        var crossSubmit = await client.PostAsync("/Grammar/Submit", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf,
            ["Token"] = tokenForUserA
        }));

        Assert.Equal(HttpStatusCode.Redirect, crossSubmit.StatusCode);
        Assert.Contains("/Account/Denied", crossSubmit.Headers.Location!.ToString());

        var submitDenied = await client.GetAsync("/Account/Denied");
        Assert.Equal(HttpStatusCode.Forbidden, submitDenied.StatusCode);

        // Assert protected owner's data remains unchanged
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var count = await db.GrammarAttempts.CountAsync(a => a.UserId == userAId);
            Assert.Equal(1, count);
            var original = await db.GrammarAttempts.SingleAsync(a => a.Id == attemptOwnedByUserA);
            Assert.Equal(3, original.Score);
        }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;

        try
        {
            try { client?.Dispose(); }
            finally { factory?.Dispose(); }
        }
        finally { envScope.Dispose(); }
    }
}
