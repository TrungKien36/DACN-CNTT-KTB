using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Web.Controllers;

[Authorize]
public class LessonController(
    AppDbContext db,
    CurrentUser current,
    LearningService learning
) : Controller
{
    [HttpPost]
    public async Task<IActionResult> Start(Guid id, bool review = false)
    {
        try
        {
            var run = await learning.StartLessonAsync(current.Id, id, review);
            return RedirectToAction("Run", new { id = run.Id });
        }
        catch (RuleException e)
        {
            TempData["Error"] = e.Message;
            return RedirectToAction("Index", "Dashboard");
        }
    }

    public async Task<IActionResult> Run(Guid id)
    {
        var run = await db.LearningRuns
            .Include(r => r.Lesson)
            .ThenInclude(l => l.Questions)
            .SingleOrDefaultAsync(r => r.Id == id && r.UserId == current.Id);

        if (run == null)
        {
            return NotFound();
        }

        var user = await learning.UserAsync(current.Id);
        var questions = run.Lesson.Questions
            .OrderBy(q => q.Prompt)
            .ThenBy(q => q.Id)
            .ToList();

        var currentQuestion = run.CompletedAt.HasValue
            ? null
            : questions.ElementAtOrDefault(run.Index);

        var pageModel = new LessonPageModel(run, currentQuestion, questions.Count, user);
        return View(pageModel);
    }

    [HttpPost]
    public async Task<IActionResult> Answer(Guid id, AnswerInput input)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Vui lòng nhập hoặc chọn câu trả lời.";
            return RedirectToAction("Run", new { id });
        }

        try
        {
            await learning.AnswerAsync(current.Id, id, input);
        }
        catch (RuleException e)
        {
            TempData["Error"] = e.Message;
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "Dữ liệu đã thay đổi. Hãy thử lại trên trang mới nhất.";
        }

        return RedirectToAction("Run", new { id });
    }
}
