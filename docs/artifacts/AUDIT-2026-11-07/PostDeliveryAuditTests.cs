using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using EnglishFun.Tests;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

// Separate audit harness: these assert desired behavior and currently expose defects.
public sealed class PostDeliveryAuditTests
{
    private static async Task<string> Csrf(HttpClient client, string path)
    {
        var html = await client.GetStringAsync(path);
        var tag = Regex.Matches(html, "<input[^>]*>").Select(m => m.Value)
            .First(t => t.Contains("name=\"__RequestVerificationToken\""));
        return WebUtility.HtmlDecode(Regex.Match(tag, "value=\"([^\"]+)\"").Groups[1].Value);
    }

    private static async Task Login(HttpClient client)
    {
        using var response = await client.PostAsync("/Account/Demo", new FormUrlEncodedContent(new Dictionary<string,string>
        {
            ["__RequestVerificationToken"] = await Csrf(client, "/"), ["role"] = "Student"
        }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Fact]
    public async Task SpeakingTextMustRemainSpeakingInQueue()
    {
        using var isolation = new TestEnvironmentScope();
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseEnvironment("Development"));
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        await Login(client);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync(u => u.Email == "student@demo.local");
        var queue = scope.ServiceProvider.GetRequiredService<CoachQueueService>();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/Coach")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string,string>
            {
                ["__RequestVerificationToken"] = await Csrf(client, "/Coach?kind=speaking"),
                ["Kind"] = "speaking", ["Exam"] = "general",
                ["Text"] = "I enjoy speaking English with my friends every day.",
                ["Nonce"] = queue.CreateProtectedNonceToken(user.Id)
            })
        };
        request.Headers.Accept.ParseAdd("application/json");
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = json.GetProperty("jobId").GetGuid();
        var job = await db.CoachJobs.AsNoTracking().SingleAsync(j => j.Id == id);
        Assert.Equal("speaking", job.Kind);
    }

    [Fact]
    public async Task NormalPollingMustNotExhaustSubmissionRateLimit()
    {
        using var isolation = new TestEnvironmentScope();
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseEnvironment("Development"));
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        await Login(client);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync(u => u.Email == "student@demo.local");
        var queue = scope.ServiceProvider.GetRequiredService<CoachQueueService>();
        var nonce = queue.ValidateAndExtractNonce(user.Id, queue.CreateProtectedNonceToken(user.Id));
        var job = await queue.SubmitWritingJobAsync(user.Id, nonce, "general", "I learn English every day with my friends.");
        for (var i = 1; i <= 9; i++)
        {
            using var response = await client.GetAsync($"/Coach/Status/{job.Id}");
            Assert.True(response.StatusCode == HttpStatusCode.OK,
                $"Poll {i}: expected 200, actual {(int)response.StatusCode}. UI polls every 2-2.5 seconds.");
        }
    }

    [Fact]
    public async Task PasswordChangeMustInvalidatePreviouslyIssuedResetLink()
    {
        using var isolation = new TestEnvironmentScope();
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseEnvironment("Development"));
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        await Login(client);
        var rawToken = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(u => u.Email == "student@demo.local");
            user.PasswordHash = new Microsoft.AspNetCore.Identity.PasswordHasher<AppUser>().HashPassword(user, "OldAuditPassword!123");
            db.PasswordResetTokens.Add(new PasswordResetToken
            {
                UserId = user.Id,
                TokenHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(rawToken))).ToLowerInvariant(),
                SecurityStampAtIssue = (await db.AccountSecurities.SingleAsync(s => s.UserId == user.Id)).SecurityStamp,
                CreatedAt = DateTime.UtcNow, ExpiresAt = DateTime.UtcNow.AddMinutes(30)
            });
            await db.SaveChangesAsync();
        }
        var initiallyValidLink = await client.GetStringAsync("/Account/ResetPassword?token=" + rawToken);
        Assert.Contains("name=\"Password\"", initiallyValidLink);
        using var change = await client.PostAsync("/Profile/ChangePassword", new FormUrlEncodedContent(new Dictionary<string,string>
        {
            ["__RequestVerificationToken"] = await Csrf(client, "/Profile"),
            ["ChangePassword.CurrentPassword"] = "OldAuditPassword!123",
            ["ChangePassword.NewPassword"] = "NewAuditPassword!123",
            ["ChangePassword.ConfirmPassword"] = "NewAuditPassword!123"
        }));
        Assert.Equal(HttpStatusCode.Redirect, change.StatusCode);
        using (var verify = factory.Services.CreateScope())
        {
            var db = verify.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.AsNoTracking().SingleAsync(u => u.Email == "student@demo.local");
            Assert.NotEqual(Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed,
                new Microsoft.AspNetCore.Identity.PasswordHasher<AppUser>().VerifyHashedPassword(user, user.PasswordHash, "NewAuditPassword!123"));
        }
        using var reset = await client.PostAsync("/Account/ResetPassword", new FormUrlEncodedContent(new Dictionary<string,string>
        {
            ["__RequestVerificationToken"] = await Csrf(client, "/Account/ResetPassword?token=" + rawToken),
            ["Token"] = rawToken, ["Password"] = "StaleLinkPassword!123", ["ConfirmPassword"] = "StaleLinkPassword!123"
        }));
        using var check = factory.Services.CreateScope();
        var checkDb = check.ServiceProvider.GetRequiredService<AppDbContext>();
        var updated = await checkDb.Users.AsNoTracking().SingleAsync(u => u.Email == "student@demo.local");
        Assert.NotEqual(Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed,
            new Microsoft.AspNetCore.Identity.PasswordHasher<AppUser>().VerifyHashedPassword(updated, updated.PasswordHash, "NewAuditPassword!123"));
    }

    [Fact]
    public void SpeakingTextValidatorMustRejectOrClearAcousticScores()
    {
        var result = new CoachResult("live", "B1", 5,
            new() { ["grammar"] = 5, ["pronunciation"] = 9, ["fluency"] = 9 },
            [], "A rewritten answer.", "Educational estimate.", "A text-only answer.");
        CoachResult sanitized;
        try { sanitized = CoachService.ValidateAndSanitizeResult(result, isSpeaking: true, isDemo: false); }
        catch (HttpRequestException) { return; }
        Assert.True(!sanitized.Scores.GetValueOrDefault("pronunciation").HasValue
            && !sanitized.Scores.GetValueOrDefault("fluency").HasValue,
            "Text-derived speaking results retained invented pronunciation/fluency scores.");
    }
}
