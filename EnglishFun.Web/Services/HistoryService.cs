using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Web.Services;

public class HistoryService
{
    private readonly AppDbContext _db;

    public HistoryService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<UnifiedHistoryViewModel> GetUnifiedHistoryAsync(Guid userId, HistoryFilterType filter, int page = 1, int pageSize = 10)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;
        if (pageSize > 50) pageSize = 50;

        // Count totals for stats
        var lessonCount = await _db.Progress.CountAsync(p => p.UserId == userId);
        var placementCount = await _db.Placements.CountAsync(p => p.UserId == userId && p.CompletedAt != null);
        var grammarCount = await _db.GrammarAttempts.CountAsync(g => g.UserId == userId);
        var practiceCount = await _db.PracticeExamAttempts.CountAsync(p => p.UserId == userId && p.CompletedAt != null);

        var allItems = new List<HistoryItemViewModel>();

        // 1. Lessons
        if (filter == HistoryFilterType.All || filter == HistoryFilterType.Lesson)
        {
            var lessons = await _db.Progress
                .AsNoTracking()
                .Include(p => p.Lesson)
                .ThenInclude(l => l.Course)
                .Where(p => p.UserId == userId)
                .Select(p => new HistoryItemViewModel
                {
                    Id = p.LessonId,
                    Category = HistoryFilterType.Lesson,
                    Title = p.Lesson.Title,
                    Subtitle = p.Lesson.Course != null ? p.Lesson.Course.Title : "Bài học chuẩn",
                    Tag = p.Lesson.Course != null ? p.Lesson.Course.Cefr : "A1",
                    ResultSummary = "Đã hoàn thành",
                    CompletedAt = p.CompletedAt,
                    ActionUrl = $"/Lesson/Run/{p.LessonId}",
                    ActionLabel = "Ôn lại bài"
                })
                .ToListAsync();
            allItems.AddRange(lessons);
        }

        // 2. Placements
        if (filter == HistoryFilterType.All || filter == HistoryFilterType.Placement)
        {
            var placements = await _db.Placements
                .AsNoTracking()
                .Where(p => p.UserId == userId && p.CompletedAt != null)
                .Select(p => new HistoryItemViewModel
                {
                    Id = p.Id,
                    Category = HistoryFilterType.Placement,
                    Title = "Kiểm tra xếp lớp CAT12",
                    Subtitle = $"Độ khó thích ứng: Level {p.ResultLevel ?? p.Level}",
                    Tag = p.ResultLevel.HasValue ? $"CEFR L{p.ResultLevel}" : "Hoàn thành",
                    ResultSummary = $"Đã xác định cấp độ {p.ResultLevel ?? p.Level}",
                    CompletedAt = p.CompletedAt ?? DateTime.UtcNow,
                    ActionUrl = $"/Placement/Run/{p.Id}",
                    ActionLabel = "Xem lại"
                })
                .ToListAsync();
            allItems.AddRange(placements);
        }

        // 3. Grammar
        if (filter == HistoryFilterType.All || filter == HistoryFilterType.Grammar)
        {
            var grammar = await _db.GrammarAttempts
                .AsNoTracking()
                .Include(g => g.Topic)
                .Where(g => g.UserId == userId)
                .Select(g => new HistoryItemViewModel
                {
                    Id = g.Id,
                    Category = HistoryFilterType.Grammar,
                    Title = g.Topic != null ? g.Topic.Title : "Bài tập ngữ pháp",
                    Subtitle = g.Topic != null ? $"Chủ điểm {g.Topic.Cefr}" : "Ngữ pháp",
                    Tag = g.Topic != null ? g.Topic.Cefr : "Grammar",
                    ResultSummary = $"{g.Score}/{g.Total} câu đúng",
                    CompletedAt = g.CreatedAt,
                    ActionUrl = $"/Grammar/Result/{g.Id}",
                    ActionLabel = "Xem kết quả"
                })
                .ToListAsync();
            allItems.AddRange(grammar);
        }

        // 4. Practice Exams
        if (filter == HistoryFilterType.All || filter == HistoryFilterType.Practice)
        {
            var practice = await _db.PracticeExamAttempts
                .AsNoTracking()
                .Include(p => p.PracticeSet)
                .Where(p => p.UserId == userId && p.CompletedAt != null)
                .Select(p => new HistoryItemViewModel
                {
                    Id = p.Id,
                    Category = HistoryFilterType.Practice,
                    Title = p.PracticeSet != null ? p.PracticeSet.Title : "Đề thi tự luyện",
                    Subtitle = p.PracticeSet != null ? $"Đề {p.PracticeSet.Cefr} ({p.PracticeSet.DurationMinutes} phút)" : "Đề thi",
                    Tag = p.PracticeSet != null ? p.PracticeSet.Cefr : "Exam",
                    ResultSummary = $"{p.Score}/{p.TotalQuestions} câu đúng · {(p.Status == "Expired" ? "Hết giờ" : "Đã nộp")}",
                    CompletedAt = p.CompletedAt ?? p.DeadlineUtc,
                    ActionUrl = $"/Practice/Result/{p.Id}",
                    ActionLabel = "Xem kết quả"
                })
                .ToListAsync();
            allItems.AddRange(practice);
        }

        var totalCount = allItems.Count;
        var pagedItems = allItems
            .OrderByDescending(i => i.CompletedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new UnifiedHistoryViewModel
        {
            CurrentFilter = filter,
            CurrentPage = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            Items = pagedItems,
            TotalLessonsCompleted = lessonCount,
            TotalPlacementsCompleted = placementCount,
            TotalGrammarCompleted = grammarCount,
            TotalPracticeCompleted = practiceCount
        };
    }
}
