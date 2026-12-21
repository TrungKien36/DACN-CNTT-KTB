using System.Text.Json;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AdminPracticeController(
    AppDbContext db
) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var sets = await db.PracticeSets
            .AsNoTracking()
            .OrderBy(s => s.Cefr)
            .ThenBy(s => s.Title)
            .Select(s => new AdminPracticeSetItemViewModel
            {
                Id = s.Id,
                Title = s.Title,
                Cefr = s.Cefr,
                DurationMinutes = s.DurationMinutes,
                QuestionCount = s.Questions.Count,
                AttemptCount = s.Attempts.Count,
                IsArchived = s.IsArchived,
                CreatedAt = s.CreatedAt
            })
            .ToListAsync();

        return View(new AdminPracticeListViewModel { Sets = sets });
    }

    [HttpGet]
    public IActionResult CreateSet()
    {
        return View("EditSet", new PracticeSetInputModel());
    }

    [HttpGet]
    public async Task<IActionResult> EditSet(Guid id)
    {
        var set = await db.PracticeSets.FindAsync(id);
        if (set == null)
        {
            return NotFound();
        }

        var model = new PracticeSetInputModel
        {
            Id = set.Id,
            Title = set.Title,
            Description = set.Description,
            Cefr = set.Cefr,
            DurationMinutes = set.DurationMinutes,
            IsArchived = set.IsArchived
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSet(PracticeSetInputModel input)
    {
        if (!ModelState.IsValid)
        {
            return View("EditSet", input);
        }

        if (input.Id.HasValue && input.Id.Value != Guid.Empty)
        {
            var set = await db.PracticeSets.FindAsync(input.Id.Value);
            if (set == null)
            {
                return NotFound();
            }

            set.Title = input.Title.Trim();
            set.Description = input.Description.Trim();
            set.Cefr = input.Cefr.Trim().ToUpperInvariant();
            set.DurationMinutes = input.DurationMinutes;
            set.IsArchived = input.IsArchived;
            set.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            var set = new PracticeSet
            {
                Title = input.Title.Trim(),
                Description = input.Description.Trim(),
                Cefr = input.Cefr.Trim().ToUpperInvariant(),
                DurationMinutes = input.DurationMinutes,
                IsArchived = input.IsArchived,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            db.PracticeSets.Add(set);
        }

        await db.SaveChangesAsync();
        TempData["Success"] = "Lưu đề thi thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleArchiveSet(Guid id)
    {
        var set = await db.PracticeSets.FindAsync(id);
        if (set == null)
        {
            return NotFound();
        }

        set.IsArchived = !set.IsArchived;
        set.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        TempData["Success"] = set.IsArchived ? "Đã lưu trữ đề thi." : "Đã mở lại đề thi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSet(Guid id)
    {
        var set = await db.PracticeSets
            .Include(s => s.Attempts)
            .Include(s => s.Questions)
            .SingleOrDefaultAsync(s => s.Id == id);

        if (set == null)
        {
            return NotFound();
        }

        // Block delete if history exists to protect attempts and integrity
        if (set.Attempts.Count != 0)
        {
            TempData["Error"] = "Không thể xóa đề thi đã có lịch sử làm bài của học viên. Vui lòng chọn Lưu trữ để ẩn khỏi danh sách.";
            return RedirectToAction(nameof(Index));
        }

        db.PracticeQuestions.RemoveRange(set.Questions);
        db.PracticeSets.Remove(set);
        await db.SaveChangesAsync();

        TempData["Success"] = "Đã xóa đề thi thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Questions(Guid id)
    {
        var set = await db.PracticeSets
            .Include(s => s.Questions.OrderBy(q => q.Order))
            .Include(s => s.Attempts)
            .SingleOrDefaultAsync(s => s.Id == id);

        if (set == null)
        {
            return NotFound();
        }

        var model = new AdminPracticeSetDetailViewModel
        {
            Set = set,
            Questions = set.Questions.OrderBy(q => q.Order).ToList(),
            AttemptCount = set.Attempts.Count
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> CreateQuestion(Guid practiceSetId)
    {
        var set = await db.PracticeSets.Include(s => s.Questions).SingleOrDefaultAsync(s => s.Id == practiceSetId);
        if (set == null)
        {
            return NotFound();
        }

        var nextOrder = (set.Questions.Max(q => (int?)q.Order) ?? 0) + 1;
        return View("EditQuestion", new PracticeQuestionInputModel
        {
            PracticeSetId = practiceSetId,
            Order = nextOrder
        });
    }

    [HttpGet]
    public async Task<IActionResult> EditQuestion(Guid id)
    {
        var q = await db.PracticeQuestions.FindAsync(id);
        if (q == null)
        {
            return NotFound();
        }

        var options = JsonSerializer.Deserialize<List<string>>(q.OptionsJson) ?? [];
        while (options.Count < 4) options.Add("");

        var model = new PracticeQuestionInputModel
        {
            Id = q.Id,
            PracticeSetId = q.PracticeSetId,
            Order = q.Order,
            Prompt = q.Prompt,
            QuestionType = q.QuestionType,
            OptionA = options[0],
            OptionB = options[1],
            OptionC = options[2],
            OptionD = options[3],
            CorrectAnswer = q.CorrectAnswer,
            Explanation = q.Explanation
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveQuestion(PracticeQuestionInputModel input)
    {
        var options = new List<string> { input.OptionA?.Trim() ?? "", input.OptionB?.Trim() ?? "", input.OptionC?.Trim() ?? "", input.OptionD?.Trim() ?? "" };
        if (options.Any(string.IsNullOrWhiteSpace) || options.Distinct(StringComparer.OrdinalIgnoreCase).Count() != 4)
        {
            ModelState.AddModelError(nameof(input.OptionA), "Bốn phương án phải khác nhau và không được để trống.");
        }
        if (!options.Contains(input.CorrectAnswer?.Trim() ?? ""))
        {
            ModelState.AddModelError(nameof(input.CorrectAnswer), "Đáp án đúng phải trùng chính xác với một phương án.");
        }
        if (!ModelState.IsValid)
        {
            return View("EditQuestion", input);
        }

        if (!await db.PracticeSets.AnyAsync(s => s.Id == input.PracticeSetId)) return NotFound();
        var optionsJson = JsonSerializer.Serialize(options);
        var correctAnswer = input.CorrectAnswer!.Trim();

        if (input.Id.HasValue && input.Id.Value != Guid.Empty)
        {
            var q = await db.PracticeQuestions.FindAsync(input.Id.Value);
            if (q == null || q.PracticeSetId != input.PracticeSetId)
            {
                return NotFound();
            }

            q.Order = input.Order;
            q.Prompt = input.Prompt.Trim();
            q.QuestionType = input.QuestionType;
            q.OptionsJson = optionsJson;
            q.CorrectAnswer = correctAnswer;
            q.Explanation = input.Explanation.Trim();
            q.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            var q = new PracticeQuestion
            {
                PracticeSetId = input.PracticeSetId,
                Order = input.Order,
                Prompt = input.Prompt.Trim(),
                QuestionType = input.QuestionType,
                OptionsJson = optionsJson,
                CorrectAnswer = correctAnswer,
                Explanation = input.Explanation.Trim(),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            db.PracticeQuestions.Add(q);
        }

        await db.SaveChangesAsync();
        TempData["Success"] = "Lưu câu hỏi thành công.";
        return RedirectToAction(nameof(Questions), new { id = input.PracticeSetId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteQuestion(Guid id)
    {
        var q = await db.PracticeQuestions.FindAsync(id);
        if (q == null)
        {
            return NotFound();
        }

        var setId = q.PracticeSetId;
        db.PracticeQuestions.Remove(q);
        await db.SaveChangesAsync();

        TempData["Success"] = "Đã xóa câu hỏi.";
        return RedirectToAction(nameof(Questions), new { id = setId });
    }
}
