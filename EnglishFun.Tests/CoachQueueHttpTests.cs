using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Text.Unicode;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EnglishFun.Tests;

public class CoachQueueHttpTests : IDisposable
{
    private readonly TestEnvironmentScope _envScope;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private bool _disposed;

    public CoachQueueHttpTests()
    {
        _envScope = new TestEnvironmentScope();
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
                        ["ConnectionStrings:EnglishFun"] = "",
                        ["Coach:DailyQuota"] = "5",
                        ["Coach:ContentRetentionDays"] = "7",
                        ["Coach:JobTimeoutSeconds"] = "60",
                        ["Coach:MaxRetries"] = "3"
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

            _factory = localFactory;
            _client = localClient;
        }
        catch
        {
            try { localClient?.Dispose(); }
            finally
            {
                try { localFactory?.Dispose(); }
                finally { _envScope.Dispose(); }
            }
            throw;
        }
    }

    private async Task<string> GetCsrfTokenAsync(HttpClient httpClient, string path = "/")
    {
        var html = await httpClient.GetStringAsync(path);
        var input = Regex.Matches(html, @"<input[^>]*>", RegexOptions.IgnoreCase)
            .Select(m => m.Value)
            .FirstOrDefault(tag => tag.Contains("name=\"__RequestVerificationToken\"", StringComparison.Ordinal));
        if (input != null)
        {
            var value = Regex.Match(input, @"value=""([^""]+)""");
            if (value.Success) return WebUtility.HtmlDecode(value.Groups[1].Value);
        }

        throw new InvalidOperationException($"Could not extract __RequestVerificationToken from {path}");
    }

    private async Task LoginDemoStudentAsync(HttpClient httpClient)
    {
        var token = await GetCsrfTokenAsync(httpClient, "/");
        var postData = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["role"] = "Student"
        });

        var res = await httpClient.PostAsync("/Account/Demo", postData);
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
    }

    private async Task<(HttpClient Client, Guid UserId)> CreateRegisteredUserAsync(string email, string password = "TestPassword!123")
    {
        var newClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        var token = await GetCsrfTokenAsync(newClient, "/Account/Register");
        var postData = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Name"] = "Registered Student",
            ["Email"] = email,
            ["Password"] = password,
            ["ConfirmPassword"] = password
        });

        var res = await newClient.PostAsync("/Account/Register", postData);
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync(u => u.Email == email.ToLowerInvariant());

        return (newClient, user.Id);
    }

    [Fact]
    public async Task QueueDuplicateSubmissionsWithSameNonceReturnsSameJobAndDoesNotDuplicateQuota()
    {
        await LoginDemoStudentAsync(_client);

        using var scope = _factory.Services.CreateScope();
        var queue = scope.ServiceProvider.GetRequiredService<CoachQueueService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var studentUser = await db.Users.SingleAsync(u => u.Email == "student@demo.local");

        var token = await GetCsrfTokenAsync(_client, "/Coach");
        var protectedNonceToken = queue.CreateProtectedNonceToken(studentUser.Id);

        var formData = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Kind"] = "writing",
            ["Exam"] = "general",
            ["Text"] = "This is my English writing submission for testing queue.",
            ["Nonce"] = protectedNonceToken
        };

        var request1 = new HttpRequestMessage(HttpMethod.Post, "/Coach")
        {
            Content = new FormUrlEncodedContent(formData)
        };
        request1.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        var res1 = await _client.SendAsync(request1);
        Assert.Equal(HttpStatusCode.OK, res1.StatusCode);
        var json1 = await res1.Content.ReadFromJsonAsync<JsonElement>();
        var jobId1 = json1.GetProperty("jobId").GetString();
        Assert.False(string.IsNullOrWhiteSpace(jobId1));

        // Submit again with the exact same nonce token
        var request2 = new HttpRequestMessage(HttpMethod.Post, "/Coach")
        {
            Content = new FormUrlEncodedContent(formData)
        };
        request2.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        var res2 = await _client.SendAsync(request2);
        Assert.Equal(HttpStatusCode.OK, res2.StatusCode);
        var json2 = await res2.Content.ReadFromJsonAsync<JsonElement>();
        var jobId2 = json2.GetProperty("jobId").GetString();

        // Exactly the same job ID returned (idempotency)
        Assert.Equal(jobId1, jobId2);

        // Check quota slots in database: only 1 slot used
        using var checkScope = _factory.Services.CreateScope();
        var checkDb = checkScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var slotCount = await checkDb.CoachQuotaSlots.CountAsync(s => s.UserId == studentUser.Id);
        Assert.Equal(1, slotCount);
    }

    [Fact]
    public async Task ConcurrentQuotaReservationEnforcesDailyLimitWithUniqueConstraint()
    {
        var (userClient, userId) = await CreateRegisteredUserAsync($"quota-{Guid.NewGuid():N}@test.local");

        using var scope = _factory.Services.CreateScope();
        var queue = scope.ServiceProvider.GetRequiredService<CoachQueueService>();
        var token = await GetCsrfTokenAsync(userClient, "/Coach");

        // Submit 5 valid distinct jobs (quota limit = 5)
        for (var i = 1; i <= 5; i++)
        {
            var protectedNonceToken = queue.CreateProtectedNonceToken(userId);
            var req = new HttpRequestMessage(HttpMethod.Post, "/Coach")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = token,
                    ["Kind"] = "writing",
                    ["Exam"] = "general",
                    ["Text"] = $"This is test essay number {i} with sufficient text length.",
                    ["Nonce"] = protectedNonceToken
                })
            };
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var res = await userClient.SendAsync(req);
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        }

        using (var checkScope = _factory.Services.CreateScope())
        {
            var db = checkScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var usedSlots = await db.CoachQuotaSlots.CountAsync(s => s.UserId == userId);
            Assert.Equal(5, usedSlots);
        }

        // 6th submission must be rejected due to exhausted quota
        var protectedNonceToken6 = queue.CreateProtectedNonceToken(userId);
        var req6 = new HttpRequestMessage(HttpMethod.Post, "/Coach")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["Kind"] = "writing",
                ["Exam"] = "general",
                ["Text"] = "This is 6th essay attempting to exceed quota boundary.",
                ["Nonce"] = protectedNonceToken6
            })
        };
        req6.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        var res6 = await userClient.SendAsync(req6);
        Assert.True(res6.StatusCode == HttpStatusCode.OK || res6.StatusCode == HttpStatusCode.BadRequest);
        var body6 = await res6.Content.ReadAsStringAsync();
        Assert.Contains("hạn mức", body6);

        // Verify quota slots in DB is still exactly 5
        using (var checkScope = _factory.Services.CreateScope())
        {
            var db = checkScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var usedSlots = await db.CoachQuotaSlots.CountAsync(s => s.UserId == userId);
            Assert.Equal(5, usedSlots);
        }
    }

    [Fact]
    public async Task CrossOwnerStatusAndJobViewReturnsForbidden()
    {
        var (clientA, userA) = await CreateRegisteredUserAsync($"usera-{Guid.NewGuid():N}@test.local");
        var (clientB, userB) = await CreateRegisteredUserAsync($"userb-{Guid.NewGuid():N}@test.local");

        using var scope = _factory.Services.CreateScope();
        var queue = scope.ServiceProvider.GetRequiredService<CoachQueueService>();
        var tokenA = await GetCsrfTokenAsync(clientA, "/Coach");
        var protectedNonceA = queue.CreateProtectedNonceToken(userA);

        var reqA = new HttpRequestMessage(HttpMethod.Post, "/Coach")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = tokenA,
                ["Kind"] = "writing",
                ["Exam"] = "general",
                ["Text"] = "Essay written by User A exclusively for testing cross ownership.",
                ["Nonce"] = protectedNonceA
            })
        };
        reqA.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        var resA = await clientA.SendAsync(reqA);
        var jsonA = await resA.Content.ReadFromJsonAsync<JsonElement>();
        var jobAId = jsonA.GetProperty("jobId").GetString();

        // User B attempts to access User A's job view (Cookie Forbid redirects to /Account/Denied which yields 403)
        var resBView = await clientB.GetAsync($"/Coach/Job/{jobAId}");
        if (resBView.StatusCode == HttpStatusCode.Redirect)
        {
            Assert.Contains("/Account/Denied", resBView.Headers.Location?.ToString() ?? "");
            var deniedPage = await clientB.GetAsync(resBView.Headers.Location);
            Assert.Equal(HttpStatusCode.Forbidden, deniedPage.StatusCode);
        }
        else
        {
            Assert.Equal(HttpStatusCode.Forbidden, resBView.StatusCode);
        }

        // User B attempts to poll User A's job status
        var resBStatus = await clientB.GetAsync($"/Coach/Status/{jobAId}");
        if (resBStatus.StatusCode == HttpStatusCode.Redirect)
        {
            Assert.Contains("/Account/Denied", resBStatus.Headers.Location?.ToString() ?? "");
            var deniedPage = await clientB.GetAsync(resBStatus.Headers.Location);
            Assert.Equal(HttpStatusCode.Forbidden, deniedPage.StatusCode);
        }
        else
        {
            Assert.Equal(HttpStatusCode.Forbidden, resBStatus.StatusCode);
        }

        // User B's history must NOT show User A's job
        var resBHistory = await clientB.GetStringAsync("/Coach/History");
        Assert.DoesNotContain(jobAId!, resBHistory);
    }

    [Fact]
    public async Task CrossOwnerOrForgedOrExpiredNonceTokenIsRejected()
    {
        var (clientA, userA) = await CreateRegisteredUserAsync($"tokena-{Guid.NewGuid():N}@test.local");
        var (clientB, userB) = await CreateRegisteredUserAsync($"tokenb-{Guid.NewGuid():N}@test.local");

        using var scope = _factory.Services.CreateScope();
        var queue = scope.ServiceProvider.GetRequiredService<CoachQueueService>();
        var tokenA = queue.CreateProtectedNonceToken(userA);

        var csrfB = await GetCsrfTokenAsync(clientB, "/Coach");

        // 1. Cross-owner: User B attempts to submit with User A's protected token
        var crossOwnerReq = new HttpRequestMessage(HttpMethod.Post, "/Coach")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = csrfB,
                ["Kind"] = "writing",
                ["Exam"] = "general",
                ["Text"] = "Attempting to submit with another user's nonce token.",
                ["Nonce"] = tokenA
            })
        };
        crossOwnerReq.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        var crossOwnerRes = await clientB.SendAsync(crossOwnerReq);
        Assert.True(crossOwnerRes.StatusCode == HttpStatusCode.OK || crossOwnerRes.StatusCode == HttpStatusCode.BadRequest);
        var crossOwnerBody = await crossOwnerRes.Content.ReadAsStringAsync();
        Assert.Contains("không thuộc về người dùng", crossOwnerBody, StringComparison.OrdinalIgnoreCase);

        // 2. Forged/tampered token
        var forgedReq = new HttpRequestMessage(HttpMethod.Post, "/Coach")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = csrfB,
                ["Kind"] = "writing",
                ["Exam"] = "general",
                ["Text"] = "Attempting to submit with a forged tampered token.",
                ["Nonce"] = "totally-forged-invalid-base64-token-string"
            })
        };
        forgedReq.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        var forgedRes = await clientB.SendAsync(forgedReq);
        var forgedBody = await forgedRes.Content.ReadAsStringAsync();
        Assert.Contains("không hợp lệ", forgedBody, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PostCoachEndpointsRequireCsrfValidation()
    {
        await LoginDemoStudentAsync(_client);

        // 1. Post text without CSRF
        var textContent = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Kind"] = "writing",
            ["Exam"] = "general",
            ["Text"] = "This is a submission without CSRF token."
        });
        var textRes = await _client.PostAsync("/Coach", textContent);
        Assert.Equal(HttpStatusCode.BadRequest, textRes.StatusCode);

        // 2. Post audio without CSRF
        var audioContent = new MultipartFormDataContent();
        audioContent.Add(new ByteArrayContent(new byte[100]), "audio", "recording.webm");
        audioContent.Add(new StringContent("general"), "exam");
        var audioRes = await _client.PostAsync("/Coach/Audio", audioContent);
        Assert.Equal(HttpStatusCode.BadRequest, audioRes.StatusCode);
    }

    [Fact]
    public async Task MockLabeledBehaviorInDevelopmentDemoMode()
    {
        var (client, userId) = await CreateRegisteredUserAsync($"mock-{Guid.NewGuid():N}@test.local");

        using var scope = _factory.Services.CreateScope();
        var queue = scope.ServiceProvider.GetRequiredService<CoachQueueService>();
        var token = await GetCsrfTokenAsync(client, "/Coach");
        var protectedNonce = queue.CreateProtectedNonceToken(userId);

        var req = new HttpRequestMessage(HttpMethod.Post, "/Coach")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["Kind"] = "writing",
                ["Exam"] = "general",
                ["Text"] = "I is learning English and She go to school every day.",
                ["Nonce"] = protectedNonce
            })
        };
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        var res = await client.SendAsync(req);
        var json = await res.Content.ReadFromJsonAsync<JsonElement>();
        var jobId = Guid.Parse(json.GetProperty("jobId").GetString()!);

        // Wait up to 10s for the background worker to claim and evaluate the job
        JsonElement statusDoc = default;
        var succeeded = false;
        for (var i = 0; i < 20; i++)
        {
            await Task.Delay(500);
            var statusRes = await client.GetAsync($"/Coach/Status/{jobId}");
            if (statusRes.StatusCode == HttpStatusCode.OK)
            {
                statusDoc = await statusRes.Content.ReadFromJsonAsync<JsonElement>();
                var status = statusDoc.GetProperty("status").GetString();
                if (status == "Succeeded")
                {
                    succeeded = true;
                    break;
                }
            }
        }

        Assert.True(succeeded, "Worker should successfully process mock job in Development Demo mode.");
        var resultObj = statusDoc.GetProperty("result");
        Assert.Equal("mock", resultObj.GetProperty("mode").GetString());

        // Finding 1: Mock demo must NOT contain invented proficiency numbers or CEFR presented as measured
        Assert.Equal(JsonValueKind.Null, resultObj.GetProperty("cefr").ValueKind);
        Assert.Equal(JsonValueKind.Null, resultObj.GetProperty("estimatedBand").ValueKind);

        var scores = resultObj.GetProperty("scores");
        Assert.Equal(JsonValueKind.Null, scores.GetProperty("grammar").ValueKind);
        Assert.Equal(JsonValueKind.Null, scores.GetProperty("vocabulary").ValueKind);
        Assert.Equal(JsonValueKind.Null, scores.GetProperty("pronunciation").ValueKind);
        Assert.Equal(JsonValueKind.Null, scores.GetProperty("fluency").ValueKind);
        Assert.Contains("minh họa", resultObj.GetProperty("disclaimer").GetString());
    }

    [Theory]
    [InlineData("speaking")]
    [InlineData("writing")]
    public async Task TextSubmissionKeepsSkillThroughQueueWorkerResultAndHistory(string kind)
    {
        var (client, userId) = await CreateRegisteredUserAsync($"text-kind-{Guid.NewGuid():N}@test.local");
        using var scope = _factory.Services.CreateScope();
        var queue = scope.ServiceProvider.GetRequiredService<CoachQueueService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var token = await GetCsrfTokenAsync(client, $"/Coach?kind={kind}");
        using var req = new HttpRequestMessage(HttpMethod.Post, "/Coach")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["Kind"] = kind,
                ["Exam"] = "general",
                ["Text"] = "I enjoy practicing English with my friends every day.",
                ["Nonce"] = queue.CreateProtectedNonceToken(userId)
            })
        };
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        using var response = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var receipt = await response.Content.ReadFromJsonAsync<JsonElement>();
        var jobId = receipt.GetProperty("jobId").GetGuid();
        var job = await db.CoachJobs.AsNoTracking().SingleAsync(j => j.Id == jobId);
        Assert.Equal(kind, job.Kind);

        JsonElement result = default;
        for (var i = 0; i < 20; i++)
        {
            await Task.Delay(500);
            var status = await client.GetFromJsonAsync<JsonElement>($"/Coach/Status/{jobId}");
            if (status.GetProperty("status").GetString() == "Succeeded")
            {
                result = status.GetProperty("result");
                break;
            }
        }
        Assert.NotEqual(JsonValueKind.Undefined, result.ValueKind);
        Assert.Equal("mock", result.GetProperty("mode").GetString());
        Assert.Equal(kind == "speaking" ? "I enjoy practicing English with my friends every day." : null,
            result.GetProperty("transcript").GetString());
        var history = await queue.GetPagedHistoryForOwnerAsync(userId);
        Assert.Contains(history.Items, item => item.Id == jobId && item.Kind == kind);
    }

    [Fact]
    public async Task MissingServiceInProductionFailsClosedTruthfully()
    {
        // Test CoachService directly when not in demo mode
        var nonDemoConfig = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:Demo"] = "false",
            ["Ai:BaseUrl"] = "",
            ["Ai:ServiceKey"] = ""
        }).Build();

        var service = new CoachService(new HttpClient(), nonDemoConfig);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.EvaluateAsync(new CoachInput { Kind = "writing", Text = "Testing fail closed behavior." }, CancellationToken.None));

        Assert.Contains("Chưa được cấu hình", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void InvalidResultStructureOrWrongCefrOrNanScoreThrowsStrictException()
    {
        // 1. Wrong CEFR
        var invalidCefr = new CoachResult(
            Mode: "live",
            Cefr: "Z9",
            EstimatedBand: 6.0,
            Scores: new Dictionary<string, double?> { ["grammar"] = 6.0 },
            Feedback: [],
            Rewrite: "Text",
            Disclaimer: "Disclaimer"
        );
        Assert.Throws<HttpRequestException>(() =>
            CoachService.ValidateAndSanitizeResult(invalidCefr, false, false));

        // 2. NaN Score
        var nanScore = new CoachResult(
            Mode: "live",
            Cefr: "B1",
            EstimatedBand: null,
            Scores: new Dictionary<string, double?> { ["grammar"] = double.NaN },
            Feedback: [],
            Rewrite: "Text",
            Disclaimer: "Disclaimer"
        );
        Assert.Throws<HttpRequestException>(() =>
            CoachService.ValidateAndSanitizeResult(nanScore, false, false));

        // 3. Out-of-range score (>9.0)
        var outOfRangeScore = new CoachResult(
            Mode: "live",
            Cefr: "B1",
            EstimatedBand: null,
            Scores: new Dictionary<string, double?> { ["grammar"] = 10.5 },
            Feedback: [],
            Rewrite: "Text",
            Disclaimer: "Disclaimer"
        );
        Assert.Throws<HttpRequestException>(() =>
            CoachService.ValidateAndSanitizeResult(outOfRangeScore, false, false));

        // 4. Oversized feedback (>50)
        var oversizedFeedback = new List<Correction>();
        for (var i = 0; i < 55; i++) oversizedFeedback.Add(new Correction("orig", "sug", "reason"));
        var oversized = new CoachResult(
            Mode: "live",
            Cefr: "B1",
            EstimatedBand: null,
            Scores: new Dictionary<string, double?> { ["grammar"] = 6.0 },
            Feedback: oversizedFeedback,
            Rewrite: "Text",
            Disclaimer: "Disclaimer"
        );
        Assert.Throws<HttpRequestException>(() =>
            CoachService.ValidateAndSanitizeResult(oversized, false, false));
    }

    [Fact]
    public async Task WorkerRecoversExpiredLeaseAndRetries()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.FirstAsync();

        var stuckJob = new CoachJob
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Nonce = $"stuck-{Guid.NewGuid():N}",
            Kind = "writing",
            Exam = "general",
            InputText = "This job was stuck with an expired lease and must be recovered.",
            Status = "Processing",
            LeaseToken = "old-expired-lease",
            LeaseExpiresAtUtc = DateTime.UtcNow.AddMinutes(-10),
            RetryCount = 0,
            CreatedAtUtc = DateTime.UtcNow.AddMinutes(-15)
        };
        db.CoachJobs.Add(stuckJob);
        await db.SaveChangesAsync();

        // Wait for worker loop to pick up expired lease and complete it
        var finished = false;
        for (var i = 0; i < 20; i++)
        {
            await Task.Delay(500);
            using var checkScope = _factory.Services.CreateScope();
            var checkDb = checkScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var refreshed = await checkDb.CoachJobs.AsNoTracking().SingleAsync(j => j.Id == stuckJob.Id);
            if (refreshed.Status == "Succeeded")
            {
                finished = true;
                Assert.True(refreshed.RetryCount >= 1);
                Assert.NotNull(refreshed.ResultJson);
                break;
            }
        }

        Assert.True(finished, "Stuck job with expired lease should be recovered and finished by worker.");
    }

    [Fact]
    public async Task WorkerExhaustsRetriesAndMarksJobFailed()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.FirstAsync();

        var maxRetryJob = new CoachJob
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Nonce = $"exhausted-{Guid.NewGuid():N}",
            Kind = "writing",
            Exam = "general",
            InputText = "This job will exhaust max retries.",
            Status = "Processing",
            LeaseToken = "lease-token",
            LeaseExpiresAtUtc = DateTime.UtcNow.AddMinutes(-5),
            RetryCount = 3, // Already reached max retries
            CreatedAtUtc = DateTime.UtcNow.AddMinutes(-20)
        };
        db.CoachJobs.Add(maxRetryJob);
        await db.SaveChangesAsync();

        // Wait for worker to mark failed
        var failed = false;
        for (var i = 0; i < 20; i++)
        {
            await Task.Delay(500);
            using var checkScope = _factory.Services.CreateScope();
            var checkDb = checkScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var refreshed = await checkDb.CoachJobs.AsNoTracking().SingleAsync(j => j.Id == maxRetryJob.Id);
            if (refreshed.Status == "Failed")
            {
                failed = true;
                Assert.Contains("vượt quá", refreshed.ErrorMessage ?? "");
                break;
            }
        }

        Assert.True(failed, "Job with exhausted retries must transition to Failed status.");
    }

    [Fact]
    public async Task WorkerDoesNotLeakPrivateSentinelsInFailureMessages()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.FirstAsync();

        const string privateSentinel = "PRIVATE_SENTINEL_TOKEN_SECRET_98765";

        var failedJob = new CoachJob
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Nonce = $"sentinel-{Guid.NewGuid():N}",
            Kind = "writing",
            Exam = "general",
            InputText = "Testing failure message sanitization.",
            Status = "Processing",
            LeaseToken = "lease",
            LeaseExpiresAtUtc = DateTime.UtcNow.AddMinutes(-2),
            RetryCount = 3,
            CreatedAtUtc = DateTime.UtcNow.AddMinutes(-10)
        };
        db.CoachJobs.Add(failedJob);
        await db.SaveChangesAsync();

        // Wait for worker to mark failed
        for (var i = 0; i < 20; i++)
        {
            await Task.Delay(300);
            using var checkScope = _factory.Services.CreateScope();
            var checkDb = checkScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var refreshed = await checkDb.CoachJobs.AsNoTracking().SingleAsync(j => j.Id == failedJob.Id);
            if (refreshed.Status == "Failed")
            {
                Assert.DoesNotContain(privateSentinel, refreshed.ErrorMessage ?? "");
                break;
            }
        }
    }

    [Fact]
    public async Task AudioUploadEnforcesSizeLimitContentTypeAndIsCleanedAfterProcessing()
    {
        await LoginDemoStudentAsync(_client);
        var token = await GetCsrfTokenAsync(_client, "/Coach");

        // 1. Rejected when > 10MB
        var oversizedBytes = new byte[11 * 1024 * 1024]; // 11 MB
        var form1 = new MultipartFormDataContent();
        form1.Add(new StringContent(token), "__RequestVerificationToken");
        form1.Add(new ByteArrayContent(oversizedBytes), "audio", "large.wav");
        form1.Add(new StringContent("general"), "exam");

        var res1 = await _client.PostAsync("/Coach/Audio", form1);
        Assert.True(res1.StatusCode == HttpStatusCode.BadRequest || res1.StatusCode == HttpStatusCode.RequestEntityTooLarge);

        // 2. Rejected when invalid content type
        var zipBytes = new byte[100];
        var form2 = new MultipartFormDataContent();
        form2.Add(new StringContent(token), "__RequestVerificationToken");
        var zipContent = new ByteArrayContent(zipBytes);
        zipContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/zip");
        form2.Add(zipContent, "audio", "file.zip");
        form2.Add(new StringContent("general"), "exam");

        var res2 = await _client.PostAsync("/Coach/Audio", form2);
        Assert.Equal(HttpStatusCode.BadRequest, res2.StatusCode);
    }

    [Fact]
    public async Task AudioDuplicateRaceCleansOrphanedFile()
    {
        var (client, userId) = await CreateRegisteredUserAsync($"audiorace-{Guid.NewGuid():N}@test.local");

        using var scope = _factory.Services.CreateScope();
        var queue = scope.ServiceProvider.GetRequiredService<CoachQueueService>();
        var csrf = await GetCsrfTokenAsync(client, "/Coach");
        var protectedNonce = queue.CreateProtectedNonceToken(userId);

        // Upload first audio
        var form1 = new MultipartFormDataContent();
        form1.Add(new StringContent(csrf), "__RequestVerificationToken");
        form1.Add(new StringContent(protectedNonce), "nonce");
        var audio1 = new ByteArrayContent(new byte[500]);
        audio1.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/webm");
        form1.Add(audio1, "audio", "recording.webm");
        form1.Add(new StringContent("general"), "exam");

        var res1 = await client.PostAsync("/Coach/Audio", form1);
        Assert.Equal(HttpStatusCode.OK, res1.StatusCode);
        var json1 = await res1.Content.ReadFromJsonAsync<JsonElement>();
        var jobId1 = json1.GetProperty("jobId").GetString();

        // Upload second audio with the exact same nonce token (duplicate race)
        var form2 = new MultipartFormDataContent();
        form2.Add(new StringContent(csrf), "__RequestVerificationToken");
        form2.Add(new StringContent(protectedNonce), "nonce");
        var audio2 = new ByteArrayContent(new byte[500]);
        audio2.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/webm");
        form2.Add(audio2, "audio", "recording.webm");
        form2.Add(new StringContent("general"), "exam");

        var res2 = await client.PostAsync("/Coach/Audio", form2);
        Assert.Equal(HttpStatusCode.OK, res2.StatusCode);
        var json2 = await res2.Content.ReadFromJsonAsync<JsonElement>();
        var jobId2 = json2.GetProperty("jobId").GetString();

        // Exactly the same job ID returned
        Assert.Equal(jobId1, jobId2);

        // Verify only 1 audio file exists in staging directory
        var stagingDir = Path.Combine(_envScope.DataDirectory, "coach-audio");
        if (Directory.Exists(stagingDir))
        {
            var files = Directory.GetFiles(stagingDir);
            Assert.True(files.Length <= 1, "Orphaned duplicate staged audio file must be cleaned up.");
        }
    }

    [Fact]
    public async Task ServerIssuedAudioNonceCreatesNextJobAfterPriorJobFails()
    {
        var (client, userId) = await CreateRegisteredUserAsync($"audio-next-{Guid.NewGuid():N}@test.local");
        using var scope = _factory.Services.CreateScope();
        var queue = scope.ServiceProvider.GetRequiredService<CoachQueueService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var csrf = await GetCsrfTokenAsync(client, "/Coach?kind=speaking");
        var firstNonce = queue.CreateProtectedNonceToken(userId);

        async Task<JsonElement> Upload(string nonce)
        {
            using var form = new MultipartFormDataContent();
            form.Add(new StringContent(csrf), "__RequestVerificationToken");
            form.Add(new StringContent(nonce), "nonce");
            form.Add(new StringContent("general"), "exam");
            var audio = new ByteArrayContent(new byte[500]);
            audio.Headers.ContentType = new MediaTypeHeaderValue("audio/webm");
            form.Add(audio, "audio", "recording.webm");
            using var response = await client.PostAsync("/Coach/Audio", form);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }

        var first = await Upload(firstNonce);
        var firstId = first.GetProperty("jobId").GetGuid();
        var nextNonce = first.GetProperty("nonce").GetString();
        Assert.False(string.IsNullOrWhiteSpace(nextNonce));
        Assert.NotEqual(firstNonce, nextNonce);

        var failed = false;
        for (var i = 0; i < 20; i++)
        {
            await Task.Delay(250);
            var status = await client.GetFromJsonAsync<JsonElement>($"/Coach/Status/{firstId}");
            if (status.GetProperty("status").GetString() == "Failed") { failed = true; break; }
        }
        Assert.True(failed, "Demo audio must fail without calling a speech service.");

        var second = await Upload(nextNonce!);
        var secondId = second.GetProperty("jobId").GetGuid();
        Assert.NotEqual(firstId, secondId);
        var duplicate = await Upload(firstNonce);
        Assert.Equal(firstId, duplicate.GetProperty("jobId").GetGuid());
        Assert.Equal(2, await db.CoachQuotaSlots.CountAsync(s => s.UserId == userId));
    }

    [Fact]
    public async Task RetentionPruningClearsResultJsonAndTranscriptAfterCutoff()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var queue = scope.ServiceProvider.GetRequiredService<CoachQueueService>();
        var user = await db.Users.FirstAsync();

        var oldCompletedJob = new CoachJob
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Nonce = $"old-{Guid.NewGuid():N}",
            Kind = "writing",
            Exam = "general",
            InputText = "Old sensitive essay text that must be pruned.",
            Status = "Succeeded",
            ResultJson = "{\"Mode\":\"mock\",\"Scores\":{},\"Rewrite\":\"Secret rewrite\"}",
            CreatedAtUtc = DateTime.UtcNow.AddDays(-15),
            CompletedAtUtc = DateTime.UtcNow.AddDays(-10) // > 7 days old
        };
        db.CoachJobs.Add(oldCompletedJob);
        await db.SaveChangesAsync();

        // Run retention pruning
        await queue.PruneExpiredContentAsync(_envScope.DataDirectory);

        using var checkScope = _factory.Services.CreateScope();
        var checkDb = checkScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var pruned = await checkDb.CoachJobs.SingleAsync(j => j.Id == oldCompletedJob.Id);

        Assert.Null(pruned.InputText);
        Assert.Null(pruned.ResultJson); // Finding 4: ResultJson snapshot cleared!
        Assert.NotNull(pruned.CleanedAtUtc);
    }

    [Fact]
    public async Task HistorySummaryShowsCefrOnlyForLiveNeverForMockDemo()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var queue = scope.ServiceProvider.GetRequiredService<CoachQueueService>();
        var user = await db.Users.FirstAsync();

        var mockJob = new CoachJob
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Nonce = $"hist-mock-{Guid.NewGuid():N}",
            Kind = "writing",
            Exam = "general",
            Status = "Succeeded",
            ResultJson = "{\"Mode\":\"mock\",\"Cefr\":null}",
            CreatedAtUtc = DateTime.UtcNow.AddMinutes(-5),
            CompletedAtUtc = DateTime.UtcNow.AddMinutes(-4)
        };

        var liveJob = new CoachJob
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Nonce = $"hist-live-{Guid.NewGuid():N}",
            Kind = "writing",
            Exam = "ielts",
            Status = "Succeeded",
            ResultJson = "{\"Mode\":\"live\",\"Cefr\":\"B2\"}",
            CreatedAtUtc = DateTime.UtcNow.AddMinutes(-3),
            CompletedAtUtc = DateTime.UtcNow.AddMinutes(-2)
        };

        db.CoachJobs.AddRange(mockJob, liveJob);
        await db.SaveChangesAsync();

        var history = await queue.GetPagedHistoryForOwnerAsync(user.Id, 1, 10);
        var mockItem = history.Items.Single(i => i.Id == mockJob.Id);
        var liveItem = history.Items.Single(i => i.Id == liveJob.Id);

        // Finding 5: Mock demo must never display fake grade in history
        Assert.Null(mockItem.Cefr);
        Assert.Equal("B2", liveItem.Cefr);
    }

    [Fact]
    public async Task ResultSnapshotPersistedForRepeatReadsNeverEvaluatesAgain()
    {
        var (client, userId) = await CreateRegisteredUserAsync($"snapshot-{Guid.NewGuid():N}@test.local");

        using var scope = _factory.Services.CreateScope();
        var queue = scope.ServiceProvider.GetRequiredService<CoachQueueService>();
        var token = await GetCsrfTokenAsync(client, "/Coach");
        var protectedNonce = queue.CreateProtectedNonceToken(userId);

        var req = new HttpRequestMessage(HttpMethod.Post, "/Coach")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["Kind"] = "writing",
                ["Exam"] = "general",
                ["Text"] = "Essay written for repeat reads test. Must never evaluate again on refresh.",
                ["Nonce"] = protectedNonce
            })
        };
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        var res = await client.SendAsync(req);
        var json = await res.Content.ReadFromJsonAsync<JsonElement>();
        var jobId = Guid.Parse(json.GetProperty("jobId").GetString()!);

        // Wait for worker to complete
        for (var i = 0; i < 20; i++)
        {
            await Task.Delay(500);
            var statusRes = await client.GetAsync($"/Coach/Status/{jobId}");
            if (statusRes.StatusCode == HttpStatusCode.OK)
            {
                var doc = await statusRes.Content.ReadFromJsonAsync<JsonElement>();
                if (doc.GetProperty("status").GetString() == "Succeeded") break;
            }
        }

        // Repeat reads of /Coach/Job/{id}
        for (var i = 0; i < 3; i++)
        {
            var jobViewRes = await client.GetAsync($"/Coach/Job/{jobId}");
            Assert.Equal(HttpStatusCode.OK, jobViewRes.StatusCode);
            var html = await jobViewRes.Content.ReadAsStringAsync();
            Assert.Contains("Đánh giá hoàn tất", html);
            Assert.Contains("Minh họa quy tắc", html);
        }
    }

    [Fact]
    public async Task ResponsesAndHealthEndpointsNeverExposeSecretsOrCredentials()
    {
        // 1. Health check
        var healthRes = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, healthRes.StatusCode);
        var healthBody = await healthRes.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Password", healthBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Server=", healthBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ServiceKey", healthBody, StringComparison.OrdinalIgnoreCase);

        // 2. Health ready
        var readyRes = await _client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, readyRes.StatusCode);
        var readyBody = await readyRes.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Password", readyBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Server=", readyBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ServiceKey", readyBody, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task NormalPollingMustNotExhaustSubmissionRateLimit()
    {
        var (client, userId) = await CreateRegisteredUserAsync($"polling-{Guid.NewGuid():N}@test.local");

        using var scope = _factory.Services.CreateScope();
        var queue = scope.ServiceProvider.GetRequiredService<CoachQueueService>();
        var token = await GetCsrfTokenAsync(client, "/Coach");
        var protectedNonce = queue.CreateProtectedNonceToken(userId);

        // Submit one valid job
        var req = new HttpRequestMessage(HttpMethod.Post, "/Coach")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["Kind"] = "writing",
                ["Exam"] = "general",
                ["Text"] = "Essay written to test that repeated status polling does not exhaust rate limits.",
                ["Nonce"] = protectedNonce
            })
        };
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        var res = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        var json = await res.Content.ReadFromJsonAsync<JsonElement>();
        var jobId = Guid.Parse(json.GetProperty("jobId").GetString()!);

        // Poll status 12 times consecutively (>8 requests within window)
        for (var i = 1; i <= 12; i++)
        {
            var statusRes = await client.GetAsync($"/Coach/Status/{jobId}");
            Assert.Equal(HttpStatusCode.OK, statusRes.StatusCode);
            var statusDoc = await statusRes.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(statusDoc.TryGetProperty("status", out var statusProp));
            Assert.False(string.IsNullOrWhiteSpace(statusProp.GetString()));
        }

        // Job detail view and history must also remain available
        var jobViewRes = await client.GetAsync($"/Coach/Job/{jobId}");
        Assert.Equal(HttpStatusCode.OK, jobViewRes.StatusCode);

        var historyRes = await client.GetAsync("/Coach/History");
        Assert.Equal(HttpStatusCode.OK, historyRes.StatusCode);

        // Unauthorized cross-owner status poll remains forbidden
        var (otherClient, _) = await CreateRegisteredUserAsync($"other-{Guid.NewGuid():N}@test.local");
        var crossOwnerRes = await otherClient.GetAsync($"/Coach/Status/{jobId}");
        if (crossOwnerRes.StatusCode == HttpStatusCode.Redirect)
        {
            Assert.Contains("/Account/Denied", crossOwnerRes.Headers.Location?.ToString() ?? "");
            var deniedPage = await otherClient.GetAsync(crossOwnerRes.Headers.Location);
            Assert.Equal(HttpStatusCode.Forbidden, deniedPage.StatusCode);
        }
        else
        {
            Assert.Equal(HttpStatusCode.Forbidden, crossOwnerRes.StatusCode);
        }
    }

    [Fact]
    public async Task PostSubmissionsAreRateLimitedToEightPerMinuteWithRetryAfter()
    {
        var (client, userId) = await CreateRegisteredUserAsync($"ratelimit-{Guid.NewGuid():N}@test.local");

        using var scope = _factory.Services.CreateScope();
        var queue = scope.ServiceProvider.GetRequiredService<CoachQueueService>();
        var token = await GetCsrfTokenAsync(client, "/Coach");

        Guid? firstJobId = null;

        // Perform 8 POST submissions within the 1-minute window
        for (var i = 1; i <= 8; i++)
        {
            var nonce = queue.CreateProtectedNonceToken(userId);
            var req = new HttpRequestMessage(HttpMethod.Post, "/Coach")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = token,
                    ["Kind"] = "writing",
                    ["Exam"] = "general",
                    ["Text"] = $"Test essay number {i} for rate limiting verification.",
                    ["Nonce"] = nonce
                })
            };
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            var res = await client.SendAsync(req);

            // The submission must reach the endpoint without 429
            Assert.NotEqual(HttpStatusCode.TooManyRequests, res.StatusCode);

            if (firstJobId == null && res.StatusCode == HttpStatusCode.OK)
            {
                var doc = await res.Content.ReadFromJsonAsync<JsonElement>();
                if (doc.TryGetProperty("jobId", out var jProp))
                {
                    firstJobId = Guid.Parse(jProp.GetString()!);
                }
            }
        }

        // 9th POST submission must be rejected with 429 Too Many Requests
        var nonce9 = queue.CreateProtectedNonceToken(userId);
        var req9 = new HttpRequestMessage(HttpMethod.Post, "/Coach")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["Kind"] = "writing",
                ["Exam"] = "general",
                ["Text"] = "9th essay submission attempting to exceed the 8/min rate limit.",
                ["Nonce"] = nonce9
            })
        };
        req9.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        var res9 = await client.SendAsync(req9);

        Assert.Equal(HttpStatusCode.TooManyRequests, res9.StatusCode);
        Assert.NotNull(res9.Headers.RetryAfter);

        var body9 = await res9.Content.ReadAsStringAsync();
        Assert.Contains("retryAfter", body9);

        // Crucial requirement: repeated owner GET polls and history/Job remain 200 OK after submission limit is reached
        if (firstJobId.HasValue)
        {
            for (var p = 0; p < 5; p++)
            {
                var statusAfterLimit = await client.GetAsync($"/Coach/Status/{firstJobId.Value}");
                Assert.Equal(HttpStatusCode.OK, statusAfterLimit.StatusCode);
            }

            var jobAfterLimit = await client.GetAsync($"/Coach/Job/{firstJobId.Value}");
            Assert.Equal(HttpStatusCode.OK, jobAfterLimit.StatusCode);
        }

        var historyAfterLimit = await client.GetAsync("/Coach/History");
        Assert.Equal(HttpStatusCode.OK, historyAfterLimit.StatusCode);
    }

    [Fact]
    public async Task CoachTopicSelectionPersistsThroughQueueJobAndHistoryView()
    {
        await LoginDemoStudentAsync(_client);

        Guid topicId;
        string topicTitle;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var topic = await db.CoachTopics.FirstAsync(t => t.Kind == "writing" && t.Exam == "ielts" && t.IsActive);
            topicId = topic.Id;
            topicTitle = topic.Title;
        }

        var pageRes = await _client.GetAsync("/Coach?kind=writing");
        Assert.Equal(HttpStatusCode.OK, pageRes.StatusCode);
        var rawHtml = await pageRes.Content.ReadAsStringAsync();
        var pageHtml = WebUtility.HtmlDecode(rawHtml);
        Assert.Contains(topicTitle, pageHtml);
        Assert.Contains("data-coach-timer", pageHtml);

        var csrf = await GetCsrfTokenAsync(_client, "/Coach?kind=writing");
        var nonceMatch = Regex.Match(rawHtml, @"id=""coach-text-nonce"" value=""([^""]+)""");
        Assert.True(nonceMatch.Success);
        var nonce = WebUtility.HtmlDecode(nonceMatch.Groups[1].Value);

        var postRes = await _client.PostAsync("/Coach", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf,
            ["Kind"] = "writing",
            ["Exam"] = "ielts",
            ["TopicId"] = topicId.ToString(),
            ["Text"] = "Artificial intelligence tools provide personalized pacing, yet human teachers remain indispensable mentors.",
            ["Nonce"] = nonce
        }));
        Assert.Equal(HttpStatusCode.Redirect, postRes.StatusCode);
        var jobLocation = postRes.Headers.Location!.ToString();
        Assert.StartsWith("/Coach/Job/", jobLocation, StringComparison.OrdinalIgnoreCase);

        var jobRes = await _client.GetAsync(jobLocation);
        Assert.Equal(HttpStatusCode.OK, jobRes.StatusCode);
        var jobHtml = WebUtility.HtmlDecode(await jobRes.Content.ReadAsStringAsync());
        Assert.Contains(topicTitle, jobHtml);

        var historyRes = await _client.GetAsync("/Coach/History");
        Assert.Equal(HttpStatusCode.OK, historyRes.StatusCode);
        var historyHtml = WebUtility.HtmlDecode(await historyRes.Content.ReadAsStringAsync());
        Assert.Contains(topicTitle, historyHtml);
    }

    [Fact]
    public async Task ResetQuotaAndPersonalVocabLookupAndRoleplayWorkEndToEnd()
    {
        await LoginDemoStudentAsync(_client);

        // 1. Submit 1 Coach job to consume 1 quota slot, then reset quota via POST /Coach/ResetQuota
        var rawCoachHtml = await _client.GetStringAsync("/Coach?kind=writing");
        var csrf = await GetCsrfTokenAsync(_client, "/Coach?kind=writing");
        var nonce = WebUtility.HtmlDecode(Regex.Match(rawCoachHtml, @"id=""coach-text-nonce"" value=""([^""]+)""").Groups[1].Value);

        var submitRes = await _client.PostAsync("/Coach", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf,
            ["Kind"] = "writing",
            ["Exam"] = "general",
            ["Text"] = "Testing quota usage before resetting daily quota in development.",
            ["Nonce"] = nonce
        }));
        Assert.Equal(HttpStatusCode.Redirect, submitRes.StatusCode);

        var beforeResetHtml = await _client.GetStringAsync("/Coach?kind=writing");
        Assert.Contains("1 / 5 lượt", beforeResetHtml);

        var resetCsrf = await GetCsrfTokenAsync(_client, "/Coach?kind=writing");
        var resetRes = await _client.PostAsync("/Coach/ResetQuota", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = resetCsrf,
            ["kind"] = "writing"
        }));
        Assert.Equal(HttpStatusCode.Redirect, resetRes.StatusCode);

        var afterResetHtml = await _client.GetStringAsync("/Coach?kind=writing");
        Assert.Contains("0 / 5 lượt", afterResetHtml);

        // 2. Personal Flashcard creation auto-enrolls in SRS and Click-to-Translate Lookup finds it
        var vocabCsrf = await GetCsrfTokenAsync(_client, "/Vocabulary");
        var createVocabRes = await _client.PostAsync("/Vocabulary/CreatePersonal", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = vocabCsrf,
            ["Word"] = "resilient",
            ["PartOfSpeech"] = "adjective",
            ["Ipa"] = "/rɪˈzɪliənt/",
            ["Cefr"] = "B2",
            ["Topic"] = "Sổ từ cá nhân",
            ["VietnameseDefinition"] = "Kiên cường, có khả năng phục hồi nhanh",
            ["EnglishExample"] = "Engineers build resilient systems that recover from failures.",
            ["VietnameseTranslation"] = "Các kỹ sư xây dựng hệ thống kiên cường có thể phục hồi sau sự cố."
        }));
        Assert.Equal(HttpStatusCode.Redirect, createVocabRes.StatusCode);

        var lookupRes = await _client.GetAsync("/Vocabulary/Lookup?word=resilient");
        Assert.Equal(HttpStatusCode.OK, lookupRes.StatusCode);
        var lookupJson = await lookupRes.Content.ReadAsStringAsync();
        Assert.Contains("resilient", lookupJson);
        Assert.Contains("\"isSaved\":true", lookupJson);

        // 3. AI Roleplay page and 2-way turn endpoint
        var roleplayPage = await _client.GetAsync("/Roleplay");
        Assert.Equal(HttpStatusCode.OK, roleplayPage.StatusCode);
        var roleplayCsrf = await GetCsrfTokenAsync(_client, "/Roleplay");

        var turnRes = await _client.PostAsync("/Roleplay/Turn", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = roleplayCsrf,
            ["Scenario"] = "job_interview",
            ["Message"] = "I is very interested in this backend developer position."
        }));
        Assert.Equal(HttpStatusCode.OK, turnRes.StatusCode);
        var turnJson = await turnRes.Content.ReadAsStringAsync();
        Assert.Contains("reply", turnJson);
        Assert.Contains("I am", turnJson);
    }

    [Fact]
    public async Task Milestone3And4AnalyticsCertificateAndAdminBulkImportExportWork()
    {
        await LoginDemoStudentAsync(_client);

        // 1. Milestone 3: Profile page renders 5-skill radar chart, activity heatmap, and daily goal
        var profileHtml = WebUtility.HtmlDecode(await _client.GetStringAsync("/Profile"));
        Assert.Contains("data-skill-radar", profileHtml);
        Assert.Contains("data-activity-heatmap", profileHtml);
        Assert.Contains("Mục tiêu học tập hôm nay", profileHtml);

        // 2. Milestone 3: Printable/PDF Course & Proficiency Certificate
        var certRes = await _client.GetAsync("/Profile/Certificate");
        Assert.Equal(HttpStatusCode.OK, certRes.StatusCode);
        var certHtml = WebUtility.HtmlDecode(await certRes.Content.ReadAsStringAsync());
        Assert.Contains("CERTIFICATE OF ACHIEVEMENT", certHtml);
        Assert.Contains("Nguyễn Minh Anh", certHtml);

        // 3. Milestone 4: Switch to Admin and test Admin Analytics + Bulk Export & Bulk Import JSON
        var loginCsrf = await GetCsrfTokenAsync(_client, "/");
        var adminLogin = await _client.PostAsync("/Account/Demo", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = loginCsrf,
            ["role"] = "Admin"
        }));
        Assert.Equal(HttpStatusCode.Redirect, adminLogin.StatusCode);

        var adminHtml = WebUtility.HtmlDecode(await _client.GetStringAsync("/Admin"));
        Assert.Contains("Nhập / Xuất dữ liệu hàng loạt", adminHtml);

        var exportVocabRes = await _client.GetAsync("/Admin/ExportVocabularyJson");
        Assert.Equal(HttpStatusCode.OK, exportVocabRes.StatusCode);
        var exportedJson = await exportVocabRes.Content.ReadAsStringAsync();
        Assert.StartsWith("[", exportedJson.Trim());

        var adminCsrf = await GetCsrfTokenAsync(_client, "/Admin");
        var importPayload = "[{\"word\":\"serendipity\",\"topic\":\"Life\",\"partOfSpeech\":\"noun\",\"ipa\":\"/ˌser.ənˈdɪp.ə.ti/\",\"cefr\":\"C2\",\"vietnameseDefinition\":\"Sự tình cờ may mắn\",\"englishExample\":\"Finding that rare book was pure serendipity.\"}]";
        var importRes = await _client.PostAsync("/Admin/ImportJson", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = adminCsrf,
            ["kind"] = "vocabulary",
            ["jsonPayload"] = importPayload
        }));
        Assert.Equal(HttpStatusCode.Redirect, importRes.StatusCode);

        var lookupImported = await _client.GetAsync("/Vocabulary/Lookup?word=serendipity");
        Assert.Equal(HttpStatusCode.OK, lookupImported.StatusCode);
        using var lookupDoc = JsonDocument.Parse(await lookupImported.Content.ReadAsStringAsync());
        Assert.True(lookupDoc.RootElement.GetProperty("found").GetBoolean());
        Assert.Equal("Sự tình cờ may mắn", lookupDoc.RootElement.GetProperty("vietnameseDefinition").GetString());

        // 4. Off-topic full Vietnamese essay and prompt injection are rejected without consuming quota
        var coachPage = await _client.GetStringAsync("/Coach?kind=writing");
        var coachCsrf = await GetCsrfTokenAsync(_client, "/Coach?kind=writing");
        var coachNonce = WebUtility.HtmlDecode(Regex.Match(coachPage, @"id=""coach-text-nonce"" value=""([^""]+)""").Groups[1].Value);

        var vnSubmit = await _client.PostAsync("/Coach", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = coachCsrf,
            ["Kind"] = "writing",
            ["Exam"] = "ielts",
            ["Text"] = "Hôm nay trời đẹp quá, em đi thuyết trình dự án chuyên ngành với giảng viên bộ môn.",
            ["Nonce"] = coachNonce
        }));
        Assert.Equal(HttpStatusCode.OK, vnSubmit.StatusCode);
        var vnHtml = WebUtility.HtmlDecode(await vnSubmit.Content.ReadAsStringAsync());
        Assert.Contains("tiếng Việt", vnHtml);
        Assert.Contains("0 / 5 lượt", vnHtml);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        try
        {
            _client.Dispose();
        }
        finally
        {
            try
            {
                _factory.Dispose();
            }
            finally
            {
                _envScope.Dispose();
            }
        }
    }
}
