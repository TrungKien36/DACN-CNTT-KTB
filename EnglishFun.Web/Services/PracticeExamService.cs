using System.Text.Json;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EnglishFun.Web.Services;

public class PracticeAttemptTokenPayload
{
    public Guid AttemptId { get; set; }
    public Guid UserId { get; set; }
    public DateTime DeadlineUtc { get; set; }
    public Guid Version { get; set; }
}

public class PracticeQuestionSnapshot
{
    public Guid QuestionId { get; set; }
    public int Order { get; set; }
    public string Prompt { get; set; } = "";
    public string QuestionType { get; set; } = "mcq";
    public List<string> Options { get; set; } = [];
    public string CorrectAnswer { get; set; } = "";
    public string Explanation { get; set; } = "";
}

public class PracticeExamService
{
    private readonly AppDbContext _db;
    private readonly IDataProtector _protector;
    private readonly TimeProvider _clock;
    private readonly ILogger<PracticeExamService> _logger;

    public PracticeExamService(
        AppDbContext db,
        IDataProtectionProvider dataProtection,
        TimeProvider clock,
        ILogger<PracticeExamService> logger)
    {
        _db = db;
        _protector = dataProtection.CreateProtector("EnglishFun.Practice.Attempt.v1");
        _clock = clock;
        _logger = logger;
    }

    public string CreateAttemptToken(Guid attemptId, Guid userId, DateTime deadlineUtc, Guid version)
    {
        var payload = new PracticeAttemptTokenPayload
        {
            AttemptId = attemptId,
            UserId = userId,
            DeadlineUtc = deadlineUtc,
            Version = version
        };
        return _protector.Protect(JsonSerializer.Serialize(payload));
    }

    public (bool Success, PracticeAttemptTokenPayload? Payload) ValidateToken(string token, Guid expectedUserId, Guid expectedAttemptId)
    {
        try
        {
            var json = _protector.Unprotect(token);
            var payload = JsonSerializer.Deserialize<PracticeAttemptTokenPayload>(json);
            if (payload == null || payload.UserId != expectedUserId || payload.AttemptId != expectedAttemptId)
            {
                return (false, null);
            }
            return (true, payload);
        }
        catch
        {
            return (false, null);
        }
    }

    public async Task<PracticeSetListViewModel> GetPracticeSetsAsync(Guid userId)
    {
        var sets = await _db.PracticeSets
            .AsNoTracking()
            .Where(s => !s.IsArchived)
            .OrderBy(s => s.Cefr)
            .ThenBy(s => s.Title)
            .Select(s => new
            {
                s.Id,
                s.Title,
                s.Description,
                s.Cefr,
                s.DurationMinutes,
                QuestionCount = s.Questions.Count
            })
            .ToListAsync();

        var attempts = await _db.PracticeExamAttempts
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.CompletedAt != null)
            .GroupBy(a => a.PracticeSetId)
            .Select(g => new
            {
                PracticeSetId = g.Key,
                BestScore = g.Max(a => a.Score),
                LastAttemptAt = g.Max(a => a.CompletedAt),
                TotalQuestions = g.OrderByDescending(a => a.CompletedAt).Select(a => a.TotalQuestions).FirstOrDefault()
            })
            .ToDictionaryAsync(x => x.PracticeSetId);

        var model = new PracticeSetListViewModel();
        foreach (var s in sets)
        {
            attempts.TryGetValue(s.Id, out var att);
            model.Sets.Add(new PracticeSetCardViewModel
            {
                Id = s.Id,
                Title = s.Title,
                Description = s.Description,
                Cefr = s.Cefr,
                DurationMinutes = s.DurationMinutes,
                QuestionCount = s.QuestionCount,
                HasAttempt = att != null,
                BestScore = att?.BestScore,
                TotalQuestions = att?.TotalQuestions,
                LastAttemptAt = att?.LastAttemptAt
            });
        }

        return model;
    }

    public async Task<PracticeExamAttempt> StartAttemptAsync(Guid practiceSetId, Guid userId)
    {
        var set = await _db.PracticeSets
            .Include(s => s.Questions.OrderBy(q => q.Order))
            .SingleOrDefaultAsync(s => s.Id == practiceSetId && !s.IsArchived);

        if (set == null)
        {
            throw new InvalidOperationException("Đề thi không tồn tại hoặc đã bị lưu trữ.");
        }

        if (set.Questions.Count == 0)
        {
            throw new InvalidOperationException("Đề thi chưa có câu hỏi, không thể bắt đầu làm bài.");
        }

        var now = _clock.GetUtcNow().UtcDateTime;

        // Check for active attempt
        var active = await _db.PracticeExamAttempts
            .FirstOrDefaultAsync(a => a.UserId == userId && a.PracticeSetId == practiceSetId && a.CompletedAt == null && a.DeadlineUtc > now);

        if (active != null)
        {
            return active;
        }

        // Build snapshot of questions with correct answers and explanations
        var snapshots = set.Questions.Select(q => new PracticeQuestionSnapshot
        {
            QuestionId = q.Id,
            Order = q.Order,
            Prompt = q.Prompt,
            QuestionType = q.QuestionType,
            Options = JsonSerializer.Deserialize<List<string>>(q.OptionsJson) ?? [],
            CorrectAnswer = q.CorrectAnswer,
            Explanation = q.Explanation
        }).ToList();

        var attempt = new PracticeExamAttempt
        {
            UserId = userId,
            PracticeSetId = practiceSetId,
            StartedAt = now,
            DeadlineUtc = now.AddMinutes(set.DurationMinutes),
            Status = "InProgress",
            TotalQuestions = snapshots.Count,
            SnapshotJson = JsonSerializer.Serialize(snapshots),
            Version = Guid.NewGuid()
        };

        _db.PracticeExamAttempts.Add(attempt);
        await _db.SaveChangesAsync();

        return attempt;
    }

    public async Task<(PracticeTakeViewModel? Model, bool IsCompleted, bool IsForbidden)> GetTakeViewModelAsync(Guid attemptId, Guid userId)
    {
        var attempt = await _db.PracticeExamAttempts
            .Include(a => a.PracticeSet)
            .Include(a => a.Answers)
            .SingleOrDefaultAsync(a => a.Id == attemptId);

        if (attempt == null)
        {
            return (null, false, false);
        }

        if (attempt.UserId != userId)
        {
            return (null, false, true);
        }

        var now = _clock.GetUtcNow().UtcDateTime;

        // If already completed
        if (attempt.CompletedAt != null)
        {
            return (null, true, false);
        }

        // Auto evaluate expiry server-side
        if (now >= attempt.DeadlineUtc)
        {
            var expired = await ExpireAttemptAsync(attempt.Id, userId, now);
            if (expired)
            {
                return (null, true, false);
            }

            var persisted = await _db.PracticeExamAttempts.AsNoTracking().SingleOrDefaultAsync(a => a.Id == attemptId);
            if (persisted?.CompletedAt != null)
            {
                return (null, true, false);
            }
        }

        // Read questions strictly from snapshot without leaking correct answer or explanation
        var snapshots = JsonSerializer.Deserialize<List<PracticeQuestionSnapshot>>(attempt.SnapshotJson) ?? [];
        var answersMap = attempt.Answers.ToDictionary(a => a.QuestionId, a => a.SelectedAnswer);

        var token = CreateAttemptToken(attempt.Id, userId, attempt.DeadlineUtc, attempt.Version);

        var model = new PracticeTakeViewModel
        {
            AttemptId = attempt.Id,
            PracticeSetTitle = attempt.PracticeSet?.Title ?? "Bài luyện tập",
            Cefr = attempt.PracticeSet?.Cefr ?? "A1",
            DeadlineUtc = attempt.DeadlineUtc,
            RemainingSeconds = Math.Max(0, (int)(attempt.DeadlineUtc - now).TotalSeconds),
            Token = token,
            Questions = snapshots.OrderBy(s => s.Order).Select(s => new PracticeQuestionTakeItem
            {
                QuestionId = s.QuestionId,
                Order = s.Order,
                Prompt = s.Prompt,
                QuestionType = s.QuestionType,
                Options = s.Options,
                SelectedAnswer = answersMap.GetValueOrDefault(s.QuestionId)
            }).ToList()
        };

        return (model, false, false);
    }

    public async Task<(bool Success, string Message, bool Expired, bool ConcurrencyConflict, string? NewToken)> SaveAnswerAsync(PracticeAnswerSaveInput input, Guid userId)
    {
        var (valid, payload) = ValidateToken(input.Token, userId, input.AttemptId);
        if (!valid || payload == null)
        {
            return (false, "Mã phiên làm bài không hợp lệ hoặc đã bị can thiệp.", false, false, null);
        }

        var now = _clock.GetUtcNow().UtcDateTime;

        var attempt = await _db.PracticeExamAttempts
            .Include(a => a.Answers)
            .SingleOrDefaultAsync(a => a.Id == input.AttemptId);

        if (attempt == null || attempt.UserId != userId)
        {
            return (false, "Lượt thi không tồn tại hoặc không thuộc quyền sở hữu.", false, false, null);
        }

        if (attempt.CompletedAt != null)
        {
            return (false, "Bài thi đã kết thúc. Không thể thay đổi đáp án.", true, false, null);
        }

        if (now >= attempt.DeadlineUtc)
        {
            await ExpireAttemptAsync(attempt.Id, userId, now);
            return (false, "Đã hết thời gian làm bài.", true, false, null);
        }

        // Verify current version matches token payload version
        if (attempt.Version != payload.Version)
        {
            return (false, "Phiên làm bài đã có thay đổi từ tab khác. Vui lòng tải lại trang.", false, true, null);
        }

        // Verify question belongs to attempt snapshot
        var snapshots = JsonSerializer.Deserialize<List<PracticeQuestionSnapshot>>(attempt.SnapshotJson) ?? [];
        var questionSnapshot = snapshots.FirstOrDefault(s => s.QuestionId == input.QuestionId);
        if (questionSnapshot == null)
        {
            return (false, "Câu hỏi không thuộc đề thi này.", false, false, null);
        }

        // Verify selected answer is bounded and valid option
        var selected = input.SelectedAnswer?.Trim();
        if (string.IsNullOrWhiteSpace(selected) || selected.Length > 500 || !questionSnapshot.Options.Contains(selected))
        {
            return (false, "Phương án lựa chọn không hợp lệ.", false, false, null);
        }

        // Store or update answer
        var existing = attempt.Answers.FirstOrDefault(a => a.QuestionId == input.QuestionId);
        if (existing != null)
        {
            existing.SelectedAnswer = selected;
            existing.AnsweredAt = now;
        }
        else
        {
            _db.PracticeExamAnswers.Add(new PracticeExamAnswer
            {
                AttemptId = attempt.Id,
                QuestionId = input.QuestionId,
                SelectedAnswer = selected,
                AnsweredAt = now
            });
        }

        var nextVersion = Guid.NewGuid();
        attempt.Version = nextVersion;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return (false, "Xung đột phiên làm bài. Dữ liệu đã được cập nhật từ nơi khác.", false, true, null);
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode is 5 or 6)
        {
            return (false, "Hệ thống đang bận. Vui lòng thử lại trong giây lát.", false, true, null);
        }

        var newToken = CreateAttemptToken(attempt.Id, userId, attempt.DeadlineUtc, attempt.Version);
        return (true, "Đã lưu câu trả lời.", false, false, newToken);
    }

    public async Task<(bool Success, string Message, bool Forbidden)> SubmitAttemptAsync(PracticeSubmitInput input, Guid userId)
    {
        var (valid, payload) = ValidateToken(input.Token, userId, input.AttemptId);
        if (!valid || payload == null)
        {
            return (false, "Mã phiên làm bài không hợp lệ.", false);
        }

        var attempt = await _db.PracticeExamAttempts
            .Include(a => a.Answers)
            .SingleOrDefaultAsync(a => a.Id == input.AttemptId);

        if (attempt == null)
        {
            return (false, "Không tìm thấy bài làm.", false);
        }

        if (attempt.UserId != userId)
        {
            return (false, "Bạn không có quyền nộp bài làm của người khác.", true);
        }

        // Idempotent: already completed
        if (attempt.CompletedAt != null)
        {
            return (true, "Bài làm đã được nộp trước đó.", false);
        }

        // Enforce stale-token conflict before mutation except completed idempotent replay
        if (attempt.Version != payload.Version)
        {
            return (false, "Phiên làm bài đã có thay đổi từ tab khác hoặc đáp án mới đang được lưu. Vui lòng thử lại.", false);
        }

        var now = _clock.GetUtcNow().UtcDateTime;

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var isExpired = now >= attempt.DeadlineUtc;
            attempt.Status = isExpired ? "Expired" : "Submitted";
            attempt.CompletedAt = isExpired ? attempt.DeadlineUtc : now;

            // Grade based strictly on snapshot
            var snapshots = JsonSerializer.Deserialize<List<PracticeQuestionSnapshot>>(attempt.SnapshotJson) ?? [];
            var answersMap = attempt.Answers.ToDictionary(a => a.QuestionId, a => a.SelectedAnswer?.Trim());

            var score = 0;
            foreach (var s in snapshots)
            {
                if (answersMap.TryGetValue(s.QuestionId, out var chosen) &&
                    string.Equals(chosen, s.CorrectAnswer.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    score++;
                }
            }

            attempt.Score = score;
            attempt.TotalQuestions = snapshots.Count;
            attempt.Version = Guid.NewGuid();

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return (true, "Nộp bài thành công.", false);
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync();
            var reloaded = await _db.PracticeExamAttempts.AsNoTracking().SingleOrDefaultAsync(a => a.Id == attempt.Id);
            if (reloaded?.CompletedAt != null)
            {
                return (true, "Bài làm đã được ghi nhận hoàn tất.", false);
            }
            return (false, "Thao tác nộp bài gặp xung đột phiên làm việc. Vui lòng thử lại.", false);
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode is 5 or 6)
        {
            await tx.RollbackAsync();
            var reloaded = await _db.PracticeExamAttempts.AsNoTracking().SingleOrDefaultAsync(a => a.Id == attempt.Id);
            if (reloaded?.CompletedAt != null)
            {
                return (true, "Bài làm đã được ghi nhận hoàn tất.", false);
            }
            return (false, "Hệ thống đang bận. Vui lòng thử nộp bài lại trong giây lát.", false);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            _logger.LogError(ex, "Lỗi bất thường xảy ra trong quá trình nộp bài thi.");
            return (false, "Đã xảy ra lỗi khi nộp bài thi. Vui lòng thử lại.", false);
        }
    }

    public async Task<bool> ExpireAttemptAsync(Guid attemptId, Guid userId, DateTime now)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var attempt = await _db.PracticeExamAttempts
                .Include(a => a.Answers)
                .SingleOrDefaultAsync(a => a.Id == attemptId && a.UserId == userId);

            if (attempt == null)
            {
                await tx.RollbackAsync();
                return false;
            }

            if (attempt.CompletedAt != null)
            {
                await tx.RollbackAsync();
                return true;
            }

            attempt.Status = "Expired";
            attempt.CompletedAt = attempt.DeadlineUtc;

            var snapshots = JsonSerializer.Deserialize<List<PracticeQuestionSnapshot>>(attempt.SnapshotJson) ?? [];
            var answersMap = attempt.Answers.ToDictionary(a => a.QuestionId, a => a.SelectedAnswer?.Trim());

            var score = 0;
            foreach (var s in snapshots)
            {
                if (answersMap.TryGetValue(s.QuestionId, out var chosen) &&
                    string.Equals(chosen, s.CorrectAnswer.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    score++;
                }
            }

            attempt.Score = score;
            attempt.TotalQuestions = snapshots.Count;
            attempt.Version = Guid.NewGuid();

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync();
            _db.ChangeTracker.Clear();
            var reloaded = await _db.PracticeExamAttempts.AsNoTracking().SingleOrDefaultAsync(a => a.Id == attemptId);
            if (reloaded?.CompletedAt == null)
            {
                _logger.LogWarning("Concurrency conflict occurred during attempt auto-expiry.");
                return false;
            }
            return true;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode is 5 or 6)
        {
            await tx.RollbackAsync();
            _db.ChangeTracker.Clear();
            var reloaded = await _db.PracticeExamAttempts.AsNoTracking().SingleOrDefaultAsync(a => a.Id == attemptId);
            if (reloaded?.CompletedAt == null)
            {
                _logger.LogWarning("Database busy occurred during attempt auto-expiry.");
                return false;
            }
            return true;
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            _db.ChangeTracker.Clear();
            _logger.LogError(ex, "Unexpected failure during practice exam attempt auto-expiry.");
            return false;
        }
    }

    public async Task<(PracticeResultViewModel? Model, bool Forbidden)> GetResultViewModelAsync(Guid attemptId, Guid userId)
    {
        var attempt = await _db.PracticeExamAttempts
            .AsNoTracking()
            .Include(a => a.PracticeSet)
            .Include(a => a.Answers)
            .SingleOrDefaultAsync(a => a.Id == attemptId);

        if (attempt == null)
        {
            return (null, false);
        }

        if (attempt.UserId != userId)
        {
            return (null, true);
        }

        if (attempt.CompletedAt == null)
        {
            var now = _clock.GetUtcNow().UtcDateTime;
            if (now >= attempt.DeadlineUtc)
            {
                await ExpireAttemptAsync(attempt.Id, userId, now);
                // Reload persisted attempt strictly using AsNoTracking to confirm CompletedAt is committed
                attempt = await _db.PracticeExamAttempts
                    .AsNoTracking()
                    .Include(a => a.PracticeSet)
                    .Include(a => a.Answers)
                    .SingleOrDefaultAsync(a => a.Id == attemptId);
            }

            // If still not completed (e.g. active attempt or failed persistence), DO NOT leak answers or explanations!
            if (attempt == null || attempt.CompletedAt == null)
            {
                return (null, false);
            }
        }

        var snapshots = JsonSerializer.Deserialize<List<PracticeQuestionSnapshot>>(attempt.SnapshotJson) ?? [];
        var answersMap = attempt.Answers.ToDictionary(a => a.QuestionId, a => a.SelectedAnswer);

        var model = new PracticeResultViewModel
        {
            AttemptId = attempt.Id,
            PracticeSetTitle = attempt.PracticeSet?.Title ?? "Bài luyện tập",
            Cefr = attempt.PracticeSet?.Cefr ?? "A1",
            Score = attempt.Score,
            TotalQuestions = attempt.TotalQuestions,
            Status = attempt.Status,
            CompletedAt = attempt.CompletedAt.Value,
            Questions = snapshots.OrderBy(s => s.Order).Select(s => new PracticeQuestionResultItem
            {
                QuestionId = s.QuestionId,
                Order = s.Order,
                Prompt = s.Prompt,
                Options = s.Options,
                SelectedAnswer = answersMap.GetValueOrDefault(s.QuestionId),
                CorrectAnswer = s.CorrectAnswer,
                Explanation = s.Explanation
            }).ToList()
        };

        return (model, false);
    }
}
