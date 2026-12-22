using System.Security.Cryptography;
using System.Text.Json;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Web.Services;

public record WordSprintQuestionDto(
    string Token,
    string Word,
    string? Ipa,
    string Cefr,
    string PartOfSpeech,
    List<string> Choices
);

public record WordSprintLeaderboardRow(
    int Rank,
    string Name,
    string Cefr,
    int BestScore,
    int CorrectCount,
    int BestCombo,
    bool IsMe
);

public record WordSprintStateDto(
    Guid SessionId,
    string Mode,
    bool Finished,
    int Score,
    int CorrectCount,
    int WrongCount,
    int Combo,
    int BestCombo,
    int RemainingSeconds,
    bool? LastCorrect,
    int LastPointsDelta,
    string? LastCorrectAnswer,
    WordSprintQuestionDto? NextQuestion,
    bool IsNewPersonalBest,
    List<WordSprintLeaderboardRow>? Leaderboard = null,
    int CoinsEarned = 0
);

public record WordSprintPageViewModel(
    string SelectedMode,
    WordSprintScore? PersonalBest,
    int TotalPlayedCount,
    List<WordSprintLeaderboardRow> Leaderboard
);

/// <summary>
/// Engine cho Mini-game Đua Từ 60 Giây (Word Sprint).
/// Chấm điểm, kiểm soát thời gian, phạt trừ 2 giây khi bấm sai (chống spam) và mã hóa token câu hỏi ở server.
/// Điểm Đua Từ hoàn toàn tách biệt với điểm XP.
/// </summary>
public class WordSprintService
{
    public const int DefaultDurationSeconds = 60;
    public const int WrongPenaltySeconds = 2;
    public const int ServerGraceSeconds = 2;

    private readonly AppDbContext _db;
    private readonly TimeProvider _clock;
    private readonly IDataProtector _protector;

    public WordSprintService(AppDbContext db, TimeProvider clock, IDataProtectionProvider dataProtection)
    {
        _db = db;
        _clock = clock;
        _protector = dataProtection.CreateProtector("EnglishFun.WordSprint.Token.v1");
    }

    private DateTime NowUtc => _clock.GetUtcNow().UtcDateTime;

    private sealed class SprintRoundToken
    {
        public Guid SessionId { get; set; }
        public Guid UserId { get; set; }
        public Guid WordId { get; set; }
        public string CorrectAnswer { get; set; } = "";
        public int TurnNumber { get; set; }
    }

    public static string NormalizeMode(string? mode) =>
        string.Equals(mode, "advanced", StringComparison.OrdinalIgnoreCase) ? "advanced" : "all";

    public static int ComputeRemainingSeconds(WordSprintScore session, DateTime nowUtc)
    {
        var elapsed = (nowUtc - session.StartedAtUtc).TotalSeconds;
        var penalty = session.WrongCount * WrongPenaltySeconds;
        var left = session.DurationSeconds - elapsed - penalty;
        return Math.Max(0, (int)Math.Ceiling(left));
    }

    public static bool IsServerExpired(WordSprintScore session, DateTime nowUtc)
    {
        var elapsed = (nowUtc - session.StartedAtUtc).TotalSeconds;
        var penalty = session.WrongCount * WrongPenaltySeconds;
        return elapsed + penalty > session.DurationSeconds + ServerGraceSeconds;
    }

    public async Task<WordSprintPageViewModel> GetPageModelAsync(Guid userId, string? mode)
    {
        var normMode = NormalizeMode(mode);
        var leaderboard = await GetLeaderboardAsync(userId, normMode, top: 15);
        var personalBest = await _db.WordSprintScores
            .AsNoTracking()
            .Where(s => s.UserId == userId && s.Mode == normMode && s.IsFinished)
            .OrderByDescending(s => s.Score)
            .ThenByDescending(s => s.CorrectCount)
            .FirstOrDefaultAsync();

        var totalPlayed = await _db.WordSprintScores
            .AsNoTracking()
            .CountAsync(s => s.UserId == userId && s.IsFinished);

        return new WordSprintPageViewModel(normMode, personalBest, totalPlayed, leaderboard);
    }

    public async Task<List<WordSprintLeaderboardRow>> GetLeaderboardAsync(Guid currentUserId, string mode, int top = 15)
    {
        var normMode = NormalizeMode(mode);

        var finishedRows = await _db.WordSprintScores
            .AsNoTracking()
            .Where(s => s.Mode == normMode && s.IsFinished && s.Score > 0)
            .Select(s => new { s.UserId, s.Score, s.CorrectCount, s.BestCombo, s.CompletedAtUtc })
            .ToListAsync();

        var bestPerUser = finishedRows
            .GroupBy(x => x.UserId)
            .Select(g => g
                .OrderByDescending(x => x.Score)
                .ThenByDescending(x => x.CorrectCount)
                .ThenByDescending(x => x.BestCombo)
                .ThenBy(x => x.CompletedAtUtc)
                .First())
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.CorrectCount)
            .ThenByDescending(x => x.BestCombo)
            .Take(top)
            .ToList();

        var userIds = bestPerUser.Select(b => b.UserId).ToList();
        var users = await _db.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => (u.Name, u.Cefr));

        return bestPerUser.Select((row, idx) =>
        {
            var (name, cefr) = users.TryGetValue(row.UserId, out var info) ? info : ("Học viên", "A1");
            return new WordSprintLeaderboardRow(
                Rank: idx + 1,
                Name: name,
                Cefr: cefr,
                BestScore: row.Score,
                CorrectCount: row.CorrectCount,
                BestCombo: row.BestCombo,
                IsMe: row.UserId == currentUserId
            );
        }).ToList();
    }

    public async Task<WordSprintStateDto> StartAsync(Guid userId, string? mode)
    {
        var normMode = NormalizeMode(mode);
        var pool = await LoadVocabularyPoolAsync(normMode);
        if (pool.Count < 4)
        {
            throw new RuleException("Kho từ vựng hiện chưa đủ tối thiểu 4 từ để bắt đầu trò chơi.");
        }

        var now = NowUtc;
        var session = new WordSprintScore
        {
            UserId = userId,
            Mode = normMode,
            DurationSeconds = DefaultDurationSeconds,
            StartedAtUtc = now,
            IsFinished = false
        };

        _db.WordSprintScores.Add(session);
        await _db.SaveChangesAsync();

        var firstQ = BuildNextQuestion(session, pool, excludeWordId: null, turnNumber: 1);

        return new WordSprintStateDto(
            SessionId: session.Id,
            Mode: session.Mode,
            Finished: false,
            Score: 0,
            CorrectCount: 0,
            WrongCount: 0,
            Combo: 0,
            BestCombo: 0,
            RemainingSeconds: session.DurationSeconds,
            LastCorrect: null,
            LastPointsDelta: 0,
            LastCorrectAnswer: null,
            NextQuestion: firstQ,
            IsNewPersonalBest: false
        );
    }

    public async Task<WordSprintStateDto> AnswerAsync(Guid userId, Guid sessionId, string token, string choice)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new RuleException("Phiên câu hỏi không hợp lệ.");
        }

        SprintRoundToken payload;
        try
        {
            var raw = _protector.Unprotect(token);
            payload = JsonSerializer.Deserialize<SprintRoundToken>(raw)
                ?? throw new RuleException("Mã câu hỏi không hợp lệ.");
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            throw new RuleException("Mã câu hỏi đã bị thay đổi hoặc không hợp lệ.");
        }

        if (payload.UserId != userId || payload.SessionId != sessionId)
        {
            throw new RuleException("Bạn không có quyền gửi câu trả lời cho phiên chơi này.");
        }

        var session = await _db.WordSprintScores
            .SingleOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId)
            ?? throw new RuleException("Không tìm thấy phiên chơi.");

        if (session.IsFinished)
        {
            return await BuildFinishedStateAsync(session, userId, lastCorrect: null, pointsDelta: 0, lastCorrectAnswer: null);
        }

        var expectedTurn = session.CorrectCount + session.WrongCount + 1;
        if (payload.TurnNumber != expectedTurn)
        {
            throw new RuleException("Câu hỏi này đã được ghi nhận trước đó.");
        }

        var now = NowUtc;
        if (IsServerExpired(session, now))
        {
            var coins = await FinalizeSessionAndAwardCoinsAsync(session, userId, now);
            return await BuildFinishedStateAsync(session, userId, lastCorrect: false, pointsDelta: 0, lastCorrectAnswer: payload.CorrectAnswer, coinsEarned: coins);
        }

        var isCorrect = string.Equals((choice ?? "").Trim(), payload.CorrectAnswer.Trim(), StringComparison.OrdinalIgnoreCase);
        var pointsDelta = 0;

        if (isCorrect)
        {
            session.CorrectCount++;
            session.CurrentCombo++;
            if (session.CurrentCombo > session.BestCombo)
            {
                session.BestCombo = session.CurrentCombo;
            }

            var multiplier = session.CurrentCombo >= 10 ? 3 : (session.CurrentCombo >= 5 ? 2 : 1);
            var basePoints = session.Mode == "advanced" ? 15 : 10;
            pointsDelta = basePoints * multiplier;
            session.Score += pointsDelta;
        }
        else
        {
            session.WrongCount++;
            session.CurrentCombo = 0;
        }

        var remaining = ComputeRemainingSeconds(session, now);
        if (remaining <= 0)
        {
            var coins = await FinalizeSessionAndAwardCoinsAsync(session, userId, now);
            return await BuildFinishedStateAsync(session, userId, lastCorrect: isCorrect, pointsDelta: pointsDelta, lastCorrectAnswer: payload.CorrectAnswer, coinsEarned: coins);
        }

        await _db.SaveChangesAsync();

        var pool = await LoadVocabularyPoolAsync(session.Mode);
        var nextQ = BuildNextQuestion(session, pool, excludeWordId: payload.WordId, turnNumber: expectedTurn + 1);

        return new WordSprintStateDto(
            SessionId: session.Id,
            Mode: session.Mode,
            Finished: false,
            Score: session.Score,
            CorrectCount: session.CorrectCount,
            WrongCount: session.WrongCount,
            Combo: session.CurrentCombo,
            BestCombo: session.BestCombo,
            RemainingSeconds: remaining,
            LastCorrect: isCorrect,
            LastPointsDelta: pointsDelta,
            LastCorrectAnswer: payload.CorrectAnswer,
            NextQuestion: nextQ,
            IsNewPersonalBest: false
        );
    }

    public async Task<WordSprintStateDto> FinishAsync(Guid userId, Guid sessionId)
    {
        var session = await _db.WordSprintScores
            .SingleOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId)
            ?? throw new RuleException("Không tìm thấy phiên chơi.");

        var coinsEarned = 0;
        if (!session.IsFinished)
        {
            coinsEarned = await FinalizeSessionAndAwardCoinsAsync(session, userId, NowUtc);
        }

        return await BuildFinishedStateAsync(session, userId, lastCorrect: null, pointsDelta: 0, lastCorrectAnswer: null, coinsEarned: coinsEarned);
    }

    private async Task<int> FinalizeSessionAndAwardCoinsAsync(WordSprintScore session, Guid userId, DateTime now)
    {
        session.IsFinished = true;
        session.CompletedAtUtc = now;

        // Thưởng Xu theo số từ đúng (tối đa 30 Xu/lượt, hoàn toàn không cộng XP)
        var coinsEarned = Math.Min(30, session.CorrectCount * 2);
        if (coinsEarned > 0)
        {
            var wallet = await _db.UserWallets.SingleOrDefaultAsync(w => w.UserId == userId);
            if (wallet == null)
            {
                wallet = new UserWallet { UserId = userId, Coins = 50, UpdatedAtUtc = now };
                _db.UserWallets.Add(wallet);
            }
            wallet.Coins += coinsEarned;
            wallet.UpdatedAtUtc = now;
        }

        await _db.SaveChangesAsync();
        return coinsEarned;
    }

    private async Task<WordSprintStateDto> BuildFinishedStateAsync(
        WordSprintScore session,
        Guid userId,
        bool? lastCorrect,
        int pointsDelta,
        string? lastCorrectAnswer,
        int coinsEarned = 0)
    {
        var previousBest = await _db.WordSprintScores
            .AsNoTracking()
            .Where(s => s.UserId == userId && s.Mode == session.Mode && s.IsFinished && s.Id != session.Id)
            .MaxAsync(s => (int?)s.Score) ?? 0;

        var isNewBest = session.Score > 0 && session.Score > previousBest;
        var leaderboard = await GetLeaderboardAsync(userId, session.Mode, top: 15);

        return new WordSprintStateDto(
            SessionId: session.Id,
            Mode: session.Mode,
            Finished: true,
            Score: session.Score,
            CorrectCount: session.CorrectCount,
            WrongCount: session.WrongCount,
            Combo: session.CurrentCombo,
            BestCombo: session.BestCombo,
            RemainingSeconds: 0,
            LastCorrect: lastCorrect,
            LastPointsDelta: pointsDelta,
            LastCorrectAnswer: lastCorrectAnswer,
            NextQuestion: null,
            IsNewPersonalBest: isNewBest,
            Leaderboard: leaderboard,
            CoinsEarned: coinsEarned
        );
    }

    private async Task<List<VocabularyWord>> LoadVocabularyPoolAsync(string mode)
    {
        var query = _db.VocabularyWords
            .AsNoTracking()
            .Where(w => !w.IsArchived && w.Word != "" && w.VietnameseDefinition != "");

        if (mode == "advanced")
        {
            var adv = await query
                .Where(w => w.Cefr == "B2" || w.Cefr == "C1" || w.Cefr == "C2")
                .ToListAsync();
            if (adv.Count >= 4)
            {
                return adv;
            }
        }

        return await query.ToListAsync();
    }

    private WordSprintQuestionDto BuildNextQuestion(
        WordSprintScore session,
        List<VocabularyWord> pool,
        Guid? excludeWordId,
        int turnNumber)
    {
        var candidates = excludeWordId.HasValue && pool.Count > 1
            ? pool.Where(w => w.Id != excludeWordId.Value).ToList()
            : pool;

        var target = candidates[RandomNumberGenerator.GetInt32(candidates.Count)];

        var distractors = pool
            .Where(w => w.Id != target.Id
                && !string.Equals(w.Word, target.Word, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(w.VietnameseDefinition, target.VietnameseDefinition, StringComparison.OrdinalIgnoreCase))
            .OrderBy(_ => RandomNumberGenerator.GetInt32(int.MaxValue))
            .Select(w => w.VietnameseDefinition)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(3)
            .ToList();

        var choices = new List<string> { target.VietnameseDefinition };
        choices.AddRange(distractors);
        choices = choices.OrderBy(_ => RandomNumberGenerator.GetInt32(int.MaxValue)).ToList();

        var tokenPayload = new SprintRoundToken
        {
            SessionId = session.Id,
            UserId = session.UserId,
            WordId = target.Id,
            CorrectAnswer = target.VietnameseDefinition,
            TurnNumber = turnNumber
        };
        var protectedToken = _protector.Protect(JsonSerializer.Serialize(tokenPayload));

        return new WordSprintQuestionDto(
            Token: protectedToken,
            Word: target.Word,
            Ipa: target.Ipa,
            Cefr: target.Cefr,
            PartOfSpeech: target.PartOfSpeech,
            Choices: choices
        );
    }
}
