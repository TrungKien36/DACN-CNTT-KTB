using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AdminVocabularyController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? topic, string? q, int page = 1, int pageSize = 20)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.VocabularyWords.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(topic) && topic != "all")
        {
            query = query.Where(w => w.Topic == topic);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToLower();
            query = query.Where(w => w.Word.ToLower().Contains(search)
                || w.VietnameseDefinition.ToLower().Contains(search));
        }

        var totalWords = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling((double)totalWords / pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var words = await query
            .OrderBy(w => w.Topic)
            .ThenBy(w => w.Word)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var topics = await db.VocabularyWords
            .AsNoTracking()
            .Select(w => w.Topic)
            .Distinct()
            .OrderBy(t => t)
            .ToListAsync();

        var model = new AdminVocabularyListModel(
            words,
            topic,
            q,
            page,
            totalPages,
            totalWords,
            topics
        );

        return View(model);
    }

    public IActionResult Create()
    {
        return View("Edit", new VocabularyWordInputModel());
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var word = await db.VocabularyWords.FindAsync(id);
        if (word == null)
        {
            return NotFound();
        }

        var model = new VocabularyWordInputModel
        {
            Id = word.Id,
            Word = word.Word,
            Topic = word.Topic,
            VietnameseDefinition = word.VietnameseDefinition,
            PartOfSpeech = word.PartOfSpeech,
            Ipa = word.Ipa,
            EnglishExample = word.EnglishExample,
            VietnameseTranslation = word.VietnameseTranslation,
            Cefr = word.Cefr,
            IsArchived = word.IsArchived
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid? id, VocabularyWordInputModel input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        VocabularyWord entity;
        if (id.HasValue && id.Value != Guid.Empty)
        {
            var existing = await db.VocabularyWords.FindAsync(id.Value);
            if (existing == null)
            {
                return NotFound();
            }
            entity = existing;
        }
        else
        {
            entity = new VocabularyWord();
            db.VocabularyWords.Add(entity);
        }

        entity.Word = input.Word.Trim();
        entity.Topic = input.Topic.Trim();
        entity.VietnameseDefinition = input.VietnameseDefinition.Trim();
        entity.PartOfSpeech = input.PartOfSpeech.Trim();
        entity.Ipa = string.IsNullOrWhiteSpace(input.Ipa) ? null : input.Ipa.Trim();
        entity.EnglishExample = input.EnglishExample.Trim();
        entity.VietnameseTranslation = input.VietnameseTranslation.Trim();
        entity.Cefr = input.Cefr.Trim().ToUpperInvariant();
        entity.IsArchived = input.IsArchived;

        await db.SaveChangesAsync();
        TempData["Success"] = "Đã lưu thông tin từ vựng thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var hasHistory = await db.UserVocabularies.AnyAsync(uv => uv.WordId == id)
            || await db.ReviewLogs.AnyAsync(l => l.WordId == id);

        if (hasHistory)
        {
            TempData["Error"] = "Không thể xóa từ vựng đã có học viên lưu vào sổ từ hoặc có lịch sử ôn tập. Hãy dùng chức năng Lưu trữ (Archive) để giữ toàn vẹn lịch sử.";
            return RedirectToAction(nameof(Index));
        }

        var word = await db.VocabularyWords.FindAsync(id);
        if (word != null)
        {
            db.VocabularyWords.Remove(word);
            await db.SaveChangesAsync();
            TempData["Success"] = "Đã xóa từ vựng thành công.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleArchive(Guid id)
    {
        var word = await db.VocabularyWords.FindAsync(id);
        if (word != null)
        {
            word.IsArchived = !word.IsArchived;
            await db.SaveChangesAsync();
            TempData["Success"] = word.IsArchived
                ? "Đã lưu trữ từ vựng (ẩn khỏi danh sách học viên)."
                : "Đã kích hoạt lại từ vựng.";
        }

        return RedirectToAction(nameof(Index));
    }
}
