using System.Security.Cryptography;
using System.Text.Json;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Web.Services;

public class ReviewTokenPayload
{
    public Guid UserId { get; set; }
    public Guid WordId { get; set; }
    public Guid Revision { get; set; }
    public string Nonce { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
}

public enum ReviewProcessStatus
{
    Success,
    InvalidToken,
    Expired,
    Forbidden,
    NotDue,
    NotFound,
    ConcurrencyConflict,
    Replay,
    InvalidRating
}

public record ReviewProcessResult(
    ReviewProcessStatus Status,
    string Message,
    NextSchedule? NextSchedule = null
)
{
    public static ReviewProcessResult Ok(NextSchedule next) =>
        new(ReviewProcessStatus.Success, "Ôn tập thẻ thành công.", next);

    public static ReviewProcessResult Fail(ReviewProcessStatus status, string message) =>
        new(status, message);
}

public class ReviewService
{
    private readonly AppDbContext _db;
    private readonly IDataProtector _protector;

    public ReviewService(AppDbContext db, IDataProtectionProvider dataProtection)
    {
        _db = db;
        _protector = dataProtection.CreateProtector("EnglishFun.ReviewToken.v1");
    }

    public async Task<int> GetDueCountAsync(Guid userId, DateTime now)
    {
        return await _db.UserVocabularies
            .AsNoTracking()
            .CountAsync(uv => uv.UserId == userId && uv.DueAt <= now && !uv.Word.IsArchived);
    }

    public async Task<ReviewSessionViewModel> GetSessionAsync(Guid userId, DateTime now)
    {
        var savedEntities = await _db.UserVocabularies
            .Include(uv => uv.Word)
            .Where(uv => uv.UserId == userId && !uv.Word.IsArchived)
            .OrderBy(uv => uv.DueAt)
            .ToListAsync();

        var savedWords = savedEntities
            .Select(uv => new SavedWordReviewItemViewModel(
                uv.WordId,
                uv.Word.Word,
                uv.Word.Ipa,
                uv.Word.PartOfSpeech,
                uv.Word.Cefr,
                uv.Word.Topic,
                uv.Word.VietnameseDefinition,
                uv.Word.EnglishExample,
                uv.Word.VietnameseTranslation,
                uv.ReviewCount,
                uv.Interval,
                uv.DueAt,
                uv.DueAt <= now
            ))
            .ToList();

        var totalSaved = savedWords.Count;
        var nextCard = savedEntities.FirstOrDefault(uv => uv.DueAt <= now);
        var dueCount = savedWords.Count(s => s.IsDue);

        if (nextCard == null)
        {
            return new ReviewSessionViewModel(0, null, totalSaved, savedWords, now);
        }

        var nonce = Guid.NewGuid().ToString("N");
        var payload = new ReviewTokenPayload
        {
            UserId = userId,
            WordId = nextCard.WordId,
            Revision = nextCard.Revision,
            Nonce = nonce,
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(30)
        };

        var tokenString = _protector.Protect(JsonSerializer.Serialize(payload));

        var cardVm = new ReviewCardViewModel(
            nextCard.WordId,
            nextCard.Word.Word,
            nextCard.Word.Ipa,
            nextCard.Word.PartOfSpeech,
            nextCard.Word.EnglishExample,
            nextCard.Word.VietnameseDefinition,
            nextCard.Word.VietnameseTranslation,
            nextCard.Word.Topic,
            nextCard.Word.Cefr,
            nextCard.ReviewCount,
            nextCard.Interval,
            tokenString
        );

        return new ReviewSessionViewModel(dueCount, cardVm, totalSaved, savedWords, now);
    }

    public async Task<bool> ResetCardDueNowAsync(Guid userId, Guid wordId, DateTime now)
    {
        var item = await _db.UserVocabularies
            .Include(uv => uv.Word)
            .SingleOrDefaultAsync(uv => uv.UserId == userId && uv.WordId == wordId && !uv.Word.IsArchived);

        if (item == null)
        {
            return false;
        }

        item.DueAt = now;
        item.Revision = Guid.NewGuid();
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<ReviewProcessResult> ProcessReviewAsync(
        Guid currentUserId,
        string token,
        int ratingValue,
        DateTime now
    )
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return ReviewProcessResult.Fail(ReviewProcessStatus.InvalidToken, "Token ôn tập không được để trống.");
        }

        ReviewTokenPayload payload;
        try
        {
            var json = _protector.Unprotect(token);
            var deserialized = JsonSerializer.Deserialize<ReviewTokenPayload>(json);
            if (deserialized == null)
            {
                return ReviewProcessResult.Fail(ReviewProcessStatus.InvalidToken, "Dữ liệu token không hợp lệ.");
            }
            payload = deserialized;
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            return ReviewProcessResult.Fail(ReviewProcessStatus.InvalidToken, "Token ôn tập không hợp lệ hoặc đã bị thay đổi.");
        }

        if (now >= payload.ExpiresAt)
        {
            return ReviewProcessResult.Fail(ReviewProcessStatus.Expired, "Phiên ôn tập đã hết hạn. Vui lòng tải lại trang.");
        }

        // Ownership validation: Token user must match authenticated user
        if (payload.UserId != currentUserId)
        {
            return ReviewProcessResult.Fail(ReviewProcessStatus.Forbidden, "Bạn không có quyền thực hiện ôn tập thẻ này.");
        }

        if (ratingValue < 1 || ratingValue > 4)
        {
            return ReviewProcessResult.Fail(ReviewProcessStatus.InvalidRating, "Mức tự đánh giá không hợp lệ (phải từ 1 đến 4).");
        }

        var rating = (ReviewRating)ratingValue;

        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync();

            var card = await _db.UserVocabularies
                .Include(uv => uv.Word)
                .SingleOrDefaultAsync(uv => uv.UserId == currentUserId && uv.WordId == payload.WordId);

            if (card == null)
            {
                await tx.RollbackAsync();
                return ReviewProcessResult.Fail(ReviewProcessStatus.NotFound, "Thẻ từ vựng không tồn tại trong sổ từ của bạn.");
            }

            // Reject POST on archived card
            if (card.Word.IsArchived)
            {
                await tx.RollbackAsync();
                return ReviewProcessResult.Fail(ReviewProcessStatus.NotFound, "Từ vựng này đã được lưu trữ (ẩn khỏi hệ thống) nên không thể ôn tập.");
            }

            // Check optimistic concurrency: Revision token
            if (card.Revision != payload.Revision)
            {
                await tx.RollbackAsync();
                return ReviewProcessResult.Fail(
                    ReviewProcessStatus.ConcurrencyConflict,
                    "Lịch ôn tập của thẻ này đã được cập nhật bởi một phiên khác hoặc tab khác."
                );
            }

            // Nonce replay check: prevent duplicate submission of the same token
            var nonceAlreadyUsed = await _db.ReviewLogs
                .AnyAsync(l => l.UserId == currentUserId && l.WordId == payload.WordId && l.Nonce == payload.Nonce);
            if (nonceAlreadyUsed)
            {
                await tx.RollbackAsync();
                return ReviewProcessResult.Fail(
                    ReviewProcessStatus.Replay,
                    "Phiên đánh giá này đã được ghi nhận trước đó."
                );
            }

            // Check if card is due (genuinely current not-due token rejected)
            if (card.DueAt > now)
            {
                await tx.RollbackAsync();
                return ReviewProcessResult.Fail(ReviewProcessStatus.NotDue, "Thẻ từ vựng này chưa đến hạn ôn tập.");
            }

            // Calculate next schedule
            var next = SpacedRepetitionSchedule.CalculateNext(
                card.Interval,
                card.Ease,
                card.ReviewCount,
                rating,
                now
            );

            // Update card schedule and rotate revision Guid
            card.DueAt = next.DueAt;
            card.LastReviewedAt = now;
            card.Interval = next.Interval;
            card.Ease = next.Ease;
            card.ReviewCount = next.ReviewCount;
            card.Revision = Guid.NewGuid();

            // Log review attempt
            var log = new ReviewLog
            {
                Id = Guid.NewGuid(),
                UserId = currentUserId,
                WordId = card.WordId,
                Rating = rating.ToString(),
                ReviewedAt = now,
                ScheduledDueAt = next.DueAt,
                Interval = next.Interval,
                Ease = next.Ease,
                Nonce = payload.Nonce
            };
            _db.ReviewLogs.Add(log);

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return ReviewProcessResult.Ok(next);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ReviewProcessResult.Fail(
                ReviewProcessStatus.ConcurrencyConflict,
                "Xung đột đồng thời: Dữ liệu thẻ đã thay đổi trong khi đang xử lý bởi một phiên khác."
            );
        }
        catch (Exception ex) when (IsSqliteContention(ex))
        {
            return ReviewProcessResult.Fail(
                ReviewProcessStatus.ConcurrencyConflict,
                "Xung đột đồng thời hoặc hệ thống bận. Vui lòng thử lại."
            );
        }
    }

    private static bool IsSqliteContention(Exception ex)
    {
        for (var current = ex; current != null; current = current.InnerException)
        {
            if (current is SqliteException sqliteEx &&
                (sqliteEx.SqliteErrorCode == 5 || sqliteEx.SqliteErrorCode == 6))
            {
                return true;
            }
        }
        return false;
    }
}
