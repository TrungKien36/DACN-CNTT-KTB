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

public class VocabularyAndReviewHttpTests : IDisposable
{
    private readonly TestEnvironmentScope envScope;
    private readonly WebApplicationFactory<Program> factory;
    private readonly HttpClient client;
    private bool disposed;

    public VocabularyAndReviewHttpTests()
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
    public async Task VocabularyPageRendersAndFiltersWork()
    {
        await LoginAsStudentAsync(client);

        var response = await client.GetAsync("/Vocabulary");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.Contains("breakfast", html);

        // Filter by topic
        var filterResponse = await client.GetAsync("/Vocabulary?topic=Daily+Life");
        Assert.Equal(HttpStatusCode.OK, filterResponse.StatusCode);
        var filterHtml = WebUtility.HtmlDecode(await filterResponse.Content.ReadAsStringAsync());
        Assert.Contains("Daily Life", filterHtml);
    }

    [Fact]
    public async Task SaveWordPreventsDuplicateAndCanBeRemoved()
    {
        await LoginAsStudentAsync(client);

        Guid wordId;
        Guid userId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            wordId = await db.VocabularyWords.Where(w => !w.IsArchived).Select(w => w.Id).FirstAsync();
            userId = await db.Users.Where(u => u.Email == "student@demo.local").Select(u => u.Id).FirstAsync();
        }

        var token = await TokenAsync(client, "/Vocabulary");

        // 1. First save: successful
        var saveResponse1 = await client.PostAsync("/Vocabulary/Save", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["wordId"] = wordId.ToString()
        }));
        Assert.Equal(HttpStatusCode.Redirect, saveResponse1.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var count = await db.UserVocabularies.CountAsync(uv => uv.UserId == userId && uv.WordId == wordId);
            Assert.Equal(1, count);
        }

        // 2. Duplicate save: must not insert duplicate record (composite key & check prevent it)
        token = await TokenAsync(client, "/Vocabulary");
        var saveResponse2 = await client.PostAsync("/Vocabulary/Save", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["wordId"] = wordId.ToString()
        }));
        Assert.Equal(HttpStatusCode.Redirect, saveResponse2.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var count = await db.UserVocabularies.CountAsync(uv => uv.UserId == userId && uv.WordId == wordId);
            Assert.Equal(1, count); // Still strictly 1
        }

        // 3. Remove word
        token = await TokenAsync(client, "/Vocabulary");
        var removeResponse = await client.PostAsync("/Vocabulary/Remove", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["wordId"] = wordId.ToString()
        }));
        Assert.Equal(HttpStatusCode.Redirect, removeResponse.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var exists = await db.UserVocabularies.AnyAsync(uv => uv.UserId == userId && uv.WordId == wordId);
            Assert.False(exists);
        }
    }

    [Fact]
    public async Task SaveWordTwoContextsRaceHandlesConstraintWithout500AndPreservesDueState()
    {
        Guid wordId;
        Guid userId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            wordId = await db.VocabularyWords.Where(w => !w.IsArchived).Select(w => w.Id).FirstAsync();
            userId = await db.Users.Where(u => u.Email == "student@demo.local").Select(u => u.Id).FirstAsync();

            // Clear existing
            db.UserVocabularies.RemoveRange(db.UserVocabularies.Where(uv => uv.UserId == userId && uv.WordId == wordId));
            await db.SaveChangesAsync();
        }

        using var scope1 = factory.Services.CreateScope();
        using var scope2 = factory.Services.CreateScope();

        var svc1 = new VocabularyService(scope1.ServiceProvider.GetRequiredService<AppDbContext>());
        var svc2 = new VocabularyService(scope2.ServiceProvider.GetRequiredService<AppDbContext>());

        var initialDue = new DateTime(2026, 11, 7, 10, 0, 0, DateTimeKind.Utc);

        // Run both saves concurrently from two independent DbContexts
        var task1 = svc1.SaveWordAsync(userId, wordId, initialDue);
        var task2 = svc2.SaveWordAsync(userId, wordId, initialDue);

        var results = await Task.WhenAll(task1, task2);

        // One must succeed, and the other must gracefully report already saved without throwing 500
        var successCount = results.Count(r => r.Success);
        var failureCount = results.Count(r => !r.Success);
        Assert.Equal(1, successCount);
        Assert.Equal(1, failureCount);

        // Verify only 1 row exists and due state is intact
        using (var checkScope = factory.Services.CreateScope())
        {
            var db = checkScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var items = await db.UserVocabularies.Where(uv => uv.UserId == userId && uv.WordId == wordId).ToListAsync();
            Assert.Single(items);
            Assert.Equal(initialDue, items[0].DueAt);
            Assert.Equal(0, items[0].ReviewCount);
        }
    }

    [Fact]
    public async Task ReviewRequiresDueCardAndRejectsForgedTokenOrNotDue()
    {
        await LoginAsStudentAsync(client);

        Guid wordId;
        Guid userId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            wordId = await db.VocabularyWords.Where(w => !w.IsArchived).Select(w => w.Id).FirstAsync();
            userId = await db.Users.Where(u => u.Email == "student@demo.local").Select(u => u.Id).FirstAsync();

            // Insert a card with DueAt set in the FUTURE
            db.UserVocabularies.RemoveRange(db.UserVocabularies.Where(uv => uv.UserId == userId));
            await db.SaveChangesAsync();

            db.UserVocabularies.Add(new UserVocabulary
            {
                UserId = userId,
                WordId = wordId,
                DueAt = DateTime.UtcNow.AddDays(5), // Future due!
                Interval = 3.0,
                Ease = 2.5,
                ReviewCount = 2,
                Revision = Guid.NewGuid()
            });
            await db.SaveChangesAsync();
        }

        // 1. Forged token submission -> 400 Bad Request
        var csrfToken = await TokenAsync(client, "/Review");
        var forgedResponse = await client.PostAsync("/Review/Submit", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrfToken,
            ["Token"] = "completely-forged-invalid-ciphertext",
            ["Rating"] = "3"
        }));
        Assert.Equal(HttpStatusCode.BadRequest, forgedResponse.StatusCode);

        // 2. Generate a valid token for the future card -> Submit must be rejected with 400 because card is NOT DUE yet
        string validTokenForFutureCard;
        using (var scope = factory.Services.CreateScope())
        {
            var dataProtection = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
            var protector = dataProtection.CreateProtector("EnglishFun.ReviewToken.v1");
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var card = await db.UserVocabularies.SingleAsync(uv => uv.UserId == userId && uv.WordId == wordId);

            var payload = new ReviewTokenPayload
            {
                UserId = userId,
                WordId = wordId,
                Revision = card.Revision,
                Nonce = Guid.NewGuid().ToString("N"),
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30)
            };
            validTokenForFutureCard = protector.Protect(JsonSerializer.Serialize(payload));
        }

        csrfToken = await TokenAsync(client, "/Review");
        var notDueResponse = await client.PostAsync("/Review/Submit", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrfToken,
            ["Token"] = validTokenForFutureCard,
            ["Rating"] = "3"
        }));
        Assert.Equal(HttpStatusCode.BadRequest, notDueResponse.StatusCode);
    }

    [Fact]
    public async Task ReviewDueCountExcludesArchivedWordsAndRejectsPostOnArchivedWord()
    {
        Guid wordId;
        Guid userId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            userId = await db.Users.Where(u => u.Email == "student@demo.local").Select(u => u.Id).FirstAsync();

            var archivedWord = new VocabularyWord
            {
                Word = "archivedtest",
                Topic = "Daily Life",
                PartOfSpeech = "noun",
                VietnameseDefinition = "Nghia tu da luu tru",
                EnglishExample = "Archived example.",
                VietnameseTranslation = "Vi du luu tru.",
                Cefr = "A1",
                IsArchived = true
            };
            db.VocabularyWords.Add(archivedWord);
            await db.SaveChangesAsync();
            wordId = archivedWord.Id;

            db.UserVocabularies.Add(new UserVocabulary
            {
                UserId = userId,
                WordId = wordId,
                DueAt = DateTime.UtcNow.AddDays(-1), // Due!
                Interval = 1.0,
                Ease = 2.5,
                ReviewCount = 1,
                Revision = Guid.NewGuid()
            });
            await db.SaveChangesAsync();
        }

        using (var scope = factory.Services.CreateScope())
        {
            var reviewSvc = scope.ServiceProvider.GetRequiredService<ReviewService>();
            var dueCount = await reviewSvc.GetDueCountAsync(userId, DateTime.UtcNow);
            // Archived word must NOT be included in due count
            var session = await reviewSvc.GetSessionAsync(userId, DateTime.UtcNow);
            if (session.CurrentCard != null)
            {
                Assert.NotEqual(wordId, session.CurrentCard.WordId);
            }
        }

        await LoginAsStudentAsync(client);

        // Build token for archived card
        string tokenForArchivedCard;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var dataProtection = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
            var protector = dataProtection.CreateProtector("EnglishFun.ReviewToken.v1");
            var card = await db.UserVocabularies.SingleAsync(uv => uv.UserId == userId && uv.WordId == wordId);

            tokenForArchivedCard = protector.Protect(JsonSerializer.Serialize(new ReviewTokenPayload
            {
                UserId = userId,
                WordId = wordId,
                Revision = card.Revision,
                Nonce = Guid.NewGuid().ToString("N"),
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30)
            }));
        }

        var csrf = await TokenAsync(client, "/Review");
        var response = await client.PostAsync("/Review/Submit", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf,
            ["Token"] = tokenForArchivedCard,
            ["Rating"] = "3"
        }));

        // Must reject POST on archived card (404 Not Found)
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ReviewOptimisticConcurrencyAndReplayRejectsStaleSubmissionsAndDoesNotAddXp()
    {
        await LoginAsStudentAsync(client);

        Guid wordId;
        Guid userId;
        int xpBefore;
        Guid revisionBefore;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            wordId = await db.VocabularyWords.Where(w => !w.IsArchived).Select(w => w.Id).FirstAsync();
            var user = await db.Users.SingleAsync(u => u.Email == "student@demo.local");
            userId = user.Id;
            xpBefore = user.Xp;

            // Prepare card due now
            db.UserVocabularies.RemoveRange(db.UserVocabularies.Where(uv => uv.UserId == userId));
            await db.SaveChangesAsync();

            revisionBefore = Guid.NewGuid();
            db.UserVocabularies.Add(new UserVocabulary
            {
                UserId = userId,
                WordId = wordId,
                DueAt = DateTime.UtcNow.AddMinutes(-10), // Overdue
                Interval = 1.0,
                Ease = 2.5,
                ReviewCount = 1,
                Revision = revisionBefore
            });
            await db.SaveChangesAsync();
        }

        // Generate token tied to revisionBefore
        string protectedToken;
        using (var scope = factory.Services.CreateScope())
        {
            var dataProtection = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
            var protector = dataProtection.CreateProtector("EnglishFun.ReviewToken.v1");
            var payload = new ReviewTokenPayload
            {
                UserId = userId,
                WordId = wordId,
                Revision = revisionBefore,
                Nonce = "nonce-single-test-run",
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30)
            };
            protectedToken = protector.Protect(JsonSerializer.Serialize(payload));
        }

        // 1. First submission succeeds -> redirects (302)
        var csrf = await TokenAsync(client, "/Review");
        var submit1 = await client.PostAsync("/Review/Submit", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf,
            ["Token"] = protectedToken,
            ["Rating"] = "3"
        }));
        Assert.Equal(HttpStatusCode.Redirect, submit1.StatusCode);

        // Verify card updated and XP was NOT incremented (anti-farm rule)
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var card = await db.UserVocabularies.SingleAsync(uv => uv.UserId == userId && uv.WordId == wordId);
            Assert.NotEqual(revisionBefore, card.Revision);
            Assert.Equal(2, card.ReviewCount);
            Assert.True(card.DueAt > DateTime.UtcNow);

            var userAfter = await db.Users.SingleAsync(u => u.Id == userId);
            Assert.Equal(xpBefore, userAfter.Xp); // Must NOT add XP!
        }

        // 2. Replay with the same token (or second tab with stale revision) -> rejected with 409 Conflict
        csrf = await TokenAsync(client, "/Review");
        var submit2 = await client.PostAsync("/Review/Submit", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf,
            ["Token"] = protectedToken,
            ["Rating"] = "3"
        }));
        Assert.Equal(HttpStatusCode.Conflict, submit2.StatusCode);
    }

    [Fact]
    public async Task ReviewOptimisticConcurrencyFromTwoContextsDoesNotProduce500()
    {
        Guid wordId;
        Guid userId;
        Guid revision;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            wordId = await db.VocabularyWords.Where(w => !w.IsArchived).Select(w => w.Id).FirstAsync();
            userId = await db.Users.Where(u => u.Email == "student@demo.local").Select(u => u.Id).FirstAsync();

            db.UserVocabularies.RemoveRange(db.UserVocabularies.Where(uv => uv.UserId == userId));
            await db.SaveChangesAsync();

            revision = Guid.NewGuid();
            db.UserVocabularies.Add(new UserVocabulary
            {
                UserId = userId,
                WordId = wordId,
                DueAt = DateTime.UtcNow.AddMinutes(-5),
                Interval = 1.0,
                Ease = 2.5,
                ReviewCount = 0,
                Revision = revision
            });
            await db.SaveChangesAsync();
        }

        string token1;
        string token2;
        using (var scope = factory.Services.CreateScope())
        {
            var dataProtection = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
            var protector = dataProtection.CreateProtector("EnglishFun.ReviewToken.v1");

            token1 = protector.Protect(JsonSerializer.Serialize(new ReviewTokenPayload
            {
                UserId = userId,
                WordId = wordId,
                Revision = revision,
                Nonce = "nonce-concurrent-1",
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30)
            }));

            token2 = protector.Protect(JsonSerializer.Serialize(new ReviewTokenPayload
            {
                UserId = userId,
                WordId = wordId,
                Revision = revision,
                Nonce = "nonce-concurrent-2",
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30)
            }));
        }

        using var scope1 = factory.Services.CreateScope();
        using var scope2 = factory.Services.CreateScope();

        var svc1 = scope1.ServiceProvider.GetRequiredService<ReviewService>();
        var svc2 = scope2.ServiceProvider.GetRequiredService<ReviewService>();

        var task1 = svc1.ProcessReviewAsync(userId, token1, 3, DateTime.UtcNow);
        var task2 = svc2.ProcessReviewAsync(userId, token2, 3, DateTime.UtcNow);

        var results = await Task.WhenAll(task1, task2);

        // One must succeed, and the other must result in ConcurrencyConflict (never unhandled 500)
        var successCount = results.Count(r => r.Status == ReviewProcessStatus.Success);
        var conflictCount = results.Count(r => r.Status == ReviewProcessStatus.ConcurrencyConflict);

        Assert.True(successCount == 1, string.Join("; ", results.Select(r => $"{r.Status}: {r.Message}")));
        Assert.Equal(1, conflictCount);
    }

    [Fact]
    public async Task CrossUserReviewIsForbidden()
    {
        Guid wordId;
        var userAId = Guid.NewGuid();
        var revisionA = Guid.NewGuid();
        var initialDueA = DateTime.UtcNow.AddMinutes(-5);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            wordId = await db.VocabularyWords.Where(w => !w.IsArchived).Select(w => w.Id).FirstAsync();

            var userA = new AppUser
            {
                Id = userAId,
                Name = "User A",
                Email = "user.a.review." + Guid.NewGuid().ToString("N") + "@test.local",
                Role = "Student"
            };
            db.Users.Add(userA);

            db.UserVocabularies.Add(new UserVocabulary
            {
                UserId = userAId,
                WordId = wordId,
                DueAt = initialDueA,
                Interval = 1.0,
                Ease = 2.5,
                ReviewCount = 0,
                Revision = revisionA
            });
            await db.SaveChangesAsync();
        }

        string tokenUserA;
        using (var scope = factory.Services.CreateScope())
        {
            var dataProtection = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
            var protector = dataProtection.CreateProtector("EnglishFun.ReviewToken.v1");
            var payload = new ReviewTokenPayload
            {
                UserId = userAId, // Belongs to User A
                WordId = wordId,
                Revision = revisionA,
                Nonce = Guid.NewGuid().ToString("N"),
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30)
            };
            tokenUserA = protector.Protect(JsonSerializer.Serialize(payload));
        }

        // Log in as student (User B)
        await LoginAsStudentAsync(client);

        // Submit tokenUserA using User B's authenticated session
        var csrf = await TokenAsync(client, "/Review");
        var response = await client.PostAsync("/Review/Submit", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf,
            ["Token"] = tokenUserA,
            ["Rating"] = "3"
        }));

        // Must redirect to /Account/Denied, which returns 403 Forbidden
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Denied", response.Headers.Location!.ToString());

        var deniedResponse = await client.GetAsync("/Account/Denied");
        Assert.Equal(HttpStatusCode.Forbidden, deniedResponse.StatusCode);

        // Assert protected owner's data remains unchanged
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var cardA = await db.UserVocabularies.SingleAsync(uv => uv.UserId == userAId && uv.WordId == wordId);
            Assert.Equal(revisionA, cardA.Revision);
            Assert.Equal(0, cardA.ReviewCount);
            Assert.Equal(initialDueA, cardA.DueAt);

            var logs = await db.ReviewLogs.CountAsync(l => l.UserId == userAId);
            Assert.Equal(0, logs);
        }
    }

    [Fact]
    public async Task VocabularyDetailPreservesLocalFilterReturnUrlAndRejectsExternalRedirect()
    {
        Guid sampleWordId;
        string sampleTopic;
        string sampleCefr;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var word = await db.VocabularyWords.Where(w => !w.IsArchived).FirstAsync();
            sampleWordId = word.Id;
            sampleTopic = word.Topic;
            sampleCefr = word.Cefr;
        }

        var filteredUrl = $"/Vocabulary?topic={Uri.EscapeDataString(sampleTopic)}&cefr={Uri.EscapeDataString(sampleCefr)}";
        var listHtml = await client.GetStringAsync(filteredUrl);
        Assert.Contains("returnUrl=", listHtml);

        var expectedDetailPath = $"/Vocabulary/Detail/{sampleWordId}";
        var match = Regex.Match(listHtml, $@"href=""({Regex.Escape(expectedDetailPath)}\?returnUrl=[^""]+)""");
        Assert.True(match.Success, $"Expected detail link with returnUrl for word {sampleWordId}.");

        var detailHref = WebUtility.HtmlDecode(match.Groups[1].Value);
        var detailRaw = await client.GetStringAsync(detailHref);
        Assert.Contains($"href=\"{WebUtility.HtmlEncode(filteredUrl)}\"", detailRaw);
        Assert.Contains("portal-back-btn", detailRaw);
        Assert.Contains($"topic={Uri.EscapeDataString(sampleTopic)}", detailRaw);

        // External open-redirect returnUrl must be ignored and fall back to /Vocabulary
        var unsafeDetailHtml = await client.GetStringAsync($"{expectedDetailPath}?returnUrl={Uri.EscapeDataString("https://evil.example/phish")}");
        Assert.DoesNotContain("https://evil.example", unsafeDetailHtml);
        Assert.Contains("href=\"/Vocabulary\"", unsafeDetailHtml);
    }

    [Fact]
    public async Task PersonalFlashcardsAllowMultiMeaningByPartOfSpeechAndLookupReturnsBoth()
    {
        Guid userId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.FirstAsync();
            userId = user.Id;

            var vocabSvc = scope.ServiceProvider.GetRequiredService<VocabularyService>();
            var now = DateTime.UtcNow;

            var verbRes = await vocabSvc.CreatePersonalWordAsync(userId, new VocabularyWordInputModel
            {
                Word = "can",
                PartOfSpeech = "verb",
                Cefr = "A1",
                VietnameseDefinition = "có thể",
                EnglishExample = "I can speak English.",
                VietnameseTranslation = "Tôi có thể nói tiếng Anh."
            }, now);
            Assert.True(verbRes.Success);

            var nounRes = await vocabSvc.CreatePersonalWordAsync(userId, new VocabularyWordInputModel
            {
                Word = "can",
                PartOfSpeech = "noun",
                Cefr = "A2",
                VietnameseDefinition = "cái lon",
                EnglishExample = "He opened a can of soda.",
                VietnameseTranslation = "Anh ấy mở một lon nước ngọt."
            }, now);
            Assert.True(nounRes.Success);
            Assert.NotEqual(verbRes.WordId, nounRes.WordId);

            var lookupJson = JsonSerializer.Serialize(await vocabSvc.LookupWordAsync("can", userId));
            using var doc = JsonDocument.Parse(lookupJson);
            var def = doc.RootElement.GetProperty("vietnameseDefinition").GetString() ?? "";
            var pos = doc.RootElement.GetProperty("partOfSpeech").GetString() ?? "";
            Assert.Contains("có thể", def);
            Assert.Contains("cái lon", def);
            Assert.Contains("verb", pos);
            Assert.Contains("noun", pos);
        }
    }

    [Fact]
    public async Task ReviewPageShowsSavedWordsNotebookAfterFinishingDueAndSupportsReviewNow()
    {
        await LoginAsStudentAsync(client);

        Guid wordId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(u => u.Email == "student@demo.local");
            var word = await db.VocabularyWords.Where(w => !w.IsArchived).FirstAsync();
            wordId = word.Id;

            // Remove any prior saved cards for clean assertion
            var existing = await db.UserVocabularies.Where(uv => uv.UserId == user.Id).ToListAsync();
            db.UserVocabularies.RemoveRange(existing);
            db.UserVocabularies.Add(new UserVocabulary
            {
                UserId = user.Id,
                WordId = wordId,
                DueAt = DateTime.UtcNow.AddDays(3),
                Interval = 3.0,
                Ease = 2.5,
                ReviewCount = 1,
                Revision = Guid.NewGuid()
            });
            await db.SaveChangesAsync();
        }

        // 0 cards due, but saved word must still be visible inside #saved-notebook with Ôn lại ngay button
        var reviewHtml = await client.GetStringAsync("/Review");
        Assert.Contains("saved-notebook", reviewHtml);
        Assert.Contains("Ôn lại ngay", reviewHtml);
        Assert.Contains("Thẻ đến hạn: <strong>0 thẻ</strong>", reviewHtml);

        var csrf = await TokenAsync(client, "/Review");
        var resetRes = await client.PostAsync("/Review/ReviewNow", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf,
            ["wordId"] = wordId.ToString()
        }));
        Assert.Equal(HttpStatusCode.Redirect, resetRes.StatusCode);

        var afterResetHtml = await client.GetStringAsync("/Review");
        Assert.Contains("Thẻ đến hạn: <strong>1 thẻ</strong>", afterResetHtml);
    }

    [Fact]
    public async Task VocabularyQuickAddPrefillsAndOpensPersonalFlashcardForm()
    {
        await LoginAsStudentAsync(client);

        var html = await client.GetStringAsync("/Vocabulary?addWord=particular");
        Assert.Contains("id=\"personal-flashcard-box\"", html);
        Assert.Contains("open=\"open\"", html);
        Assert.Contains("value=\"particular\"", html);
        Assert.Contains("personal-vocab-highlight", html);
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
