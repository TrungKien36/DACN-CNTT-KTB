using System.Text.Json;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var courses = await db.Courses
            .Include(c => c.Lessons)
            .OrderBy(c => c.Title)
            .ToListAsync();

        var questions = await db.Questions
            .Include(q => q.Lesson)
            .OrderBy(q => q.Prompt)
            .Take(150)
            .ToListAsync();

        var usersCount = await db.Users.CountAsync();
        var progressCount = await db.Progress.CountAsync();

        ViewBag.TotalVocabCount = await db.VocabularyWords.CountAsync(w => !w.IsArchived);
        ViewBag.TotalCoachJobs = await db.CoachJobs.CountAsync();
        ViewBag.TotalPracticeAttempts = await db.PracticeExamAttempts.CountAsync();
        ViewBag.TotalPlacements = await db.Placements.CountAsync(p => p.CompletedAt != null);
        ViewBag.LessonQuestionCounts = await db.Questions
            .Where(q => q.LessonId != null)
            .GroupBy(q => q.LessonId!.Value)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        var model = new AdminModel(courses, questions, usersCount, progressCount);
        return View(model);
    }

    public async Task<IActionResult> Course(Guid? id)
    {
        var model = id.HasValue
            ? await db.Courses.FindAsync(id.Value)
            : new Course();

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Course(Guid id, [Bind("Title,Track,Cefr,Description")] Course input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var entity = await db.Courses.FindAsync(id);
        if (entity == null)
        {
            entity = new Course();
            db.Courses.Add(entity);
        }

        entity.Title = input.Title;
        entity.Track = input.Track;
        entity.Cefr = input.Cefr;
        entity.Description = input.Description;

        await db.SaveChangesAsync();
        return RedirectToAction("Index");
    }

    [HttpPost]
    public async Task<IActionResult> DeleteCourse(Guid id)
    {
        if (await db.Lessons.AnyAsync(l => l.CourseId == id))
        {
            TempData["Error"] = "Không thể xóa khóa đang có bài học.";
            return RedirectToAction("Index");
        }

        var course = await db.Courses.FindAsync(id);
        if (course != null)
        {
            db.Courses.Remove(course);
            await db.SaveChangesAsync();
        }

        return RedirectToAction("Index");
    }

    public async Task<IActionResult> Lesson(Guid? id, Guid courseId)
    {
        ViewBag.Courses = await db.Courses.OrderBy(c => c.Title).ToListAsync();
        Lesson? model;
        if (id.HasValue && id.Value != Guid.Empty)
        {
            model = await db.Lessons.FindAsync(id.Value);
            if (model == null) return NotFound();
            ViewBag.LessonQuestions = await db.Questions
                .AsNoTracking()
                .Where(q => q.LessonId == id.Value)
                .OrderBy(q => q.Level)
                .ThenBy(q => q.Prompt)
                .ToListAsync();
        }
        else
        {
            var maxOrder = await db.Lessons
                .Where(l => l.CourseId == courseId)
                .Select(l => (int?)l.Order)
                .MaxAsync() ?? 0;
            model = new Lesson { CourseId = courseId, Order = maxOrder + 1 };
            ViewBag.LessonQuestions = new List<Question>();
        }

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Lesson(Guid id, [Bind("CourseId,Title,Order")] Lesson input)
    {
        ModelState.Remove(nameof(input.Course));
        ViewBag.Courses = await db.Courses.OrderBy(c => c.Title).ToListAsync();
        ViewBag.LessonQuestions = id != Guid.Empty
            ? await db.Questions.AsNoTracking().Where(q => q.LessonId == id).OrderBy(q => q.Level).ThenBy(q => q.Prompt).ToListAsync()
            : new List<Question>();

        if (!await db.Courses.AnyAsync(c => c.Id == input.CourseId))
        {
            ModelState.AddModelError("CourseId", "Khóa học không tồn tại.");
        }

        if (await db.Lessons.AnyAsync(l => l.Id != id && l.CourseId == input.CourseId && l.Order == input.Order))
        {
            ModelState.AddModelError("Order", "Thứ tự bài học đã được sử dụng.");
        }

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var entity = await db.Lessons.FindAsync(id);
        var isNew = entity == null;
        if (entity == null)
        {
            entity = new Lesson();
            db.Lessons.Add(entity);
        }

        entity.CourseId = input.CourseId;
        entity.Title = input.Title;
        entity.Order = input.Order;

        await db.SaveChangesAsync();
        TempData["Success"] = isNew
            ? "Đã tạo bài học mới. Hãy bấm '+ Thêm câu hỏi cho bài này' bên dưới để thêm nội dung bài học."
            : "Đã cập nhật thông tin bài học.";
        return RedirectToAction("Lesson", new { id = entity.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLesson(Guid id)
    {
        if (await db.Questions.AnyAsync(q => q.LessonId == id)
            || await db.Progress.AnyAsync(p => p.LessonId == id)
            || await db.LessonAttempts.AnyAsync(a => a.Question.LessonId == id))
        {
            TempData["Error"] = "Không thể xóa bài học đang có câu hỏi hoặc lịch sử làm bài của học viên.";
            return RedirectToAction("Index");
        }

        var lesson = await db.Lessons.FindAsync(id);
        if (lesson != null)
        {
            db.Lessons.Remove(lesson);
            await db.SaveChangesAsync();
            TempData["Success"] = "Đã xóa bài học thành công.";
        }

        return RedirectToAction("Index");
    }

    public async Task<IActionResult> Question(Guid? id, Guid? lessonId = null, bool returnToLesson = false)
    {
        await QuestionOptionsAsync();
        Question? model;
        if (id.HasValue && id.Value != Guid.Empty)
        {
            model = await db.Questions.FindAsync(id.Value);
            if (model == null) return NotFound();
            ViewBag.ReturnToLesson = returnToLesson && model.LessonId.HasValue;
        }
        else
        {
            model = new Question();
            if (lessonId.HasValue && lessonId.Value != Guid.Empty)
            {
                var targetLesson = await db.Lessons
                    .AsNoTracking()
                    .Include(l => l.Course)
                    .FirstOrDefaultAsync(l => l.Id == lessonId.Value);
                if (targetLesson != null)
                {
                    model.LessonId = targetLesson.Id;
                    var cefrIdx = Array.IndexOf(LearningRules.Levels, targetLesson.Course.Cefr);
                    model.Level = cefrIdx >= 0 ? cefrIdx + 1 : 1;
                    ViewBag.ReturnToLesson = true;
                }
            }
        }

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Question(
        Guid id,
        [Bind("LessonId,Level,Type,Prompt,OptionsJson,PairsJson,Answer,Explanation,AudioText,Placement")] Question input,
        bool returnToLesson = false
    )
    {
        ModelState.Remove(nameof(input.Lesson));
        await QuestionOptionsAsync();
        ViewBag.ReturnToLesson = returnToLesson;

        if (input.LessonId.HasValue && !await db.Lessons.AnyAsync(l => l.Id == input.LessonId))
        {
            ModelState.AddModelError("LessonId", "Bài học không tồn tại.");
        }

        if (!input.Placement && !input.LessonId.HasValue)
        {
            ModelState.AddModelError("LessonId", "Câu hỏi bài học cần được gán vào một bài.");
        }

        ValidateQuestion(input);

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var entity = await db.Questions.FindAsync(id);
        if (entity != null && (await db.PlacementAnswers.AnyAsync(a => a.QuestionId == id) || await db.LessonAttempts.AnyAsync(a => a.QuestionId == id)))
        {
            ModelState.AddModelError("", "Câu hỏi đã được dùng. Hãy tạo bản mới để giữ lịch sử chính xác.");
            return View(input);
        }

        if (entity == null)
        {
            entity = new Question();
            db.Questions.Add(entity);
        }

        entity.LessonId = input.LessonId;
        entity.Level = input.Level;
        entity.Type = input.Type;
        entity.Prompt = input.Prompt;
        entity.OptionsJson = input.OptionsJson;
        entity.PairsJson = input.PairsJson;
        entity.Answer = input.Answer;
        entity.Explanation = input.Explanation;
        entity.AudioText = input.AudioText;
        entity.Placement = input.Placement;

        await db.SaveChangesAsync();
        if (returnToLesson && entity.LessonId.HasValue)
        {
            TempData["Success"] = "Đã lưu câu hỏi vào bài học.";
            return RedirectToAction("Lesson", new { id = entity.LessonId.Value });
        }

        return RedirectToAction("Index");
    }

    private async Task QuestionOptionsAsync()
    {
        ViewBag.Lessons = await db.Lessons
            .Include(l => l.Course)
            .OrderBy(l => l.Title)
            .ToListAsync();
    }

    private void ValidateQuestion(Question q)
    {
        try
        {
            if (q.Type is "mcq" or "order")
            {
                var options = JsonSerializer.Deserialize<string[]>(q.OptionsJson) ?? [];
                if (options.Length < 2 || options.Any(string.IsNullOrWhiteSpace))
                {
                    ModelState.AddModelError("OptionsJson", "Cần JSON gồm ít nhất hai từ hoặc lựa chọn.");
                }

                if (q.Type == "mcq" && !options.Contains(q.Answer))
                {
                    ModelState.AddModelError("Answer", "Đáp án phải nằm trong các lựa chọn.");
                }
            }

            if (q.Type == "matching")
            {
                var pairs = JsonSerializer.Deserialize<Dictionary<string, string>>(q.PairsJson);
                var answer = JsonSerializer.Deserialize<Dictionary<string, string>>(q.Answer);

                if (pairs == null
                    || answer == null
                    || pairs.Count < 2
                    || pairs.Count != answer.Count
                    || pairs.Any(p => !answer.TryGetValue(p.Key, out var value) || value != p.Value))
                {
                    ModelState.AddModelError("Answer", "Pairs và đáp án cần là hai JSON map khớp nhau, ít nhất hai cặp.");
                }
            }

            if (q.Type == "listening" && string.IsNullOrWhiteSpace(q.AudioText))
            {
                ModelState.AddModelError("AudioText", "Bài nghe cần văn bản phát âm.");
            }

            if (q.Placement && q.Type != "mcq")
            {
                ModelState.AddModelError("Type", "Bài kiểm tra đầu vào dùng câu trắc nghiệm.");
            }
        }
        catch (JsonException)
        {
            ModelState.AddModelError("", "Định dạng JSON chưa hợp lệ.");
        }
    }

    [HttpPost]
    public async Task<IActionResult> DeleteQuestion(Guid id, Guid? returnLessonId = null)
    {
        if (await db.PlacementAnswers.AnyAsync(a => a.QuestionId == id)
            || await db.Placements.AnyAsync(p => p.QuestionId == id)
            || await db.LessonAttempts.AnyAsync(a => a.QuestionId == id))
        {
            TempData["Error"] = "Câu hỏi đang được sử dụng hoặc có lịch sử làm bài.";
            return returnLessonId.HasValue
                ? RedirectToAction("Lesson", new { id = returnLessonId.Value })
                : RedirectToAction("Index");
        }

        var question = await db.Questions.FindAsync(id);
        if (question != null)
        {
            db.Questions.Remove(question);
            await db.SaveChangesAsync();
            TempData["Success"] = "Đã xóa câu hỏi thành công.";
        }

        return returnLessonId.HasValue
            ? RedirectToAction("Lesson", new { id = returnLessonId.Value })
            : RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> ExportVocabularyJson()
    {
        var words = await db.VocabularyWords
            .AsNoTracking()
            .Where(w => !w.IsArchived)
            .OrderBy(w => w.Topic)
            .ThenBy(w => w.Word)
            .Select(w => new
            {
                word = w.Word,
                topic = w.Topic,
                partOfSpeech = w.PartOfSpeech,
                ipa = w.Ipa,
                cefr = w.Cefr,
                vietnameseDefinition = w.VietnameseDefinition,
                englishExample = w.EnglishExample,
                vietnameseTranslation = w.VietnameseTranslation
            })
            .ToListAsync();

        var json = JsonSerializer.Serialize(words, new JsonSerializerOptions { WriteIndented = true });
        return File(System.Text.Encoding.UTF8.GetBytes(json), "application/json; charset=utf-8", "englishfun-vocabulary.json");
    }

    [HttpGet]
    public async Task<IActionResult> ExportQuestionsJson()
    {
        var list = await db.Questions
            .AsNoTracking()
            .Where(q => q.Placement)
            .OrderBy(q => q.Level)
            .ThenBy(q => q.Prompt)
            .Select(q => new
            {
                level = q.Level,
                type = q.Type,
                prompt = q.Prompt,
                optionsJson = q.OptionsJson,
                answer = q.Answer,
                explanation = q.Explanation,
                placement = q.Placement
            })
            .ToListAsync();

        var json = JsonSerializer.Serialize(list, new JsonSerializerOptions { WriteIndented = true });
        return File(System.Text.Encoding.UTF8.GetBytes(json), "application/json; charset=utf-8", "englishfun-placement-questions.json");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportJson(string kind, string jsonPayload)
    {
        if (string.IsNullOrWhiteSpace(jsonPayload))
        {
            TempData["Error"] = "Nội dung JSON nhập vào không được để trống.";
            return RedirectToAction("Index");
        }

        try
        {
            using var doc = JsonDocument.Parse(jsonPayload);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                TempData["Error"] = "Dữ liệu JSON phải là một mảng danh sách ([...]).";
                return RedirectToAction("Index");
            }

            var added = 0;
            if (kind == "vocabulary")
            {
                foreach (var item in doc.RootElement.EnumerateArray())
                {
                    var word = item.TryGetProperty("word", out var wProp) ? wProp.GetString()?.Trim() : null;
                    var def = item.TryGetProperty("vietnameseDefinition", out var dProp) ? dProp.GetString()?.Trim() : null;
                    if (string.IsNullOrWhiteSpace(word) || string.IsNullOrWhiteSpace(def)) continue;

                    if (await db.VocabularyWords.AnyAsync(x => x.Word.ToLower() == word.ToLower())) continue;

                    db.VocabularyWords.Add(new VocabularyWord
                    {
                        Word = word,
                        Topic = item.TryGetProperty("topic", out var tProp) && !string.IsNullOrWhiteSpace(tProp.GetString()) ? tProp.GetString()!.Trim() : "Imported",
                        PartOfSpeech = item.TryGetProperty("partOfSpeech", out var pProp) && !string.IsNullOrWhiteSpace(pProp.GetString()) ? pProp.GetString()!.Trim() : "noun",
                        Ipa = item.TryGetProperty("ipa", out var iProp) ? iProp.GetString()?.Trim() : $"/{word.ToLowerInvariant()}/",
                        Cefr = item.TryGetProperty("cefr", out var cProp) && !string.IsNullOrWhiteSpace(cProp.GetString()) ? cProp.GetString()!.Trim().ToUpperInvariant() : "B1",
                        VietnameseDefinition = def,
                        EnglishExample = item.TryGetProperty("englishExample", out var eProp) && !string.IsNullOrWhiteSpace(eProp.GetString()) ? eProp.GetString()!.Trim() : $"Example with {word}.",
                        VietnameseTranslation = item.TryGetProperty("vietnameseTranslation", out var vProp) && !string.IsNullOrWhiteSpace(vProp.GetString()) ? vProp.GetString()!.Trim() : def
                    });
                    added++;
                }
            }
            else if (kind == "questions")
            {
                foreach (var item in doc.RootElement.EnumerateArray())
                {
                    var prompt = item.TryGetProperty("prompt", out var pProp) ? pProp.GetString()?.Trim() : null;
                    var answer = item.TryGetProperty("answer", out var aProp) ? aProp.GetString()?.Trim() : null;
                    if (string.IsNullOrWhiteSpace(prompt) || string.IsNullOrWhiteSpace(answer)) continue;

                    if (await db.Questions.AnyAsync(q => q.Prompt == prompt)) continue;

                    db.Questions.Add(new Question
                    {
                        Placement = true,
                        Level = item.TryGetProperty("level", out var lProp) && lProp.TryGetInt32(out var lvl) ? Math.Clamp(lvl, 1, 6) : 3,
                        Type = "mcq",
                        Prompt = prompt,
                        OptionsJson = item.TryGetProperty("optionsJson", out var oProp) && !string.IsNullOrWhiteSpace(oProp.GetString()) ? oProp.GetString()! : JsonSerializer.Serialize(new[] { answer, "Option B", "Option C", "Option D" }),
                        Answer = answer,
                        Explanation = item.TryGetProperty("explanation", out var exProp) && !string.IsNullOrWhiteSpace(exProp.GetString()) ? exProp.GetString()! : $"Đáp án đúng: {answer}"
                    });
                    added++;
                }
            }

            await db.SaveChangesAsync();
            TempData["Success"] = $"Đã nhập thành công {added} bản ghi mới vào hệ thống.";
        }
        catch (JsonException)
        {
            TempData["Error"] = "Định dạng chuỗi JSON không hợp lệ.";
        }

        return RedirectToAction("Index");
    }
}
