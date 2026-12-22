using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishFun.Web.Controllers;

[Authorize]
public class ReviewController(
    ReviewService reviewService,
    CurrentUser current,
    TimeProvider clock
) : Controller
{
    public async Task<IActionResult> Index()
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var model = await reviewService.GetSessionAsync(current.Id, now);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(ReviewSubmitModel input)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var result = await reviewService.ProcessReviewAsync(
            current.Id,
            input.Token,
            input.Rating,
            now
        );

        return result.Status switch
        {
            ReviewProcessStatus.Success => RedirectToAction(nameof(Index)),
            ReviewProcessStatus.Forbidden => Forbid(),
            ReviewProcessStatus.NotFound => NotFound(result.Message),
            ReviewProcessStatus.InvalidToken => BadRequest(result.Message),
            ReviewProcessStatus.Expired => BadRequest(result.Message),
            ReviewProcessStatus.NotDue => BadRequest(result.Message),
            ReviewProcessStatus.InvalidRating => BadRequest(result.Message),
            ReviewProcessStatus.ConcurrencyConflict => Conflict(result.Message),
            ReviewProcessStatus.Replay => Conflict(result.Message),
            _ => BadRequest(result.Message)
        };
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewNow(Guid wordId)
    {
        var ok = await reviewService.ResetCardDueNowAsync(current.Id, wordId, clock.GetUtcNow().UtcDateTime);
        if (ok)
        {
            TempData["Success"] = "Đã đưa thẻ vào hàng đợi ôn tập ngay.";
        }
        else
        {
            TempData["Error"] = "Không tìm thấy từ vựng này trong sổ từ của bạn.";
        }

        return RedirectToAction(nameof(Index));
    }
}
