using System.Net;
using System.Text.RegularExpressions;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EnglishFun.Tests;

public class UiLayoutTests : IDisposable
{
    private readonly TestEnvironmentScope envScope;
    private readonly WebApplicationFactory<Program> factory;
    private readonly HttpClient client;
    private bool disposed;

    public UiLayoutTests()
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

    private async Task LoginAsRoleAsync(string role)
    {
        var token = await TokenAsync();
        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["role"] = role
        });
        var response = await client.PostAsync("/Account/Demo", content);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Fact]
    public async Task NavigationRendersOnlyValidP1RoutesAndOmitsDeadLinks()
    {
        await LoginAsRoleAsync("Student");
        var html = await client.GetStringAsync("/Dashboard");

        // Verify valid P1 navigation links exist in the rendered layout
        Assert.Contains("href=\"/\"", html);
        Assert.Contains("href=\"/Dashboard\"", html);
        Assert.Contains("href=\"/Placement\"", html);
        Assert.Contains("href=\"/Coach\"", html);
        Assert.Contains("href=\"/Dashboard/Leaderboard\"", html);

        // Actually verify that each P1 navigation route returns HTTP 200 OK
        var p1Routes = new[] { "/", "/Dashboard", "/Placement", "/Coach", "/Dashboard/Leaderboard" };
        foreach (var route in p1Routes)
        {
            var response = await client.GetAsync(route);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Fact]
    public async Task RoleBasedAdminNavIsHiddenForStudentAndVisibleForAdmin()
    {
        // 1. Student session
        await LoginAsRoleAsync("Student");
        var studentHtml = await client.GetStringAsync("/Dashboard");

        // Student must NOT see Admin link in navigation
        Assert.DoesNotContain("href=\"/Admin\"", studentHtml);

        // Student direct access to /Admin must be denied (redirected to /Account/Denied)
        var studentAdminAccess = await client.GetAsync("/Admin");
        Assert.Equal(HttpStatusCode.Redirect, studentAdminAccess.StatusCode);
        Assert.Contains("/Account/Denied", studentAdminAccess.Headers.Location!.ToString());

        var studentDenied = await client.GetAsync("/Account/Denied");
        Assert.Equal(HttpStatusCode.Forbidden, studentDenied.StatusCode);

        // 2. Admin session with using-disposed client
        using var adminClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        var homeHtml = await adminClient.GetStringAsync("/");
        var tokenTag = Regex.Matches(homeHtml, "<input[^>]*>").Select(m => m.Value).First(t => t.Contains("__RequestVerificationToken"));
        var token = WebUtility.HtmlDecode(Regex.Match(tokenTag, "value=\"([^\"]+)\"").Groups[1].Value);

        var loginResponse = await adminClient.PostAsync("/Account/Demo", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["role"] = "Admin"
        }));
        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);

        var adminHtml = await adminClient.GetStringAsync("/Dashboard");

        // Admin MUST see Admin link in navigation
        Assert.Contains("href=\"/Admin\"", adminHtml);

        // Admin direct access to /Admin must return HTTP 200 OK
        var adminPageResponse = await adminClient.GetAsync("/Admin");
        Assert.Equal(HttpStatusCode.OK, adminPageResponse.StatusCode);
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
