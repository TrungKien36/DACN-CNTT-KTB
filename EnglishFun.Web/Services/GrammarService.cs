using System.Security.Cryptography;
using System.Text.Json;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Web.Services;

public class GrammarTokenPayload
{
    public Guid UserId { get; set; }
    public Guid TopicId { get; set; }
    public string Nonce { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
}

public class GrammarService
{
    private readonly AppDbContext _db;
    private readonly IDataProtector _protector;

    public GrammarService(AppDbContext db, IDataProtectionProvider dataProtection)
    {
        _db = db;
        _protector = dataProtection.CreateProtector("EnglishFun.GrammarToken.v1");
    }

    public async Task<GrammarListViewModel> GetListAsync(Guid? currentUserId)
    {
        var topics = await _db.GrammarTopics
            .AsNoTracking()
            .Where(t => !t.IsArchived)
            .OrderBy(t => t.Order)
            .ToListAsync();

        var userAttempts = new Dictionary<Guid, GrammarAttemptSummary>();

        if (currentUserId.HasValue && currentUserId.Value != Guid.Empty)
        {
            var attempts = await _db.GrammarAttempts
                .AsNoTracking()
                .Where(a => a.UserId == currentUserId.Value)
                .GroupBy(a => a.TopicId)
                .Select(g => new
                {
                    TopicId = g.Key,
                    BestScore = g.Max(a => a.Score),
                    Total = g.First().Total,
                    BestPercentage = g.Max(a => a.Percentage),
                    LastAttemptAt = g.Max(a => a.CreatedAt)
                })
                .ToListAsync();

            foreach (var a in attempts)
            {
                userAttempts[a.TopicId] = new GrammarAttemptSummary(
                    a.BestScore,
                    a.Total,
                    a.BestPercentage,
                    a.LastAttemptAt
                );
            }
        }

        return new GrammarListViewModel(topics, userAttempts);
    }

    public async Task<GrammarStudyViewModel?> GetStudyTopicAsync(Guid topicId, Guid? currentUserId)
    {
        var topic = await _db.GrammarTopics
            .AsNoTracking()
            .Include(t => t.Questions)
            .SingleOrDefaultAsync(t => t.Id == topicId && !t.IsArchived);

        if (topic == null)
        {
            return null;
        }

        GrammarAttemptSummary? previous = null;
        if (currentUserId.HasValue && currentUserId.Value != Guid.Empty)
        {
            var attempts = await _db.GrammarAttempts
                .AsNoTracking()
                .Where(a => a.UserId == currentUserId.Value && a.TopicId == topicId)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            if (attempts.Count > 0)
            {
                var best = attempts.Max(a => a.Score);
                var bestPct = attempts.Max(a => a.Percentage);
                previous = new GrammarAttemptSummary(
                    best,
                    attempts[0].Total,
                    bestPct,
                    attempts[0].CreatedAt
                );
            }
        }

        return new GrammarStudyViewModel(topic, topic.Questions.Count, previous);
    }

    public async Task<GrammarPracticeViewModel?> CreatePracticeSessionAsync(
        Guid topicId,
        Guid currentUserId,
        DateTime now
    )
    {
        var topic = await _db.GrammarTopics
            .AsNoTracking()
            .Include(t => t.Questions.OrderBy(q => q.Order))
            .SingleOrDefaultAsync(t => t.Id == topicId && !t.IsArchived);

        if (topic == null || topic.Questions.Count == 0)
        {
            return null;
        }

        var nonce = Guid.NewGuid().ToString("N");
        var payload = new GrammarTokenPayload
        {
            UserId = currentUserId,
            TopicId = topicId,
            Nonce = nonce,
            CreatedAt = now,
            ExpiresAt = now.AddHours(1)
        };

        var tokenString = _protector.Protect(JsonSerializer.Serialize(payload));

        // SECURITY: ONLY include Prompt and Options in the returned practice question items!
        // DO NOT include Answer or Explanation!
        var questionItems = topic.Questions.Select(q =>
        {
            var options = new List<string>();
            try
            {
                options = JsonSerializer.Deserialize<List<string>>(q.OptionsJson) ?? [];
            }
            catch (JsonException)
            {
                options = [];
            }

            return new GrammarPracticeQuestionItem(
                q.Id,
                q.Order,
                q.Prompt,
                options
            );
        }).ToList();

        return new GrammarPracticeViewModel(
            topic.Id,
            topic.Title,
            topic.Cefr,
            tokenString,
            questionItems
        );
    }

    public async Task<(Guid? AttemptId, string? ErrorMessage)> SubmitPracticeAsync(
        Guid currentUserId,
        string token,
        Dictionary<Guid, string> answers,
        DateTime now
    )
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return (null, "Token bài thực hành không được để trống.");
        }

        GrammarTokenPayload payload;
        try
        {
            var json = _protector.Unprotect(token);
            var deserialized = JsonSerializer.Deserialize<GrammarTokenPayload>(json);
            if (deserialized == null)
            {
                return (null, "Dữ liệu token không hợp lệ.");
            }
            payload = deserialized;
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            return (null, "Token làm bài không hợp lệ hoặc đã bị chỉnh sửa.");
        }

        // Ownership validation
        if (payload.UserId != currentUserId)
        {
            return (null, "FORBIDDEN: Bạn không có quyền nộp bài cho phiên của người khác.");
        }

        // Nonce replay / idempotency check: repeat submission with same token/nonce returns identical result.
        // Return prior result also on replay after token expiry if securely authenticated token belongs to same owner.
        var existing = await _db.GrammarAttempts
            .AsNoTracking()
            .SingleOrDefaultAsync(a => a.UserId == currentUserId && a.TopicId == payload.TopicId && a.Nonce == payload.Nonce);

        if (existing != null)
        {
            return (existing.Id, null);
        }

        // Expiry check: No new attempt after expiry (now >= ExpiresAt)
        if (now >= payload.ExpiresAt)
        {
            return (null, "Phiên làm bài thực hành đã hết hạn. Vui lòng bắt đầu lại.");
        }

        // Load questions with correct answers from DB
        var questions = await _db.GrammarQuestions
            .Where(q => q.TopicId == payload.TopicId)
            .OrderBy(q => q.Order)
            .ToListAsync();

        if (questions.Count == 0)
        {
            return (null, "Chủ điểm không có câu hỏi thực hành nào.");
        }

        var correctCount = 0;
        var details = new List<GrammarQuestionResultItem>();

        foreach (var q in questions)
        {
            var userChoice = (answers.GetValueOrDefault(q.Id) ?? "").Trim();
            var isCorrect = string.Equals(userChoice, q.Answer.Trim(), StringComparison.OrdinalIgnoreCase);

            if (isCorrect)
            {
                correctCount++;
            }

            details.Add(new GrammarQuestionResultItem(
                q.Id,
                q.Order,
                q.Prompt,
                userChoice,
                q.Answer,
                isCorrect,
                q.Explanation
            ));
        }

        var total = questions.Count;
        var percentage = total > 0 ? (int)Math.Round(100.0 * correctCount / total) : 0;

        var attempt = new GrammarAttempt
        {
            Id = Guid.NewGuid(),
            UserId = currentUserId,
            TopicId = payload.TopicId,
            Nonce = payload.Nonce,
            Score = correctCount,
            Total = total,
            Percentage = percentage,
            AnswersJson = JsonSerializer.Serialize(details),
            CreatedAt = now
        };

        try
        {
            _db.GrammarAttempts.Add(attempt);
            await _db.SaveChangesAsync();
            return (attempt.Id, null);
        }
        catch (DbUpdateException)
        {
            // Clean DbContext state so failed entity does not corrupt tracker
            _db.ChangeTracker.Clear();

            var concurrentAttempt = await _db.GrammarAttempts
                .AsNoTracking()
                .SingleOrDefaultAsync(a => a.UserId == currentUserId && a.TopicId == payload.TopicId && a.Nonce == payload.Nonce);

            if (concurrentAttempt != null)
            {
                return (concurrentAttempt.Id, null);
            }

            throw;
        }
    }

    public async Task<(GrammarResultViewModel? Result, bool Forbidden)> GetResultAsync(
        Guid attemptId,
        Guid currentUserId
    )
    {
        var attempt = await _db.GrammarAttempts
            .Include(a => a.Topic)
            .SingleOrDefaultAsync(a => a.Id == attemptId);

        if (attempt == null)
        {
            return (null, false);
        }

        // Ownership check: only owner can view results
        if (attempt.UserId != currentUserId)
        {
            return (null, true);
        }

        var details = new List<GrammarQuestionResultItem>();
        try
        {
            details = JsonSerializer.Deserialize<List<GrammarQuestionResultItem>>(attempt.AnswersJson) ?? [];
        }
        catch (JsonException)
        {
            details = [];
        }

        var vm = new GrammarResultViewModel(
            attempt.Id,
            attempt.TopicId,
            attempt.Topic?.Title ?? "Chủ điểm ngữ pháp",
            attempt.Topic?.Cefr ?? "A1",
            attempt.Score,
            attempt.Total,
            attempt.Percentage,
            attempt.CreatedAt,
            details
        );

        return (vm, false);
    }

    public async Task<List<GrammarAttempt>> GetUserHistoryAsync(Guid currentUserId)
    {
        return await _db.GrammarAttempts
            .AsNoTracking()
            .Include(a => a.Topic)
            .Where(a => a.UserId == currentUserId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public Task<List<GrammarAttempt>> GetHistoryAsync(Guid currentUserId) => GetUserHistoryAsync(currentUserId);
}
