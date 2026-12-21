using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

/// <summary>
/// Lưu vết các Nhiệm vụ hằng ngày (Daily Quests) mà học viên đã nhận thưởng XP,
/// chống nhận thưởng trùng lặp trong cùng một ngày.
/// </summary>
public class DailyQuestClaim
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public AppUser User { get; set; } = null!;

    public DateTime DateUtc { get; set; }

    [Required, MaxLength(50)]
    public string QuestKey { get; set; } = "";

    public int XpReward { get; set; }

    public DateTime ClaimedAtUtc { get; set; } = DateTime.UtcNow;
}
