using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishFun.Web.Controllers;

[Authorize]
public class RoleplayController(CoachService coach) : Controller
{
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
}
