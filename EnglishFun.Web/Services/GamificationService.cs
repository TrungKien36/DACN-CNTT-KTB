using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Web.Services;

/// <summary>
/// Quản lý hệ thống Game hóa (Nhiệm vụ hằng ngày, nhận thưởng XP chống trùng lặp,
/// Danh hiệu theo bậc XP và Huy hiệu thành tựu).
/// </summary>
public class GamificationService(AppDbContext db, TimeProvider clock)
{
    public const string QuestDailyLogin = "daily_login";
    public const string QuestDailyStudy = "daily_study";
    public const string QuestDailySkill = "daily_skill";
    public const string QuestDailyChallenge = "daily_challenge";

    private DateTime NowUtc => clock.GetUtcNow().UtcDateTime;

    public async Task<GamificationSummary> GetSummaryAsync(AppUser user)
    {
        var now = NowUtc;
        var today = now.Date;
        var tomorrow = today.AddDays(1);

        var quests = await BuildDailyQuestsAsync(user.Id, today, tomorrow);

        var dailyXp = await db.XpEvents
            .AsNoTracking()
            .Where(e => e.UserId == user.Id && e.CreatedAt >= today && e.CreatedAt < tomorrow)
            .SumAsync(e => (int?)e.Amount) ?? 0;

        var totalSavedWords = await db.UserVocabularies
            .AsNoTracking()
            .CountAsync(uv => uv.UserId == user.Id);

        var totalReviews = await db.ReviewLogs
            .AsNoTracking()
            .CountAsync(r => r.UserId == user.Id);

        var totalCoachSuccess = await db.CoachJobs
            .AsNoTracking()
            .CountAsync(j => j.UserId == user.Id && j.Status == "Succeeded");

        var totalQuestClaims = await db.DailyQuestClaims
            .AsNoTracking()
            .CountAsync(c => c.UserId == user.Id);

        var bestSprintCorrect = await db.WordSprintScores
            .AsNoTracking()
            .Where(s => s.UserId == user.Id && s.IsFinished)
            .MaxAsync(s => (int?)s.CorrectCount) ?? 0;

        var totalShopPurchases = await db.ShopPurchaseLogs
            .AsNoTracking()
            .CountAsync(p => p.UserId == user.Id);

        var wallet = await db.UserWallets
            .AsNoTracking()
            .SingleOrDefaultAsync(w => w.UserId == user.Id);
        var coins = wallet?.Coins ?? 50;
        var streakFreezes = wallet?.StreakFreezes ?? 0;

        var hasAdvancedUnlock = Array.IndexOf(LearningRules.Levels, user.Cefr) >= 3; // B2, C1, C2

        var badges = new List<GamificationBadge>
        {
            new("🔥", "Ngọn lửa bền bỉ", "Duy trì chuỗi học ≥ 3 ngày liên tiếp", user.Streak >= 3),
            new("🚀", "Chinh phục B2+", "Đạt cấp độ CEFR B2, C1 hoặc C2", hasAdvancedUnlock),
            new("⚡", "Vua tốc độ", "Đoán đúng ≥ 10 từ trong 1 lượt Đua từ 60 giây", bestSprintCorrect >= 10),
            new("🛒", "Nhà đầu tư Thông thái", "Mua vật phẩm đầu tiên tại Cửa hàng Xu", totalShopPurchases >= 1),
            new("📚", "Người sưu tầm từ", "Lưu từ 10 từ vựng vào sổ từ cá nhân", totalSavedWords >= 10),
            new("🔄", "Bậc thầy trí nhớ", "Hoàn thành ≥ 5 lượt ôn tập SRS", totalReviews >= 5),
            new("✍️", "Cây bút AI", "Hoàn thành ≥ 1 bài đánh giá AI Coach", totalCoachSuccess >= 1),
            new("🎁", "Chiến binh Chuyên cần", "Hoàn thành & nhận thưởng ≥ 1 Nhiệm vụ ngày", totalQuestClaims >= 1)
        };

        var (tierLevel, title, icon, floorXp, nextTargetXp) = LearningRules.GetRankTier(user.Xp);
        var progressPercent = nextTargetXp <= floorXp
            ? 100
            : Math.Clamp((int)Math.Round((user.Xp - floorXp) * 100.0 / (nextTargetXp - floorXp)), 0, 100);

        var rank = new RankTierInfo(
            TierLevel: tierLevel,
            Title: title,
            Icon: icon,
            CurrentXp: user.Xp,
            CurrentFloorXp: floorXp,
            NextTargetXp: nextTargetXp,
            ProgressPercent: progressPercent
        );

        return new GamificationSummary(
            Rank: rank,
            DailyQuests: quests,
            Badges: badges,
            DailyXpEarned: dailyXp,
            DailyXpGoal: 60,
            CompletedQuestsCount: quests.Count(q => q.IsCompleted),
            ClaimedQuestsCount: quests.Count(q => q.IsClaimed),
            Coins: coins,
            StreakFreezes: streakFreezes
        );
    }

    public async Task<(bool Success, string Message, int XpAwarded)> ClaimDailyQuestAsync(Guid userId, string questKey)
    {
        var normalizedKey = (questKey ?? "").Trim().ToLowerInvariant();
        if (normalizedKey is not (QuestDailyLogin or QuestDailyStudy or QuestDailySkill or QuestDailyChallenge))
        {
            return (false, "Nhiệm vụ không hợp lệ.", 0);
        }

        var now = NowUtc;
        var today = now.Date;
        var tomorrow = today.AddDays(1);

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var alreadyClaimed = await db.DailyQuestClaims
                .AnyAsync(c => c.UserId == userId && c.DateUtc == today && c.QuestKey == normalizedKey);
            if (alreadyClaimed)
            {
                await tx.RollbackAsync();
                return (false, "Bạn đã nhận thưởng nhiệm vụ này trong hôm nay rồi.", 0);
            }

            var quests = await BuildDailyQuestsAsync(userId, today, tomorrow);
            var quest = quests.Single(q => q.Key == normalizedKey);
            if (!quest.IsCompleted)
            {
                await tx.RollbackAsync();
                return (false, "Bạn chưa hoàn thành đủ mục tiêu của nhiệm vụ này.", 0);
            }

            var user = await db.Users.SingleOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                await tx.RollbackAsync();
                return (false, "Không tìm thấy tài khoản người dùng.", 0);
            }

            db.DailyQuestClaims.Add(new DailyQuestClaim
            {
                UserId = userId,
                DateUtc = today,
                QuestKey = normalizedKey,
                XpReward = quest.XpReward,
                ClaimedAtUtc = now
            });

            var wallet = await db.UserWallets.SingleOrDefaultAsync(w => w.UserId == userId);
            if (wallet == null)
            {
                wallet = new UserWallet { UserId = userId, Coins = 50, UpdatedAtUtc = now };
                db.UserWallets.Add(wallet);
            }

            user.Xp += quest.XpReward;
            wallet.Coins += quest.XpReward;
            wallet.UpdatedAtUtc = now;
            LearningRules.Study(user, now, wallet);
            db.XpEvents.Add(new XpEvent
            {
                UserId = userId,
                Amount = quest.XpReward,
                CreatedAt = now
            });

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return (true, $"Chúc mừng! Bạn đã nhận +{quest.XpReward} XP và +{quest.XpReward} Xu từ nhiệm vụ \"{quest.Title}\".", quest.XpReward);
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync();
            return (false, "Phần thưởng nhiệm vụ này đã được ghi nhận trước đó.", 0);
        }
    }

    private async Task<List<DailyQuestItem>> BuildDailyQuestsAsync(Guid userId, DateTime today, DateTime tomorrow)
    {
        var claimedKeys = (await db.DailyQuestClaims
            .AsNoTracking()
            .Where(c => c.UserId == userId && c.DateUtc == today)
            .Select(c => c.QuestKey)
            .ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);

        // 1. Nhiệm vụ 1: Hoàn thành 1 bài học trong lộ trình HOẶC ôn 3 thẻ SRS hôm nay
        var lessonsToday = await db.LearningRuns
            .AsNoTracking()
            .CountAsync(r => r.UserId == userId && r.CompletedAt != null && r.CompletedAt >= today && r.CompletedAt < tomorrow);

        var reviewsToday = await db.ReviewLogs
            .AsNoTracking()
            .CountAsync(r => r.UserId == userId && r.ReviewedAt >= today && r.ReviewedAt < tomorrow);

        var q1Done = lessonsToday >= 1 || reviewsToday >= 3;
        var q1Current = lessonsToday >= 1 ? 1 : Math.Min(3, reviewsToday);
        var q1Target = lessonsToday >= 1 ? 1 : 3;

        // 2. Nhiệm vụ 2: Hoàn thành 1 bài Ngữ pháp, 1 đề Luyện thi, HOẶC 1 bài Kiểm tra đầu vào hôm nay
        var grammarToday = await db.GrammarAttempts
            .AsNoTracking()
            .CountAsync(g => g.UserId == userId && g.CreatedAt >= today && g.CreatedAt < tomorrow);

        var practiceToday = await db.PracticeExamAttempts
            .AsNoTracking()
            .CountAsync(p => p.UserId == userId && p.CompletedAt != null && p.CompletedAt >= today && p.CompletedAt < tomorrow);

        var placementToday = await db.Placements
            .AsNoTracking()
            .CountAsync(p => p.UserId == userId && p.CompletedAt != null && p.CompletedAt >= today && p.CompletedAt < tomorrow);

        var sprintToday = await db.WordSprintScores
            .AsNoTracking()
            .CountAsync(s => s.UserId == userId && s.IsFinished && s.CompletedAtUtc != null && s.CompletedAtUtc >= today && s.CompletedAtUtc < tomorrow);

        var q2Total = grammarToday + practiceToday + placementToday + sprintToday;
        var q2Done = q2Total >= 1;

        // 3. Nhiệm vụ 3: Nộp 1 bài AI Coach HOẶC lưu/ôn 2 từ vựng vào sổ từ hôm nay
        var coachToday = await db.CoachJobs
            .AsNoTracking()
            .CountAsync(j => j.UserId == userId && j.CreatedAtUtc >= today && j.CreatedAtUtc < tomorrow);

        var vocabActivityToday = await db.UserVocabularies
            .AsNoTracking()
            .CountAsync(uv => uv.UserId == userId
                && ((uv.ReviewCount == 0 && uv.DueAt >= today && uv.DueAt < tomorrow)
                    || (uv.LastReviewedAt != null && uv.LastReviewedAt >= today && uv.LastReviewedAt < tomorrow)));

        var q3Done = coachToday >= 1 || vocabActivityToday >= 2;
        var q3Current = coachToday >= 1 ? 1 : Math.Min(2, vocabActivityToday);
        var q3Target = coachToday >= 1 ? 1 : 2;

        return
        [
            new DailyQuestItem(
                Key: QuestDailyLogin,
                Icon: "📅",
                Title: "Điểm danh mỗi ngày",
                Description: "Đăng nhập và ghé thăm trang học tập EnglishFun hôm nay.",
                Current: 1,
                Target: 1,
                XpReward: 10,
                IsCompleted: true,
                IsClaimed: claimedKeys.Contains(QuestDailyLogin),
                ActionController: "Dashboard",
                ActionName: "Index",
                ActionLabel: "Điểm danh ngay"
            ),
            new DailyQuestItem(
                Key: QuestDailyStudy,
                Icon: "📖",
                Title: "Khởi động ngày mới",
                Description: "Hoàn thành 1 bài học lộ trình hoặc ôn 3 thẻ SRS hôm nay.",
                Current: q1Current,
                Target: q1Target,
                XpReward: 15,
                IsCompleted: q1Done,
                IsClaimed: claimedKeys.Contains(QuestDailyStudy),
                ActionController: "Review",
                ActionName: "Index",
                ActionLabel: "Ôn SRS ngay"
            ),
            new DailyQuestItem(
                Key: QuestDailySkill,
                Icon: "🎯",
                Title: "Thử sức kỹ năng",
                Description: "Chơi 1 ván Đua từ 60s, làm 1 bài Ngữ pháp, Luyện thi hoặc Kiểm tra đầu vào.",
                Current: Math.Min(1, q2Total),
                Target: 1,
                XpReward: 20,
                IsCompleted: q2Done,
                IsClaimed: claimedKeys.Contains(QuestDailySkill),
                ActionController: "Game",
                ActionName: "Index",
                ActionLabel: "Chơi Đua từ 60s"
            ),
            new DailyQuestItem(
                Key: QuestDailyChallenge,
                Icon: "⚡",
                Title: "Chinh phục AI & Từ vựng",
                Description: "Nộp 1 bài AI Coach hoặc lưu 2 từ vựng vào sổ từ hôm nay.",
                Current: q3Current,
                Target: q3Target,
                XpReward: 25,
                IsCompleted: q3Done,
                IsClaimed: claimedKeys.Contains(QuestDailyChallenge),
                ActionController: "Coach",
                ActionName: "Index",
                ActionLabel: "Mở AI Coach"
            )
        ];
    }
}
