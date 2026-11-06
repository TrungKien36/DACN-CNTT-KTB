using System.Text.Json;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace EnglishFun.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index() => View(new AdminModel(await db.Courses.Include(c => c.Lessons).OrderBy(c => c.Title).ToListAsync(), await db.Questions.Include(q => q.Lesson).OrderBy(q => q.Prompt).Take(150).ToListAsync(), await db.Users.CountAsync(), await db.Progress.CountAsync()));
    public async Task<IActionResult> Course(Guid? id) => View(id.HasValue ? await db.Courses.FindAsync(id.Value) : new Course());
    [HttpPost]
    public async Task<IActionResult> Course(Guid id, [Bind("Title,Track,Cefr,Description")] Course input)
    {
        if (!ModelState.IsValid) return View(input);
        var entity = await db.Courses.FindAsync(id); if (entity == null) { entity = new Course(); db.Courses.Add(entity); }
        entity.Title = input.Title; entity.Track = input.Track; entity.Cefr = input.Cefr; entity.Description = input.Description;
        await db.SaveChangesAsync(); return RedirectToAction("Index");
    }
    [HttpPost]
    public async Task<IActionResult> DeleteCourse(Guid id)
    {
        if (await db.Lessons.AnyAsync(l => l.CourseId == id)) { TempData["Error"] = "Không thể xóa khóa đang có bài học."; return RedirectToAction("Index"); }
        var course = await db.Courses.FindAsync(id); if (course != null) { db.Courses.Remove(course); await db.SaveChangesAsync(); }
        return RedirectToAction("Index");
    }
    public async Task<IActionResult> Lesson(Guid? id, Guid courseId) { ViewBag.Courses = await db.Courses.OrderBy(c => c.Title).ToListAsync(); return View(id.HasValue ? await db.Lessons.FindAsync(id.Value) : new Lesson { CourseId = courseId, Order = 1 }); }
    [HttpPost]
    public async Task<IActionResult> Lesson(Guid id, [Bind("CourseId,Title,Order")] Lesson input)
    {
        ModelState.Remove(nameof(input.Course)); ViewBag.Courses = await db.Courses.OrderBy(c => c.Title).ToListAsync();
        if (!await db.Courses.AnyAsync(c => c.Id == input.CourseId)) ModelState.AddModelError("CourseId", "Khóa học không tồn tại.");
        if (await db.Lessons.AnyAsync(l => l.Id != id && l.CourseId == input.CourseId && l.Order == input.Order)) ModelState.AddModelError("Order", "Thứ tự bài học đã được sử dụng.");
        if (!ModelState.IsValid) return View(input); var entity = await db.Lessons.FindAsync(id); if (entity == null) { entity = new Lesson(); db.Lessons.Add(entity); }
        entity.CourseId = input.CourseId; entity.Title = input.Title; entity.Order = input.Order; await db.SaveChangesAsync(); return RedirectToAction("Index");
    }
    public async Task<IActionResult> Question(Guid? id) { await QuestionOptionsAsync(); return View(id.HasValue ? await db.Questions.FindAsync(id.Value) : new Question()); }
    [HttpPost]
    public async Task<IActionResult> Question(Guid id, [Bind("LessonId,Level,Type,Prompt,OptionsJson,PairsJson,Answer,Explanation,AudioText,Placement")] Question input)
    {
        ModelState.Remove(nameof(input.Lesson)); await QuestionOptionsAsync();
        if (input.LessonId.HasValue && !await db.Lessons.AnyAsync(l => l.Id == input.LessonId)) ModelState.AddModelError("LessonId", "Bài học không tồn tại.");
        if (!input.Placement && !input.LessonId.HasValue) ModelState.AddModelError("LessonId", "Câu hỏi bài học cần được gán vào một bài.");
        ValidateQuestion(input);
        if (!ModelState.IsValid) return View(input);
        var entity = await db.Questions.FindAsync(id); if (entity != null && (await db.PlacementAnswers.AnyAsync(a => a.QuestionId == id) || await db.LessonAttempts.AnyAsync(a => a.QuestionId == id))) { ModelState.AddModelError("", "Câu hỏi đã được dùng. Hãy tạo bản mới để giữ lịch sử chính xác."); return View(input); }
        if (entity == null) { entity = new Question(); db.Questions.Add(entity); }
        entity.LessonId = input.LessonId; entity.Level = input.Level; entity.Type = input.Type; entity.Prompt = input.Prompt; entity.OptionsJson = input.OptionsJson; entity.PairsJson = input.PairsJson; entity.Answer = input.Answer; entity.Explanation = input.Explanation; entity.AudioText = input.AudioText; entity.Placement = input.Placement; await db.SaveChangesAsync(); return RedirectToAction("Index");
    }
    private async Task QuestionOptionsAsync() => ViewBag.Lessons = await db.Lessons.Include(l => l.Course).OrderBy(l => l.Title).ToListAsync();
    private void ValidateQuestion(Question q)
    {
        try
        {
            if (q.Type is "mcq" or "order")
            {
                var options = JsonSerializer.Deserialize<string[]>(q.OptionsJson) ?? [];
                if (options.Length < 2 || options.Any(string.IsNullOrWhiteSpace)) ModelState.AddModelError("OptionsJson", "Cần JSON gồm ít nhất hai từ hoặc lựa chọn.");
                if (q.Type == "mcq" && !options.Contains(q.Answer)) ModelState.AddModelError("Answer", "Đáp án phải nằm trong các lựa chọn.");
            }
            if (q.Type == "matching")
            {
                var pairs = JsonSerializer.Deserialize<Dictionary<string, string>>(q.PairsJson); var answer = JsonSerializer.Deserialize<Dictionary<string, string>>(q.Answer);
                if (pairs == null || answer == null || pairs.Count < 2 || pairs.Count != answer.Count || pairs.Any(p => !answer.TryGetValue(p.Key, out var value) || value != p.Value)) ModelState.AddModelError("Answer", "Pairs và đáp án cần là hai JSON map khớp nhau, ít nhất hai cặp.");
            }
            if (q.Type == "listening" && string.IsNullOrWhiteSpace(q.AudioText)) ModelState.AddModelError("AudioText", "Bài nghe cần văn bản phát âm.");
            if (q.Placement && q.Type != "mcq") ModelState.AddModelError("Type", "Bài kiểm tra đầu vào dùng câu trắc nghiệm.");
        }
        catch (JsonException) { ModelState.AddModelError("", "Định dạng JSON chưa hợp lệ."); }
    }
    [HttpPost]
    public async Task<IActionResult> DeleteQuestion(Guid id)
    {
        if (await db.PlacementAnswers.AnyAsync(a => a.QuestionId == id) || await db.Placements.AnyAsync(p => p.QuestionId == id) || await db.LessonAttempts.AnyAsync(a => a.QuestionId == id)) { TempData["Error"] = "Câu hỏi đang được sử dụng hoặc có lịch sử làm bài."; return RedirectToAction("Index"); }
        var question = await db.Questions.FindAsync(id); if (question != null) { db.Questions.Remove(question); await db.SaveChangesAsync(); }
        return RedirectToAction("Index");
    }
}
