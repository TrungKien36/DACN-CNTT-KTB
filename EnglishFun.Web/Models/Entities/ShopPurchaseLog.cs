using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

/// <summary>
/// Lịch sử mua vật phẩm Game hóa bằng Xu (Coins) tại Cửa hàng EnglishFun (/Shop).
/// </summary>
public class ShopPurchaseLog
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public AppUser User { get; set; } = null!;

    [Required, MaxLength(50)]
    public string ItemKey { get; set; } = "";

    [Required, MaxLength(120)]
    public string ItemName { get; set; } = "";

    public int CoinsSpent { get; set; }

    [Required, MaxLength(300)]
    public string EffectSummary { get; set; } = "";

    public DateTime PurchasedAtUtc { get; set; } = DateTime.UtcNow;
}
