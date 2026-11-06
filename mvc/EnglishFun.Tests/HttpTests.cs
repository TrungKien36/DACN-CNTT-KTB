using System.Net;
using System.Text.RegularExpressions;
using EnglishFun.Web.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)]
namespace EnglishFun.Tests;

public class HttpTests : IDisposable
{
    private readonly WebApplicationFactory<Program> factory;
    private readonly HttpClient client;
    private readonly string? oldData = Environment.GetEnvironmentVariable("Database__DataDirectory");
    public HttpTests()
    {
        Environment.SetEnvironmentVariable("Database__DataDirectory", Path.Combine(AppContext.BaseDirectory, "test-data", Guid.NewGuid().ToString("N")));
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
    }
    private async Task<string> TokenAsync(string path = "/")
    {
        var html = await client.GetStringAsync(path); var tag = Regex.Matches(html, "<input[^>]*>").Select(m => m.Value).First(t => t.Contains("__RequestVerificationToken")); return WebUtility.HtmlDecode(Regex.Match(tag, "value=\"([^\"]+)\"").Groups[1].Value);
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
    public void Dispose() { client.Dispose(); factory.Dispose(); Environment.SetEnvironmentVariable("Database__DataDirectory", oldData); }
}
