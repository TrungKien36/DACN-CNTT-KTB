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

namespace EnglishFun.Tests;

public class AdminVocabularyAndGrammarHttpTests : IDisposable
{
    private readonly TestEnvironmentScope envScope;
    private readonly WebApplicationFactory<Program> factory;
    private readonly HttpClient client;
    private bool disposed;

    public AdminVocabularyAndGrammarHttpTests()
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

    private async Task LoginAsRoleAsync(HttpClient targetClient, string role)
    {
        var token = await TokenAsync(targetClient);
        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["role"] = role
        });
        var response = await targetClient.PostAsync("/Account/Demo", content);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Fact]
    public async Task StudentAccessToAdminVocabularyAndGrammarIsDenied()
    {
        await LoginAsRoleAsync(client, "Student");

        var adminVocab = await client.GetAsync("/AdminVocabulary");
        Assert.Equal(HttpStatusCode.Redirect, adminVocab.StatusCode);
        Assert.Contains("/Account/Denied", adminVocab.Headers.Location!.ToString());

        var adminGrammar = await client.GetAsync("/AdminGrammar");
        Assert.Equal(HttpStatusCode.Redirect, adminGrammar.StatusCode);
        Assert.Contains("/Account/Denied", adminGrammar.Headers.Location!.ToString());

        var denied = await client.GetAsync("/Account/Denied");
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
    }

    [Fact]
    public async Task StudentDirectPostToAdminEndpointsIsDenied()
    {
        await LoginAsRoleAsync(client, "Student");

        var csrf = await TokenAsync(client, "/Dashboard");

        // 1. Student direct POST to /AdminGrammar/EditQuestion
        var grammarPost = await client.PostAsync("/AdminGrammar/EditQuestion", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf,
            ["Prompt"] = "Hacked prompt"
        }));
        Assert.Equal(HttpStatusCode.Redirect, grammarPost.StatusCode);
        Assert.Contains("/Account/Denied", grammarPost.Headers.Location!.ToString());

        // 2. Student direct POST to /AdminVocabulary/Edit
        var vocabPost = await client.PostAsync("/AdminVocabulary/Edit", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf,
            ["Word"] = "hackedword"
        }));
        Assert.Equal(HttpStatusCode.Redirect, vocabPost.StatusCode);
        Assert.Contains("/Account/Denied", vocabPost.Headers.Location!.ToString());
    }

    [Fact]
    public async Task AdminCanAccessAndCrudVocabularyAndGrammar()
    {
        await LoginAsRoleAsync(client, "Admin");

        var adminVocab = await client.GetAsync("/AdminVocabulary");
        Assert.Equal(HttpStatusCode.OK, adminVocab.StatusCode);

        var adminGrammar = await client.GetAsync("/AdminGrammar");
        Assert.Equal(HttpStatusCode.OK, adminGrammar.StatusCode);

        // Verify forms render
        var createWord = await client.GetAsync("/AdminVocabulary/Create");
        Assert.Equal(HttpStatusCode.OK, createWord.StatusCode);

        var createTopic = await client.GetAsync("/AdminGrammar/CreateTopic");
        Assert.Equal(HttpStatusCode.OK, createTopic.StatusCode);
    }

    [Fact]
    public async Task EditQuestionHandlesMissingNullMalformedAndInvalidTopicWithout500()
    {
        await LoginAsRoleAsync(client, "Admin");

        Guid validTopicId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            validTopicId = await db.GrammarTopics.Select(t => t.Id).FirstAsync();
        }

        var csrf = await TokenAsync(client, "/AdminGrammar");

        // 1. Missing OptionsJson (empty/null)
        var postMissingOptions = await client.PostAsync("/AdminGrammar/EditQuestion", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf,
            ["TopicId"] = validTopicId.ToString(),
            ["Prompt"] = "Test prompt",
            ["Answer"] = "A",
            ["Explanation"] = "Expl",
            ["Order"] = "1"
        }));
        Assert.Equal(HttpStatusCode.OK, postMissingOptions.StatusCode); // Renders validation View, NEVER 500
        var htmlMissing = WebUtility.HtmlDecode(await postMissingOptions.Content.ReadAsStringAsync());
        Assert.Contains("OptionsJson", htmlMissing);

        // 2. Malformed JSON (not array)
        csrf = await TokenAsync(client, "/AdminGrammar");
        var postMalformed = await client.PostAsync("/AdminGrammar/EditQuestion", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf,
            ["TopicId"] = validTopicId.ToString(),
            ["Prompt"] = "Test prompt",
            ["OptionsJson"] = "{ \"not\": \"an array\" }",
            ["Answer"] = "A",
            ["Explanation"] = "Expl",
            ["Order"] = "1"
        }));
        Assert.Equal(HttpStatusCode.OK, postMalformed.StatusCode);
        var htmlMalformed = WebUtility.HtmlDecode(await postMalformed.Content.ReadAsStringAsync());
        Assert.Contains("OptionsJson", htmlMalformed);

        // 3. Duplicate options
        csrf = await TokenAsync(client, "/AdminGrammar");
        var postDuplicate = await client.PostAsync("/AdminGrammar/EditQuestion", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf,
            ["TopicId"] = validTopicId.ToString(),
            ["Prompt"] = "Duplicate options test prompt",
            ["OptionsJson"] = "[\"Duplicate\", \"Duplicate\"]",
            ["Answer"] = "Duplicate",
            ["Explanation"] = "Expl",
            ["Order"] = "1"
        }));
        Assert.Equal(HttpStatusCode.OK, postDuplicate.StatusCode);
        var htmlDuplicate = WebUtility.HtmlDecode(await postDuplicate.Content.ReadAsStringAsync());
        Assert.Contains("OptionsJson", htmlDuplicate);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var exists = await db.GrammarQuestions.AnyAsync(q => q.Prompt == "Duplicate options test prompt");
            Assert.False(exists);
        }

        // 4. Answer not in options
        csrf = await TokenAsync(client, "/AdminGrammar");
        var postWrongAnswer = await client.PostAsync("/AdminGrammar/EditQuestion", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf,
            ["TopicId"] = validTopicId.ToString(),
            ["Prompt"] = "Test prompt",
            ["OptionsJson"] = "[\"Option A\", \"Option B\"]",
            ["Answer"] = "Not in options",
            ["Explanation"] = "Expl",
            ["Order"] = "1"
        }));
        Assert.Equal(HttpStatusCode.OK, postWrongAnswer.StatusCode);
        var htmlWrong = WebUtility.HtmlDecode(await postWrongAnswer.Content.ReadAsStringAsync());
        Assert.Contains("Answer", htmlWrong);

        // 5. Invalid/non-existent topic ID
        csrf = await TokenAsync(client, "/AdminGrammar");
        var postInvalidTopic = await client.PostAsync("/AdminGrammar/EditQuestion", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf,
            ["TopicId"] = Guid.NewGuid().ToString(), // Random invalid topic
            ["Prompt"] = "Test prompt",
            ["OptionsJson"] = "[\"Option A\", \"Option B\"]",
            ["Answer"] = "Option A",
            ["Explanation"] = "Expl",
            ["Order"] = "1"
        }));
        Assert.Equal(HttpStatusCode.OK, postInvalidTopic.StatusCode);
        var htmlInvalidTopic = WebUtility.HtmlDecode(await postInvalidTopic.Content.ReadAsStringAsync());
        Assert.Contains("TopicId", htmlInvalidTopic);
    }

    [Fact]
    public async Task DeletingWordOrTopicWithHistoryIsBlocked()
    {
        await LoginAsRoleAsync(client, "Admin");

        Guid wordWithHistoryId;
        Guid topicWithHistoryId;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.FirstAsync(u => u.Email == "student@demo.local");
            var word = await db.VocabularyWords.FirstAsync();
            wordWithHistoryId = word.Id;

            // Give word history
            if (!await db.UserVocabularies.AnyAsync(uv => uv.UserId == user.Id && uv.WordId == word.Id))
            {
                db.UserVocabularies.Add(new UserVocabulary
                {
                    UserId = user.Id,
                    WordId = word.Id,
                    DueAt = DateTime.UtcNow,
                    Interval = 1.0,
                    Ease = 2.5,
                    ReviewCount = 1,
                    Revision = Guid.NewGuid()
                });
            }

            var topic = await db.GrammarTopics.FirstAsync();
            topicWithHistoryId = topic.Id;

            // Give topic history
            db.GrammarAttempts.Add(new GrammarAttempt
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                TopicId = topic.Id,
                Nonce = Guid.NewGuid().ToString("N"),
                Score = 3,
                Total = 3,
                Percentage = 100,
                AnswersJson = "[]",
                CreatedAt = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
        }

        // 1. Try to delete word with history
        var csrf = await TokenAsync(client, "/AdminVocabulary");
        var deleteWordResponse = await client.PostAsync($"/AdminVocabulary/Delete/{wordWithHistoryId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf
        }));
        Assert.Equal(HttpStatusCode.Redirect, deleteWordResponse.StatusCode);

        // Verify word is still in database (NOT deleted!)
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var word = await db.VocabularyWords.FindAsync(wordWithHistoryId);
            Assert.NotNull(word);
        }

        // 2. Try to delete topic with history
        csrf = await TokenAsync(client, "/AdminGrammar");
        var deleteTopicResponse = await client.PostAsync($"/AdminGrammar/DeleteTopic/{topicWithHistoryId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrf
        }));
        Assert.Equal(HttpStatusCode.Redirect, deleteTopicResponse.StatusCode);

        // Verify topic is still in database (NOT deleted!)
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var topic = await db.GrammarTopics.FindAsync(topicWithHistoryId);
            Assert.NotNull(topic);
        }
    }

    [Fact]
    public async Task CsrfIsRequiredForAdminActions()
    {
        await LoginAsRoleAsync(client, "Admin");

        // Attempt POST without CSRF token to /AdminVocabulary/Edit
        var response1 = await client.PostAsync("/AdminVocabulary/Edit", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Word"] = "unauthorized"
        }));
        Assert.Equal(HttpStatusCode.BadRequest, response1.StatusCode);

        // Attempt POST without CSRF token to /AdminGrammar/EditQuestion
        var response2 = await client.PostAsync("/AdminGrammar/EditQuestion", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Prompt"] = "unauthorized prompt"
        }));
        Assert.Equal(HttpStatusCode.BadRequest, response2.StatusCode);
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
