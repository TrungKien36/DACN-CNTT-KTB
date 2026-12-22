using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishFun.Web.Controllers;

public class VocabularyController(
    VocabularyService vocabularyService,
    CurrentUser current,
    TimeProvider clock
) : Controller
{
    public async Task<IActionResult> Index(string? topic, string? q, string? cefr, int page = 1, string? addWord = null)
    {
        var model = await vocabularyService.GetListAsync(
            current.Id,
            topic,
            q,
            cefr,
            page
        );

        if (!string.IsNullOrWhiteSpace(addWord))
        {
            ViewBag.AddWord = addWord.Trim();
        }

        return View(model);
    }

    public async Task<IActionResult> Detail(Guid id, string? returnUrl = null)
    {
        var model = await vocabularyService.GetDetailAsync(id, current.Id);
        if (model == null)
        {
            return NotFound();
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            ViewBag.ReturnUrl = returnUrl;
        }

        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(Guid wordId, string? returnUrl)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var (success, message) = await vocabularyService.SaveWordAsync(current.Id, wordId, now);

        if (success)
        {
            TempData["Success"] = message;
        }
        else
        {
            TempData["Error"] = message;
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(Guid wordId, string? returnUrl)
    {
        var (success, message) = await vocabularyService.RemoveWordAsync(current.Id, wordId);

        if (success)
        {
            TempData["Success"] = message;
        }
        else
        {
            TempData["Error"] = message;
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Lookup(string? word)
    {
        var result = await vocabularyService.LookupWordAsync(word, current.Id);
        return Json(result);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreatePersonal(VocabularyWordInputModel input)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var (success, message, _) = await vocabularyService.CreatePersonalWordAsync(current.Id, input, now);
        if (success)
        {
            TempData["Success"] = message;
        }
        else
        {
            TempData["Error"] = message;
        }

        return RedirectToAction(nameof(Index), new { q = input.Word });
    }
}
