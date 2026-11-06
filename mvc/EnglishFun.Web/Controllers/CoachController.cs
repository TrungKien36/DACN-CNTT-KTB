using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace EnglishFun.Web.Controllers;

[Authorize, EnableRateLimiting("coach")]
public class CoachController(CoachService coach, AppDbContext db, CurrentUser current) : Controller
{
    public IActionResult Index(string kind = "writing") => View(new CoachPageModel(new() { Kind = kind == "speaking" ? "speaking" : "writing" }));
    [HttpPost]
    public async Task<IActionResult> Index(CoachInput input, CancellationToken token)
    {
        input.Kind = input.Kind == "speaking" ? "speaking" : "writing";
        if (!ModelState.IsValid) return View(new CoachPageModel(input));
        try { var result = await coach.EvaluateAsync(input, token); await LogAsync(input.Kind, result); return View(new CoachPageModel(input, result)); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { ModelState.AddModelError("", "Dịch vụ AI chưa sẵn sàng. Hãy thử lại sau."); return View(new CoachPageModel(input)); }
    }
    [HttpPost, RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<IActionResult> Audio(IFormFile? audio, string exam = "general", CancellationToken token = default)
    {
        if (audio == null || !new[] { "general", "ielts", "toeic" }.Contains(exam)) return BadRequest(new { error = "Tệp hoặc loại bài thi không hợp lệ." });
        try { var result = await coach.AudioAsync(audio, exam, token); await LogAsync("speaking", result); return Json(result); }
        catch (RuleException e) { return BadRequest(new { error = e.Message }); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { return StatusCode(503, new { error = "Không thể chuyển âm thanh lúc này. Không có transcript nào được tạo." }); }
    }
    private async Task LogAsync(string kind, CoachResult result) { db.AiLogs.Add(new() { UserId = current.Id, Kind = kind, Mode = result.Mode, Cefr = result.Cefr }); await db.SaveChangesAsync(); }
}
