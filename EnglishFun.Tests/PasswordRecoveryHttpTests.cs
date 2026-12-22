using System.Net;
using System.Security.Cryptography;
using System.Text;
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
using Microsoft.Extensions.Logging.Abstractions;

namespace EnglishFun.Tests;

public class PasswordRecoveryHttpTests : IDisposable
{
    private readonly TestEnvironmentScope _envScope;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private bool _disposed;

    public PasswordRecoveryHttpTests()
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
        return await GetTokenAsync(_client, path);
    }

    private static async Task<string> GetTokenAsync(HttpClient client, string path)
    {
        var html = await client.GetStringAsync(path);
        var tag = Regex.Matches(html, "<input[^>]*>").Select(m => m.Value).First(t => t.Contains("__RequestVerificationToken"));
        return WebUtility.HtmlDecode(Regex.Match(tag, "value=\"([^\"]+)\"").Groups[1].Value);
    }

    private static async Task LoginDemoStudentAsync(HttpClient client)
    {
        var token = await GetTokenAsync(client, "/");
        using var response = await client.PostAsync("/Account/Demo", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["role"] = "Student"
        }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Fact]
    public async Task ForgotPasswordGivesSameGenericResponseForExistingAndNonExistingUser()
    {
        // 1. Post with real existing user
        var token1 = await GetTokenAsync("/Account/ForgotPassword");
        var resReal = await _client.PostAsync("/Account/ForgotPassword", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token1,
            ["Email"] = "student@demo.local"
        }));
        Assert.Equal(HttpStatusCode.OK, resReal.StatusCode);
        var htmlReal = await resReal.Content.ReadAsStringAsync();
        Assert.Contains("Đã tiếp nhận yêu cầu", htmlReal);
        Assert.Contains("Nếu địa chỉ email bạn vừa nhập trùng khớp", htmlReal);

        // 2. Post with non-existent user
        var token2 = await GetTokenAsync("/Account/ForgotPassword");
        var resFake = await _client.PostAsync("/Account/ForgotPassword", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token2,
            ["Email"] = "nobody_ever_exists_12345@demo.local"
        }));
        Assert.Equal(HttpStatusCode.OK, resFake.StatusCode);
        var htmlFake = await resFake.Content.ReadAsStringAsync();

        // 3. Responses must be identical (no account enumeration leak)
        Assert.Contains("Đã tiếp nhận yêu cầu", htmlFake);
        Assert.Contains("Nếu địa chỉ email bạn vừa nhập trùng khớp", htmlFake);
    }

    [Fact]
    public async Task ResetPasswordRejectsExpiredConsumedOrTamperedToken()
    {
        // 1. Tampered token
        var tamperedRes = await _client.GetAsync("/Account/ResetPassword?token=totally_fake_token_hex_string");
        Assert.Equal(HttpStatusCode.OK, tamperedRes.StatusCode);
        var tamperedHtml = await tamperedRes.Content.ReadAsStringAsync();
        Assert.Contains("không hợp lệ, đã được sử dụng hoặc đã hết hạn", WebUtility.HtmlDecode(tamperedHtml));

        // 2. Expired token in database
        var rawExpiredToken = "expired_raw_token_1234567890abcdef";
        var expiredHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawExpiredToken))).ToLowerInvariant();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.FirstAsync();
            db.PasswordResetTokens.Add(new PasswordResetToken
            {
                UserId = user.Id,
                TokenHash = expiredHash,
                CreatedAt = DateTime.UtcNow.AddMinutes(-40),
                ExpiresAt = DateTime.UtcNow.AddMinutes(-10),
                UsedAt = null
            });
            await db.SaveChangesAsync();
        }

        var expiredRes = await _client.GetAsync($"/Account/ResetPassword?token={rawExpiredToken}");
        Assert.Equal(HttpStatusCode.OK, expiredRes.StatusCode);
        var expiredHtml = await expiredRes.Content.ReadAsStringAsync();
        Assert.Contains("không hợp lệ, đã được sử dụng hoặc đã hết hạn", WebUtility.HtmlDecode(expiredHtml));

        // 3. Consumed token in database
        var rawUsedToken = "used_raw_token_1234567890abcdef";
        var usedHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawUsedToken))).ToLowerInvariant();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.FirstAsync();
            db.PasswordResetTokens.Add(new PasswordResetToken
            {
                UserId = user.Id,
                TokenHash = usedHash,
                CreatedAt = DateTime.UtcNow.AddMinutes(-10),
                ExpiresAt = DateTime.UtcNow.AddMinutes(20),
                UsedAt = DateTime.UtcNow.AddMinutes(-5)
            });
            await db.SaveChangesAsync();
        }

        var usedRes = await _client.GetAsync($"/Account/ResetPassword?token={rawUsedToken}");
        Assert.Equal(HttpStatusCode.OK, usedRes.StatusCode);
        var usedHtml = await usedRes.Content.ReadAsStringAsync();
        Assert.Contains("không hợp lệ, đã được sử dụng hoặc đã hết hạn", WebUtility.HtmlDecode(usedHtml));
    }

    [Fact]
    public async Task ValidResetPasswordConsumesTokenAtomicallyRotatesStampAndAllowsLogin()
    {
        var rawValidToken = "valid_random_token_9876543210fedcba";
        var validHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawValidToken))).ToLowerInvariant();

        Guid userId;
        string initialStamp;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(u => u.Email == "student@demo.local");
            userId = user.Id;

            var sec = await db.AccountSecurities.SingleOrDefaultAsync(s => s.UserId == user.Id);
            if (sec == null)
            {
                sec = new AccountSecurity { UserId = user.Id, SecurityStamp = Guid.NewGuid().ToString("N") };
                db.AccountSecurities.Add(sec);
            }
            initialStamp = sec.SecurityStamp;

            db.PasswordResetTokens.Add(new PasswordResetToken
            {
                UserId = user.Id,
                TokenHash = validHash,
                SecurityStampAtIssue = initialStamp,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
                UsedAt = null
            });
            await db.SaveChangesAsync();
        }

        var getRes = await _client.GetAsync($"/Account/ResetPassword?token={rawValidToken}");
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);
        var getHtml = await getRes.Content.ReadAsStringAsync();
        Assert.Contains("Thiết lập mật khẩu mới", getHtml);

        var token = await GetTokenAsync($"/Account/ResetPassword?token={rawValidToken}");
        var postRes = await _client.PostAsync("/Account/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Token"] = rawValidToken,
            ["Password"] = "SuperNewSecretPassword123!",
            ["ConfirmPassword"] = "SuperNewSecretPassword123!"
        }));
        Assert.Equal(HttpStatusCode.Redirect, postRes.StatusCode);
        Assert.Contains("/Account/Login", postRes.Headers.Location!.ToString());

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var tokenEntity = await db.PasswordResetTokens.SingleAsync(t => t.TokenHash == validHash);
            Assert.NotNull(tokenEntity.UsedAt);

            var sec = await db.AccountSecurities.SingleAsync(s => s.UserId == userId);
            Assert.NotEqual(initialStamp, sec.SecurityStamp);
        }

        // Second use is rejected
        var replayToken = await GetTokenAsync("/Account/ForgotPassword");
        var secondRes = await _client.PostAsync("/Account/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = replayToken,
            ["Token"] = rawValidToken,
            ["Password"] = "AnotherPassword123!",
            ["ConfirmPassword"] = "AnotherPassword123!"
        }));
        Assert.Equal(HttpStatusCode.OK, secondRes.StatusCode);
        var secondHtml = await secondRes.Content.ReadAsStringAsync();
        Assert.Contains("không hợp lệ hoặc đã hết hạn", WebUtility.HtmlDecode(secondHtml));

        // Login with new password succeeds
        var loginToken = await GetTokenAsync("/Account/Login");
        var loginRes = await _client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = loginToken,
            ["Email"] = "student@demo.local",
            ["Password"] = "SuperNewSecretPassword123!"
        }));
        Assert.Equal(HttpStatusCode.Redirect, loginRes.StatusCode);
        Assert.Contains("/Dashboard", loginRes.Headers.Location!.ToString());
    }

    [Fact]
    public void UrlSecurityHelperValidatesOriginCorrectly()
    {
        var devEnv = new FakeHostEnvironment { EnvironmentName = Environments.Development };
        var prodEnv = new FakeHostEnvironment { EnvironmentName = Environments.Production };

        // 1. In Development without config, defaults to http://127.0.0.1:5080
        var emptyConfig = new ConfigurationBuilder().Build();
        Assert.Equal("http://127.0.0.1:5080", UrlSecurityHelper.GetTrustedPublicOrigin(emptyConfig, devEnv));

        // 2. In Production without config, throws
        Assert.Throws<InvalidOperationException>(() => UrlSecurityHelper.GetTrustedPublicOrigin(emptyConfig, prodEnv));

        // 3. Userinfo in origin throws
        var userinfoConfig = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["App:PublicOrigin"] = "https://user:pass@englishfun.example"
        }).Build();
        Assert.Throws<InvalidOperationException>(() => UrlSecurityHelper.GetTrustedPublicOrigin(userinfoConfig, prodEnv));

        // 4. Valid HTTPS origin in production succeeds
        var validHttpsConfig = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["App:PublicOrigin"] = "https://englishfun.example/extra/path"
        }).Build();
        Assert.Equal("https://englishfun.example", UrlSecurityHelper.GetTrustedPublicOrigin(validHttpsConfig, prodEnv));
    }

    [Fact]
    public async Task SmtpAbsentInProductionFailsClosedWithoutCrashOrLeak()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Smtp:Host"] = "",
            ["Smtp:Username"] = "",
            ["Smtp:Password"] = "",
            ["Database:DataDirectory"] = _envScope.DataDirectory
        }).Build();

        var prodEnv = new FakeHostEnvironment { EnvironmentName = Environments.Production };
        var mailService = new AuthMailService(config, prodEnv, NullLogger<AuthMailService>.Instance);

        var result = await mailService.SendPasswordResetEmailAsync("target@example.test", "https://englishfun.example/reset?token=secret123");

        Assert.False(result.Success);
        Assert.Equal("SMTP service is unconfigured.", result.ErrorMessage);
    }

    [Fact]
    public async Task DevMailPreviewIsSavedUnderIsolatedDataDirectory()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:DataDirectory"] = _envScope.DataDirectory
        }).Build();

        var devEnv = new FakeHostEnvironment { EnvironmentName = Environments.Development };
        var mailService = new AuthMailService(config, devEnv, NullLogger<AuthMailService>.Instance);

        var testUrl = "http://127.0.0.1:5080/Account/ResetPassword?token=test_preview_12345";
        var result = await mailService.SendPasswordResetEmailAsync("preview@example.test", testUrl);

        Assert.True(result.Success);
        Assert.True(result.IsSimulated);

        var previewDir = Path.Combine(_envScope.DataDirectory, "mail-previews");
        Assert.True(Directory.Exists(previewDir));

        var files = Directory.GetFiles(previewDir, "*.json");
        Assert.NotEmpty(files);

        var content = await File.ReadAllTextAsync(files[0]);
        Assert.Contains("preview@example.test", content);
        Assert.Contains(testUrl, content);
    }

    [Fact]
    public async Task SmtpErrorAndTimeoutHandledCleanlyWithoutRetryOrSecretLeak()
    {
        var smtpSecret = "super_secret_smtp_password_999";
        var rawToken = "sensitive_raw_reset_token_abcdef123456";
        var resetUrl = $"https://englishfun.example/Account/ResetPassword?token={rawToken}";

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Smtp:Host"] = "smtp.englishfun.example",
            ["Smtp:Port"] = "587",
            ["Smtp:Username"] = "mailer@englishfun.example",
            ["Smtp:Password"] = smtpSecret,
            ["Smtp:TimeoutMs"] = "150",
            ["Database:DataDirectory"] = _envScope.DataDirectory
        }).Build();

        var prodEnv = new FakeHostEnvironment { EnvironmentName = Environments.Production };

        // 1. SMTP network/auth error: single attempt, no blind retry
        var errorCalls = 0;
        var errorMail = new AuthMailService(
            config,
            prodEnv,
            NullLogger<AuthMailService>.Instance,
            (_, _) =>
            {
                errorCalls++;
                throw new System.Net.Mail.SmtpException("Simulated SMTP rejection");
            });

        var errResult = await errorMail.SendPasswordResetEmailAsync("user@example.test", resetUrl);
        Assert.False(errResult.Success);
        Assert.Equal("SMTP outbound dispatch failed.", errResult.ErrorMessage);
        Assert.Equal(1, errorCalls);
        Assert.DoesNotContain(rawToken, errResult.ErrorMessage ?? "");
        Assert.DoesNotContain(smtpSecret, errResult.ErrorMessage ?? "");

        // 2. SMTP timeout: cancelled via token, single attempt, no blind retry
        var timeoutCalls = 0;
        var timeoutMail = new AuthMailService(
            config,
            prodEnv,
            NullLogger<AuthMailService>.Instance,
            async (_, ct) =>
            {
                timeoutCalls++;
                await Task.Delay(5000, ct);
            });

        var timeoutResult = await timeoutMail.SendPasswordResetEmailAsync("user@example.test", resetUrl);
        Assert.False(timeoutResult.Success);
        Assert.Equal("SMTP outbound dispatch timed out.", timeoutResult.ErrorMessage);
        Assert.Equal(1, timeoutCalls);
        Assert.DoesNotContain(rawToken, timeoutResult.ErrorMessage ?? "");
        Assert.DoesNotContain(smtpSecret, timeoutResult.ErrorMessage ?? "");
    }

    [Fact]
    public async Task DevelopmentSendsRealHtmlEmailViaSmtpWhenGmailCredentialsConfigured()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Smtp:Host"] = "smtp.gmail.com",
            ["Smtp:Port"] = "587",
            ["Smtp:Username"] = "englishfun.demo@gmail.com",
            ["Smtp:Password"] = "abcd efgh ijkl mnop",
            ["Smtp:EnableSsl"] = "true",
            ["Database:DataDirectory"] = _envScope.DataDirectory
        }).Build();

        var devEnv = new FakeHostEnvironment { EnvironmentName = Environments.Development };
        System.Net.Mail.MailMessage? captured = null;
        var mailService = new AuthMailService(
            config,
            devEnv,
            NullLogger<AuthMailService>.Instance,
            (msg, _) =>
            {
                captured = new System.Net.Mail.MailMessage
                {
                    From = msg.From!,
                    Subject = msg.Subject,
                    Body = msg.Body,
                    IsBodyHtml = msg.IsBodyHtml
                };
                foreach (var to in msg.To) captured.To.Add(to);
                return Task.CompletedTask;
            });

        var resetUrl = "http://127.0.0.1:5080/Account/ResetPassword?token=dev_gmail_test_token";
        var result = await mailService.SendPasswordResetEmailAsync("learner@gmail.com", resetUrl);

        Assert.True(result.Success);
        Assert.False(result.IsSimulated);
        Assert.NotNull(captured);
        Assert.True(captured!.IsBodyHtml);
        Assert.Equal("englishfun.demo@gmail.com", captured.From!.Address);
        Assert.Contains("EnglishFun", captured.Body);
        Assert.Contains(resetUrl, captured.Body);
    }

    [Fact]
    public async Task MultipleOutstandingResetLinks_WhenOneUsed_OtherLinksBecomeUnusable()
    {
        var rawToken1 = "multilink_token_11111111111111111111";
        var hash1 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken1))).ToLowerInvariant();
        var rawToken2 = "multilink_token_22222222222222222222";
        var hash2 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken2))).ToLowerInvariant();

        Guid userId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(u => u.Email == "student@demo.local");
            userId = user.Id;

            var sec = await db.AccountSecurities.SingleOrDefaultAsync(s => s.UserId == user.Id);
            if (sec == null)
            {
                sec = new AccountSecurity { UserId = user.Id, SecurityStamp = Guid.NewGuid().ToString("N") };
                db.AccountSecurities.Add(sec);
                await db.SaveChangesAsync();
            }
            var currentStamp = sec.SecurityStamp;

            // Issue two outstanding tokens at the current security stamp
            db.PasswordResetTokens.Add(new PasswordResetToken
            {
                UserId = user.Id,
                TokenHash = hash1,
                SecurityStampAtIssue = currentStamp,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
                UsedAt = null
            });
            db.PasswordResetTokens.Add(new PasswordResetToken
            {
                UserId = user.Id,
                TokenHash = hash2,
                SecurityStampAtIssue = currentStamp,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
                UsedAt = null
            });
            await db.SaveChangesAsync();
        }

        // Before reset, both GET requests are valid
        var get1 = await _client.GetAsync($"/Account/ResetPassword?token={rawToken1}");
        Assert.Equal(HttpStatusCode.OK, get1.StatusCode);
        var html1 = await get1.Content.ReadAsStringAsync();
        Assert.Contains("Thiết lập mật khẩu mới", html1);

        var get2 = await _client.GetAsync($"/Account/ResetPassword?token={rawToken2}");
        Assert.Equal(HttpStatusCode.OK, get2.StatusCode);
        var html2 = await get2.Content.ReadAsStringAsync();
        Assert.Contains("Thiết lập mật khẩu mới", html2);

        // Reset password using Token 1
        var csrf1 = await GetTokenAsync($"/Account/ResetPassword?token={rawToken1}");
        var post1 = await _client.PostAsync("/Account/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf1,
            ["Token"] = rawToken1,
            ["Password"] = "Token1NewSecretPass!123",
            ["ConfirmPassword"] = "Token1NewSecretPass!123"
        }));
        Assert.Equal(HttpStatusCode.Redirect, post1.StatusCode);
        Assert.Contains("/Account/Login", post1.Headers.Location!.ToString());

        // Now Token 2 must be unusable on both GET and POST
        var getStale2 = await _client.GetAsync($"/Account/ResetPassword?token={rawToken2}");
        Assert.Equal(HttpStatusCode.OK, getStale2.StatusCode);
        var htmlStale2 = await getStale2.Content.ReadAsStringAsync();
        Assert.Contains("không hợp lệ, đã được sử dụng hoặc đã hết hạn", WebUtility.HtmlDecode(htmlStale2));
        Assert.DoesNotContain("name=\"Password\"", htmlStale2);

        var csrfForStale = await GetTokenAsync("/Account/Login");
        var postStale2 = await _client.PostAsync("/Account/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrfForStale,
            ["Token"] = rawToken2,
            ["Password"] = "Token2NewSecretPass!123",
            ["ConfirmPassword"] = "Token2NewSecretPass!123"
        }));
        Assert.Equal(HttpStatusCode.OK, postStale2.StatusCode);
        var htmlPost2 = await postStale2.Content.ReadAsStringAsync();
        Assert.Contains("không hợp lệ hoặc đã hết hạn", WebUtility.HtmlDecode(htmlPost2));

        // Replaying Token 1 is also rejected
        var postReplay1 = await _client.PostAsync("/Account/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrfForStale,
            ["Token"] = rawToken1,
            ["Password"] = "Token1ReplayPass!123",
            ["ConfirmPassword"] = "Token1ReplayPass!123"
        }));
        Assert.Equal(HttpStatusCode.OK, postReplay1.StatusCode);
        var htmlReplay1 = await postReplay1.Content.ReadAsStringAsync();
        Assert.Contains("không hợp lệ hoặc đã hết hạn", WebUtility.HtmlDecode(htmlReplay1));

        // Verify database: password was set by Token 1, not Token 2; both tokens are marked used
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId);
            var hasher = new Microsoft.AspNetCore.Identity.PasswordHasher<AppUser>();
            Assert.NotEqual(Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed,
                hasher.VerifyHashedPassword(user, user.PasswordHash, "Token1NewSecretPass!123"));
            Assert.Equal(Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed,
                hasher.VerifyHashedPassword(user, user.PasswordHash, "Token2NewSecretPass!123"));

            var t1 = await db.PasswordResetTokens.AsNoTracking().SingleAsync(t => t.TokenHash == hash1);
            var t2 = await db.PasswordResetTokens.AsNoTracking().SingleAsync(t => t.TokenHash == hash2);
            Assert.NotNull(t1.UsedAt);
            Assert.NotNull(t2.UsedAt);
        }
    }

    [Fact]
    public async Task PasswordChangeFromProfile_RevokesAllOutstandingResetLinks_BothGetAndPostStaleLinksRejected()
    {
        var rawToken1 = "profile_stale_token_111111111111111";
        var hash1 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken1))).ToLowerInvariant();
        var rawToken2 = "profile_stale_token_222222222222222";
        var hash2 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken2))).ToLowerInvariant();

        Guid userId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(u => u.Email == "student@demo.local");
            userId = user.Id;
            user.PasswordHash = new Microsoft.AspNetCore.Identity.PasswordHasher<AppUser>().HashPassword(user, "OldProfilePassword!123");

            var sec = await db.AccountSecurities.SingleOrDefaultAsync(s => s.UserId == user.Id);
            if (sec == null)
            {
                sec = new AccountSecurity { UserId = user.Id, SecurityStamp = Guid.NewGuid().ToString("N") };
                db.AccountSecurities.Add(sec);
                await db.SaveChangesAsync();
            }
            var currentStamp = sec.SecurityStamp;

            db.PasswordResetTokens.Add(new PasswordResetToken
            {
                UserId = user.Id,
                TokenHash = hash1,
                SecurityStampAtIssue = currentStamp,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
                UsedAt = null
            });
            db.PasswordResetTokens.Add(new PasswordResetToken
            {
                UserId = user.Id,
                TokenHash = hash2,
                SecurityStampAtIssue = currentStamp,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
                UsedAt = null
            });
            await db.SaveChangesAsync();
        }

        // Login as student
        await LoginDemoStudentAsync(_client);

        // Change password via Profile
        var profileCsrf = await GetTokenAsync("/Profile");
        var changeRes = await _client.PostAsync("/Profile/ChangePassword", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = profileCsrf,
            ["ChangePassword.CurrentPassword"] = "OldProfilePassword!123",
            ["ChangePassword.NewPassword"] = "NewProfilePassword!123",
            ["ChangePassword.ConfirmPassword"] = "NewProfilePassword!123"
        }));
        Assert.Equal(HttpStatusCode.Redirect, changeRes.StatusCode);
        Assert.Contains("/Account/Login", changeRes.Headers.Location!.ToString());

        // Stale GET on Token 1 and Token 2 must both be rejected
        var get1 = await _client.GetAsync($"/Account/ResetPassword?token={rawToken1}");
        Assert.Equal(HttpStatusCode.OK, get1.StatusCode);
        var htmlGet1 = await get1.Content.ReadAsStringAsync();
        Assert.Contains("không hợp lệ, đã được sử dụng hoặc đã hết hạn", WebUtility.HtmlDecode(htmlGet1));
        Assert.DoesNotContain("name=\"Password\"", htmlGet1);

        var get2 = await _client.GetAsync($"/Account/ResetPassword?token={rawToken2}");
        Assert.Equal(HttpStatusCode.OK, get2.StatusCode);
        var htmlGet2 = await get2.Content.ReadAsStringAsync();
        Assert.Contains("không hợp lệ, đã được sử dụng hoặc đã hết hạn", WebUtility.HtmlDecode(htmlGet2));

        // Stale POST on Token 1 and Token 2 must both be rejected
        var csrfForStale = await GetTokenAsync("/Account/Login");
        var postStale1 = await _client.PostAsync("/Account/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrfForStale,
            ["Token"] = rawToken1,
            ["Password"] = "AttackerStalePassword!123",
            ["ConfirmPassword"] = "AttackerStalePassword!123"
        }));
        Assert.Equal(HttpStatusCode.OK, postStale1.StatusCode);
        var htmlPost1 = await postStale1.Content.ReadAsStringAsync();
        Assert.Contains("không hợp lệ hoặc đã hết hạn", WebUtility.HtmlDecode(htmlPost1));

        var postStale2 = await _client.PostAsync("/Account/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrfForStale,
            ["Token"] = rawToken2,
            ["Password"] = "AttackerStalePassword!123",
            ["ConfirmPassword"] = "AttackerStalePassword!123"
        }));
        Assert.Equal(HttpStatusCode.OK, postStale2.StatusCode);
        var htmlPost2 = await postStale2.Content.ReadAsStringAsync();
        Assert.Contains("không hợp lệ hoặc đã hết hạn", WebUtility.HtmlDecode(htmlPost2));

        // Password remains NewProfilePassword!123
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId);
            var hasher = new Microsoft.AspNetCore.Identity.PasswordHasher<AppUser>();
            Assert.NotEqual(Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed,
                hasher.VerifyHashedPassword(user, user.PasswordHash, "NewProfilePassword!123"));
            Assert.Equal(Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed,
                hasher.VerifyHashedPassword(user, user.PasswordHash, "AttackerStalePassword!123"));
        }
    }

    [Fact]
    public async Task ConcurrentlyIssuedStaleLink_WithOldSecurityStamp_CannotBeUsedEvenIfUsedAtIsNull()
    {
        var rawStaleToken = "concurrent_stale_in_flight_token_xyz";
        var hashStale = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawStaleToken))).ToLowerInvariant();

        Guid userId;
        string oldStamp;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(u => u.Email == "student@demo.local");
            userId = user.Id;

            var sec = await db.AccountSecurities.SingleOrDefaultAsync(s => s.UserId == user.Id);
            if (sec == null)
            {
                sec = new AccountSecurity { UserId = user.Id, SecurityStamp = Guid.NewGuid().ToString("N") };
                db.AccountSecurities.Add(sec);
                await db.SaveChangesAsync();
            }
            oldStamp = sec.SecurityStamp;
        }

        // Now simulate that the account's password was changed or reset, rotating the security stamp
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var sec = await db.AccountSecurities.SingleAsync(s => s.UserId == userId);
            sec.SecurityStamp = Guid.NewGuid().ToString("N");
            sec.UpdatedAt = DateTime.UtcNow;

            var user = await db.Users.SingleAsync(u => u.Id == userId);
            user.PasswordHash = new Microsoft.AspNetCore.Identity.PasswordHasher<AppUser>().HashPassword(user, "LegitPasswordAfterChange!123");
            await db.SaveChangesAsync();
        }

        // Now simulate the concurrent in-flight ForgotPassword request finishing AFTER the password change:
        // It persists with SecurityStampAtIssue = oldStamp and UsedAt = null!
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.PasswordResetTokens.Add(new PasswordResetToken
            {
                UserId = userId,
                TokenHash = hashStale,
                SecurityStampAtIssue = oldStamp, // Stale stamp at issuance!
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
                UsedAt = null // Crucial: UsedAt is still null!
            });
            await db.SaveChangesAsync();
        }

        // GET must reject the stale token due to stamp mismatch
        var getRes = await _client.GetAsync($"/Account/ResetPassword?token={rawStaleToken}");
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);
        var getHtml = await getRes.Content.ReadAsStringAsync();
        Assert.Contains("không hợp lệ, đã được sử dụng hoặc đã hết hạn", WebUtility.HtmlDecode(getHtml));
        Assert.DoesNotContain("name=\"Password\"", getHtml);

        // POST must reject the stale token due to stamp mismatch
        var csrf = await GetTokenAsync("/Account/Login");
        var postRes = await _client.PostAsync("/Account/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf,
            ["Token"] = rawStaleToken,
            ["Password"] = "MaliciousOverridePass!123",
            ["ConfirmPassword"] = "MaliciousOverridePass!123"
        }));
        Assert.Equal(HttpStatusCode.OK, postRes.StatusCode);
        var postHtml = await postRes.Content.ReadAsStringAsync();
        Assert.Contains("không hợp lệ hoặc đã hết hạn", WebUtility.HtmlDecode(postHtml));

        // User's password must remain untouched
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId);
            var hasher = new Microsoft.AspNetCore.Identity.PasswordHasher<AppUser>();
            Assert.NotEqual(Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed,
                hasher.VerifyHashedPassword(user, user.PasswordHash, "LegitPasswordAfterChange!123"));
            Assert.Equal(Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed,
                hasher.VerifyHashedPassword(user, user.PasswordHash, "MaliciousOverridePass!123"));
        }
    }

    [Fact]
    public async Task ConcurrentResetRequests_OnlyOneWins_OtherFailsSafely()
    {
        var raw1 = "concurrent_race_token_1111111111111111";
        var hash1 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw1))).ToLowerInvariant();
        var raw2 = "concurrent_race_token_2222222222222222";
        var hash2 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw2))).ToLowerInvariant();

        Guid userId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(u => u.Email == "student@demo.local");
            userId = user.Id;

            var sec = await db.AccountSecurities.SingleOrDefaultAsync(s => s.UserId == user.Id);
            if (sec == null)
            {
                sec = new AccountSecurity { UserId = user.Id, SecurityStamp = Guid.NewGuid().ToString("N") };
                db.AccountSecurities.Add(sec);
                await db.SaveChangesAsync();
            }
            var currentStamp = sec.SecurityStamp;

            db.PasswordResetTokens.Add(new PasswordResetToken
            {
                UserId = user.Id,
                TokenHash = hash1,
                SecurityStampAtIssue = currentStamp,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
                UsedAt = null
            });
            db.PasswordResetTokens.Add(new PasswordResetToken
            {
                UserId = user.Id,
                TokenHash = hash2,
                SecurityStampAtIssue = currentStamp,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
                UsedAt = null
            });
            await db.SaveChangesAsync();
        }

        using var client1 = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        using var client2 = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });

        var csrf1 = await GetTokenAsync(client1, "/Account/Login");
        var csrf2 = await GetTokenAsync(client2, "/Account/Login");

        var content1 = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf1,
            ["Token"] = raw1,
            ["Password"] = "RaceWinnerPass1!123",
            ["ConfirmPassword"] = "RaceWinnerPass1!123"
        });

        var content2 = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf2,
            ["Token"] = raw2,
            ["Password"] = "RaceWinnerPass2!123",
            ["ConfirmPassword"] = "RaceWinnerPass2!123"
        });

        // Fire both reset requests concurrently
        var task1 = client1.PostAsync("/Account/ResetPassword", content1);
        var task2 = client2.PostAsync("/Account/ResetPassword", content2);
        await Task.WhenAll(task1, task2);

        var res1 = await task1;
        var res2 = await task2;

        var redirects = new[] { res1, res2 }.Count(r => r.StatusCode == HttpStatusCode.Redirect);
        Assert.Equal(1, redirects);

        // Verify the loser was rejected safely
        var nonRedirect = res1.StatusCode == HttpStatusCode.Redirect ? res2 : res1;
        Assert.Equal(HttpStatusCode.OK, nonRedirect.StatusCode);
        var htmlNonRedirect = await nonRedirect.Content.ReadAsStringAsync();
        Assert.True(
            htmlNonRedirect.Contains("không hợp lệ hoặc đã hết hạn") ||
            htmlNonRedirect.Contains("xung đột tranh chấp") ||
            htmlNonRedirect.Contains("Hệ thống đang bận"));

        // Verify database: the winning password is active, the losing password is not
        var winningPassword = res1.StatusCode == HttpStatusCode.Redirect ? "RaceWinnerPass1!123" : "RaceWinnerPass2!123";
        var losingPassword = res1.StatusCode == HttpStatusCode.Redirect ? "RaceWinnerPass2!123" : "RaceWinnerPass1!123";

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId);
            var hasher = new Microsoft.AspNetCore.Identity.PasswordHasher<AppUser>();
            Assert.NotEqual(Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed,
                hasher.VerifyHashedPassword(user, user.PasswordHash, winningPassword));
            Assert.Equal(Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed,
                hasher.VerifyHashedPassword(user, user.PasswordHash, losingPassword));

            var t1 = await db.PasswordResetTokens.AsNoTracking().SingleAsync(t => t.TokenHash == hash1);
            var t2 = await db.PasswordResetTokens.AsNoTracking().SingleAsync(t => t.TokenHash == hash2);
            Assert.NotNull(t1.UsedAt);
            Assert.NotNull(t2.UsedAt);
        }
    }

    [Fact]
    public async Task PasswordReset_InvalidatesExistingCookieSessionsViaStampRotation()
    {
        var rawToken = "session_invalidation_token_999999999";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken))).ToLowerInvariant();

        Guid userId;
        string initialStamp;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(u => u.Email == "student@demo.local");
            userId = user.Id;

            var sec = await db.AccountSecurities.SingleOrDefaultAsync(s => s.UserId == user.Id);
            if (sec == null)
            {
                sec = new AccountSecurity { UserId = user.Id, SecurityStamp = Guid.NewGuid().ToString("N") };
                db.AccountSecurities.Add(sec);
                await db.SaveChangesAsync();
            }
            initialStamp = sec.SecurityStamp;

            db.PasswordResetTokens.Add(new PasswordResetToken
            {
                UserId = user.Id,
                TokenHash = hash,
                SecurityStampAtIssue = initialStamp,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
                UsedAt = null
            });
            await db.SaveChangesAsync();
        }

        // Establish an authenticated session for student in userClient
        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        await LoginDemoStudentAsync(userClient);

        // Verify session is active: GET /Profile succeeds (200 OK)
        var profileBefore = await userClient.GetAsync("/Profile");
        Assert.Equal(HttpStatusCode.OK, profileBefore.StatusCode);

        // Perform password reset using a separate client
        using var resetClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        var csrf = await GetTokenAsync(resetClient, "/Account/Login");
        var resetRes = await resetClient.PostAsync("/Account/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf,
            ["Token"] = rawToken,
            ["Password"] = "BrandNewSessionPass!123",
            ["ConfirmPassword"] = "BrandNewSessionPass!123"
        }));
        Assert.Equal(HttpStatusCode.Redirect, resetRes.StatusCode);

        // Now userClient's session must be rejected because SecurityStamp rotated
        var profileAfter = await userClient.GetAsync("/Profile");
        Assert.Equal(HttpStatusCode.Redirect, profileAfter.StatusCode);
        Assert.Contains("/Account/Login", profileAfter.Headers.Location!.ToString());
    }

    [Fact]
    public async Task AuthMailService_DispatchesViaHttpsWebhookInProduction()
    {
        string? capturedBody = null;
        Uri? capturedUri = null;
        var handler = new WebhookTestHandler(async (req, ct) =>
        {
            capturedUri = req.RequestUri;
            capturedBody = await req.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"ok\":true}", Encoding.UTF8, "application/json")
            };
        });

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Email:WebhookUrl"] = "https://script.google.com/macros/s/test-deploy/exec",
            ["Email:WebhookSecret"] = "test-webhook-secret",
            ["Database:DataDirectory"] = _envScope.DataDirectory
        }).Build();

        var prodEnv = new FakeHostEnvironment { EnvironmentName = Environments.Production };
        var factory = new SingleClientFactory(new HttpClient(handler));
        var mailService = new AuthMailService(config, prodEnv, NullLogger<AuthMailService>.Instance, factory);

        var resetUrl = "https://englishfun-ktb.onrender.com/Account/ResetPassword?token=abc123";
        var result = await mailService.SendPasswordResetEmailAsync("user@example.com", resetUrl);

        Assert.True(result.Success);
        Assert.False(result.IsSimulated);
        Assert.Equal("https://script.google.com/macros/s/test-deploy/exec", capturedUri?.ToString());
        Assert.NotNull(capturedBody);
        Assert.Contains("test-webhook-secret", capturedBody);
        Assert.Contains("user@example.com", capturedBody);
        Assert.Contains("ResetPassword", capturedBody);
    }

    private sealed class WebhookTestHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> fn) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            fn(request, cancellationToken);
    }

    private sealed class SingleClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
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
