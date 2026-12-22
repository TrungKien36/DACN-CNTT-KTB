using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Web.Services;

public class VocabularyService(AppDbContext db)
{
    public async Task<VocabularyListViewModel> GetListAsync(
        Guid? currentUserId,
        string? topic,
        string? query,
        string? cefr,
        int page = 1,
        int pageSize = 12
    )
    {
        var q = db.VocabularyWords.AsNoTracking().Where(w => !w.IsArchived);

        if (!string.IsNullOrWhiteSpace(topic) && topic != "all")
        {
            q = q.Where(w => w.Topic == topic);
        }

        if (!string.IsNullOrWhiteSpace(cefr) && cefr != "all")
        {
            q = q.Where(w => w.Cefr == cefr);
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            var search = query.Trim().ToLower();
            q = q.Where(w => w.Word.ToLower().Contains(search)
                || w.VietnameseDefinition.ToLower().Contains(search)
                || w.EnglishExample.ToLower().Contains(search));
        }

        var totalWords = await q.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling((double)totalWords / pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var words = await q
            .OrderBy(w => w.Topic)
            .ThenBy(w => w.Word)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var savedWordIds = new HashSet<Guid>();
        if (currentUserId.HasValue && currentUserId.Value != Guid.Empty)
        {
            var ids = await db.UserVocabularies
                .AsNoTracking()
                .Where(uv => uv.UserId == currentUserId.Value)
                .Select(uv => uv.WordId)
                .ToListAsync();
            savedWordIds = ids.ToHashSet();
        }

        var topics = await db.VocabularyWords
            .AsNoTracking()
            .Where(w => !w.IsArchived)
            .Select(w => w.Topic)
            .Distinct()
            .OrderBy(t => t)
            .ToListAsync();

        var cefrLevels = new List<string> { "A1", "A2", "B1", "B2" };

        return new VocabularyListViewModel(
            words,
            savedWordIds,
            topic,
            query,
            cefr,
            page,
            totalPages,
            totalWords,
            topics,
            cefrLevels
        );
    }

    public async Task<VocabularyDetailViewModel?> GetDetailAsync(Guid wordId, Guid? currentUserId)
    {
        var word = await db.VocabularyWords
            .AsNoTracking()
            .SingleOrDefaultAsync(w => w.Id == wordId);

        if (word == null)
        {
            return null;
        }

        UserVocabulary? userVocab = null;
        var isSaved = false;

        if (currentUserId.HasValue && currentUserId.Value != Guid.Empty)
        {
            userVocab = await db.UserVocabularies
                .AsNoTracking()
                .SingleOrDefaultAsync(uv => uv.UserId == currentUserId.Value && uv.WordId == wordId);
            isSaved = userVocab != null;
        }

        return new VocabularyDetailViewModel(word, isSaved, userVocab);
    }

    public async Task<(bool Success, string Message)> SaveWordAsync(Guid userId, Guid wordId, DateTime now)
    {
        var wordExists = await db.VocabularyWords.AnyAsync(w => w.Id == wordId && !w.IsArchived);
        if (!wordExists)
        {
            return (false, "Từ vựng không tồn tại.");
        }

        var alreadySaved = await db.UserVocabularies.AnyAsync(uv => uv.UserId == userId && uv.WordId == wordId);
        if (alreadySaved)
        {
            return (false, "Từ vựng này đã có trong sổ từ cá nhân của bạn.");
        }

        var item = new UserVocabulary
        {
            UserId = userId,
            WordId = wordId,
            DueAt = now, // Due immediately for first study/review
            LastReviewedAt = null,
            Interval = 0,
            Ease = 2.5,
            ReviewCount = 0,
            Revision = Guid.NewGuid()
        };

        try
        {
            db.UserVocabularies.Add(item);
            await db.SaveChangesAsync();
            return (true, "Đã lưu từ vựng vào sổ từ cá nhân.");
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();

            // Check if another concurrent context won the race and inserted the record
            var existing = await db.UserVocabularies
                .AsNoTracking()
                .SingleOrDefaultAsync(uv => uv.UserId == userId && uv.WordId == wordId);

            if (existing != null)
            {
                // Due state and record preserved; returns gracefully without 500
                return (false, "Từ vựng này đã có trong sổ từ cá nhân của bạn.");
            }

            // Don't swallow unrelated DB errors
            throw;
        }
    }

    public async Task<(bool Success, string Message)> RemoveWordAsync(Guid userId, Guid wordId)
    {
        var item = await db.UserVocabularies
            .SingleOrDefaultAsync(uv => uv.UserId == userId && uv.WordId == wordId);

        if (item == null)
        {
            return (false, "Từ vựng không có trong sổ từ của bạn.");
        }

        db.UserVocabularies.Remove(item);
        await db.SaveChangesAsync();
        return (true, "Đã xóa từ vựng khỏi sổ từ cá nhân.");
    }

    public async Task<object> LookupWordAsync(string? rawTerm, Guid? currentUserId)
    {
        var term = (rawTerm ?? "").Trim().ToLowerInvariant();
        term = new string(term.Where(c => char.IsLetter(c) || c == '-' || c == '\'').ToArray());
        if (string.IsNullOrWhiteSpace(term))
        {
            return new { found = false, word = "", vietnameseDefinition = "Hãy chọn một từ tiếng Anh hợp lệ." };
        }

        var exactMatches = await db.VocabularyWords
            .AsNoTracking()
            .Where(w => !w.IsArchived && w.Word.ToLower() == term)
            .OrderBy(w => w.PartOfSpeech)
            .Take(4)
            .ToListAsync();

        if (exactMatches.Count > 1)
        {
            var primary = exactMatches[0];
            var matchIds = exactMatches.Select(m => m.Id).ToList();
            var isSaved = currentUserId.HasValue && currentUserId.Value != Guid.Empty &&
                          await db.UserVocabularies.AnyAsync(uv => uv.UserId == currentUserId.Value && matchIds.Contains(uv.WordId));
            return new
            {
                found = true,
                wordId = primary.Id,
                word = primary.Word,
                ipa = primary.Ipa ?? $"/{primary.Word}/",
                partOfSpeech = string.Join(" / ", exactMatches.Select(m => m.PartOfSpeech).Distinct(StringComparer.OrdinalIgnoreCase)),
                cefr = primary.Cefr,
                vietnameseDefinition = string.Join(" | ", exactMatches.Select(m => $"({m.PartOfSpeech}) {m.VietnameseDefinition}")),
                englishExample = primary.EnglishExample,
                isSaved
            };
        }

        var match = exactMatches.FirstOrDefault()
            ?? await db.VocabularyWords
                .AsNoTracking()
                .FirstOrDefaultAsync(w => !w.IsArchived && w.Word.ToLower().StartsWith(term));

        if (match != null)
        {
            var isSaved = currentUserId.HasValue && currentUserId.Value != Guid.Empty &&
                          await db.UserVocabularies.AnyAsync(uv => uv.UserId == currentUserId.Value && uv.WordId == match.Id);
            return new
            {
                found = true,
                wordId = match.Id,
                word = match.Word,
                ipa = match.Ipa ?? $"/{match.Word}/",
                partOfSpeech = match.PartOfSpeech,
                cefr = match.Cefr,
                vietnameseDefinition = match.VietnameseDefinition,
                englishExample = match.EnglishExample,
                isSaved
            };
        }

        return new
        {
            found = false,
            wordId = (Guid?)null,
            word = term,
            ipa = $"/{term}/",
            partOfSpeech = "word",
            cefr = "B1",
            vietnameseDefinition = $"Từ '{term}' chưa có trong kho từ. Bạn có thể bấm '+ Thêm vào sổ từ cá nhân' ở trang Từ vựng để lưu nghĩa riêng.",
            englishExample = $"Example context with '{term}'.",
            isSaved = false
        };
    }

    public async Task<(bool Success, string Message, Guid? WordId)> CreatePersonalWordAsync(
        Guid userId,
        VocabularyWordInputModel input,
        DateTime now)
    {
        var normalizedWord = (input.Word ?? "").Trim();
        if (string.IsNullOrWhiteSpace(normalizedWord) || string.IsNullOrWhiteSpace(input.VietnameseDefinition))
        {
            return (false, "Vui lòng nhập đầy đủ từ tiếng Anh và nghĩa tiếng Việt.", null);
        }

        var validCefrs = new[] { "A1", "A2", "B1", "B2", "C1", "C2" };
        var cefr = (input.Cefr ?? "B1").Trim().ToUpperInvariant();
        if (!validCefrs.Contains(cefr)) cefr = "B1";

        var partOfSpeech = string.IsNullOrWhiteSpace(input.PartOfSpeech) ? "noun" : input.PartOfSpeech.Trim().ToLowerInvariant();
        var existing = await db.VocabularyWords
            .FirstOrDefaultAsync(w => !w.IsArchived
                && w.Word.ToLower() == normalizedWord.ToLower()
                && w.PartOfSpeech.ToLower() == partOfSpeech);

        VocabularyWord entity;
        if (existing != null)
        {
            entity = existing;
        }
        else
        {
            entity = new VocabularyWord
            {
                Word = normalizedWord,
                Topic = string.IsNullOrWhiteSpace(input.Topic) ? "Sổ từ cá nhân" : input.Topic.Trim(),
                PartOfSpeech = partOfSpeech,
                Ipa = string.IsNullOrWhiteSpace(input.Ipa) ? $"/{normalizedWord.ToLowerInvariant()}/" : input.Ipa.Trim(),
                Cefr = cefr,
                VietnameseDefinition = input.VietnameseDefinition.Trim(),
                EnglishExample = string.IsNullOrWhiteSpace(input.EnglishExample)
                    ? $"I practice using the word '{normalizedWord}' in context."
                    : input.EnglishExample.Trim(),
                VietnameseTranslation = !string.IsNullOrWhiteSpace(input.VietnameseTranslation)
                    ? input.VietnameseTranslation.Trim()
                    : (string.IsNullOrWhiteSpace(input.EnglishExample)
                        ? $"Tôi luyện dùng từ '{normalizedWord}' trong ngữ cảnh ({input.VietnameseDefinition.Trim()})."
                        : ""),
                IsArchived = false
            };
            db.VocabularyWords.Add(entity);
            await db.SaveChangesAsync();
        }

        await SaveWordAsync(userId, entity.Id, now);
        return (true, $"Đã tạo và lưu '{entity.Word}' vào sổ từ ôn tập SRS của bạn.", entity.Id);
    }
}
