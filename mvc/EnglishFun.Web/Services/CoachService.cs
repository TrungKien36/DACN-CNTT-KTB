using System.Net.Http.Headers;
using System.Net.Http.Json;
using EnglishFun.Web.Models;
namespace EnglishFun.Web.Services;

public class CoachService(HttpClient client, IConfiguration config)
{
    public async Task<CoachResult> EvaluateAsync(CoachInput input, CancellationToken token)
    {
        var baseUrl = config["Ai:BaseUrl"]; var key = config["Ai:ServiceKey"];
        if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(key))
        {
            var feedback = new List<Correction>(); var rewrite = input.Text;
            foreach (var pair in new[] { ("I is", "I am"), ("She go", "She goes"), ("He go", "He goes") }) if (rewrite.Contains(pair.Item1, StringComparison.Ordinal)) { feedback.Add(new(pair.Item1, pair.Item2, "Kiểm tra sự hòa hợp chủ ngữ và động từ.")); rewrite = rewrite.Replace(pair.Item1, pair.Item2, StringComparison.Ordinal); }
            if (feedback.Count == 0) feedback.Add(new("", "Thêm ví dụ cụ thể và liên kết các ý.", "Đây là gợi ý theo quy tắc, không phải đánh giá của mô hình AI."));
            return new("mock", "A2", null, new() { ["grammar"] = 4, ["vocabulary"] = 4, ["coherence"] = input.Kind == "writing" ? 4 : null, ["fluency"] = null, ["pronunciation"] = null }, feedback, rewrite, "Dữ liệu minh họa theo quy tắc; điểm và CEFR không phải kết quả đo năng lực. Không đo phát âm hoặc độ trôi chảy từ văn bản.", input.Kind == "speaking" ? input.Text : null);
        }
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(baseUrl.TrimEnd('/') + "/"), input.Kind == "writing" ? "writing" : "speaking/text"));
        request.Headers.Add("x-service-key", key); request.Content = JsonContent.Create(new { text = input.Text, exam = input.Exam });
        using var response = await client.SendAsync(request, token); response.EnsureSuccessStatusCode(); return await response.Content.ReadFromJsonAsync<CoachResult>(cancellationToken: token) ?? throw new HttpRequestException("Dịch vụ trả kết quả rỗng.");
    }
    public async Task<CoachResult> AudioAsync(IFormFile audio, string exam, CancellationToken token)
    {
        var baseUrl = config["Ai:BaseUrl"]; var key = config["Ai:ServiceKey"];
        if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(key)) throw new RuleException("Chưa cấu hình dịch vụ chuyển giọng nói. Bạn có thể luyện bằng văn bản; hệ thống sẽ không tự tạo transcript.");
        if (audio.Length == 0 || audio.Length > 10 * 1024 * 1024 || !new[] { "audio/webm", "audio/wav", "audio/mpeg", "audio/mp4", "audio/ogg" }.Contains(audio.ContentType)) throw new RuleException("Cần tệp âm thanh hợp lệ, tối đa 10 MB.");
        using var form = new MultipartFormDataContent(); await using var stream = audio.OpenReadStream(); var content = new StreamContent(stream); content.Headers.ContentType = MediaTypeHeaderValue.Parse(audio.ContentType); form.Add(content, "audio", "recording" + (audio.ContentType == "audio/webm" ? ".webm" : ".wav")); form.Add(new StringContent(exam), "exam");
        using var request = new HttpRequestMessage(HttpMethod.Post, baseUrl.TrimEnd('/') + "/speaking/audio"); request.Headers.Add("x-service-key", key); request.Content = form;
        using var response = await client.SendAsync(request, token); response.EnsureSuccessStatusCode(); return await response.Content.ReadFromJsonAsync<CoachResult>(cancellationToken: token) ?? throw new HttpRequestException();
    }
}
