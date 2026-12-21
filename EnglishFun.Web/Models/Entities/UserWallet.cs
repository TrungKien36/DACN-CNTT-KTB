using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

/// <summary>
/// Ví Xu và vật phẩm Game hóa tách riêng theo quan hệ 1-1 với AppUser (giống AccountSecurity),
/// giúp mở rộng tính năng Game hóa mà không phá vỡ cấu trúc bảng Users cũ.
/// </summary>
public class UserWallet
{
    public Guid UserId { get; set; }

    public AppUser User { get; set; } = null!;

    public int Coins { get; set; } = 50;

    public int StreakFreezes { get; set; }

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    [ConcurrencyCheck]
    public Guid Version { get; set; } = Guid.NewGuid();
}
