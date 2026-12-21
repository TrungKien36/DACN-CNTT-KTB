using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishFun.Web.Controllers;

[Authorize]
public class PracticeController(
    PracticeExamService practiceService,
    CurrentUser current
) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = await practiceService.GetPracticeSetsAsync(current.Id);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(Guid id)
    {
        try
        {
            var attempt = await practiceService.StartAttemptAsync(id, current.Id);
            return RedirectToAction(nameof(Take), new { id = attempt.Id });
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    public async Task<IActionResult> Take(Guid id)
    {
        var (model, isCompleted, isForbidden) = await practiceService.GetTakeViewModelAsync(id, current.Id);

        if (isForbidden)
        {
            return Forbid();
        }

        if (isCompleted)
        {
            return RedirectToAction(nameof(Result), new { id });
        }

        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAnswer([FromBody] PracticeAnswerSaveInput input)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new { success = false, message = "Dữ liệu không hợp lệ." });
        }

        var (success, message, expired, conflict, newToken) = await practiceService.SaveAnswerAsync(input, current.Id);

        if (expired)
        {
            return StatusCode(409, new { success = false, message, expired = true });
        }

        if (conflict)
        {
            return StatusCode(409, new { success = false, message, conflict = true });
        }

        if (!success)
        {
            return BadRequest(new { success = false, message });
        }

        return Ok(new { success = true, message, token = newToken });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(PracticeSubmitInput input)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var (success, message, forbidden) = await practiceService.SubmitAttemptAsync(input, current.Id);

        if (forbidden)
        {
            return Forbid();
        }

        if (!success)
        {
            TempData["Error"] = message;
            return RedirectToAction(nameof(Take), new { id = input.AttemptId });
        }

        return RedirectToAction(nameof(Result), new { id = input.AttemptId });
    }

    [HttpGet]
    public async Task<IActionResult> Result(Guid id)
    {
        var (model, forbidden) = await practiceService.GetResultViewModelAsync(id, current.Id);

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
}
