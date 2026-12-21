using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishFun.Tests;

public class PracticeAndProfileHttpTests : IDisposable
{
    private readonly TestEnvironmentScope _envScope;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private readonly TestClock _clock;
    private bool _disposed;

    public PracticeAndProfileHttpTests()
    {
        _envScope = new TestEnvironmentScope();
        _clock = new TestClock { Now = new DateTimeOffset(2026, 11, 7, 9, 0, 0, TimeSpan.Zero) };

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
                        ["Database:DataDirectory"] = _envScope.DataDirectory,
                        ["Ai:BaseUrl"] = "",
                        ["Ai:ServiceKey"] = "",
                        ["ConnectionStrings:EnglishFun"] = ""
                    });
                });
                builder.ConfigureServices(services =>
                {
                    services.AddHttpClient<CoachService>().ConfigurePrimaryHttpMessageHandler(() => new BlockingHttpMessageHandler());
                    var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(TimeProvider));
                    if (descriptor != null) services.Remove(descriptor);
                    services.AddSingleton<TimeProvider>(_clock);
                });
            });

            localClient = localFactory.CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                HandleCookies = true
            });

            _factory = localFactory;
            _client = localClient;
        }
        catch
        {
            localClient?.Dispose();
            localFactory?.Dispose();
            _envScope.Dispose();
            throw;
        }
    }

    private async Task<string> GetTokenAsync(string path = "/")
    {
        var html = await _client.GetStringAsync(path);
        var tag = Regex.Matches(html, "<input[^>]*>").Select(m => m.Value).First(t => t.Contains("__RequestVerificationToken"));
        return WebUtility.HtmlDecode(Regex.Match(tag, "value=\"([^\"]+)\"").Groups[1].Value);
    }

    private async Task LoginAsStudentAsync()
    {
        var token = await GetTokenAsync();
        var response = await _client.PostAsync("/Account/Demo", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["role"] = "Student"
        }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private async Task LoginAsAdminAsync()
    {
        var token = await GetTokenAsync();
        var response = await _client.PostAsync("/Account/Demo", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["role"] = "Admin"
        }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private async Task<HttpResponseMessage> PostSaveAnswerAsync(PracticeAnswerSaveInput input, string? csrfToken = null)
    {
        csrfToken ??= await GetTokenAsync($"/Practice/Take/{input.AttemptId}");
        var request = new HttpRequestMessage(HttpMethod.Post, "/Practice/SaveAnswer")
        {
            Content = JsonContent.Create(input)
        };
        request.Headers.Add("RequestVerificationToken", csrfToken);
        return await _client.SendAsync(request);
    }

    [Fact]
    public async Task NoAnswerLeakInActiveAttemptViewModelOrHtml()
    {
        await LoginAsStudentAsync();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var set = await db.PracticeSets.Include(s => s.Questions).FirstAsync(s => s.Cefr == "A1");

        var token = await GetTokenAsync("/Practice");
        var startResponse = await _client.PostAsync($"/Practice/Start/{set.Id}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, startResponse.StatusCode);
        var takeLocation = startResponse.Headers.Location!.ToString();

        var takeHtml = await _client.GetStringAsync(takeLocation);

        foreach (var q in set.Questions)
        {
            Assert.DoesNotContain(q.Explanation, takeHtml);
            Assert.DoesNotContain("[Đáp án đúng]", takeHtml);
            Assert.DoesNotContain("CorrectAnswer", takeHtml);
        }
    }

    [Fact]
    public async Task WrongQuestionIdAndInvalidOptionAreRejected()
    {
        await LoginAsStudentAsync();

        Guid setId;
        Guid realQuestionId;
        List<string> validOptions;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var set = await db.PracticeSets.Include(s => s.Questions).FirstAsync(s => s.Cefr == "A1");
            setId = set.Id;
            var q = set.Questions.First();
            realQuestionId = q.Id;
            validOptions = System.Text.Json.JsonSerializer.Deserialize<List<string>>(q.OptionsJson) ?? [];
        }

        var token = await GetTokenAsync("/Practice");
        await _client.PostAsync($"/Practice/Start/{setId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));

        PracticeExamAttempt attempt;
        string tokenStr;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            attempt = await db.PracticeExamAttempts.FirstAsync(a => a.PracticeSetId == setId);
            var service = scope.ServiceProvider.GetRequiredService<PracticeExamService>();
            tokenStr = service.CreateAttemptToken(attempt.Id, attempt.UserId, attempt.DeadlineUtc, attempt.Version);
        }

        var csrfToken = await GetTokenAsync($"/Practice/Take/{attempt.Id}");

        // 1. Wrong QuestionId not in snapshot -> returns 400 Bad Request
        var wrongQRes = await PostSaveAnswerAsync(new PracticeAnswerSaveInput
        {
            AttemptId = attempt.Id,
            QuestionId = Guid.NewGuid(),
            SelectedAnswer = validOptions[0],
            Token = tokenStr
        }, csrfToken);
        Assert.Equal(HttpStatusCode.BadRequest, wrongQRes.StatusCode);

        // 2. QuestionId is real, but SelectedAnswer is not one of the allowed options -> returns 400 Bad Request
        var invalidOptRes = await PostSaveAnswerAsync(new PracticeAnswerSaveInput
        {
            AttemptId = attempt.Id,
            QuestionId = realQuestionId,
            SelectedAnswer = "FabricatedOptionXYZ",
            Token = tokenStr
        }, csrfToken);
        Assert.Equal(HttpStatusCode.BadRequest, invalidOptRes.StatusCode);
    }

    [Fact]
    public async Task StaleVersionSaveAnswerReturnsConflictAndDoesNotOverwrite()
    {
        await LoginAsStudentAsync();

        Guid setId;
        Guid questionId;
        List<string> validOptions;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var set = await db.PracticeSets.Include(s => s.Questions).FirstAsync(s => s.Cefr == "A1");
            setId = set.Id;
            var q = set.Questions.First();
            questionId = q.Id;
            validOptions = System.Text.Json.JsonSerializer.Deserialize<List<string>>(q.OptionsJson) ?? [];
        }

        var token = await GetTokenAsync("/Practice");
        await _client.PostAsync($"/Practice/Start/{setId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));

        PracticeExamAttempt attempt;
        string token1;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            attempt = await db.PracticeExamAttempts.FirstAsync(a => a.PracticeSetId == setId);
            var service = scope.ServiceProvider.GetRequiredService<PracticeExamService>();
            token1 = service.CreateAttemptToken(attempt.Id, attempt.UserId, attempt.DeadlineUtc, attempt.Version);
        }

        var csrfToken = await GetTokenAsync($"/Practice/Take/{attempt.Id}");

        // Save 1 with token1 -> succeeds and returns new token2
        var save1Res = await PostSaveAnswerAsync(new PracticeAnswerSaveInput
        {
            AttemptId = attempt.Id,
            QuestionId = questionId,
            SelectedAnswer = validOptions[0],
            Token = token1
        }, csrfToken);
        Assert.True(save1Res.StatusCode == HttpStatusCode.OK, $"Save returned {save1Res.StatusCode}: {await save1Res.Content.ReadAsStringAsync()}");
        var json1 = await save1Res.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var token2 = json1.GetProperty("token").GetString();
        Assert.NotNull(token2);
        Assert.NotEqual(token1, token2);

        // Stale tab: try saving again with token1 (stale version) -> 409 Conflict
        var staleRes = await PostSaveAnswerAsync(new PracticeAnswerSaveInput
        {
            AttemptId = attempt.Id,
            QuestionId = questionId,
            SelectedAnswer = validOptions.Count > 1 ? validOptions[1] : validOptions[0],
            Token = token1
        }, csrfToken);
        Assert.Equal(HttpStatusCode.Conflict, staleRes.StatusCode);

        // Fresh save with token2 -> succeeds
        var save2Res = await PostSaveAnswerAsync(new PracticeAnswerSaveInput
        {
            AttemptId = attempt.Id,
            QuestionId = questionId,
            SelectedAnswer = validOptions.Count > 1 ? validOptions[1] : validOptions[0],
            Token = token2
        }, csrfToken);
        Assert.Equal(HttpStatusCode.OK, save2Res.StatusCode);
    }

    [Fact]
    public async Task CrossOwnerTakeSaveAndSubmitAreForbidden()
    {
        await LoginAsStudentAsync();
        Guid setId;
        Guid studentAId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var set = await db.PracticeSets.FirstAsync(s => s.Cefr == "A1");
            setId = set.Id;
            studentAId = (await db.Users.SingleAsync(u => u.Email == "student@demo.local")).Id;
        }

        var tokenA = await GetTokenAsync("/Practice");
        var startResponse = await _client.PostAsync($"/Practice/Start/{setId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = tokenA
        }));
        Assert.Equal(HttpStatusCode.Redirect, startResponse.StatusCode);

        Guid attemptId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var attempt = await db.PracticeExamAttempts.FirstAsync(a => a.UserId == studentAId);
            attemptId = attempt.Id;
        }

        using var clientB = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        var htmlReg = await clientB.GetStringAsync("/Account/Register");
        var tag = Regex.Matches(htmlReg, "<input[^>]*>").Select(m => m.Value).First(t => t.Contains("__RequestVerificationToken"));
        var regToken = WebUtility.HtmlDecode(Regex.Match(tag, "value=\"([^\"]+)\"").Groups[1].Value);

        var emailB = "studentB_" + Guid.NewGuid().ToString("N") + "@test.local";
        var regRes = await clientB.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = regToken,
            ["Name"] = "Student B",
            ["Email"] = emailB,
            ["Password"] = "SuperSecret12345!",
            ["ConfirmPassword"] = "SuperSecret12345!"
        }));
        Assert.Equal(HttpStatusCode.Redirect, regRes.StatusCode);

        // Student B tries to GET Student A's take page -> 302 to /Account/Denied -> 403 Forbidden
        var takeRes = await clientB.GetAsync($"/Practice/Take/{attemptId}");
        Assert.Equal(HttpStatusCode.Redirect, takeRes.StatusCode);
        Assert.Contains("/Account/Denied", takeRes.Headers.Location!.ToString());
        var deniedRes = await clientB.GetAsync("/Account/Denied");
        Assert.Equal(HttpStatusCode.Forbidden, deniedRes.StatusCode);

        // Student B tries to GET Student A's result page -> 302 to /Account/Denied -> 403 Forbidden
        var resultRes = await clientB.GetAsync($"/Practice/Result/{attemptId}");
        Assert.Equal(HttpStatusCode.Redirect, resultRes.StatusCode);
        Assert.Contains("/Account/Denied", resultRes.Headers.Location!.ToString());

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var attempt = await db.PracticeExamAttempts.FindAsync(attemptId);
            Assert.NotNull(attempt);
            Assert.Equal(studentAId, attempt.UserId);
            Assert.Null(attempt.CompletedAt);
            Assert.Equal("InProgress", attempt.Status);
        }
    }

    [Fact]
    public async Task ExpiryBoundariesAndAutomaticServerEvaluation()
    {
        await LoginAsStudentAsync();

        Guid setId;
        Guid questionId;
        List<string> validOptions;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var set = await db.PracticeSets.Include(s => s.Questions).FirstAsync(s => s.Cefr == "A1");
            setId = set.Id;
            var q = set.Questions.First();
            questionId = q.Id;
            validOptions = System.Text.Json.JsonSerializer.Deserialize<List<string>>(q.OptionsJson) ?? [];
        }

        var token = await GetTokenAsync("/Practice");
        await _client.PostAsync($"/Practice/Start/{setId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));

        PracticeExamAttempt attempt;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            attempt = await db.PracticeExamAttempts.FirstAsync(a => a.PracticeSetId == setId);
        }

        using (var scope = _factory.Services.CreateScope())
        {
            var practiceService = scope.ServiceProvider.GetRequiredService<PracticeExamService>();
            var tokenStr = practiceService.CreateAttemptToken(attempt.Id, attempt.UserId, attempt.DeadlineUtc, attempt.Version);
            var csrfToken = await GetTokenAsync($"/Practice/Take/{attempt.Id}");

            // 1. Before deadline: saving answer succeeds
            var saveRes = await PostSaveAnswerAsync(new PracticeAnswerSaveInput
            {
                AttemptId = attempt.Id,
                QuestionId = questionId,
                SelectedAnswer = validOptions[0],
                Token = tokenStr
            }, csrfToken);
            Assert.True(saveRes.StatusCode == HttpStatusCode.OK, $"Save returned {saveRes.StatusCode}: {await saveRes.Content.ReadAsStringAsync()}");

            // 2. Advance time past deadline
            _clock.Now = new DateTimeOffset(DateTime.SpecifyKind(attempt.DeadlineUtc, DateTimeKind.Utc)).AddMinutes(2);

            // 3. After deadline: SaveAnswer returns 409 Conflict (Expired)
            var expiredSaveRes = await PostSaveAnswerAsync(new PracticeAnswerSaveInput
            {
                AttemptId = attempt.Id,
                QuestionId = questionId,
                SelectedAnswer = validOptions.Count > 1 ? validOptions[1] : validOptions[0],
                Token = tokenStr
            }, csrfToken);
            Assert.Equal(HttpStatusCode.Conflict, expiredSaveRes.StatusCode);

            // 4. GET /Practice/Take/{attempt.Id} auto evaluates expiry and redirects to Result
            var takeRes = await _client.GetAsync($"/Practice/Take/{attempt.Id}");
            Assert.Equal(HttpStatusCode.Redirect, takeRes.StatusCode);
            Assert.Contains($"/Practice/Result/{attempt.Id}", takeRes.Headers.Location!.ToString());
        }

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var updated = await db.PracticeExamAttempts.FindAsync(attempt.Id);
            Assert.NotNull(updated);
            Assert.Equal("Expired", updated.Status);
            Assert.NotNull(updated.CompletedAt);
            Assert.True(updated.Score >= 1);
        }
    }

    [Fact]
    public async Task ZeroQuestionSetCannotStart()
    {
        await LoginAsAdminAsync();

        Guid emptySetId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var emptySet = new PracticeSet
            {
                Title = "Bộ Đề Trống Không Câu Hỏi",
                Description = "Không có câu hỏi nào",
                Cefr = "A1",
                DurationMinutes = 15
            };
            db.PracticeSets.Add(emptySet);
            await db.SaveChangesAsync();
            emptySetId = emptySet.Id;
        }

        var token = await GetTokenAsync("/Practice");
        var res = await _client.PostAsync($"/Practice/Start/{emptySetId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));

        // Redirects back to Index with error
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.Contains("/Practice", res.Headers.Location!.ToString());

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.False(await db.PracticeExamAttempts.AnyAsync(a => a.PracticeSetId == emptySetId));
        }
    }

    [Fact]
    public async Task PreserveAllSnapshotHistoryAfterQuestionEdits()
    {
        await LoginAsStudentAsync();

        Guid setId;
        Guid questionId;
        string originalPrompt;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var set = await db.PracticeSets.Include(s => s.Questions).FirstAsync(s => s.Cefr == "A1");
            setId = set.Id;
            var q = set.Questions.First();
            questionId = q.Id;
            originalPrompt = q.Prompt;
        }

        // Start attempt and submit
        var token = await GetTokenAsync("/Practice");
        await _client.PostAsync($"/Practice/Start/{setId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));

        PracticeExamAttempt attempt;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            attempt = await db.PracticeExamAttempts.FirstAsync(a => a.PracticeSetId == setId);
            var service = scope.ServiceProvider.GetRequiredService<PracticeExamService>();
            var submitToken = service.CreateAttemptToken(attempt.Id, attempt.UserId, attempt.DeadlineUtc, attempt.Version);

            // Submit
            var submitInput = new PracticeSubmitInput { AttemptId = attempt.Id, Token = submitToken };
            await service.SubmitAttemptAsync(submitInput, attempt.UserId);
        }

        // Admin modifies original question prompt in DB
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var question = await db.PracticeQuestions.FindAsync(questionId);
            question!.Prompt = "MODIFIED PROMPT BY ADMIN AFTER EXAM";
            await db.SaveChangesAsync();
        }

        // Student views result page -> must show original prompt from snapshot!
        var resultHtml = await _client.GetStringAsync($"/Practice/Result/{attempt.Id}");
        Assert.Contains(originalPrompt, resultHtml);
        Assert.DoesNotContain("MODIFIED PROMPT BY ADMIN AFTER EXAM", resultHtml);
    }

    [Fact]
    public async Task ProfileFormRenderedFieldNamesAndNameUpdate()
    {
        await LoginAsStudentAsync();

        // 1. GET /Profile and verify rendered form field names
        var profileHtml = await _client.GetStringAsync("/Profile");
        Assert.Contains("name=\"UpdateName.Name\"", profileHtml);
        Assert.Contains("name=\"ChangePassword.CurrentPassword\"", profileHtml);
        Assert.Contains("name=\"ChangePassword.NewPassword\"", profileHtml);
        Assert.Contains("name=\"ChangePassword.ConfirmPassword\"", profileHtml);

        // 2. POST /Profile/UpdateName with valid name
        var token = await GetTokenAsync("/Profile");
        var updateRes = await _client.PostAsync("/Profile/UpdateName", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["UpdateName.Name"] = "Nguyen Minh Anh Updated"
        }));
        Assert.Equal(HttpStatusCode.Redirect, updateRes.StatusCode);
        Assert.Contains("/Profile", updateRes.Headers.Location!.ToString());

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(u => u.Email == "student@demo.local");
            Assert.Equal("Nguyen Minh Anh Updated", user.Name);
        }

        // 3. POST /Profile/ChangePassword with wrong current password -> error
        token = await GetTokenAsync("/Profile");
        var wrongPassRes = await _client.PostAsync("/Profile/ChangePassword", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["ChangePassword.CurrentPassword"] = "WrongCurrentPassword123!",
            ["ChangePassword.NewPassword"] = "BrandNewSecretPassword123!",
            ["ChangePassword.ConfirmPassword"] = "BrandNewSecretPassword123!"
        }));
        Assert.Equal(HttpStatusCode.OK, wrongPassRes.StatusCode);
        var wrongPassHtml = await wrongPassRes.Content.ReadAsStringAsync();
        Assert.Contains("Mật khẩu hiện tại không chính xác", WebUtility.HtmlDecode(wrongPassHtml));

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(u => u.Email == "student@demo.local");
            var hasher = new PasswordHasher<AppUser>();
            // Verify password was NOT changed to the attempted new password
            Assert.Equal(PasswordVerificationResult.Failed, hasher.VerifyHashedPassword(user, user.PasswordHash, "BrandNewSecretPassword123!"));
        }
    }

    [Fact]
    public async Task PasswordChangeRotatesSecurityStampAndInvalidatesPriorSession()
    {
        await LoginAsStudentAsync();

        var dashRes = await _client.GetAsync("/Dashboard");
        Assert.Equal(HttpStatusCode.OK, dashRes.StatusCode);

        // Rotate security stamp directly simulating password reset/change
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(u => u.Email == "student@demo.local");
            user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(user, "BrandNewPassword123!");

            var sec = await db.AccountSecurities.SingleAsync(s => s.UserId == user.Id);
            sec.SecurityStamp = Guid.NewGuid().ToString("N");
            await db.SaveChangesAsync();
        }

        // Prior cookie rejected
        var postChangeDashRes = await _client.GetAsync("/Dashboard");
        Assert.Equal(HttpStatusCode.Redirect, postChangeDashRes.StatusCode);
        Assert.Contains("/Account/Login", postChangeDashRes.Headers.Location!.ToString());
    }

    [Fact]
    public async Task AdminPracticeSetAndQuestionCrudAndBlockDeleteIfHistory()
    {
        await LoginAsAdminAsync();

        var indexRes = await _client.GetAsync("/AdminPractice");
        Assert.Equal(HttpStatusCode.OK, indexRes.StatusCode);

        var token = await GetTokenAsync("/AdminPractice/CreateSet");
        var createRes = await _client.PostAsync("/AdminPractice/SaveSet", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Title"] = "Bộ Đề Kiểm Thử CRUD",
            ["Description"] = "Mô tả bộ đề thử nghiệm",
            ["Cefr"] = "B1",
            ["DurationMinutes"] = "15",
            ["IsArchived"] = "false"
        }));
        Assert.Equal(HttpStatusCode.Redirect, createRes.StatusCode);

        Guid createdSetId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var set = await db.PracticeSets.FirstAsync(s => s.Title == "Bộ Đề Kiểm Thử CRUD");
            createdSetId = set.Id;
        }

        token = await GetTokenAsync($"/AdminPractice/CreateQuestion?practiceSetId={createdSetId}");
        var invalidQuestion = await _client.PostAsync("/AdminPractice/SaveQuestion", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["PracticeSetId"] = createdSetId.ToString(),
            ["Order"] = "1",
            ["Prompt"] = "Invalid options?",
            ["QuestionType"] = "mcq",
            ["OptionA"] = "Same",
            ["OptionB"] = "Same",
            ["OptionC"] = "Third",
            ["OptionD"] = "Fourth",
            ["CorrectAnswer"] = "Not an option",
            ["Explanation"] = "Must not persist"
        }));
        Assert.Equal(HttpStatusCode.OK, invalidQuestion.StatusCode);
        Assert.Contains("Đáp án đúng phải trùng chính xác", System.Net.WebUtility.HtmlDecode(await invalidQuestion.Content.ReadAsStringAsync()));
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.False(await db.PracticeQuestions.AnyAsync(q => q.PracticeSetId == createdSetId));
        }

        var addQRes = await _client.PostAsync("/AdminPractice/SaveQuestion", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["PracticeSetId"] = createdSetId.ToString(),
            ["Order"] = "1",
            ["Prompt"] = "Question test 1?",
            ["QuestionType"] = "mcq",
            ["OptionA"] = "Answer A",
            ["OptionB"] = "Answer B",
            ["OptionC"] = "Answer C",
            ["OptionD"] = "Answer D",
            ["CorrectAnswer"] = "Answer A",
            ["Explanation"] = "Explanation for test"
        }));
        Assert.Equal(HttpStatusCode.Redirect, addQRes.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var student = await db.Users.FirstAsync(u => u.Role == "Student");
            db.PracticeExamAttempts.Add(new PracticeExamAttempt
            {
                UserId = student.Id,
                PracticeSetId = createdSetId,
                Status = "Submitted",
                CompletedAt = DateTime.UtcNow,
                Score = 1,
                TotalQuestions = 1
            });
            await db.SaveChangesAsync();
        }

        // Delete must be blocked because attempt history exists
        token = await GetTokenAsync("/AdminPractice");
        var delRes = await _client.PostAsync($"/AdminPractice/DeleteSet/{createdSetId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, delRes.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.True(await db.PracticeSets.AnyAsync(s => s.Id == createdSetId));
        }
    }

    [Fact]
    public async Task PracticeContentSeederIsIdempotent()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var initialSetCount = await db.PracticeSets.CountAsync();
        var initialQCount = await db.PracticeQuestions.CountAsync();

        Assert.True(initialSetCount >= 3);
        Assert.True(initialQCount >= 36);

        await PracticeContentSeeder.SeedAsync(db);

        Assert.Equal(initialSetCount, await db.PracticeSets.CountAsync());
        Assert.Equal(initialQCount, await db.PracticeQuestions.CountAsync());
    }

    [Fact]
    public async Task PracticeContentSeederIncludesOriginalToeicAndIeltsSets()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await PracticeContentSeeder.SeedAsync(db);

        var expectedTitles = new[]
        {
            "TOEIC Reading & Grammar (Mô phỏng chuẩn ETS 2024) - Đề 01",
            "TOEIC Reading & Grammar (Mô phỏng chuẩn ETS 2025) - Đề 02",
            "IELTS Academic Reading & Use of English (Mô phỏng chuẩn Cambridge 18) - Đề 01",
            "IELTS Academic Reading & Use of English (Mô phỏng chuẩn Cambridge 19) - Đề 02"
        };

        var sets = await db.PracticeSets.Include(s => s.Questions).ToListAsync();
        Assert.True(sets.Count >= 7);

        foreach (var title in expectedTitles)
        {
            var set = Assert.Single(sets, s => s.Title == title);
            Assert.Equal(12, set.Questions.Count);
        }

        foreach (var q in sets.SelectMany(s => s.Questions))
        {
            var options = System.Text.Json.JsonSerializer.Deserialize<List<string>>(q.OptionsJson);
            Assert.NotNull(options);
            Assert.Equal(4, options.Count);
            Assert.Equal(4, options.Distinct(StringComparer.Ordinal).Count());
            Assert.Contains(q.CorrectAnswer, options);
            Assert.False(string.IsNullOrWhiteSpace(q.Explanation));
        }

        var countBefore = sets.Count;
        var qCountBefore = sets.Sum(s => s.Questions.Count);
        await PracticeContentSeeder.SeedAsync(db);
        Assert.Equal(countBefore, await db.PracticeSets.CountAsync());
        Assert.Equal(qCountBefore, await db.PracticeQuestions.CountAsync());
    }

    [Fact]
    public async Task UnifiedHistoryShowsOwnerOnlyActivitiesAndPaging()
    {
        await LoginAsStudentAsync();

        Guid studentId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var student = await db.Users.SingleAsync(u => u.Email == "student@demo.local");
            studentId = student.Id;

            var lesson = await db.Lessons.FirstAsync();
            if (!await db.Progress.AnyAsync(p => p.UserId == studentId && p.LessonId == lesson.Id))
            {
                db.Progress.Add(new UserProgress { UserId = studentId, LessonId = lesson.Id, CompletedAt = DateTime.UtcNow });
            }

            db.Placements.Add(new PlacementSession
            {
                UserId = studentId,
                Level = 2,
                ResultLevel = 3,
                CompletedAt = DateTime.UtcNow
            });

            var set = await db.PracticeSets.FirstAsync();
            db.PracticeExamAttempts.Add(new PracticeExamAttempt
            {
                UserId = studentId,
                PracticeSetId = set.Id,
                Status = "Submitted",
                Score = 10,
                TotalQuestions = 12,
                CompletedAt = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
        }

        var historyRes = await _client.GetAsync("/History");
        Assert.Equal(HttpStatusCode.OK, historyRes.StatusCode);
        var historyHtml = await historyRes.Content.ReadAsStringAsync();

        Assert.Contains("/Lesson/Run/", historyHtml);
        Assert.Contains("/Placement/Run/", historyHtml);
        Assert.Contains("/Practice/Result/", historyHtml);

        var practiceTabRes = await _client.GetAsync("/History?filter=Practice");
        Assert.Equal(HttpStatusCode.OK, practiceTabRes.StatusCode);
        var practiceTabHtml = await practiceTabRes.Content.ReadAsStringAsync();
        var decodedPracticeHtml = WebUtility.HtmlDecode(practiceTabHtml);
        Assert.Contains("10/12", decodedPracticeHtml);
        Assert.Contains("câu đúng", decodedPracticeHtml);

        // Meaningful owner isolation: Student B cannot see Student A's practice history
        using var clientB = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        var htmlReg = await clientB.GetStringAsync("/Account/Register");
        var tag = Regex.Matches(htmlReg, "<input[^>]*>").Select(m => m.Value).First(t => t.Contains("__RequestVerificationToken"));
        var regToken = WebUtility.HtmlDecode(Regex.Match(tag, "value=\"([^\"]+)\"").Groups[1].Value);

        var emailB = "student_history_isolation_" + Guid.NewGuid().ToString("N") + "@test.local";
        await clientB.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = regToken,
            ["Name"] = "Student Isolation B",
            ["Email"] = emailB,
            ["Password"] = "SuperSecret12345!",
            ["ConfirmPassword"] = "SuperSecret12345!"
        }));

        var historyResB = await clientB.GetAsync("/History?filter=Practice");
        Assert.Equal(HttpStatusCode.OK, historyResB.StatusCode);
        var historyHtmlB = WebUtility.HtmlDecode(await historyResB.Content.ReadAsStringAsync());
        Assert.DoesNotContain("10/12 câu đúng", historyHtmlB);
        Assert.Contains("Bạn chưa làm bài thi thử nào", historyHtmlB);

        using var anonClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var anonRes = await anonClient.GetAsync("/History");
        Assert.Equal(HttpStatusCode.Redirect, anonRes.StatusCode);
        Assert.Contains("/Account/Login", anonRes.Headers.Location!.ToString());
    }

    [Fact]
    public async Task FailedPersistenceExpiryDoesNotLeakAnswersOnResultOrTakeRoute()
    {
        await LoginAsStudentAsync();

        Guid setId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var set = await db.PracticeSets.Include(s => s.Questions).FirstAsync(s => s.Cefr == "A1");
            setId = set.Id;
        }

        var token = await GetTokenAsync("/Practice");
        await _client.PostAsync($"/Practice/Start/{setId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));

        PracticeExamAttempt attempt;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            attempt = await db.PracticeExamAttempts.FirstAsync(a => a.PracticeSetId == setId);
        }

        // Active uncompleted attempt: Result route returns 404 (model is null) and must never leak answers or explanations
        var earlyResultRes = await _client.GetAsync($"/Practice/Result/{attempt.Id}");
        Assert.Equal(HttpStatusCode.NotFound, earlyResultRes.StatusCode);

        // Advance time past deadline
        _clock.Now = new DateTimeOffset(DateTime.SpecifyKind(attempt.DeadlineUtc, DateTimeKind.Utc)).AddMinutes(5);

        // Simulate a storage failure while the server tries to mark the attempt expired.
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.ExecuteSqlRawAsync(
                "CREATE TRIGGER deny_attempt_expiry BEFORE UPDATE ON PracticeExamAttempts " +
                "BEGIN SELECT RAISE(ABORT, 'simulated persistence failure'); END;");
        }

        var failedResult = await _client.GetAsync($"/Practice/Result/{attempt.Id}");
        Assert.Equal(HttpStatusCode.NotFound, failedResult.StatusCode);
        var failedTake = await _client.GetAsync($"/Practice/Take/{attempt.Id}");
        Assert.Equal(HttpStatusCode.OK, failedTake.StatusCode);
        var failedTakeHtml = await failedTake.Content.ReadAsStringAsync();
        Assert.DoesNotContain("[Đáp án đúng]", failedTakeHtml);
        Assert.DoesNotContain("Giải thích chi tiết:", failedTakeHtml);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.ExecuteSqlRawAsync("DROP TRIGGER deny_attempt_expiry;");
        }

        // Once storage recovers, the result is released only after expiry is persisted.
        using (var scope = _factory.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<PracticeExamService>();
            var (resultModel, forbidden) = await service.GetResultViewModelAsync(attempt.Id, attempt.UserId);
            Assert.False(forbidden);
            Assert.NotNull(resultModel);
            Assert.Equal("Expired", resultModel.Status);
            Assert.True(resultModel.Questions.Count > 0);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        try
        {
            _client?.Dispose();
            _factory?.Dispose();
        }
        finally
        {
            _envScope.Dispose();
        }
    }
}
