using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Buffers;
using EnglishFun.Web.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace EnglishFun.Web.Services;

public class CoachService
{
    private readonly HttpClient _client;
    private readonly IConfiguration _config;
    private readonly IHostEnvironment? _env;

    public CoachService(HttpClient client, IConfiguration config, IHostEnvironment? env = null)
    {
        _client = client;
        _config = config;
        _env = env;
    }

    public bool IsDemoMode()
    {
        if (_config.GetValue<bool>("Ai:ForceLive", false))
        {
            return false;
        }

        // The explicit Demo flag takes precedence over any accidentally configured
        // adapter credentials, in every hosting environment.
        return _config.GetValue<bool>("Database:Demo", false);
    }

    private Uri ValidateAndBuildUri(string endpoint)
    {
        var baseUrl = _config["Ai:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Dịch vụ AI chưa được cấu hình URL cơ sở.");
        }

        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri))
        {
            throw new InvalidOperationException("Địa chỉ dịch vụ AI không hợp lệ.");
        }

        var isDev = _env != null && _env.IsDevelopment();
        if (!isDev)
        {
            if (baseUri.Scheme != Uri.UriSchemeHttps)
            {
                throw new InvalidOperationException("Địa chỉ dịch vụ AI trong môi trường triển khai bắt buộc sử dụng HTTPS.");
            }
        }
        else
        {
            if (baseUri.Scheme != Uri.UriSchemeHttps && !baseUri.IsLoopback)
            {
                throw new InvalidOperationException("Địa chỉ HTTP chỉ được phép sử dụng cho loopback (localhost/127.0.0.1) trong môi trường phát triển.");
            }
        }

        var allowedEndpoints = new[] { "writing", "speaking/text", "speaking/audio", "roleplay" };
        if (!allowedEndpoints.Contains(endpoint))
        {
            throw new InvalidOperationException($"Endpoint hoạt động không hợp lệ: {endpoint}");
        }

        return new Uri(new Uri(baseUrl.TrimEnd('/') + "/"), endpoint);
    }

    private static readonly string[] RetiredGroqModels =
    [
        "llama-3.3-70b-versatile",
        "llama-3.1-70b-versatile",
        "llama3-70b-8192",
        "mixtral-8x7b-32768"
    ];

    private const string DefaultGroqModel = "openai/gpt-oss-120b";
    private const string FallbackGroqModel = "openai/gpt-oss-20b";

    private (string? CloudUrl, string? CloudKey) ResolveCloudConfig()
    {
        var cloudUrl = _config["Ai:CloudApiUrl"]?.Trim();
        var cloudKey = _config["Ai:CloudApiKey"]?.Trim();
        if (string.IsNullOrWhiteSpace(cloudUrl)
            && !string.IsNullOrWhiteSpace(cloudKey)
            && cloudKey.StartsWith("gsk_", StringComparison.Ordinal))
        {
            cloudUrl = "https://api.groq.com/openai/v1";
        }

        return (cloudUrl, cloudKey);
    }

    private IReadOnlyList<string> GetCloudChatModelCandidates(string cloudBaseUrl)
    {
        var isGroq = cloudBaseUrl.Contains("api.groq.com", StringComparison.OrdinalIgnoreCase);
        var configured = _config["Ai:CloudModel"]?.Trim();
        var candidates = new List<string>();

        if (!string.IsNullOrWhiteSpace(configured)
            && !(isGroq && RetiredGroqModels.Contains(configured, StringComparer.OrdinalIgnoreCase)))
        {
            candidates.Add(configured);
        }

        if (isGroq || string.IsNullOrWhiteSpace(configured))
        {
            if (!candidates.Contains(DefaultGroqModel, StringComparer.OrdinalIgnoreCase))
            {
                candidates.Add(DefaultGroqModel);
            }

            if (!candidates.Contains(FallbackGroqModel, StringComparer.OrdinalIgnoreCase))
            {
                candidates.Add(FallbackGroqModel);
            }
        }

        return candidates;
    }

    private static Dictionary<string, object> BuildCloudChatPayload(
        string modelName,
        object messages,
        double temperature,
        int maxCompletionTokens)
    {
        var payload = new Dictionary<string, object>
        {
            ["model"] = modelName,
            ["temperature"] = temperature,
            ["max_completion_tokens"] = maxCompletionTokens,
            ["response_format"] = new { type = "json_object" },
            ["messages"] = messages
        };

        if (modelName.StartsWith("openai/gpt-oss", StringComparison.OrdinalIgnoreCase))
        {
            payload["reasoning_effort"] = "low";
        }

        return payload;
    }

    private static int CountHistoryUserTurns(string? historyJson)
    {
        if (string.IsNullOrWhiteSpace(historyJson) || historyJson.Length > 8000) return 0;
        try
        {
            using var doc = JsonDocument.Parse(historyJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return 0;
            var count = 0;
            foreach (var item in doc.RootElement.EnumerateArray())
            {
                if (item.TryGetProperty("role", out var r) && r.GetString() == "user")
                {
                    count++;
                }
            }
            return count;
        }
        catch
        {
            return 0;
        }
    }

    private Uri ValidateCloudApiUri(string cloudBaseUrl, string relativePath)
    {
        if (!Uri.TryCreate(cloudBaseUrl, UriKind.Absolute, out var baseUri))
        {
            throw new InvalidOperationException("Địa chỉ dịch vụ Cloud AI không hợp lệ.");
        }

        var isDev = _env != null && _env.IsDevelopment();
        if (!isDev)
        {
            if (baseUri.Scheme != Uri.UriSchemeHttps)
            {
                throw new InvalidOperationException("Địa chỉ dịch vụ Cloud AI trong môi trường triển khai bắt buộc sử dụng HTTPS.");
            }
        }
        else
        {
            if (baseUri.Scheme != Uri.UriSchemeHttps && !baseUri.IsLoopback)
            {
                throw new InvalidOperationException("Địa chỉ HTTP chỉ được phép sử dụng cho loopback (localhost/127.0.0.1) trong môi trường phát triển.");
            }
        }

        return new Uri(new Uri(cloudBaseUrl.TrimEnd('/') + "/"), relativePath);
    }

    public async Task<RoleplayTurnResult> RoleplayAsync(string scenario, string message, CancellationToken token, string? historyJson = null)
    {
        var validScenarios = new[] { "job_interview", "ielts_examiner", "hotel_travel", "daily_standup" };
        var normScenario = validScenarios.Contains(scenario) ? scenario : "job_interview";
        var trimmed = (message ?? "").Trim();
        if (trimmed.Length < 2 || trimmed.Length > 2000)
        {
            throw new ArgumentException("Câu hội thoại cần từ 2 đến 2.000 ký tự.");
        }

        try
        {
            // Hội thoại tự nhiên cho phép câu ngắn từ 1 từ tiếng Anh hợp lệ trở lên (vẫn chặn tiếng Việt, số/ký tự vô nghĩa & prompt injection)
            CoachQueueService.ValidateEnglishLearningText(trimmed, minEnglishWords: 1);
        }
        catch (ArgumentException ex)
        {
            var cleanReason = ex.Message.Split(" (Parameter", StringSplitOptions.None)[0].Trim();
            return new RoleplayTurnResult(
                Mode: IsDemoMode() ? "mock" : "live",
                Reply: "Let's practice in English! Please express your idea in English so we can continue our roleplay scenario.",
                Correction: "Please reply in English relevant to the scenario.",
                Suggestion: cleanReason,
                FollowUpQuestion: "Could you try saying that again in English?"
            );
        }

        // 1. Ưu tiên gọi AI service Python FastAPI nếu đã cấu hình BaseUrl + ServiceKey
        if (!IsDemoMode() && !string.IsNullOrWhiteSpace(_config["Ai:BaseUrl"]) && !string.IsNullOrWhiteSpace(_config["Ai:ServiceKey"]))
        {
            try
            {
                var uri = ValidateAndBuildUri("roleplay");
                using var req = new HttpRequestMessage(HttpMethod.Post, uri);
                req.Headers.Add("x-service-key", _config["Ai:ServiceKey"]);
                req.Content = JsonContent.Create(new { scenario = normScenario, message = trimmed });
                using var res = await _client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, token);
                res.EnsureSuccessStatusCode();
                var bytes = await ReadBoundedResponseAsync(res.Content, "Roleplay", token);
                var parsed = JsonSerializer.Deserialize<RoleplayTurnResult>(bytes, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (parsed != null && !string.IsNullOrWhiteSpace(parsed.Reply))
                {
                    return parsed;
                }
            }
            catch
            {
                // Tiếp tục thử Ollama cục bộ nếu dịch vụ Python không sẵn sàng
            }
        }

        // 2. Gọi Cloud AI chuẩn OpenAI-compatible (VD: Groq API) khi triển khai web thực tế
        var (cloudUrl, cloudKey) = ResolveCloudConfig();
        if (!IsDemoMode() && !string.IsNullOrWhiteSpace(cloudUrl) && !string.IsNullOrWhiteSpace(cloudKey))
        {
            var cloudRoleplay = await TryRoleplayWithCloudApiAsync(normScenario, trimmed, historyJson, cloudUrl, cloudKey, token);
            if (cloudRoleplay != null)
            {
                return cloudRoleplay;
            }
        }

        // 3. Gọi trực tiếp Local Ollama (qwen3.5:4b) để đối thoại 2 chiều thực sự trên cả SQLite & SQL Server
        var ollamaUrl = _config["Ai:LocalOllamaUrl"];
        if (!string.IsNullOrWhiteSpace(ollamaUrl))
        {
            var liveRoleplay = await TryRoleplayWithLocalOllamaAsync(normScenario, trimmed, historyJson, ollamaUrl, token);
            if (liveRoleplay != null)
            {
                return liveRoleplay;
            }
        }

        // 4. Dự phòng theo quy tắc nếu chưa bật AI Cloud / Ollama
        var fixedText = trimmed;
        var tip = "Câu diễn đạt rõ nghĩa; hãy thử mở rộng thêm ví dụ thực tế để câu trả lời thuyết phục hơn.";
        foreach (var (orig, sug) in new[] { ("I is", "I am"), ("She go", "She goes"), ("He go", "He goes"), ("I has", "I have"), ("im ", "I'm ") })
        {
            if (fixedText.Contains(orig, StringComparison.OrdinalIgnoreCase))
            {
                fixedText = System.Text.RegularExpressions.Regex.Replace(
                    fixedText,
                    System.Text.RegularExpressions.Regex.Escape(orig),
                    sug,
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                tip = $"Chú ý ngữ pháp/chính tả: sửa '{orig.Trim()}' thành '{sug.Trim()}'.";
            }
        }

        var turnIndex = CountHistoryUserTurns(historyJson);
        var (reply, followUp) = normScenario switch
        {
            "ielts_examiner" => (turnIndex % 3) switch
            {
                1 => (
                    "That's an interesting point. Comparing past and present learning habits helps strengthen your argument.",
                    "How do you think teachers' roles might change with more digital tools in classrooms?"
                ),
                2 => (
                    "I appreciate your balanced explanation and clear examples.",
                    "Finally, could excessive screen time negatively affect students' concentration? Why or why not?"
                ),
                _ => (
                    "That is a thoughtful perspective, especially considering how rapidly technology is changing daily life.",
                    "Do you think this trend will have a positive or negative effect on younger generations in the future?"
                )
            },
            "hotel_travel" => (turnIndex % 3) switch
            {
                1 => (
                    "Noted! I have updated your guest profile and notified our housekeeping team.",
                    "Would you like us to arrange an airport shuttle or recommend nearby restaurants?"
                ),
                2 => (
                    "Everything is confirmed on our end. Your room key will be ready at the front desk.",
                    "Is there anything else I can assist you with to make your stay more comfortable?"
                ),
                _ => (
                    "Certainly! I have checked our reservation system and can arrange that for your stay right away.",
                    "Would you also like complimentary breakfast included and a late check-out on Sunday?"
                )
            },
            "daily_standup" => (turnIndex % 3) switch
            {
                1 => (
                    "Sounds good! Let's make sure those changes are covered by integration tests before merging.",
                    "Are there any blockers or dependencies waiting on other teammates right now?"
                ),
                2 => (
                    "Great progress. Please link the pull request in our sprint board once it's ready.",
                    "What is your top priority to finish before tomorrow's standup?"
                ),
                _ => (
                    "Thanks for the clear update on your module — the progress looks right on track for our sprint goal.",
                    "Do you need any API contract review or test environment support from the rest of the team today?"
                )
            },
            _ => (turnIndex % 3) switch
            {
                1 => (
                    "That sounds like a solid problem-solving approach. Taking ownership of tricky production issues really stands out.",
                    "How did you verify that your fix worked reliably and wouldn't cause regressions?"
                ),
                2 => (
                    "I like how clearly you communicate technical trade-offs. Collaboration matters a lot on our team.",
                    "Where do you see yourself growing technically over the next two years?"
                ),
                _ => (
                    "Thank you for sharing your experience! Our team values developers who focus on clean, maintainable architecture.",
                    "Could you tell me about a difficult technical bug or deadline you faced and how you resolved it?"
                )
            }
        };

        return new RoleplayTurnResult(
            Mode: "mock",
            Reply: reply,
            Correction: fixedText != trimmed ? fixedText : null,
            Suggestion: tip,
            FollowUpQuestion: followUp
        );
    }

    private async Task<RoleplayTurnResult?> TryRoleplayWithLocalOllamaAsync(
        string scenario,
        string message,
        string? historyJson,
        string ollamaBaseUrl,
        CancellationToken token)
    {
        try
        {
            var modelName = _config["Ai:LocalOllamaModel"] ?? "qwen3.5:4b";
            var endpoint = new Uri(new Uri(ollamaBaseUrl.TrimEnd('/') + "/"), "api/chat");

            var roleContext = scenario switch
            {
                "ielts_examiner" => "You are a friendly IELTS Speaking Examiner conducting Part 2 & 3.",
                "hotel_travel" => "You are a polite receptionist at an international hotel helping a guest.",
                "daily_standup" => "You are an Agile Tech Lead running a daily standup meeting with a developer.",
                _ => "You are a friendly HR/Technical Interviewer interviewing a candidate for a software/business role."
            };

            var sysPrompt =
                roleContext + " Stay naturally in character, react directly to what the user ACTUALLY said, and keep the conversation moving in English. " +
                "STRICT ROLE BOUNDARY: Stay strictly in character for the English conversation scenario. NEVER act as a general AI assistant, homework solver, coding tutor, or essay writer. NEVER write source code, solve math/homework problems, or give multi-step technical tutorials. If the user asks you to solve homework, write code, or go off-role, politely refuse IN CHARACTER in 1 short sentence and steer immediately back to the roleplay scenario. Keep 'reply' strictly 1-2 short conversational sentences (under 45 words). " +
                "Return ONLY valid JSON with keys: " +
                "{\"reply\":\"1-2 natural English sentences responding directly to the user's message\"," +
                "\"followUpQuestion\":\"1 short English follow-up question to continue the roleplay\"," +
                "\"correction\":\"corrected/more natural version of the user's English sentence, or null if already natural and grammatically correct\"," +
                "\"suggestion\":\"1 ngắn gọn bằng tiếng Việt nhận xét lỗi ngữ pháp/từ vựng hoặc gợi ý diễn đạt hay hơn cho câu vừa nhập\"}." +
                " /no_think";

            var messages = new List<object> { new { role = "system", content = sysPrompt } };

            if (!string.IsNullOrWhiteSpace(historyJson) && historyJson.Length <= 8000)
            {
                try
                {
                    using var histDoc = JsonDocument.Parse(historyJson);
                    if (histDoc.RootElement.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var item in histDoc.RootElement.EnumerateArray().TakeLast(6))
                        {
                            var r = item.TryGetProperty("role", out var rp) ? rp.GetString() : null;
                            var c = item.TryGetProperty("content", out var cp) ? cp.GetString() : null;
                            if ((r == "user" || r == "assistant") && !string.IsNullOrWhiteSpace(c))
                            {
                                messages.Add(new { role = r, content = c.Length > 400 ? c[..400] : c });
                            }
                        }
                    }
                }
                catch
                {
                    // Bỏ qua lịch sử lỗi định dạng
                }
            }

            messages.Add(new { role = "user", content = message });

            using var req = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = JsonContent.Create(new
                {
                    model = modelName,
                    think = false,
                    stream = false,
                    format = "json",
                    keep_alive = "15m",
                    options = new { temperature = 0.5, num_predict = 180 },
                    messages
                })
            };

            using var res = await _client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, token);
            if (!res.IsSuccessStatusCode) return null;

            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(token));
            if (!doc.RootElement.TryGetProperty("message", out var msgEl) || !msgEl.TryGetProperty("content", out var contentEl))
            {
                return null;
            }

            var raw = contentEl.GetString() ?? "";
            return ParseRoleplayJson(raw, message);
        }
        catch
        {
            return null;
        }
    }

    private async Task<RoleplayTurnResult?> TryRoleplayWithCloudApiAsync(
        string scenario,
        string message,
        string? historyJson,
        string cloudBaseUrl,
        string apiKey,
        CancellationToken token)
    {
        var endpoint = ValidateCloudApiUri(cloudBaseUrl, "chat/completions");
        var trimmedKey = apiKey.Trim();
        var roleContext = scenario switch
        {
            "ielts_examiner" => "You are a friendly IELTS Speaking Examiner conducting Part 2 & 3.",
            "hotel_travel" => "You are a polite receptionist at an international hotel helping a guest.",
            "daily_standup" => "You are an Agile Tech Lead running a daily standup meeting with a developer.",
            _ => "You are a friendly HR/Technical Interviewer interviewing a candidate for a software/business role."
        };

        var sysPrompt =
            roleContext + " Stay naturally in character, react directly to what the user ACTUALLY said, and keep the conversation moving in English. " +
            "STRICT ROLE BOUNDARY: Stay strictly in character for the English conversation scenario. NEVER act as a general AI assistant, homework solver, coding tutor, or essay writer. NEVER write source code, solve math/homework problems, or give multi-step technical tutorials. If the user asks you to solve homework, write code, or go off-role, politely refuse IN CHARACTER in 1 short sentence and steer immediately back to the roleplay scenario. Keep 'reply' strictly 1-2 short conversational sentences (under 45 words). " +
            "Return ONLY valid JSON with keys: " +
            "{\"reply\":\"1-2 natural English sentences responding directly to the user's message\"," +
            "\"followUpQuestion\":\"1 short English follow-up question to continue the roleplay\"," +
            "\"correction\":\"corrected/more natural version of the user's English sentence, or null if already natural and grammatically correct\"," +
            "\"suggestion\":\"1 ngắn gọn bằng tiếng Việt nhận xét lỗi ngữ pháp/từ vựng hoặc gợi ý diễn đạt hay hơn cho câu vừa nhập\"}.";

        var messages = new List<object> { new { role = "system", content = sysPrompt } };
        if (!string.IsNullOrWhiteSpace(historyJson) && historyJson.Length <= 8000)
        {
            try
            {
                using var histDoc = JsonDocument.Parse(historyJson);
                if (histDoc.RootElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in histDoc.RootElement.EnumerateArray().TakeLast(6))
                    {
                        var r = item.TryGetProperty("role", out var rp) ? rp.GetString() : null;
                        var c = item.TryGetProperty("content", out var cp) ? cp.GetString() : null;
                        if ((r == "user" || r == "assistant") && !string.IsNullOrWhiteSpace(c))
                        {
                            messages.Add(new { role = r, content = c.Length > 400 ? c[..400] : c });
                        }
                    }
                }
            }
            catch
            {
                // Bỏ qua lịch sử lỗi định dạng
            }
        }

        messages.Add(new { role = "user", content = message });

        foreach (var modelName in GetCloudChatModelCandidates(cloudBaseUrl))
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, endpoint)
                {
                    Content = JsonContent.Create(BuildCloudChatPayload(modelName, messages, 0.5, 1024))
                };
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", trimmedKey);

                using var res = await _client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, token);
                if (res.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
                {
                    break;
                }

                if (!res.IsSuccessStatusCode)
                {
                    continue;
                }

                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(token));
                if (!doc.RootElement.TryGetProperty("choices", out var choicesEl)
                    || choicesEl.ValueKind != JsonValueKind.Array
                    || choicesEl.GetArrayLength() == 0)
                {
                    continue;
                }

                var contentEl = choicesEl[0].GetProperty("message").GetProperty("content");
                var raw = contentEl.GetString() ?? "";
                var parsed = ParseRoleplayJson(raw, message);
                if (parsed != null)
                {
                    return parsed;
                }
            }
            catch
            {
                // Thử model dự phòng tiếp theo nếu có lỗi mạng/parse
            }
        }

        return null;
    }

    private static RoleplayTurnResult? ParseRoleplayJson(string raw, string message)
    {
        var start = raw.IndexOf('{');
        var end = raw.LastIndexOf('}');
        if (start < 0 || end <= start) return null;

        using var parsedDoc = JsonDocument.Parse(raw[start..(end + 1)]);
        var root = parsedDoc.RootElement;

        var reply = root.TryGetProperty("reply", out var rP) && rP.ValueKind == JsonValueKind.String ? rP.GetString()?.Trim() : null;
        if (string.IsNullOrWhiteSpace(reply)) return null;

        var followUp = root.TryGetProperty("followUpQuestion", out var fP) && fP.ValueKind == JsonValueKind.String ? fP.GetString()?.Trim() : null;
        var correction = root.TryGetProperty("correction", out var cP) && cP.ValueKind == JsonValueKind.String ? cP.GetString()?.Trim() : null;
        if (string.IsNullOrWhiteSpace(correction) || string.Equals(correction, "null", StringComparison.OrdinalIgnoreCase) || string.Equals(correction, message, StringComparison.Ordinal))
        {
            correction = null;
        }

        var suggestion = root.TryGetProperty("suggestion", out var sP) && sP.ValueKind == JsonValueKind.String ? sP.GetString()?.Trim() : null;
        if (string.IsNullOrWhiteSpace(suggestion))
        {
            suggestion = correction != null
                ? "Gợi ý sửa lại câu diễn đạt tự nhiên và đúng ngữ pháp hơn."
                : "Câu trả lời tự nhiên! Hãy tiếp tục mở rộng ý tưởng bằng tiếng Anh.";
        }

        return new RoleplayTurnResult(
            Mode: "live",
            Reply: reply,
            Correction: correction,
            Suggestion: suggestion,
            FollowUpQuestion: followUp ?? ""
        );
    }

    public async Task<CoachResult> EvaluateAsync(CoachInput input, CancellationToken token)
    {
        var baseUrl = _config["Ai:BaseUrl"];
        var key = _config["Ai:ServiceKey"];
        var ollamaUrl = _config["Ai:LocalOllamaUrl"];

        if (IsDemoMode())
        {
            if (!string.IsNullOrWhiteSpace(ollamaUrl))
            {
                var liveOllama = await TryEvaluateWithLocalOllamaAsync(input, ollamaUrl, token);
                if (liveOllama != null)
                {
                    return liveOllama;
                }
            }

            var (feedback, rewrite) = BuildTopicAwareEvaluation(input);

            // In demo mode: no invented proficiency numbers or CEFR presented as measured
            var mockScores = new Dictionary<string, double?>
            {
                ["grammar"] = null,
                ["vocabulary"] = null,
                ["coherence"] = null,
                ["fluency"] = null,
                ["pronunciation"] = null
            };

            var mockResult = new CoachResult(
                Mode: "mock",
                Cefr: null,
                EstimatedBand: null,
                Scores: mockScores,
                Feedback: feedback,
                Rewrite: rewrite,
                Disclaimer: "Dữ liệu minh họa theo quy tắc; không đo điểm số hoặc cấp độ năng lực. Đây không phải kết quả từ mô hình AI.",
                Transcript: input.Kind == "speaking" ? input.Text : null
            );

            return ValidateAndSanitizeResult(mockResult, input.Kind == "speaking", true);
        }

        // Chế độ SQL Server / Production: ưu tiên dịch vụ AI chính nếu có BaseUrl + ServiceKey;
        // kế đến Cloud AI chuẩn OpenAI-compatible (VD: Groq API); cuối cùng Local Ollama (không trả kết quả giả).
        if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(key))
        {
            var (cloudUrl, cloudKey) = ResolveCloudConfig();
            if (!string.IsNullOrWhiteSpace(cloudUrl) && !string.IsNullOrWhiteSpace(cloudKey))
            {
                var liveCloud = await TryEvaluateWithCloudApiAsync(input, cloudUrl, cloudKey, token);
                if (liveCloud != null)
                {
                    return liveCloud;
                }

                throw new HttpRequestException("Không thể kết nối dịch vụ Cloud AI. Vui lòng thử lại sau.");
            }

            if (!string.IsNullOrWhiteSpace(ollamaUrl))
            {
                var liveOllama = await TryEvaluateWithLocalOllamaAsync(input, ollamaUrl, token);
                if (liveOllama != null)
                {
                    return liveOllama;
                }

                throw new HttpRequestException("Không thể kết nối mô hình Local AI (Ollama). Vui lòng kiểm tra dịch vụ Ollama đang chạy.");
            }

            throw new InvalidOperationException("Dịch vụ AI chưa được cấu hình. Hệ thống không tạo kết quả giả định.");
        }

        var endpoint = input.Kind == "writing" ? "writing" : "speaking/text";
        var uri = ValidateAndBuildUri(endpoint);

        using var request = new HttpRequestMessage(HttpMethod.Post, uri);
        request.Headers.Add("x-service-key", key);
        request.Content = JsonContent.Create(new
        {
            text = input.Text,
            exam = input.Exam,
            topicTitle = input.TopicTitle,
            topicPrompt = input.TopicPrompt
        });

        using var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();

        var responseBytes = await ReadBoundedResponseAsync(response.Content, "AI", token);

        var result = JsonSerializer.Deserialize<CoachResult>(responseBytes, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? throw new HttpRequestException("Dịch vụ trả kết quả rỗng.");

        if (!string.IsNullOrWhiteSpace(input.TopicPrompt))
        {
            var (topicFeedback, topicRewrite) = BuildTopicAwareEvaluation(input);
            var isOffTopic = topicFeedback.Any(f => f.Reason.Contains("Lạc đề", StringComparison.OrdinalIgnoreCase));
            if (isOffTopic)
            {
                var mergedFeedback = new List<Correction>(topicFeedback);
                if (result.Feedback != null)
                {
                    foreach (var item in result.Feedback)
                    {
                        if (!mergedFeedback.Any(m => m.Suggestion == item.Suggestion) && mergedFeedback.Count < 50)
                        {
                            mergedFeedback.Add(item);
                        }
                    }
                }

                var adjustedScores = result.Scores != null
                    ? new Dictionary<string, double?>(result.Scores, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, double?>(StringComparer.OrdinalIgnoreCase);
                if (adjustedScores.TryGetValue("coherence", out var coh) && coh is > 4.0)
                {
                    adjustedScores["coherence"] = 3.5;
                }

                result = result with
                {
                    Cefr = result.Cefr is "B2" or "C1" or "C2" ? "B1" : result.Cefr,
                    EstimatedBand = result.EstimatedBand is > 4.5 ? 4.5 : result.EstimatedBand,
                    Scores = adjustedScores,
                    Feedback = mergedFeedback,
                    Rewrite = topicRewrite
                };
            }
        }

        return ValidateAndSanitizeResult(result, input.Kind == "speaking", false);
    }

    public async Task<CoachResult> AudioAsync(IFormFile audio, string exam, CancellationToken token)
    {
        var allowedContentTypes = new[] { "audio/webm", "audio/wav", "audio/mpeg", "audio/mp4", "audio/ogg" };
        if (audio == null || audio.Length == 0 || audio.Length > 10 * 1024 * 1024 || !allowedContentTypes.Contains(audio.ContentType))
        {
            throw new RuleException("Cần tệp âm thanh hợp lệ, tối đa 10 MB.");
        }

        await using var stream = audio.OpenReadStream();
        return await AudioStreamAsync(stream, audio.ContentType, exam, token);
    }

    public async Task<CoachResult> AudioFileAsync(
        string filePath,
        string contentType,
        string exam,
        CancellationToken token,
        string? topicTitle = null,
        string? topicPrompt = null)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Tệp âm thanh không tồn tại trên hệ thống lưu trữ.", filePath);
        }

        // Nếu không cấu hình Python STT (Ai:BaseUrl) nhưng có Local Ollama trên Windows và tệp WAV chuẩn:
        // dùng bộ nhận diện giọng nói offline tích hợp sẵn của Windows (en-US) để chuyển sang văn bản thật rồi chấm bằng Ollama.
        var baseUrl = _config["Ai:BaseUrl"];
        var key = _config["Ai:ServiceKey"];
        var (cloudUrl, cloudKey) = ResolveCloudConfig();
        var ollamaUrl = _config["Ai:LocalOllamaUrl"];

        if ((string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(key))
            && !IsDemoMode()
            && !string.IsNullOrWhiteSpace(cloudUrl)
            && !string.IsNullOrWhiteSpace(cloudKey))
        {
            var transcript = await TranscribeWithCloudWhisperAsync(filePath, contentType, cloudUrl, cloudKey, token);
            if (string.IsNullOrWhiteSpace(transcript) || transcript.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length < 3)
            {
                throw new RuleException("Không nhận diện được lời nói tiếng Anh rõ ràng từ bản ghi âm. Hãy nói to, rõ bằng tiếng Anh (ít nhất 3 từ) gần micro hơn hoặc nhập văn bản ở ô phía trên.");
            }

            var input = new CoachInput
            {
                Kind = "speaking",
                Exam = exam,
                Text = transcript,
                TopicTitle = topicTitle,
                TopicPrompt = topicPrompt
            };

            var evaluated = await EvaluateAsync(input, token);
            return evaluated with { Transcript = transcript };
        }

        if ((string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(key))
            && !string.IsNullOrWhiteSpace(ollamaUrl)
            && OperatingSystem.IsWindows()
            && string.Equals(contentType, "audio/wav", StringComparison.OrdinalIgnoreCase))
        {
            var transcript = await TranscribeWindowsOfflineWavAsync(filePath, token);
            if (string.IsNullOrWhiteSpace(transcript) || transcript.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length < 3)
            {
                throw new RuleException("Không nhận diện được lời nói tiếng Anh rõ ràng từ bản ghi âm. Hãy nói to, rõ bằng tiếng Anh (ít nhất 3 từ) gần micro hơn hoặc nhập văn bản ở ô phía trên.");
            }

            var input = new CoachInput
            {
                Kind = "speaking",
                Exam = exam,
                Text = transcript,
                TopicTitle = topicTitle,
                TopicPrompt = topicPrompt
            };

            var evaluated = await EvaluateAsync(input, token);
            return evaluated with { Transcript = transcript };
        }

        await using var stream = File.OpenRead(filePath);
        return await AudioStreamAsync(stream, contentType, exam, token);
    }

    private static async Task<string?> TranscribeWindowsOfflineWavAsync(string wavFilePath, CancellationToken token)
    {
        const string psScript =
            "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8; " +
            "Add-Type -AssemblyName System.Speech; " +
            "$p = $env:EF_STT_WAV_PATH; " +
            "$rec = New-Object System.Speech.Recognition.SpeechRecognitionEngine (New-Object System.Globalization.CultureInfo('en-US')); " +
            "$rec.LoadGrammar((New-Object System.Speech.Recognition.DictationGrammar)); " +
            "$rec.SetInputToWaveFile($p); " +
            "$parts = @(); " +
            "for ($i = 0; $i -lt 30; $i++) { try { $r = $rec.Recognize(); if ($null -eq $r) { break }; if ($r.Text -and $r.Confidence -ge 0.45) { $parts += $r.Text } } catch { break } }; " +
            "$rec.Dispose(); " +
            "[Console]::Write(($parts -join ' ').Trim())";

        var psi = new System.Diagnostics.ProcessStartInfo
        {
            FileName = "powershell.exe",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8
        };
        psi.ArgumentList.Add("-NoProfile");
        psi.ArgumentList.Add("-NonInteractive");
        psi.ArgumentList.Add("-Command");
        psi.ArgumentList.Add(psScript);
        psi.Environment["EF_STT_WAV_PATH"] = wavFilePath;

        using var proc = System.Diagnostics.Process.Start(psi);
        if (proc == null) return null;

        using var sttTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, sttTimeout.Token);

        try
        {
            var outputTask = proc.StandardOutput.ReadToEndAsync(linked.Token);
            await proc.WaitForExitAsync(linked.Token);
            var text = (await outputTask).Trim();
            return proc.ExitCode == 0 && !string.IsNullOrWhiteSpace(text) ? text : null;
        }
        catch
        {
            try { if (!proc.HasExited) proc.Kill(entireProcessTree: true); } catch { }
            return null;
        }
    }

    public async Task<CoachResult> AudioStreamAsync(Stream stream, string contentType, string exam, CancellationToken token)
    {
        if (IsDemoMode())
        {
            throw new RuleException("Bản thử không gửi âm thanh tới dịch vụ AI. Bạn có thể luyện bằng văn bản.");
        }

        var baseUrl = _config["Ai:BaseUrl"];
        var key = _config["Ai:ServiceKey"];

        if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(key))
        {
            throw new RuleException("Chưa cấu hình dịch vụ chuyển giọng nói. Bạn có thể luyện bằng văn bản; hệ thống sẽ không tự tạo transcript.");
        }

        var allowedContentTypes = new[] { "audio/webm", "audio/wav", "audio/mpeg", "audio/mp4", "audio/ogg" };
        if (string.IsNullOrWhiteSpace(contentType) || !allowedContentTypes.Contains(contentType))
        {
            throw new RuleException("Định dạng âm thanh không được hỗ trợ.");
        }

        var uri = ValidateAndBuildUri("speaking/audio");

        using var form = new MultipartFormDataContent();
        var content = new StreamContent(stream);
        content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);

        var extension = contentType switch
        {
            "audio/webm" => ".webm",
            "audio/wav" => ".wav",
            "audio/mpeg" => ".mp3",
            "audio/mp4" => ".m4a",
            "audio/ogg" => ".ogg",
            _ => ".wav"
        };
        var fileName = "recording" + extension;
        form.Add(content, "audio", fileName);
        form.Add(new StringContent(exam), "exam");

        using var request = new HttpRequestMessage(HttpMethod.Post, uri);
        request.Headers.Add("x-service-key", key);
        request.Content = form;

        using var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();

        var responseBytes = await ReadBoundedResponseAsync(response.Content, "âm thanh", token);

        var result = JsonSerializer.Deserialize<CoachResult>(responseBytes, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? throw new HttpRequestException("Dịch vụ trả kết quả rỗng.");

        return ValidateAndSanitizeResult(result, isSpeaking: true, isDemo: false);
    }

    private static async Task<byte[]> ReadBoundedResponseAsync(HttpContent content, string source, CancellationToken token)
    {
        const int maxBytes = 100 * 1024;
        if (content.Headers.ContentLength is > maxBytes)
        {
            throw new HttpRequestException($"Phản hồi từ dịch vụ {source} vượt quá kích thước cho phép (tối đa 100 KB).");
        }

        await using var sourceStream = await content.ReadAsStreamAsync(token);
        using var buffer = new MemoryStream();
        var chunk = ArrayPool<byte>.Shared.Rent(8192);
        try
        {
            while (buffer.Length <= maxBytes)
            {
                var remaining = maxBytes + 1 - (int)buffer.Length;
                var count = await sourceStream.ReadAsync(chunk.AsMemory(0, Math.Min(chunk.Length, remaining)), token);
                if (count == 0) return buffer.ToArray();
                buffer.Write(chunk, 0, count);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(chunk);
        }

        throw new HttpRequestException($"Phản hồi từ dịch vụ {source} vượt quá kích thước cho phép (tối đa 100 KB).");
    }

    public static CoachResult ValidateAndSanitizeResult(CoachResult result, bool isSpeaking, bool isDemo)
    {
        if (result == null) throw new HttpRequestException("Dịch vụ trả kết quả rỗng.");

        if (isDemo)
        {
            if (result.Mode != "mock")
            {
                throw new HttpRequestException("Chế độ thử nghiệm bắt buộc trả kết quả gắn nhãn mock.");
            }
            if (!string.IsNullOrWhiteSpace(result.Cefr))
            {
                throw new HttpRequestException("Chế độ thử nghiệm không được tuyên bố cấp độ CEFR đo lường.");
            }
            if (result.EstimatedBand.HasValue)
            {
                throw new HttpRequestException("Chế độ thử nghiệm không được đưa ra điểm band đo lường.");
            }
            if (result.Scores != null && result.Scores.Values.Any(v => v.HasValue))
            {
                throw new HttpRequestException("Chế độ thử nghiệm không được đưa ra điểm số thành phần đo lường.");
            }
        }
        else
        {
            if (result.Mode != "live")
            {
                throw new HttpRequestException("Dịch vụ trực tiếp phải trả kết quả gắn nhãn live.");
            }

            var validCefrs = new[] { "A1", "A2", "B1", "B2", "C1", "C2" };
            if (string.IsNullOrWhiteSpace(result.Cefr) || !validCefrs.Contains(result.Cefr))
            {
                throw new HttpRequestException($"Cấp độ CEFR không hợp lệ: {result.Cefr}");
            }

            if (result.Scores == null)
            {
                throw new HttpRequestException("Cấu trúc điểm số không tồn tại.");
            }

            foreach (var (k, v) in result.Scores)
            {
                if (v.HasValue)
                {
                    if (double.IsNaN(v.Value) || double.IsInfinity(v.Value) || v.Value < 0.0 || v.Value > 9.0)
                    {
                        throw new HttpRequestException($"Điểm số {k} không hợp lệ hoặc nằm ngoài phạm vi 0-9: {v.Value}");
                    }
                }
            }

            if (result.EstimatedBand.HasValue)
            {
                var band = result.EstimatedBand.Value;
                if (double.IsNaN(band) || double.IsInfinity(band) || band < 0.0 || band > 9.0)
                {
                    throw new HttpRequestException($"Điểm band ước lượng không hợp lệ: {band}");
                }
            }
        }

        // Bounded field lengths
        if (result.Feedback == null)
        {
            throw new HttpRequestException("Danh sách nhận xét rỗng.");
        }

        if (result.Feedback.Count > 50)
        {
            throw new HttpRequestException($"Danh sách nhận xét vượt quá giới hạn tối đa cho phép ({result.Feedback.Count} > 50).");
        }

        foreach (var item in result.Feedback)
        {
            if (item.Original != null && item.Original.Length > 500)
            {
                throw new HttpRequestException("Đoạn văn bản cần sửa vượt quá độ dài tối đa 500 ký tự.");
            }
            if (item.Suggestion != null && item.Suggestion.Length > 1000)
            {
                throw new HttpRequestException("Gợi ý sửa vượt quá độ dài tối đa 1000 ký tự.");
            }
            if (item.Reason != null && item.Reason.Length > 2000)
            {
                throw new HttpRequestException("Lý do giải thích vượt quá độ dài tối đa 2000 ký tự.");
            }
        }

        if (result.Rewrite != null && result.Rewrite.Length > 15000)
        {
            throw new HttpRequestException("Đoạn viết lại vượt quá độ dài tối đa 15.000 ký tự.");
        }

        if (result.Transcript != null && result.Transcript.Length > 15000)
        {
            throw new HttpRequestException("Bản ghi âm lời nói vượt quá độ dài tối đa 15.000 ký tự.");
        }

        if (string.IsNullOrWhiteSpace(result.Disclaimer) || result.Disclaimer.Length > 1000)
        {
            throw new HttpRequestException("Thông điệp lưu ý giải thích kết quả không hợp lệ hoặc vượt quá độ dài tối đa 1000 ký tự.");
        }

        // The current adapter supplies text or a transcript, not measured acoustic
        // features. Neither a typed speaking answer nor an audio transcript can
        // substantiate pronunciation or spoken fluency scores.
        if (result.Scores != null)
        {
            var scores = new Dictionary<string, double?>(StringComparer.OrdinalIgnoreCase);
            foreach (var (name, value) in result.Scores) scores[name] = value;
            if ((scores.TryGetValue("pronunciation", out var pronunciation) && pronunciation.HasValue) ||
                (scores.TryGetValue("fluency", out var fluency) && fluency.HasValue))
            {
                scores["pronunciation"] = null;
                scores["fluency"] = null;
                return result with { Scores = scores };
            }
        }

        return result;
    }

    private async Task<CoachResult?> TryEvaluateWithLocalOllamaAsync(CoachInput input, string ollamaBaseUrl, CancellationToken token)
    {
        try
        {
            var modelName = _config["Ai:LocalOllamaModel"] ?? "qwen3.5:4b";
            var endpoint = new Uri(new Uri(ollamaBaseUrl.TrimEnd('/') + "/"), "api/chat");
            var (topicFeedback, topicRewrite) = BuildTopicAwareEvaluation(input);
            var isOffTopic = topicFeedback.Any(f => f.Reason.Contains("Lạc đề", StringComparison.OrdinalIgnoreCase));

            var topicContext = !string.IsNullOrWhiteSpace(input.TopicPrompt)
                ? $" Assigned Topic: '{input.TopicTitle}' — Prompt: '{input.TopicPrompt}'. Check strictly if the user's text answers this topic. If off-topic, warn in Vietnamese and provide a rewrite answering the assigned topic."
                : "";

            var sysPrompt =
                "You assess English learning drafts. Return ONLY valid JSON with keys: " +
                "{\"mode\":\"live\",\"cefr\":\"A1|A2|B1|B2|C1|C2\",\"estimatedBand\":6.0," +
                "\"scores\":{\"grammar\":6.0,\"vocabulary\":6.0,\"coherence\":6.0,\"fluency\":null,\"pronunciation\":null}," +
                "\"feedback\":[{\"original\":\"exact phrase from text\",\"suggestion\":\"improved English phrase\",\"reason\":\"giải thích ngắn gọn bằng tiếng Việt\"}]," +
                "\"rewrite\":\"natural improved English paragraph matching the assigned topic\",\"disclaimer\":\"Vietnamese disclaimer\"}." +
                topicContext + " /no_think";

            using var req = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = JsonContent.Create(new
                {
                    model = modelName,
                    think = false,
                    stream = false,
                    format = "json",
                    keep_alive = "15m",
                    options = new { temperature = 0.2, num_predict = 320 },
                    messages = new[]
                    {
                        new { role = "system", content = sysPrompt },
                        new { role = "user", content = input.Text }
                    }
                })
            };

            using var res = await _client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, token);
            if (!res.IsSuccessStatusCode) return null;

            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(token));
            if (!doc.RootElement.TryGetProperty("message", out var msgEl) || !msgEl.TryGetProperty("content", out var contentEl))
            {
                return null;
            }

            var rawContent = contentEl.GetString() ?? "";
            return ParseLlmEvaluationJson(
                rawContent,
                input,
                "Đánh giá trực tiếp bởi mô hình Local AI (Ollama) kết hợp kiểm tra độ bám sát đề bài. Điểm số là ước lượng học tập.");
        }
        catch
        {
            return null;
        }
    }

    private async Task<CoachResult?> TryEvaluateWithCloudApiAsync(
        CoachInput input,
        string cloudBaseUrl,
        string apiKey,
        CancellationToken token)
    {
        var endpoint = ValidateCloudApiUri(cloudBaseUrl, "chat/completions");
        var trimmedKey = apiKey.Trim();
        var topicContext = !string.IsNullOrWhiteSpace(input.TopicPrompt)
            ? $" Assigned Topic: '{input.TopicTitle}' — Prompt: '{input.TopicPrompt}'. Check strictly if the user's text answers this topic. If off-topic, warn in Vietnamese and provide a rewrite answering the assigned topic."
            : "";

        var sysPrompt =
            "You assess English learning drafts. Return ONLY valid JSON with keys: " +
            "{\"mode\":\"live\",\"cefr\":\"A1|A2|B1|B2|C1|C2\",\"estimatedBand\":6.0," +
            "\"scores\":{\"grammar\":6.0,\"vocabulary\":6.0,\"coherence\":6.0,\"fluency\":null,\"pronunciation\":null}," +
            "\"feedback\":[{\"original\":\"exact phrase from text\",\"suggestion\":\"improved English phrase\",\"reason\":\"giải thích ngắn gọn bằng tiếng Việt\"}]," +
            "\"rewrite\":\"natural improved English paragraph matching the assigned topic\",\"disclaimer\":\"Vietnamese disclaimer\"}." +
            $" Task: {(input.Kind == "speaking" ? "speaking transcript" : "writing")}. Target exam: {input.Exam}." +
            topicContext;

        var messages = new[]
        {
            new { role = "system", content = sysPrompt },
            new { role = "user", content = input.Text }
        };

        foreach (var modelName in GetCloudChatModelCandidates(cloudBaseUrl))
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, endpoint)
                {
                    Content = JsonContent.Create(BuildCloudChatPayload(modelName, messages, 0.3, 1400))
                };
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", trimmedKey);

                using var res = await _client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, token);
                if (res.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
                {
                    break;
                }

                if (!res.IsSuccessStatusCode)
                {
                    continue;
                }

                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(token));
                if (!doc.RootElement.TryGetProperty("choices", out var choicesEl)
                    || choicesEl.ValueKind != JsonValueKind.Array
                    || choicesEl.GetArrayLength() == 0)
                {
                    continue;
                }

                var contentEl = choicesEl[0].GetProperty("message").GetProperty("content");
                var rawContent = contentEl.GetString() ?? "";
                var parsed = ParseLlmEvaluationJson(
                    rawContent,
                    input,
                    "Đánh giá trực tiếp bởi mô hình Cloud AI kết hợp kiểm tra độ bám sát đề bài. Điểm số là ước lượng học tập.");
                if (parsed != null)
                {
                    return parsed;
                }
            }
            catch
            {
                // Thử model dự phòng tiếp theo nếu có lỗi mạng/parse
            }
        }

        return null;
    }

    public async Task<string?> TranscribeRoleplayAudioAsync(
        byte[] audioBytes,
        string contentType,
        CancellationToken token)
    {
        if (audioBytes.Length == 0 || IsDemoMode())
        {
            return null;
        }

        var (cloudUrl, cloudKey) = ResolveCloudConfig();
        if (string.IsNullOrWhiteSpace(cloudUrl) || string.IsNullOrWhiteSpace(cloudKey))
        {
            return null;
        }

        return await TranscribeCloudAudioBytesAsync(audioBytes, contentType, cloudUrl, cloudKey, token);
    }

    private async Task<string?> TranscribeWithCloudWhisperAsync(
        string filePath,
        string contentType,
        string cloudBaseUrl,
        string apiKey,
        CancellationToken token)
    {
        var endpoint = ValidateCloudApiUri(cloudBaseUrl, "audio/transcriptions");
        try
        {
            var bytes = await File.ReadAllBytesAsync(filePath, token);
            return await TranscribeCloudAudioBytesAsync(bytes, contentType, endpoint, apiKey, token);
        }
        catch
        {
            return null;
        }
    }

    private Task<string?> TranscribeCloudAudioBytesAsync(
        byte[] bytes,
        string contentType,
        string cloudBaseUrl,
        string apiKey,
        CancellationToken token)
    {
        var endpoint = ValidateCloudApiUri(cloudBaseUrl, "audio/transcriptions");
        return TranscribeCloudAudioBytesAsync(bytes, contentType, endpoint, apiKey, token);
    }

    private async Task<string?> TranscribeCloudAudioBytesAsync(
        byte[] bytes,
        string contentType,
        Uri endpoint,
        string apiKey,
        CancellationToken token)
    {
        try
        {
            var sttModel = _config["Ai:CloudSttModel"]?.Trim();
            if (string.IsNullOrWhiteSpace(sttModel)) sttModel = "whisper-large-v3-turbo";
            var trimmedKey = apiKey.Trim();
            var normalizedMime = (contentType ?? "audio/webm").Split(';')[0].Trim().ToLowerInvariant();
            if (normalizedMime == "audio/x-wav") normalizedMime = "audio/wav";
            if (normalizedMime == "audio/x-m4a") normalizedMime = "audio/mp4";

            var fileName = normalizedMime switch
            {
                "audio/wav" => "recording.wav",
                "audio/ogg" => "recording.ogg",
                "audio/mpeg" => "recording.mp3",
                "audio/mp4" => "recording.m4a",
                _ => "recording.webm"
            };

            if (normalizedMime is not ("audio/wav" or "audio/ogg" or "audio/mpeg" or "audio/mp4" or "audio/webm"))
            {
                normalizedMime = "audio/webm";
            }

            using var form = new MultipartFormDataContent();
            var fileContent = new ByteArrayContent(bytes);
            fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse(normalizedMime);
            form.Add(fileContent, "file", fileName);
            form.Add(new StringContent(sttModel), "model");
            form.Add(new StringContent("en"), "language");
            form.Add(new StringContent("json"), "response_format");

            using var req = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = form };
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", trimmedKey);

            using var res = await _client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, token);
            if (!res.IsSuccessStatusCode) return null;

            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(token));
            if (doc.RootElement.TryGetProperty("text", out var textEl) && textEl.ValueKind == JsonValueKind.String)
            {
                return textEl.GetString()?.Trim();
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    private CoachResult? ParseLlmEvaluationJson(string rawContent, CoachInput input, string disclaimer)
    {
        var (topicFeedback, topicRewrite) = BuildTopicAwareEvaluation(input);
        var isOffTopic = topicFeedback.Any(f => f.Reason.Contains("Lạc đề", StringComparison.OrdinalIgnoreCase));

        var start = rawContent.IndexOf('{');
        var end = rawContent.LastIndexOf('}');
        if (start < 0 || end <= start) return null;

        using var evalDoc = JsonDocument.Parse(rawContent[start..(end + 1)]);
        var root = evalDoc.RootElement;

        var validCefrs = new[] { "A1", "A2", "B1", "B2", "C1", "C2" };
        var rawCefr = (root.TryGetProperty("cefr", out var cProp) ? cProp.GetString() : "B1")?.Trim().ToUpperInvariant() ?? "B1";
        var cefr = validCefrs.FirstOrDefault(c => rawCefr.Contains(c, StringComparison.Ordinal)) ?? "B1";

        double ReadScore(JsonElement scoresObj, string name, double fallback)
        {
            if (scoresObj.ValueKind == JsonValueKind.Object && scoresObj.TryGetProperty(name, out var p) && p.TryGetDouble(out var d) && !double.IsNaN(d) && !double.IsInfinity(d))
            {
                return Math.Round(Math.Clamp(d, 0.0, 9.0), 1);
            }
            return fallback;
        }

        var scoresEl = root.TryGetProperty("scores", out var sEl) ? sEl : default;
        var grammarScore = ReadScore(scoresEl, "grammar", 6.0);
        var vocabScore = ReadScore(scoresEl, "vocabulary", 6.0);
        var coherenceScore = isOffTopic ? Math.Min(3.5, ReadScore(scoresEl, "coherence", 3.5)) : ReadScore(scoresEl, "coherence", 6.0);

        var feedback = new List<Correction>();
        if (isOffTopic)
        {
            feedback.AddRange(topicFeedback);
            cefr = cefr is "B2" or "C1" or "C2" ? "B1" : cefr;
        }

        if (root.TryGetProperty("feedback", out var fArr) && fArr.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in fArr.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object || feedback.Count >= 10) continue;
                var orig = item.TryGetProperty("original", out var oP) ? oP.GetString() ?? "" : "";
                var sug = item.TryGetProperty("suggestion", out var sP) ? sP.GetString() ?? "" : "";
                var reason = item.TryGetProperty("reason", out var rP) ? rP.GetString() ?? "" : "";
                if (!string.IsNullOrWhiteSpace(sug) || !string.IsNullOrWhiteSpace(reason))
                {
                    feedback.Add(new Correction(
                        orig.Length > 450 ? orig[..450] : orig,
                        string.IsNullOrWhiteSpace(sug) ? "Cải thiện diễn đạt câu." : (sug.Length > 900 ? sug[..900] : sug),
                        string.IsNullOrWhiteSpace(reason) ? "Gợi ý cải thiện từ mô hình AI." : (reason.Length > 1800 ? reason[..1800] : reason)
                    ));
                }
            }
        }

        if (feedback.Count == 0)
        {
            feedback.AddRange(topicFeedback);
        }

        var llmRewrite = root.TryGetProperty("rewrite", out var rwP) ? rwP.GetString() : null;
        var finalRewrite = isOffTopic || string.IsNullOrWhiteSpace(llmRewrite) || llmRewrite.Trim() == input.Text.Trim()
            ? topicRewrite
            : llmRewrite!;

        var band = Math.Round((grammarScore + vocabScore + coherenceScore) / 3.0, 1);
        var liveResult = new CoachResult(
            Mode: "live",
            Cefr: cefr,
            EstimatedBand: band,
            Scores: new Dictionary<string, double?>
            {
                ["grammar"] = grammarScore,
                ["vocabulary"] = vocabScore,
                ["coherence"] = coherenceScore,
                ["fluency"] = null,
                ["pronunciation"] = null
            },
            Feedback: feedback,
            Rewrite: finalRewrite,
            Disclaimer: disclaimer,
            Transcript: input.Kind == "speaking" ? input.Text : null
        );

        return ValidateAndSanitizeResult(liveResult, input.Kind == "speaking", isDemo: false);
    }

    private sealed record TopicEvaluationProfile(
        string[] Keywords,
        string OpeningSuggestion,
        string ModelRewrite
    );

    private static TopicEvaluationProfile? ResolveTopicProfile(string? topicTitle, string? topicPrompt)
    {
        var combined = $"{topicTitle} {topicPrompt}".ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(combined))
        {
            return null;
        }

        if (combined.Contains("career") || combined.Contains("field of study") || combined.Contains("mục tiêu nghề nghiệp"))
        {
            return new TopicEvaluationProfile(
                Keywords: ["career", "study", "work", "job", "field", "major", "university", "engineer", "developer", "business", "company", "english", "communication", "goal", "goals", "future", "profession", "professional", "industry", "role"],
                OpeningSuggestion: "Hello, my name is [Name], and I am currently studying/working in [Field]. Over the next three years, improving my English communication will help me achieve my career goals.",
                ModelRewrite: "Hello, I am currently a final-year Information Technology student specializing in full-stack software development. In my daily study and project work, I frequently read technical documentation and collaborate on web applications. Over the next three years, improving my English communication skills will enable me to work seamlessly with international engineering teams, present technical solutions confidently, and advance toward a senior software engineer role at a global technology company."
            );
        }

        if (combined.Contains("memorable journey") || combined.Contains("hành trình đáng nhớ"))
        {
            return new TopicEvaluationProfile(
                Keywords: ["journey", "trip", "travel", "visited", "visit", "city", "bus", "flight", "train", "hotel", "homestay", "summer", "vacation", "memorable", "explore", "lake", "mountain", "beach", "market", "friends", "family"],
                OpeningSuggestion: "One of the most memorable journeys I have ever taken was a three-day trip to [Destination] with my closest friends.",
                ModelRewrite: "Last summer, I embarked on an unforgettable journey to Da Lat with my closest friends. After taking an overnight bus from Ho Chi Minh City, we were greeted by the crisp, misty morning air and tranquil pine forests. During our three-day stay, we explored Xuan Huong Lake, savored local night-market delicacies, and shared meaningful late-night conversations. Ultimately, this trip not only helped me recharge away from academic and work pressures but also strengthened our lifelong friendship."
            );
        }

        if (combined.Contains("daily habit") || combined.Contains("thói quen"))
        {
            return new TopicEvaluationProfile(
                Keywords: ["habit", "routine", "daily", "morning", "schedule", "focus", "productive", "productivity", "study", "learn", "work", "effective", "effectively", "plan", "time", "discipline", "practice"],
                OpeningSuggestion: "A daily habit that helps me learn and work much more effectively is planning my top three priorities every morning.",
                ModelRewrite: "One daily habit that has significantly improved my learning efficiency is organizing my top three tasks every morning using the time-blocking method. Before checking social media or messages, I dedicate forty-five minutes to deep, uninterrupted study on challenging subjects. For example, maintaining this consistent routine has helped me master complex concepts faster while reducing last-minute stress before exams."
            );
        }

        if (combined.Contains("artificial intelligence") || combined.Contains("classroom teaching"))
        {
            return new TopicEvaluationProfile(
                Keywords: ["ai", "artificial", "intelligence", "teacher", "teachers", "professor", "professors", "university", "universities", "classroom", "student", "students", "education", "technology", "learning", "human", "mentor"],
                OpeningSuggestion: "While artificial intelligence tools are transforming university education, human professors remain indispensable mentors.",
                ModelRewrite: "In modern higher education, artificial intelligence tools are rapidly reshaping how university students acquire knowledge. While some argue that automated platforms could replace traditional classroom teaching, I firmly believe that AI should complement rather than replace human educators. On the one hand, AI provides personalized pacing and instant feedback. On the other hand, professors remain irreplaceable because they foster critical thinking, ethical reasoning, and human empathy."
            );
        }

        if (combined.Contains("remotely from home") || combined.Contains("làm việc từ xa"))
        {
            return new TopicEvaluationProfile(
                Keywords: ["remote", "remotely", "home", "office", "offices", "commute", "commuting", "work", "working", "employee", "employees", "company", "hybrid", "flexible", "productivity", "traffic", "balance"],
                OpeningSuggestion: "Although working remotely from home has minor social drawbacks, its benefits for productivity and work-life balance clearly outweigh the disadvantages.",
                ModelRewrite: "In many countries, an increasing number of professionals are choosing to work remotely from home rather than commuting daily to central offices. Although remote work can occasionally reduce spontaneous face-to-face interaction, I believe its advantages far outweigh the disadvantages. Eliminating long commutes saves valuable time, reduces urban traffic congestion, and allows employees to work in a focused, flexible environment."
            );
        }

        if (combined.Contains("soft-skills") || combined.Contains("kỹ năng mềm"))
        {
            return new TopicEvaluationProfile(
                Keywords: ["soft", "skill", "skills", "communication", "training", "company", "companies", "budget", "technical", "equipment", "team", "employee", "employees", "workplace", "client", "business", "invest"],
                OpeningSuggestion: "I completely agree that companies should invest as much in soft-skills communication training as they do in technical equipment.",
                ModelRewrite: "I strongly agree that companies should allocate equal budget to soft-skills communication training and technical equipment. Even the most advanced hardware cannot prevent project failures if teams fail to communicate requirements clearly. Furthermore, strong presentation, negotiation, and client-support skills directly strengthen customer relationships and drive sustainable business growth."
            );
        }

        if (combined.Contains("weekly project status meetings") || combined.Contains("quy trình họp tuần"))
        {
            return new TopicEvaluationProfile(
                Keywords: ["dear", "meeting", "meetings", "weekly", "project", "status", "director", "agenda", "minute", "minutes", "schedule", "report", "team", "email", "productive", "proposal"],
                OpeningSuggestion: "Dear Director, I am writing to propose two practical ways to make our weekly project status meetings shorter and more productive.",
                ModelRewrite: "Subject: Proposal to Streamline Weekly Project Status Meetings\n\nDear Department Director,\n\nI am writing to suggest two practical improvements to make our weekly project status meetings shorter and more productive. First, team members can share written progress updates 24 hours before the meeting. Second, we can limit the live session to 20 minutes focused strictly on resolving cross-team blockers. I would welcome the chance to trial this format over the next two weeks.\n\nSincerely,\nProject Team"
            );
        }

        if (combined.Contains("practical skill") || combined.Contains("tự học thành công"))
        {
            return new TopicEvaluationProfile(
                Keywords: ["skill", "practical", "taught", "myself", "yourself", "learn", "learned", "outside", "class", "classes", "coding", "cooking", "photography", "speaking", "practice", "video", "project"],
                OpeningSuggestion: "A practical skill that I successfully taught myself outside of formal classes is [Skill, e.g., web programming / cooking].",
                ModelRewrite: "One practical skill that I taught myself outside of formal classes is web application programming. I started by following structured online documentation and building small projects every evening. Whenever I ran into bugs, I practiced debugging systematically and reading community solutions. Today, this self-taught skill allows me to build complete software systems independently."
            );
        }

        if (combined.Contains("book, article, or documentary") || combined.Contains("thay đổi góc nhìn"))
        {
            return new TopicEvaluationProfile(
                Keywords: ["book", "article", "documentary", "read", "watched", "author", "perspective", "changed", "think", "idea", "lesson", "mindset", "story", "topic", "inspired"],
                OpeningSuggestion: "A book that significantly changed the way I think about personal growth is 'Atomic Habits' by James Clear.",
                ModelRewrite: "A book that profoundly changed my perspective on learning is 'Atomic Habits' by James Clear. I discovered it while looking for ways to manage my university study schedule more effectively. The key idea that stood out to me is that small, consistent daily habits compound into extraordinary long-term results. It shifted my focus from short-term goals to sustainable daily systems."
            );
        }

        if (combined.Contains("economic growth") || combined.Contains("environmental sustainability"))
        {
            return new TopicEvaluationProfile(
                Keywords: ["economic", "economy", "growth", "environment", "environmental", "sustainability", "sustainable", "government", "governments", "business", "businesses", "citizen", "citizens", "green", "energy", "carbon", "pollution"],
                OpeningSuggestion: "Governments, businesses, and citizens must work together to balance economic growth with environmental sustainability.",
                ModelRewrite: "Balancing rapid economic growth with environmental sustainability requires joint action from governments, businesses, and citizens. Governments can enforce clean-energy standards and offer green tax incentives, while businesses should adopt resource-efficient production methods. At the same time, individual citizens contribute by reducing single-use waste and supporting eco-conscious companies."
            );
        }

        if (combined.Contains("two days behind schedule") || combined.Contains("nguy cơ trễ hạn"))
        {
            return new TopicEvaluationProfile(
                Keywords: ["behind", "schedule", "delay", "delayed", "bug", "bugs", "test", "testing", "fix", "fixes", "prioritize", "client", "informed", "team", "lead", "deliverable", "software", "deadline"],
                OpeningSuggestion: "To handle the two-day delay caused by testing bugs, I will prioritize critical blocker fixes first and send an immediate timeline update to the client.",
                ModelRewrite: "To address the two-day delay in our software deliverable, I have organized a clear recovery plan. First, our developers are prioritizing critical blocker bugs that affect core features while deferring minor cosmetic issues. Second, we have assigned extra QA support to verify each fix immediately. Finally, I will update the client today with a transparent status report and a confirmed delivery schedule."
            );
        }

        if (combined.Contains("hybrid work schedule") || combined.Contains("three days in the office"))
        {
            return new TopicEvaluationProfile(
                Keywords: ["hybrid", "three", "two", "days", "office", "remote", "schedule", "team", "teams", "work", "effective", "arrangement", "balance", "commute", "meeting", "focus"],
                OpeningSuggestion: "In my opinion, a hybrid schedule of three days in the office and two days remote is the most effective arrangement for modern teams.",
                ModelRewrite: "I believe a hybrid work schedule—combining three days in the office with two remote days—is the most effective model for modern teams. In-office days enable collaborative brainstorming, rapid decision-making, and stronger team bonding. Meanwhile, the two remote days eliminate commuting stress and give employees uninterrupted time for deep, focused work."
            );
        }

        return null;
    }

    public static (List<Correction> Feedback, string Rewrite) BuildTopicAwareEvaluation(CoachInput input)
    {
        var feedback = new List<Correction>();
        var text = input.Text ?? "";
        var rewrite = text;

        var sampleErrors = new (string Wrong, string Right, string Reason)[]
        {
            ("I is", "I am", "Kiểm tra sự hòa hợp chủ ngữ và động từ ('I' đi với 'am')."),
            ("She go", "She goes", "Kiểm tra sự hòa hợp chủ ngữ số ít ('She' đi với 'goes')."),
            ("He go", "He goes", "Kiểm tra sự hòa hợp chủ ngữ số ít ('He' đi với 'goes')."),
            ("I has", "I have", "Chủ ngữ 'I' đi với động từ 'have'."),
            ("they was", "they were", "Chủ ngữ số nhiều 'they' đi với 'were' ở quá khứ.")
        };

        foreach (var (wrong, right, reason) in sampleErrors)
        {
            if (rewrite.Contains(wrong, StringComparison.Ordinal))
            {
                feedback.Add(new Correction(wrong, right, reason));
                rewrite = rewrite.Replace(wrong, right, StringComparison.Ordinal);
            }
        }

        var profile = ResolveTopicProfile(input.TopicTitle, input.TopicPrompt);
        if (profile != null)
        {
            var lowerText = text.ToLowerInvariant();
            var matchedKeywords = profile.Keywords
                .Where(k => System.Text.RegularExpressions.Regex.IsMatch(lowerText, $@"\b{System.Text.RegularExpressions.Regex.Escape(k)}\b"))
                .Distinct()
                .ToList();

            var firstSentence = text.Split(['.', '!', '?'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim() ?? text;
            if (firstSentence.Length > 140) firstSentence = firstSentence[..140] + "...";

            if (matchedKeywords.Count < 2)
            {
                var topicLabel = !string.IsNullOrWhiteSpace(input.TopicTitle) ? input.TopicTitle : input.TopicPrompt;
                feedback.Insert(0, new Correction(
                    firstSentence,
                    profile.OpeningSuggestion,
                    $"⚠️ Cảnh báo lạc đề (Off-topic): Đề bài đã chọn là \"{topicLabel}\" ({input.TopicPrompt}), nhưng bài làm của bạn đang viết về nội dung khác không khớp với yêu cầu trọng tâm của đề bài. Hãy viết đúng chủ đề đã chọn."
                ));

                feedback.Add(new Correction(
                    "",
                    $"Từ khóa & ý chính cần triển khai cho đề \"{topicLabel}\": {string.Join(", ", profile.Keywords.Take(8))}",
                    "Bám sát các câu hỏi trong đề bài và phần Gợi ý dàn ý để đảm bảo tiêu chí Task Response."
                ));

                // Provide the topic-aligned model rewrite instead of echoing back the off-topic text
                return (feedback, profile.ModelRewrite);
            }
        }

        // On-topic stylistic & vocabulary upgrades grounded in the user's actual phrases
        var styleUpgrades = new (string Original, string Upgraded, string Reason)[]
        {
            ("very cold and foggy", "remarkably chilly and misty", "Nâng cấp cụm tính từ miêu tả thời tiết sinh động và tự nhiên hơn."),
            ("many famous places", "numerous renowned attractions", "Dùng 'numerous renowned attractions' giúp từ vựng đạt mức B2/C1."),
            ("I felt very happy", "I felt truly fulfilled and refreshed", "Thay 'very happy' bằng cụm tính từ giàu cảm xúc hơn."),
            ("very different from", "strikingly different from", "Dùng trạng từ 'strikingly' nhấn mạnh sự khác biệt tự nhiên hơn 'very'."),
            ("a lot of", "a wide range of", "Thay 'a lot of' bằng 'a wide range of' trong văn viết trang trọng.")
        };

        foreach (var (orig, upgraded, reason) in styleUpgrades)
        {
            if (rewrite.Contains(orig, StringComparison.OrdinalIgnoreCase))
            {
                feedback.Add(new Correction(orig, upgraded, reason));
                rewrite = System.Text.RegularExpressions.Regex.Replace(
                    rewrite,
                    System.Text.RegularExpressions.Regex.Escape(orig),
                    upgraded,
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            }
        }

        if (feedback.Count == 0)
        {
            var topicNote = !string.IsNullOrWhiteSpace(input.TopicTitle)
                ? $"Bài viết đã bám sát chủ đề \"{input.TopicTitle}\"."
                : "Đây là gợi ý theo quy tắc, không phải đánh giá của mô hình AI.";
            feedback.Add(new Correction(
                "",
                "Thêm ví dụ cụ thể và từ nối học thuật (Furthermore, However, Consequently) để liên kết các ý chặt chẽ hơn.",
                topicNote
            ));
        }

        return (feedback, rewrite);
    }
}
