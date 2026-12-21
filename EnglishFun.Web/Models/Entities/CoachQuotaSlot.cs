using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public class CoachQuotaSlot
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public DateTime DateUtc { get; set; } // UTC midnight

    public int SlotIndex { get; set; } // 1, 2, ..., DailyQuota

    public Guid JobId { get; set; }
    public CoachJob Job { get; set; } = null!;

    public DateTime ReservedAtUtc { get; set; } = DateTime.UtcNow;
}
