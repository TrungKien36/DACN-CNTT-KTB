using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishFun.Web.Controllers;

[Authorize]
public class GameController(
    CurrentUser current,
    WordSprintService sprint
) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string mode = "all")
    {
        var model = await sprint.GetPageModelAsync(current.Id, mode);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(string mode = "all")
    {
        try
        {
            var state = await sprint.StartAsync(current.Id, mode);
            return Json(state);
        }
        catch (RuleException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Answer(Guid sessionId, string token, string choice)
    {
        try
        {
            var state = await sprint.AnswerAsync(current.Id, sessionId, token, choice);
            return Json(state);
        }
        catch (RuleException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Finish(Guid sessionId)
    {
        try
        {
            var state = await sprint.FinishAsync(current.Id, sessionId);
            return Json(state);
        }
        catch (RuleException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
