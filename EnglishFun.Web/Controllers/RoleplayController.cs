using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Caching.Memory;

namespace EnglishFun.Web.Controllers;

[Authorize]
public class RoleplayController(
    CoachService coach,
    CurrentUser current,
    IMemoryCache cache,
    IConfiguration config,
    TimeProvider clock
) : Controller
{
    private const long MaxAudioBytes = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedAudioMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "audio/webm",
        "audio/wav",
        "audio/x-wav",
        "audio/ogg",
        "audio/mpeg",
        "audio/mp4",
        "audio/x-m4a"
    };

    private int GetDailyLimit() => Math.Clamp(config.GetValue<int?>("Coach:RoleplayDailyLimit") ?? 30, 5, 200);
    private string GetTurnCacheKey() => $"roleplay_turns:{current.Id}:{clock.GetUtcNow():yyyyMMdd}";

    [HttpGet]
    public IActionResult Index(string scenario = "job_interview")
    {
        var dailyLimit = GetDailyLimit();
        var usedToday = cache.Get<int>(GetTurnCacheKey());
        ViewBag.Scenario = scenario;
        ViewBag.DailyLimit = dailyLimit;
        ViewBag.RemainingTurns = Math.Max(0, dailyLimit - usedToday);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("coach")]
    public async Task<IActionResult> Turn(string scenario, string message, string? history, CancellationToken token)
    {
        var dailyLimit = GetDailyLimit();
        var cacheKey = GetTurnCacheKey();
        var usedToday = cache.Get<int>(cacheKey);
        if (usedToday >= dailyLimit)
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new
            {
                error = $"Bạn đã dùng hết {dailyLimit} lượt hội thoại AI hôm nay. Hãy quay lại luyện tiếp vào ngày mai nhé!"
            });
        }

        try
        {
            var result = await coach.RoleplayAsync(scenario, message, token, history);
            var nextUsed = usedToday + 1;
            cache.Set(cacheKey, nextUsed, TimeSpan.FromDays(1));
            var remainingToday = Math.Max(0, dailyLimit - nextUsed);

            return Json(new
            {
                mode = result.Mode,
                reply = result.Reply,
                correction = result.Correction,
                suggestion = result.Suggestion,
                followUpQuestion = result.FollowUpQuestion,
                remainingToday,
                dailyLimit
            });
        }
        catch (ArgumentException ex)
        {
            var cleanMessage = ex.Message.Split(" (Parameter", StringSplitOptions.None)[0].Trim();
            return BadRequest(new { error = cleanMessage });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("coach")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Transcribe(IFormFile? audio, CancellationToken token)
    {
        if (audio == null || audio.Length == 0)
        {
            return BadRequest(new { error = "Không tìm thấy dữ liệu âm thanh. Hãy thử nói lại gần micro." });
        }

        if (audio.Length > MaxAudioBytes)
        {
            return BadRequest(new { error = "Đoạn ghi âm quá dài (tối đa 5 MB)." });
        }

        var rawMime = (audio.ContentType ?? "audio/webm").Split(';')[0].Trim();
        if (!AllowedAudioMimeTypes.Contains(rawMime))
        {
            return BadRequest(new { error = "Định dạng âm thanh không được hỗ trợ." });
        }

        await using var ms = new MemoryStream((int)Math.Min(audio.Length, MaxAudioBytes));
        await audio.CopyToAsync(ms, token);
        var transcript = await coach.TranscribeRoleplayAudioAsync(ms.ToArray(), rawMime, token);
        if (string.IsNullOrWhiteSpace(transcript))
        {
            return BadRequest(new { error = "Không nhận diện được lời nói tiếng Anh rõ ràng. Hãy nói to, rõ gần micro hơn hoặc gõ trực tiếp." });
        }

        return Json(new { text = transcript });
    }
}
