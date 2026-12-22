using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using System.Net;
using System.Text;
using System.Text.Json;

namespace EnglishFun.Tests;

public class CoachTests
{
    private sealed class RecordingAdapter : HttpMessageHandler
    {
        public string? Path { get; private set; }
        public int Calls { get; private set; }
        public bool IncludeAcousticScores { get; set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Path = request.RequestUri?.AbsolutePath;
            var result = new CoachResult("live", "B1", null,
                new Dictionary<string, double?> { ["grammar"] = 6,
                    ["pronunciation"] = IncludeAcousticScores ? 9 : null,
                    ["fluency"] = IncludeAcousticScores ? 9 : null },
                new List<Correction>(), "Practice English every day.", "Ước lượng từ văn bản; chưa đo phát âm.",
                Path is "/speaking/text" or "/speaking/audio" ? "Practice English every day." : null);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(result), Encoding.UTF8, "application/json")
            });
        }
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "EnglishFun.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    [Fact]
    public async Task FallbackIsLabeledAndNeverInventsSpeechMeasurements()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:Demo"] = "true",
            ["Ai:BaseUrl"] = "",
            ["Ai:ServiceKey"] = ""
        }).Build();

        var env = new TestHostEnvironment { EnvironmentName = Environments.Development };
        var service = new CoachService(new HttpClient(), config, env);

        var result = await service.EvaluateAsync(new CoachInput { Kind = "speaking", Text = "I is learning English every day." }, CancellationToken.None);

        Assert.Equal("mock", result.Mode);
        Assert.Null(result.Cefr);
        Assert.Null(result.EstimatedBand);
        Assert.Null(result.Scores["grammar"]);
        Assert.Null(result.Scores["vocabulary"]);
        Assert.Null(result.Scores["pronunciation"]);
        Assert.Null(result.Scores["fluency"]);
        Assert.Contains("I am", result.Rewrite);
        Assert.Contains("minh họa", result.Disclaimer);
    }

    [Theory]
    [InlineData("speaking", "/speaking/text", "Development")]
    [InlineData("writing", "/writing", "Development")]
    [InlineData("speaking", "/speaking/text", "Production")]
    [InlineData("writing", "/writing", "Production")]
    public async Task LiveTextAdapterUsesSkillSpecificRoute(string kind, string route, string environment)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:Demo"] = "false",
            ["Ai:BaseUrl"] = environment == "Production" ? "https://example.invalid/" : "http://127.0.0.1:9999/",
            ["Ai:ServiceKey"] = "fixture-only"
        }).Build();
        var adapter = new RecordingAdapter();
        var service = new CoachService(new HttpClient(adapter), config,
            new TestHostEnvironment { EnvironmentName = environment });
        var result = await service.EvaluateAsync(new CoachInput
        {
            Kind = kind, Exam = "general", Text = "Practice English every day."
        }, CancellationToken.None);
        Assert.Equal(route, adapter.Path);
        Assert.Equal("live", result.Mode);
        Assert.Equal(kind == "speaking" ? "Practice English every day." : null, result.Transcript);
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task DemoFlagPreventsConfiguredAdapterCallsForTextAndAudio(string environment)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:Demo"] = "true",
            ["Ai:BaseUrl"] = "https://example.invalid/",
            ["Ai:ServiceKey"] = "fixture-only"
        }).Build();
        var adapter = new RecordingAdapter();
        var service = new CoachService(new HttpClient(adapter), config,
            new TestHostEnvironment { EnvironmentName = environment });
        Assert.True(service.IsDemoMode());
        var text = await service.EvaluateAsync(new CoachInput
        {
            Kind = "speaking", Exam = "general", Text = "Practice English every day."
        }, CancellationToken.None);
        Assert.Equal("mock", text.Mode);
        Assert.Equal(0, adapter.Calls);
        await Assert.ThrowsAsync<RuleException>(() => service.AudioStreamAsync(
            new MemoryStream(new byte[] { 1, 2, 3 }), "audio/webm", "general", CancellationToken.None));
        Assert.Equal(0, adapter.Calls);
    }

    [Fact]
    public async Task LiveModeWithoutAdapterConfigurationFailsClosed()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:Demo"] = "false", ["Ai:BaseUrl"] = "", ["Ai:ServiceKey"] = ""
        }).Build();
        var adapter = new RecordingAdapter();
        var service = new CoachService(new HttpClient(adapter), config, new TestHostEnvironment());
        Assert.False(service.IsDemoMode());
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.EvaluateAsync(new CoachInput
        {
            Kind = "writing", Exam = "general", Text = "Practice English every day."
        }, CancellationToken.None));
        Assert.Equal(0, adapter.Calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TranscriptOnlyAdapterCannotSupplyAcousticScores(bool audio)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:Demo"] = "false", ["Ai:BaseUrl"] = "http://127.0.0.1:9999/",
            ["Ai:ServiceKey"] = "fixture-only"
        }).Build();
        var adapter = new RecordingAdapter { IncludeAcousticScores = true };
        var service = new CoachService(new HttpClient(adapter), config, new TestHostEnvironment());
        var result = audio
            ? await service.AudioStreamAsync(new MemoryStream([1, 2, 3]), "audio/webm", "general", CancellationToken.None)
            : await service.EvaluateAsync(new CoachInput
            {
                Kind = "speaking", Exam = "general", Text = "Practice English every day."
            }, CancellationToken.None);
        Assert.Equal(audio ? "/speaking/audio" : "/speaking/text", adapter.Path);
        Assert.Equal(6, result.Scores["grammar"]);
        Assert.Null(result.Scores["pronunciation"]);
        Assert.Null(result.Scores["fluency"]);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task UpstreamHttpStatusErrorsAndDisconnectsAreRejectedCleanly(HttpStatusCode statusCode)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:Demo"] = "false",
            ["Ai:BaseUrl"] = "http://127.0.0.1:9999/",
            ["Ai:ServiceKey"] = "fixture-only"
        }).Build();

        var handler = new DelegateHandler((_, _) => Task.FromResult(new HttpResponseMessage(statusCode)));
        var service = new CoachService(new HttpClient(handler), config, new TestHostEnvironment());

        await Assert.ThrowsAsync<HttpRequestException>(() => service.EvaluateAsync(new CoachInput
        {
            Kind = "writing",
            Exam = "ielts",
            Text = "This essay tests upstream status code handling."
        }, CancellationToken.None));
    }

    [Fact]
    public async Task ContractPayloadAndServiceKeyMatchAiServiceSpecification()
    {
        string? capturedHeader = null;
        string? capturedJson = null;

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:Demo"] = "false",
            ["Ai:BaseUrl"] = "http://127.0.0.1:9999/",
            ["Ai:ServiceKey"] = "contract-secret-key"
        }).Build();

        var handler = new DelegateHandler(async (req, ct) =>
        {
            capturedHeader = req.Headers.TryGetValues("x-service-key", out var vals) ? vals.Single() : null;
            capturedJson = await req.Content!.ReadAsStringAsync(ct);
            var res = new CoachResult(
                "live",
                "B2",
                6.5,
                new Dictionary<string, double?> { ["grammar"] = 6.5, ["vocabulary"] = 6.5, ["coherence"] = 6.5, ["fluency"] = null, ["pronunciation"] = null },
                [new Correction("He go", "He goes", "Chia động từ số ít.")],
                "He goes to work every day.",
                "Ước lượng từ văn bản; không phải chứng chỉ.",
                "He go to work every day.");
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(res), Encoding.UTF8, "application/json")
            };
        });

        var service = new CoachService(new HttpClient(handler), config, new TestHostEnvironment());
        var result = await service.EvaluateAsync(new CoachInput
        {
            Kind = "speaking",
            Exam = "ielts",
            Text = "He go to work every day."
        }, CancellationToken.None);

        Assert.Equal("contract-secret-key", capturedHeader);
        Assert.NotNull(capturedJson);
        using var doc = JsonDocument.Parse(capturedJson!);
        Assert.Equal("He go to work every day.", doc.RootElement.GetProperty("text").GetString());
        Assert.Equal("ielts", doc.RootElement.GetProperty("exam").GetString());
        Assert.Equal("live", result.Mode);
        Assert.Equal("B2", result.Cefr);
        Assert.Null(result.Scores["pronunciation"]);
        Assert.Null(result.Scores["fluency"]);
    }

    [Fact]
    public async Task OffTopicSubmissionDetectsMismatchAndGeneratesTopicAlignedRewrite()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:Demo"] = "true"
        }).Build();

        var service = new CoachService(new HttpClient(), config, new TestHostEnvironment());
        var daLatEssay = "Last summer, I went to Da Lat with my best friends. It was the most memorable journey of my life. We took a night bus from Ho Chi Minh City and arrived early in the morning. The weather was very cold and foggy.";

        // 1. Submitted under "Giới thiệu bản thân & Mục tiêu nghề nghiệp" -> Must detect Off-Topic (Lạc đề) and rewrite for Career Goals
        var offTopicResult = await service.EvaluateAsync(new CoachInput
        {
            Kind = "speaking",
            Exam = "general",
            TopicTitle = "Giới thiệu bản thân & Mục tiêu nghề nghiệp",
            TopicPrompt = "Introduce yourself, your current field of study or work, and explain how improving your English communication will support your career goals over the next three years.",
            Text = daLatEssay
        }, CancellationToken.None);

        Assert.Contains(offTopicResult.Feedback, f => f.Reason.Contains("Lạc đề", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain("Da Lat", offTopicResult.Rewrite, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("English communication", offTopicResult.Rewrite, StringComparison.OrdinalIgnoreCase);

        // 2. Submitted under "Hành trình đáng nhớ nhất của bạn" -> Must recognize On-Topic and upgrade vocabulary in the Da Lat essay
        var onTopicResult = await service.EvaluateAsync(new CoachInput
        {
            Kind = "writing",
            Exam = "general",
            TopicTitle = "Hành trình đáng nhớ nhất của bạn",
            TopicPrompt = "Describe a memorable journey you have taken and explain why it had a lasting impact on you.",
            Text = daLatEssay
        }, CancellationToken.None);

        Assert.DoesNotContain(onTopicResult.Feedback, f => f.Reason.Contains("Lạc đề", StringComparison.OrdinalIgnoreCase));
        Assert.Contains("remarkably chilly and misty", onTopicResult.Rewrite, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("writing")]
    [InlineData("speaking")]
    public async Task CloudOpenAiCompatibleAdapterEvaluatesWritingAndSpeakingInProduction(string kind)
    {
        string? capturedPath = null;
        string? capturedAuth = null;
        var handler = new DelegateHandler((req, _) =>
        {
            capturedPath = req.RequestUri?.AbsolutePath;
            capturedAuth = req.Headers.Authorization?.ToString();
            var contentJson = JsonSerializer.Serialize(new
            {
                mode = "live",
                cefr = "B2",
                estimatedBand = 6.5,
                scores = new { grammar = 6.5, vocabulary = 7.0, coherence = 6.0, fluency = (double?)null, pronunciation = (double?)null },
                feedback = new[]
                {
                    new { original = "very good", suggestion = "highly beneficial", reason = "Dùng từ học thuật tự nhiên hơn." }
                },
                rewrite = "Learning English consistently is highly beneficial for long-term career advancement.",
                disclaimer = "Ước lượng học tập."
            });
            var payload = JsonSerializer.Serialize(new
            {
                choices = new[] { new { message = new { content = contentJson } } }
            });
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            });
        });

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:Demo"] = "false",
            ["Ai:CloudApiUrl"] = "https://api.groq.com/openai/v1",
            ["Ai:CloudApiKey"] = "test-cloud-key",
            ["Ai:CloudModel"] = "llama-3.3-70b-versatile"
        }).Build();

        var service = new CoachService(new HttpClient(handler), config,
            new TestHostEnvironment { EnvironmentName = Environments.Production });
        var result = await service.EvaluateAsync(new CoachInput
        {
            Kind = kind,
            Exam = "ielts",
            Text = "Learning English every day is very good for my future career."
        }, CancellationToken.None);

        Assert.Equal("/openai/v1/chat/completions", capturedPath);
        Assert.Equal("Bearer test-cloud-key", capturedAuth);
        Assert.Equal("live", result.Mode);
        Assert.Equal("B2", result.Cefr);
        Assert.Equal(6.5, result.EstimatedBand);
        Assert.Equal(6.5, result.Scores["grammar"]);
        Assert.Null(result.Scores["pronunciation"]);
        Assert.Null(result.Scores["fluency"]);
        Assert.Contains("Cloud AI", result.Disclaimer);
        Assert.Equal(kind == "speaking" ? "Learning English every day is very good for my future career." : null, result.Transcript);
    }

    [Fact]
    public async Task CloudOpenAiCompatibleAdapterRejectsHttpInProduction()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:Demo"] = "false",
            ["Ai:CloudApiUrl"] = "http://api.insecure.invalid/openai/v1",
            ["Ai:CloudApiKey"] = "test-cloud-key"
        }).Build();

        var service = new CoachService(new HttpClient(), config,
            new TestHostEnvironment { EnvironmentName = Environments.Production });

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.EvaluateAsync(new CoachInput
            {
                Kind = "writing",
                Exam = "general",
                Text = "Learning English every day helps my future career."
            }, CancellationToken.None));
    }

    [Fact]
    public async Task CloudOpenAiCompatibleAdapterHandlesRoleplay()
    {
        string? capturedPath = null;
        string? capturedAuth = null;
        var handler = new DelegateHandler((req, _) =>
        {
            capturedPath = req.RequestUri?.AbsolutePath;
            capturedAuth = req.Headers.Authorization?.ToString();
            var contentJson = JsonSerializer.Serialize(new
            {
                reply = "Great to meet you! I appreciate your enthusiasm for backend engineering.",
                correction = "Hello, I want to apply for this developer role because I really like coding.",
                suggestion = "Sửa 'wants' thành 'want' và 'very like' thành 'really like'.",
                followUpQuestion = "Which project are you most proud of?"
            });
            var payload = JsonSerializer.Serialize(new
            {
                choices = new[] { new { message = new { content = contentJson } } }
            });
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            });
        });

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:Demo"] = "false",
            ["Ai:CloudApiUrl"] = "https://api.groq.com/openai/v1",
            ["Ai:CloudApiKey"] = "test-cloud-key"
        }).Build();

        var service = new CoachService(new HttpClient(handler), config,
            new TestHostEnvironment { EnvironmentName = Environments.Production });
        var result = await service.RoleplayAsync(
            "job_interview",
            "Hello, I wants to apply for this developer role because I very like coding.",
            CancellationToken.None);

        Assert.Equal("/openai/v1/chat/completions", capturedPath);
        Assert.Equal("Bearer test-cloud-key", capturedAuth);
        Assert.Equal("live", result.Mode);
        Assert.Contains("Great to meet you", result.Reply);
        Assert.Contains("really like coding", result.Correction);
        Assert.Contains("wants", result.Suggestion);
        Assert.Contains("proud of", result.FollowUpQuestion);
    }

    [Fact]
    public async Task CloudOpenAiCompatibleAdapterTranscribesAudioAndEvaluates()
    {
        var paths = new List<string>();
        var handler = new DelegateHandler((req, _) =>
        {
            var path = req.RequestUri?.AbsolutePath ?? "";
            paths.Add(path);
            if (path.EndsWith("/audio/transcriptions", StringComparison.Ordinal))
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"text\":\"I practice speaking English every morning before work.\"}", Encoding.UTF8, "application/json")
                });
            }

            var contentJson = JsonSerializer.Serialize(new
            {
                mode = "live",
                cefr = "B1",
                estimatedBand = 6.0,
                scores = new { grammar = 6.0, vocabulary = 6.0, coherence = 6.0, fluency = (double?)null, pronunciation = (double?)null },
                feedback = Array.Empty<object>(),
                rewrite = "I consistently practice speaking English every morning before work.",
                disclaimer = "Ước lượng học tập."
            });
            var payload = JsonSerializer.Serialize(new
            {
                choices = new[] { new { message = new { content = contentJson } } }
            });
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            });
        });

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:Demo"] = "false",
            ["Ai:CloudApiUrl"] = "https://api.groq.com/openai/v1",
            ["Ai:CloudApiKey"] = "test-cloud-key",
            ["Ai:CloudSttModel"] = "whisper-large-v3-turbo"
        }).Build();

        var tempWav = Path.Combine(Path.GetTempPath(), $"ef_cloud_test_{Guid.NewGuid():N}.wav");
        await File.WriteAllBytesAsync(tempWav, new byte[64]);
        try
        {
            var service = new CoachService(new HttpClient(handler), config,
                new TestHostEnvironment { EnvironmentName = Environments.Production });
            var result = await service.AudioFileAsync(tempWav, "audio/wav", "general", CancellationToken.None);

            Assert.Equal(["/openai/v1/audio/transcriptions", "/openai/v1/chat/completions"], paths);
            Assert.Equal("live", result.Mode);
            Assert.Equal("I practice speaking English every morning before work.", result.Transcript);
            Assert.Null(result.Scores["pronunciation"]);
            Assert.Null(result.Scores["fluency"]);
        }
        finally
        {
            if (File.Exists(tempWav))
            {
                File.Delete(tempWav);
            }
        }
    }

    [Fact]
    public async Task CloudOpenAiCompatibleAdapterRemapsRetiredGroqModelAndFallsBackOnModelNotFound()
    {
        var attemptedModels = new List<string>();
        var reasoningEfforts = new List<string?>();
        var handler = new DelegateHandler(async (req, ct) =>
        {
            var body = await req.Content!.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(body);
            var model = doc.RootElement.GetProperty("model").GetString() ?? "";
            attemptedModels.Add(model);
            reasoningEfforts.Add(doc.RootElement.TryGetProperty("reasoning_effort", out var re) ? re.GetString() : null);

            if (model == "openai/gpt-oss-120b")
            {
                return new HttpResponseMessage(HttpStatusCode.NotFound)
                {
                    Content = new StringContent("{\"error\":{\"code\":\"model_not_found\"}}", Encoding.UTF8, "application/json")
                };
            }

            var contentJson = JsonSerializer.Serialize(new
            {
                reply = "Nice fix storing DataProtection keys in Neon PostgreSQL!",
                correction = (string?)null,
                suggestion = "Câu trả lời rõ ràng và bám sát tình huống kỹ thuật.",
                followUpQuestion = "How did you verify the fix on mobile browsers?"
            });
            var payload = JsonSerializer.Serialize(new
            {
                choices = new[] { new { message = new { content = contentJson } } }
            });
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            };
        });

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:Demo"] = "false",
            ["Ai:CloudApiUrl"] = "https://api.groq.com/openai/v1",
            ["Ai:CloudApiKey"] = "test-cloud-key",
            ["Ai:CloudModel"] = "llama-3.3-70b-versatile"
        }).Build();

        var service = new CoachService(new HttpClient(handler), config,
            new TestHostEnvironment { EnvironmentName = Environments.Production });
        var result = await service.RoleplayAsync(
            "job_interview",
            "I fixed the HTTP 400 error by saving DataProtection keys in Neon PostgreSQL.",
            CancellationToken.None);

        Assert.Equal(["openai/gpt-oss-120b", "openai/gpt-oss-20b"], attemptedModels);
        Assert.Equal(["low", "low"], reasoningEfforts);
        Assert.Equal("live", result.Mode);
        Assert.Contains("Neon PostgreSQL", result.Reply);
    }

    [Fact]
    public async Task CloudOpenAiCompatibleAdapterTranscribesRoleplayAudioWithCodecMime()
    {
        string? capturedPath = null;
        string? capturedMultipart = null;
        var handler = new DelegateHandler(async (req, ct) =>
        {
            capturedPath = req.RequestUri?.AbsolutePath;
            capturedMultipart = await req.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"text\":\"  Hello, nice to meet you. I am applying for the developer role.  \"}", Encoding.UTF8, "application/json")
            };
        });

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:Demo"] = "false",
            ["Ai:CloudApiUrl"] = "https://api.groq.com/openai/v1",
            ["Ai:CloudApiKey"] = "test-cloud-key",
            ["Ai:CloudSttModel"] = "whisper-large-v3-turbo"
        }).Build();

        var service = new CoachService(new HttpClient(handler), config,
            new TestHostEnvironment { EnvironmentName = Environments.Production });
        var transcript = await service.TranscribeRoleplayAudioAsync(new byte[128], "audio/webm;codecs=opus", CancellationToken.None);

        Assert.Equal("/openai/v1/audio/transcriptions", capturedPath);
        Assert.NotNull(capturedMultipart);
        Assert.Contains("recording.webm", capturedMultipart);
        Assert.Contains("whisper-large-v3-turbo", capturedMultipart);
        Assert.Equal("Hello, nice to meet you. I am applying for the developer role.", transcript);
    }

    private sealed class DelegateHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            handler(request, cancellationToken);
    }
}
