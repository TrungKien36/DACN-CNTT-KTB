using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishFun.Web.Controllers;

[Authorize]
public class RoleplayController(CoachService coach) : Controller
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

    [HttpGet]
    public IActionResult Index(string scenario = "job_interview")
    {
        ViewBag.Scenario = scenario;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Turn(string scenario, string message, string? history, CancellationToken token)
    {
        try
        {
            var result = await coach.RoleplayAsync(scenario, message, token, history);
            return Json(result);
        }
        catch (ArgumentException ex)
        {
            var cleanMessage = ex.Message.Split(" (Parameter", StringSplitOptions.None)[0].Trim();
            return BadRequest(new { error = cleanMessage });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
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
