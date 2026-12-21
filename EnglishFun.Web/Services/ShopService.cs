using System.Security.Cryptography;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Web.Services;

public record ShopItemViewModel(
    string Key,
    string Icon,
    string Name,
    string Tag,
    string Description,
    int Price,
    bool CanPurchase,
    string StatusHint
);

public record ShopPageViewModel(
    AppUser User,
    UserWallet Wallet,
    int CoachQuotaUsedToday,
    int CoachQuotaLimit,
    bool MysteryClaimedToday,
    List<ShopItemViewModel> Items,
    List<ShopPurchaseLog> RecentPurchases
);

/// <summary>
/// Quản lý Cửa hàng vật phẩm Game hóa bằng Xu (Coins) hoàn toàn miễn phí nội bộ (không thanh toán tiền thật).
/// Mọi giao dịch được xác thực số dư trong UserWallets và thực thi nguyên tử trong Transaction trên SQL Server / SQLite.
/// </summary>
public class ShopService(AppDbContext db, TimeProvider clock, CoachQueueService coachQueue)
{
    public const string ItemHeartRefill = "heart_refill";
    public const string ItemStreakFreeze = "streak_freeze";
    public const string ItemCoachExtraQuota = "coach_extra_quota";
    public const string ItemMysteryXp = "mystery_xp_boost";

    public const int PriceHeartRefill = 30;
    public const int PriceStreakFreeze = 50;
    public const int PriceCoachExtraQuota = 40;
    public const int PriceMysteryXp = 60;
    public const int MaxStreakFreezes = 3;

    private DateTime NowUtc => clock.GetUtcNow().UtcDateTime;

    public async Task<UserWallet> GetOrCreateWalletAsync(Guid userId)
    {
        var wallet = await db.UserWallets.SingleOrDefaultAsync(w => w.UserId == userId);
        if (wallet == null)
        {
            wallet = new UserWallet
            {
                UserId = userId,
                Coins = 50,
                StreakFreezes = 0,
                UpdatedAtUtc = NowUtc
            };
            db.UserWallets.Add(wallet);
            await db.SaveChangesAsync();
        }
        return wallet;
    }

    public async Task<ShopPageViewModel> GetShopPageAsync(AppUser user)
    {
        var now = NowUtc;
        var today = now.Date;
        var tomorrow = today.AddDays(1);

        LearningRules.Refill(user, now);
        var wallet = await GetOrCreateWalletAsync(user.Id);
        await db.SaveChangesAsync();

        var quotaUsed = await coachQueue.GetDailyQuotaUsedAsync(user.Id);
        var quotaLimit = coachQueue.GetDailyQuotaLimit();

        var mysteryToday = await db.ShopPurchaseLogs
            .AsNoTracking()
            .AnyAsync(p => p.UserId == user.Id && p.ItemKey == ItemMysteryXp && p.PurchasedAtUtc >= today && p.PurchasedAtUtc < tomorrow);

        var recentLogs = await db.ShopPurchaseLogs
            .AsNoTracking()
            .Where(p => p.UserId == user.Id)
            .OrderByDescending(p => p.PurchasedAtUtc)
            .Take(12)
            .ToListAsync();

        var items = new List<ShopItemViewModel>
        {
            new(
                Key: ItemHeartRefill,
                Icon: "❤️",
                Name: "Bình Hồi Tim Đầy",
                Tag: "NĂNG LƯỢNG",
                Description: "Hồi lập tức lên đầy 5/5 tim năng lượng để tiếp tục học lộ trình không cần chờ 30 phút.",
                Price: PriceHeartRefill,
                CanPurchase: user.Hearts < 5 && wallet.Coins >= PriceHeartRefill,
                StatusHint: user.Hearts >= 5
                    ? "Bạn đang đầy 5/5 tim"
                    : (wallet.Coins < PriceHeartRefill ? $"Cần thêm {PriceHeartRefill - wallet.Coins} Xu" : $"Hiện có {user.Hearts}/5 tim · Sẵn sàng hồi đầy")
            ),
            new(
                Key: ItemStreakFreeze,
                Icon: "🧊",
                Name: "Bùa Đóng Băng Streak",
                Tag: "BẢO VỆ CHUỖI",
                Description: "Tự động bảo vệ chuỗi ngày học nếu bạn lỡ bận nghỉ 1 ngày, giữ nguyên chuỗi Streak không bị mất.",
                Price: PriceStreakFreeze,
                CanPurchase: wallet.StreakFreezes < MaxStreakFreezes && wallet.Coins >= PriceStreakFreeze,
                StatusHint: wallet.StreakFreezes >= MaxStreakFreezes
                    ? $"Đã dự trữ tối đa ({wallet.StreakFreezes}/{MaxStreakFreezes} bùa)"
                    : (wallet.Coins < PriceStreakFreeze ? $"Cần thêm {PriceStreakFreeze - wallet.Coins} Xu" : $"Đang dự trữ: {wallet.StreakFreezes}/{MaxStreakFreezes} bùa")
            ),
            new(
                Key: ItemCoachExtraQuota,
                Icon: "⚡",
                Name: "Vé Thêm Lượt AI Coach",
                Tag: "LUYỆN AI",
                Description: "Cộng thêm ngay +1 lượt chấm bài Writing/Speaking bằng AI Coach trong ngày hôm nay.",
                Price: PriceCoachExtraQuota,
                CanPurchase: quotaUsed > 0 && wallet.Coins >= PriceCoachExtraQuota,
                StatusHint: quotaUsed == 0
                    ? $"Hôm nay vẫn còn nguyên {quotaLimit}/{quotaLimit} lượt miễn phí"
                    : (wallet.Coins < PriceCoachExtraQuota ? $"Cần thêm {PriceCoachExtraQuota - wallet.Coins} Xu" : $"Đã dùng {quotaUsed}/{quotaLimit} lượt hôm nay")
            ),
            new(
                Key: ItemMysteryXp,
                Icon: "🎁",
                Name: "Rương Bí Ẩn Học Tập",
                Tag: "THƯỞNG NGÀY",
                Description: "Mở rương nhận ngẫu nhiên +25 đến +60 XP thưởng cộng thẳng vào Bảng xếp hạng tuần (tối đa 1 lần/ngày).",
                Price: PriceMysteryXp,
                CanPurchase: !mysteryToday && wallet.Coins >= PriceMysteryXp,
                StatusHint: mysteryToday
                    ? "Đã mở rương hôm nay · Quay lại vào ngày mai"
                    : (wallet.Coins < PriceMysteryXp ? $"Cần thêm {PriceMysteryXp - wallet.Coins} Xu" : "Sẵn sàng mở rương hôm nay!")
            )
        };

        return new ShopPageViewModel(user, wallet, quotaUsed, quotaLimit, mysteryToday, items, recentLogs);
    }

    public async Task<(bool Success, string Message)> PurchaseAsync(Guid userId, string itemKey)
    {
        var key = (itemKey ?? "").Trim().ToLowerInvariant();
        if (key is not (ItemHeartRefill or ItemStreakFreeze or ItemCoachExtraQuota or ItemMysteryXp))
        {
            return (false, "Vật phẩm không tồn tại trong Cửa hàng.");
        }

        var now = NowUtc;
        var today = now.Date;
        var tomorrow = today.AddDays(1);

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var user = await db.Users.SingleOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                await tx.RollbackAsync();
                return (false, "Không tìm thấy tài khoản người dùng.");
            }

            var wallet = await db.UserWallets.SingleOrDefaultAsync(w => w.UserId == userId);
            if (wallet == null)
            {
                wallet = new UserWallet { UserId = userId, Coins = 50, StreakFreezes = 0, UpdatedAtUtc = now };
                db.UserWallets.Add(wallet);
            }

            LearningRules.Refill(user, now);

            string itemName;
            int price;
            string effectSummary;

            switch (key)
            {
                case ItemHeartRefill:
                    itemName = "Bình Hồi Tim Đầy";
                    price = PriceHeartRefill;
                    if (user.Hearts >= 5)
                    {
                        await tx.RollbackAsync();
                        return (false, "Bạn đã có đủ 5/5 tim năng lượng rồi, chưa cần mua vật phẩm này.");
                    }
                    if (wallet.Coins < price)
                    {
                        await tx.RollbackAsync();
                        return (false, $"Bạn không đủ Xu (cần {price} Xu, hiện có {wallet.Coins} Xu).");
                    }
                    wallet.Coins -= price;
                    wallet.UpdatedAtUtc = now;
                    user.Hearts = 5;
                    user.HeartUpdatedAt = now;
                    effectSummary = "Đã hồi đầy 5/5 tim năng lượng.";
                    break;

                case ItemStreakFreeze:
                    itemName = "Bùa Đóng Băng Streak";
                    price = PriceStreakFreeze;
                    if (wallet.StreakFreezes >= MaxStreakFreezes)
                    {
                        await tx.RollbackAsync();
                        return (false, $"Bạn đã sở hữu tối đa {MaxStreakFreezes} Bùa đóng băng Streak.");
                    }
                    if (wallet.Coins < price)
                    {
                        await tx.RollbackAsync();
                        return (false, $"Bạn không đủ Xu (cần {price} Xu, hiện có {wallet.Coins} Xu).");
                    }
                    wallet.Coins -= price;
                    wallet.StreakFreezes += 1;
                    wallet.UpdatedAtUtc = now;
                    effectSummary = $"Đã thêm 1 Bùa đóng băng Streak (tổng dự trữ: {wallet.StreakFreezes}/{MaxStreakFreezes}).";
                    break;

                case ItemCoachExtraQuota:
                    itemName = "Vé Thêm Lượt AI Coach";
                    price = PriceCoachExtraQuota;
                    var latestSlot = await db.CoachQuotaSlots
                        .Where(s => s.UserId == userId && s.DateUtc == today)
                        .OrderByDescending(s => s.SlotIndex)
                        .FirstOrDefaultAsync();
                    if (latestSlot == null)
                    {
                        await tx.RollbackAsync();
                        return (false, "Hôm nay bạn chưa sử dụng lượt AI Coach nào nên chưa cần mua thêm vé.");
                    }
                    if (wallet.Coins < price)
                    {
                        await tx.RollbackAsync();
                        return (false, $"Bạn không đủ Xu (cần {price} Xu, hiện có {wallet.Coins} Xu).");
                    }
                    wallet.Coins -= price;
                    wallet.UpdatedAtUtc = now;
                    db.CoachQuotaSlots.Remove(latestSlot);
                    effectSummary = "Đã cộng thêm +1 lượt chấm bài AI Coach cho hôm nay.";
                    break;

                case ItemMysteryXp:
                    itemName = "Rương Bí Ẩn Học Tập";
                    price = PriceMysteryXp;
                    var alreadyOpened = await db.ShopPurchaseLogs
                        .AnyAsync(p => p.UserId == userId && p.ItemKey == ItemMysteryXp && p.PurchasedAtUtc >= today && p.PurchasedAtUtc < tomorrow);
                    if (alreadyOpened)
                    {
                        await tx.RollbackAsync();
                        return (false, "Mỗi ngày chỉ được mở Rương Bí Ẩn tối đa 1 lần.");
                    }
                    if (wallet.Coins < price)
                    {
                        await tx.RollbackAsync();
                        return (false, $"Bạn không đủ Xu (cần {price} Xu, hiện có {wallet.Coins} Xu).");
                    }
                    var bonusXp = 25 + RandomNumberGenerator.GetInt32(0, 8) * 5; // 25..60 XP
                    wallet.Coins -= price;
                    wallet.UpdatedAtUtc = now;
                    user.Xp += bonusXp;
                    LearningRules.Study(user, now, wallet);
                    db.XpEvents.Add(new XpEvent
                    {
                        UserId = userId,
                        Amount = bonusXp,
                        CreatedAt = now
                    });
                    effectSummary = $"Mở rương trúng thưởng +{bonusXp} XP!";
                    break;

                default:
                    await tx.RollbackAsync();
                    return (false, "Vật phẩm không hợp lệ.");
            }

            db.ShopPurchaseLogs.Add(new ShopPurchaseLog
            {
                UserId = userId,
                ItemKey = key,
                ItemName = itemName,
                CoinsSpent = price,
                EffectSummary = effectSummary,
                PurchasedAtUtc = now
            });

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return (true, $"Mua thành công \"{itemName}\" (-{price} Xu). {effectSummary}");
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync();
            return (false, "Giao dịch gặp xung đột đồng thời. Vui lòng thử lại.");
        }
    }
}
