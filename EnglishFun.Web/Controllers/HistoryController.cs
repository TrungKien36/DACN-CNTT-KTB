using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishFun.Web.Controllers;

[Authorize]
public class HistoryController(
    HistoryService historyService,
    CurrentUser current
) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(HistoryFilterType filter = HistoryFilterType.All, int page = 1)
    {
        var model = await historyService.GetUnifiedHistoryAsync(current.Id, filter, page, 10);
        return View(model);
    }
}
