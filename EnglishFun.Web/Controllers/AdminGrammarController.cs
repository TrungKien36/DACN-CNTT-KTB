using System.Text.Json;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AdminGrammarController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var topics = await db.GrammarTopics
            .Include(t => t.Questions.OrderBy(q => q.Order))
            .OrderBy(t => t.Order)
            .ToListAsync();

        var totalQuestions = await db.GrammarQuestions.CountAsync();
        var totalAttempts = await db.GrammarAttempts.CountAsync();

        var model = new AdminGrammarListModel(topics, totalQuestions, totalAttempts);
        return View(model);
    }

    public IActionResult CreateTopic()
    {
        return View("EditTopic", new GrammarTopicInputModel());
    }

    public async Task<IActionResult> EditTopic(Guid id)
    {
        var topic = await db.GrammarTopics.FindAsync(id);
        if (topic == null)
        {
            return NotFound();
        }

        var model = new GrammarTopicInputModel
        {
            Id = topic.Id,
            Title = topic.Title,
            Cefr = topic.Cefr,
            Summary = topic.Summary,
            Explanation = topic.Explanation,
            Examples = topic.Examples,
            Order = topic.Order,
            IsArchived = topic.IsArchived
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditTopic(Guid? id, GrammarTopicInputModel input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        GrammarTopic entity;
        if (id.HasValue && id.Value != Guid.Empty)
        {
            var existing = await db.GrammarTopics.FindAsync(id.Value);
            if (existing == null)
            {
                return NotFound();
            }
            entity = existing;
        }
        else
        {
            entity = new GrammarTopic();
            db.GrammarTopics.Add(entity);
        }

        entity.Title = input.Title.Trim();
        entity.Cefr = input.Cefr.Trim().ToUpperInvariant();
        entity.Summary = input.Summary.Trim();
        entity.Explanation = input.Explanation.Trim();
        entity.Examples = input.Examples.Trim();
        entity.Order = input.Order;
        entity.IsArchived = input.IsArchived;

        await db.SaveChangesAsync();
        TempData["Success"] = "Đã lưu chủ điểm ngữ pháp thành công.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> CreateQuestion(Guid topicId)
    {
        var topic = await db.GrammarTopics.FindAsync(topicId);
        if (topic == null)
        {
            return NotFound();
        }

        var nextOrder = await db.GrammarQuestions.CountAsync(q => q.TopicId == topicId) + 1;
        var model = new GrammarQuestionInputModel
        {
            TopicId = topicId,
            Order = nextOrder,
            OptionsJson = "[\"Option A\", \"Option B\", \"Option C\", \"Option D\"]"
        };

        ViewBag.TopicTitle = topic.Title;
        return View("EditQuestion", model);
    }

    public async Task<IActionResult> EditQuestion(Guid id)
    {
        var question = await db.GrammarQuestions
            .Include(q => q.Topic)
            .SingleOrDefaultAsync(q => q.Id == id);

        if (question == null)
        {
            return NotFound();
        }

        var model = new GrammarQuestionInputModel
        {
            Id = question.Id,
            TopicId = question.TopicId,
            Prompt = question.Prompt,
            OptionsJson = question.OptionsJson,
            Answer = question.Answer,
            Explanation = question.Explanation,
            Order = question.Order
        };

        ViewBag.TopicTitle = question.Topic?.Title ?? "Chủ điểm";
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditQuestion(Guid? id, GrammarQuestionInputModel input)
    {
        var topic = await db.GrammarTopics.FindAsync(input.TopicId);
        if (topic == null)
        {
            ModelState.AddModelError(nameof(input.TopicId), "Chủ điểm ngữ pháp không tồn tại.");
        }
        ViewBag.TopicTitle = topic?.Title ?? "Chủ điểm";

        // Validate JSON options array and answer safely without throwing NullReferenceException
        if (string.IsNullOrWhiteSpace(input.OptionsJson))
        {
            ModelState.AddModelError(nameof(input.OptionsJson), "Danh sách phương án lựa chọn (OptionsJson) là bắt buộc.");
        }
        else if (input.OptionsJson.Length > 2000)
        {
            ModelState.AddModelError(nameof(input.OptionsJson), "OptionsJson không được vượt quá 2000 ký tự.");
        }
        else
        {
            try
            {
                var options = JsonSerializer.Deserialize<List<string>>(input.OptionsJson);
                if (options == null || options.Count < 2 || options.Count > 10)
                {
                    ModelState.AddModelError(nameof(input.OptionsJson), "Cần có từ 2 đến 10 phương án lựa chọn.");
                }
                else if (options.Any(string.IsNullOrWhiteSpace))
                {
                    ModelState.AddModelError(nameof(input.OptionsJson), "Phương án lựa chọn không được để trống hoặc chỉ chứa khoảng trắng.");
                }
                else if (options.Any(o => o.Length > 200))
                {
                    ModelState.AddModelError(nameof(input.OptionsJson), "Mỗi phương án lựa chọn không được vượt quá 200 ký tự.");
                }
                else
                {
                    var distinctCount = options.Select(o => o.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count();
                    if (distinctCount != options.Count)
                    {
                        ModelState.AddModelError(nameof(input.OptionsJson), "Các phương án lựa chọn phải khác nhau, không được trùng lặp.");
                    }

                    if (string.IsNullOrWhiteSpace(input.Answer))
                    {
                        ModelState.AddModelError(nameof(input.Answer), "Đáp án đúng là bắt buộc.");
                    }
                    else
                    {
                        var trimmedAnswer = input.Answer.Trim();
                        if (!options.Any(o => string.Equals(o.Trim(), trimmedAnswer, StringComparison.OrdinalIgnoreCase)))
                        {
                            ModelState.AddModelError(nameof(input.Answer), "Đáp án đúng phải trùng khớp với một trong các phương án trong OptionsJson.");
                        }
                    }
                }
            }
            catch (JsonException)
            {
                ModelState.AddModelError(nameof(input.OptionsJson), "Định dạng JSON phương án lựa chọn chưa hợp lệ.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        GrammarQuestion entity;
        if (id.HasValue && id.Value != Guid.Empty)
        {
            var existing = await db.GrammarQuestions.FindAsync(id.Value);
            if (existing == null)
            {
                return NotFound();
            }
            entity = existing;
        }
        else
        {
            entity = new GrammarQuestion();
            db.GrammarQuestions.Add(entity);
        }

        entity.TopicId = input.TopicId;
        entity.Prompt = input.Prompt.Trim();
        entity.OptionsJson = input.OptionsJson.Trim();
        entity.Answer = input.Answer.Trim();
        entity.Explanation = input.Explanation.Trim();
        entity.Order = input.Order;

        await db.SaveChangesAsync();
        TempData["Success"] = "Đã lưu câu hỏi thực hành ngữ pháp thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTopic(Guid id)
    {
        var hasHistory = await db.GrammarAttempts.AnyAsync(a => a.TopicId == id);
        if (hasHistory)
        {
            TempData["Error"] = "Không thể xóa chủ điểm đã có lịch sử làm bài thực hành của học viên. Hãy chuyển trạng thái sang Lưu trữ (Archive) để giữ dữ liệu.";
            return RedirectToAction(nameof(Index));
        }

        var topic = await db.GrammarTopics
            .Include(t => t.Questions)
            .SingleOrDefaultAsync(t => t.Id == id);

        if (topic != null)
        {
            db.GrammarQuestions.RemoveRange(topic.Questions);
            db.GrammarTopics.Remove(topic);
            await db.SaveChangesAsync();
            TempData["Success"] = "Đã xóa chủ điểm và câu hỏi liên quan thành công.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteQuestion(Guid id)
    {
        var question = await db.GrammarQuestions.FindAsync(id);
        if (question == null)
        {
            return RedirectToAction(nameof(Index));
        }

        var hasHistory = await db.GrammarAttempts.AnyAsync(a => a.TopicId == question.TopicId);
        if (hasHistory)
        {
            TempData["Error"] = "Chủ điểm này đã có lịch sử làm bài của học viên. Không thể xóa câu hỏi riêng lẻ vì có thể ảnh hưởng đến snapshot kết quả.";
            return RedirectToAction(nameof(Index));
        }

        db.GrammarQuestions.Remove(question);
        await db.SaveChangesAsync();
        TempData["Success"] = "Đã xóa câu hỏi thực hành.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleArchiveTopic(Guid id)
    {
        var topic = await db.GrammarTopics.FindAsync(id);
        if (topic != null)
        {
            topic.IsArchived = !topic.IsArchived;
            await db.SaveChangesAsync();
            TempData["Success"] = topic.IsArchived
                ? "Đã lưu trữ chủ điểm (ẩn khỏi học viên)."
                : "Đã kích hoạt lại chủ điểm.";
        }

        return RedirectToAction(nameof(Index));
    }
}
