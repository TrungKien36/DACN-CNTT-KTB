using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishFun.Web.Controllers;

public class GrammarController(
    GrammarService grammarService,
    CurrentUser current,
    TimeProvider clock
) : Controller
{
    public async Task<IActionResult> Index()
    {
        var model = await grammarService.GetListAsync(current.Id);
        return View(model);
    }

    public async Task<IActionResult> Topic(Guid id)
    {
        var model = await grammarService.GetStudyTopicAsync(id, current.Id);
        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    [Authorize]
    public async Task<IActionResult> Practice(Guid id)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var model = await grammarService.CreatePracticeSessionAsync(id, current.Id, now);
        if (model == null)
        {
            return NotFound("Chủ điểm ngữ pháp không tồn tại hoặc chưa có câu hỏi thực hành.");
        }

        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(GrammarSubmitModel input)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var (attemptId, error) = await grammarService.SubmitPracticeAsync(
            current.Id,
            input.Token,
            input.Answers,
            now
        );

        if (error != null)
        {
            if (error.StartsWith("FORBIDDEN", StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            return BadRequest(error);
        }

        return RedirectToAction(nameof(Result), new { id = attemptId });
    }

    [Authorize]
    public async Task<IActionResult> Result(Guid id)
    {
        var (model, forbidden) = await grammarService.GetResultAsync(id, current.Id);

        if (forbidden)
        {
            return Forbid();
        }

        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    [Authorize]
    public async Task<IActionResult> History()
    {
        var history = await grammarService.GetUserHistoryAsync(current.Id);
        return View(history);
    }
}
