using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace EnglishFun.Web.Controllers;

[Authorize]
public class PlacementController(AppDbContext db, CurrentUser current, LearningService learning) : Controller
{
    public IActionResult Index() => View();
    [HttpPost]
    public async Task<IActionResult> Start()
    {
        try { var session = await learning.StartPlacementAsync(current.Id); return RedirectToAction("Run", new { id = session.Id }); } catch (RuleException e) { TempData["Error"] = e.Message; return RedirectToAction("Index"); }
    }
    public async Task<IActionResult> Run(Guid id)
    {
        var session = await db.Placements.Include(p => p.Answers).SingleOrDefaultAsync(p => p.Id == id && p.UserId == current.Id); if (session == null) return NotFound();
        var question = session.QuestionId.HasValue ? await db.Questions.FindAsync(session.QuestionId) : null; return View(new PlacementPageModel(session, question));
    }
    [HttpPost]
    public async Task<IActionResult> Answer(Guid id, AnswerInput input)
    {
        if (!ModelState.IsValid) { TempData["Error"] = "Hãy chọn một đáp án."; return RedirectToAction("Run", new { id }); }
        try { await learning.AnswerPlacementAsync(current.Id, id, input.QuestionId, input.Answer); } catch (RuleException e) { TempData["Error"] = e.Message; } catch (DbUpdateConcurrencyException) { TempData["Error"] = "Câu hỏi đã được xử lý. Vui lòng tải lại."; }
        return RedirectToAction("Run", new { id });
    }
}
